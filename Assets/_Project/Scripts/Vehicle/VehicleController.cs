using UnityEngine;

// Player scooter: constant cruise speed along the route (GDD v0, no brake or boost), sideways position from LaneChanger.
// Hits dip the speed and let it recover; a crash into a heavy barrier pushes the scooter back and holds it still.
// While staggering it wobbles and ignores repeat hits.
// Alleys: the player asks to turn in by swiping toward the alley from the lane beside it before the yellow commit
// line; at the line the choice locks and, if asked, the scooter turns in by itself,
// follows the alley at full speed (swipes move between its two sub-lanes) and rejoins the main road in the same-side lane.
[RequireComponent(typeof(LaneChanger), typeof(SwipeInput))]
public class VehicleController : MonoBehaviour, IRouteFollower
{
    const float RecoilTime = 0.25f;
    const float LaneWidth = 3f, ExitClearBehind = 35f, ExitClearAhead = 10f;  // traffic cleared from the rejoin lane
    const float ExitWarning = 15f;  // metres before the exit mouth where traffic starts to see the scooter
    const float PullOverPause = 0.6f;
    const float HoldBeforeForcing = 1f;  // standing at the stop this long, it moves over even with traffic beside
    const float PullOverClearBehind = 8f, PullOverClearAhead = 10f;  // gap needed beside the scooter to pull over  // seconds between lane changes when pulling over at the customer
    const float IntentWindow = 100f; // metres before a commit line where a swipe toward the alley asks to turn in
    const float AlleyLaneX = 0.85f, AlleyFade = 6f;  // alley sub-lanes ±0.85 m; eased in and out over 6 m at the mouths

    [Tooltip("Cruise speed in m/s (GDD v0 = 40 km/h).")]
    [SerializeField] float speed = 11.11f;
    [Tooltip("Road to follow; without one the scooter drives along +Z.")]
    [SerializeField] RouteBuilder route;
    [Tooltip("Metres along the route where the scooter starts (the road begins at 0).")]
    [SerializeField] float startDistance = 8f;
    [Tooltip("Camera follow point: on the road, half way toward the current lane.")]
    [SerializeField] Transform cameraAnchor;

    LaneChanger lanes;
    SwipeInput input;
    Vector3 start;
    float recoilLeft, recoilSpeed;          // pushed backwards
    float holdLeft;                         // held still
    float slowLeft, slowTime, slowest = 1f; // recovering toward cruise speed
    float staggerLeft, staggerTime;         // wobble and hit immunity
    float stopAt = -1f, stopLength;         // pulling over at the customer
    int stopLane;
    float pullOverWait;                     // pause between lane changes while pulling over
    float heldAtStop;                       // seconds standing at the stop still short of the customer's lane
    int nextShortcut;                       // index of the next shortcut ahead
    RouteBuilder.Shortcut alley;            // chosen alley, from the commit line until rejoining
    bool inAlley;                           // on the shortcut's path (lane runs included)
    bool onAlleySurface;                    // between the two mouths: road shake applies
    bool exitCleared;                       // traffic told about the coming rejoin
    bool wantsAlley;                        // the player asked to turn into the next alley
    int alleyLane = 1;                      // alley sub-lane: -1 left, 1 right
    float alleyFrom, alleyTo, alleyX, alleyT = 1f, alleySpeed;  // sideways move between sub-lanes
    float alleyDistance;                    // metres along the shortcut's path

    public float Speed => speed;

    // Actual forward speed this frame in m/s (hits and pulling over included).
    public float CurrentSpeed { get; private set; }

    // Metres driven along the main road since the run started (frozen at the alley's start while in it).
    public float Distance { get; private set; }

    // On a shortcut: the main-road distance it stands for (exact beside the main road), so culling and traffic keep up.
    public float RouteDistance => inAlley ? alley.MainDistance(alleyDistance) : Distance;

    // Up to the entry mouth and from the exit mouth (lane runs and turn arcs) the scooter is still in or beside the
    // main road's side lane (reported as in it), so traffic must see it there.
    public bool OnMainRoad => !inAlley || BesideMainRoad;
    public float LateralOffset => inAlley ? (BesideMainRoad ? LaneWidth * alley.Side : 0f) : lanes.Offset;
    public int Lane => lanes.Lane;

    // True from the start of a shortcut's path until rejoining the main road.
    public bool OnShortcut => inAlley;

    // Before the entry mouth, and from shortly before the exit mouth so that traffic behind slows down in time.
    bool BesideMainRoad => alleyDistance < alley.MouthIn || alleyDistance > alley.MouthOut - ExitWarning;

    // Signed road curvature under the scooter (1/R, + = turning right).
    public float Curvature { get; private set; }

    public bool Staggering => staggerLeft > 0f;

    // 1 when a stagger starts, falling to 0 when it ends.
    public float StaggerProgress => Staggering ? staggerLeft / staggerTime : 0f;

    // True once the scooter has pulled over and stopped at the customer.
    public bool Stopped { get; private set; }

    // Current speed as a share of cruise speed.
    public float SpeedFactor =>
        recoilLeft > 0f || holdLeft > 0f ? 0f : slowLeft > 0f ? Mathf.Lerp(1f, slowest, slowLeft / slowTime) : 1f;

    void Awake()
    {
        lanes = GetComponent<LaneChanger>();
        input = GetComponent<SwipeInput>();
        start = transform.position;
        Distance = startDistance;
    }

    void OnEnable() => input.Swiped += OnSwiped;

    // Stopped mid-hit (order ended): end the stagger so the model stops wobbling.
    void OnDisable()
    {
        input.Swiped -= OnSwiped;
        CurrentSpeed = 0f;
        if (!Staggering)
            return;
        staggerLeft = 0f;
        EventBus.Publish(new StaggerChanged { Active = false });
    }

    // Main road: change lane. In an alley (between the mouths): move to the left or right sub-lane.
    // From the commit line to the alley mouth, and from the exit mouth on, the steering is automatic.
    // Before an alley (within IntentWindow of its commit line), any swipe toward the alley asks to turn in, moving into
    // the lane beside it if not there yet; a swipe away cancels that. Lanes change as usual either way.
    void OnSwiped(int direction)
    {
        if (stopAt >= 0f)
            return;
        if (alley != null)
        {
            if (onAlleySurface)
                SetAlleyLane(direction);
            return;
        }
        RouteBuilder.Shortcut next = NextShortcut();
        if (next != null && Distance >= next.CommitDistance - IntentWindow)
        {
            if (direction == next.Side)
            {
                if (!wantsAlley)
                    Haptics.ConfirmTick();
                wantsAlley = true;
            }
            else
            {
                wantsAlley = false;
            }
        }
        lanes.Shift(direction);
    }

    RouteBuilder.Shortcut NextShortcut() =>
        route != null && nextShortcut < route.Shortcuts.Count ? route.Shortcuts[nextShortcut] : null;

    public bool WantsAlley => wantsAlley;

    void SetAlleyLane(int lane)
    {
        if (lane == alleyLane)
            return;
        alleyLane = lane;
        alleyFrom = alleyX;
        alleyTo = lane * AlleyLaneX;
        alleyT = 0f;
    }

    // Sideways speed in m/s (lane changes, alley sub-lane moves), for the lean.
    public float LateralSpeed => inAlley ? alleySpeed : lanes.LateralSpeed;

    // Takes over the steering: moves to 'lane' and brakes evenly to stop at route distance 'distance'.
    public void PullOver(float distance, int lane)
    {
        stopAt = distance;
        heldAtStop = 0f;
        stopLength = Mathf.Max(1f, distance - Distance);
        stopLane = lane;
        // Traffic in the lanes the scooter will cross, up to the stop, moves out of the way or speeds off
        foreach (CarFollower car in CarFollower.All)
        {
            float d = car.RouteDistance - Distance;
            bool crossed = (car.Lane - lanes.Lane) * (car.Lane - stopLane) <= 0;  // between the two lanes, inclusive
            if (crossed && car.Lane != lanes.Lane && d > -PullOverClearBehind && d < distance - Distance + 10f)
                car.MakeWay(stopLane);
        }
    }

    // No AI vehicle beside the scooter in 'lane' (a little behind to a little ahead): the pull-over waits for a gap.
    bool LaneFree(int lane)
    {
        foreach (CarFollower car in CarFollower.All)
        {
            float d = car.RouteDistance - Distance;
            if (car.Lane == lane && d > -PullOverClearBehind && d < PullOverClearAhead)
                return false;
        }
        return true;
    }

    // True from the moment the scooter takes over the steering at the customer.
    public bool PullingOver => stopAt >= 0f;

    // Dips the speed to 'slowestFactor' of cruise, recovering over 'seconds'; staggers for 'staggerSeconds' (0 = none).
    public void Slow(float seconds, float slowestFactor, float staggerSeconds)
    {
        if (slowestFactor < SpeedFactor)
        {
            slowTime = slowLeft = seconds;
            slowest = slowestFactor;
        }
        Stagger(staggerSeconds);
    }

    // Heavy crash: pushed back 'recoil' metres, held still 'hold' seconds, then back to cruise over 'recover' seconds.
    public void Crash(float recoil, float hold, float recover)
    {
        recoilLeft = RecoilTime;
        recoilSpeed = recoil / RecoilTime;
        holdLeft = hold;
        slowTime = slowLeft = recover;
        slowest = 0f;
        Stagger(RecoilTime + hold);
    }

    void Stagger(float seconds)
    {
        if (seconds <= staggerLeft)
            return;
        bool started = !Staggering;
        staggerTime = staggerLeft = seconds;
        if (started)
            EventBus.Publish(new StaggerChanged { Active = true });
    }

    void Update()
    {
        float dt = Time.deltaTime;
        CurrentSpeed = 0f;
        if (recoilLeft > 0f)
        {
            float step = Mathf.Min(dt, recoilLeft);
            Advance(-recoilSpeed * step);
            recoilLeft -= step;
        }
        else if (holdLeft > 0f)
        {
            holdLeft -= dt;
        }
        else if (!Stopped)
        {
            CurrentSpeed = Mathf.Min(speed * SpeedFactor, StopSpeed());  // alley turns are wide enough for full speed
            Advance(CurrentSpeed * dt);
            slowLeft = Mathf.Max(0f, slowLeft - dt);
        }

        if (Staggering)
        {
            staggerLeft -= dt;
            if (staggerLeft <= 0f)
            {
                staggerLeft = 0f;
                EventBus.Publish(new StaggerChanged { Active = false });
            }
        }

        CheckShortcut();
        pullOverWait -= dt;
        // Standing at the stop but not yet in the customer's lane: after a moment it moves over anyway (it is not moving,
        // so traffic beside it just passes)
        if (stopAt >= 0f && lanes.Lane != stopLane && !lanes.Moving && pullOverWait <= 0f &&
            (LaneFree(lanes.Lane + (stopLane > lanes.Lane ? 1 : -1)) || heldAtStop > HoldBeforeForcing))
        {
            lanes.Shift(stopLane > lanes.Lane ? 1 : -1);  // one lane at a time, with a short pause between
            pullOverWait = PullOverPause;
        }
        lanes.Step(dt);
        StepAlleyLane(dt);
        Place();
    }

    // Moves along the main road or the alley; a recoil never backs out of an alley.
    void Advance(float metres)
    {
        if (inAlley)
            alleyDistance = Mathf.Max(0f, alleyDistance + metres);
        else
            Distance += metres;
    }

    // Commit line: the lane picks alley or main road. Turn start: switch onto the shortcut's path. Mouths: alley shake
    // on and off; at the exit mouth the side lane is cleared of traffic. Path end: rejoin the main road.
    void CheckShortcut()
    {
        if (route == null)
            return;
        if (inAlley)
        {
            bool surface = alleyDistance >= alley.MouthIn && alleyDistance < alley.MouthOut;
            if (surface != onAlleySurface)
            {
                onAlleySurface = surface;
                EventBus.Publish(new RoadChanged { Alley = surface });
                if (surface && alleyDistance < alley.MouthIn + AlleyFade)  // just entered: start in the right sub-lane
                {
                    alleyLane = 1;
                    alleyFrom = alleyTo = alleyX = AlleyLaneX;
                    alleyT = 1f;
                }
            }
            if (!exitCleared && alleyDistance >= alley.MouthOut - ExitWarning)
            {
                exitCleared = true;
                ClearExitLane();
            }
            if (alleyDistance < alley.Path.Length)
                return;
            Distance = alley.RejoinDistance + (alleyDistance - alley.Path.Length);  // keep the overshoot
            lanes.Snap(alley.Side);
            inAlley = false;
            alley = null;
            return;
        }
        if (alley != null)
        {
            if (Distance < alley.TurnDistance)
                return;
            alleyDistance = Distance - alley.TurnDistance;
            inAlley = true;
            exitCleared = false;
            return;
        }
        var list = route.Shortcuts;
        if (nextShortcut >= list.Count || Distance < list[nextShortcut].CommitDistance)
            return;
        RouteBuilder.Shortcut next = list[nextShortcut++];
        bool turnIn = wantsAlley && lanes.Lane == next.Side;  // only when asked for: no swipe, no alley
        wantsAlley = false;
        if (turnIn)
            alley = next;
        EventBus.Publish(new TurnCommitted { Alley = turnIn });
    }

    // Leaving the alley: scooters in the side lane near the rejoin point swerve away. One that cannot hurries if it is
    // ahead of where the scooter is now reported; one behind that keeps following (it sees the scooter and brakes).
    void ClearExitLane()
    {
        float reported = RouteDistance;
        foreach (CarFollower car in CarFollower.All)
        {
            float d = car.RouteDistance - alley.RejoinDistance;
            if (car.Lane != alley.Side || d <= -ExitClearBehind || d >= ExitClearAhead || car.Swerve())
                continue;
            if (car.Yields && car.RouteDistance > reported)  // cars and buses still change lane, but never hurry
                car.Hurry();
        }
    }

    // Smoothstep move between alley sub-lanes over the same time as a lane change (0.3 s).
    void StepAlleyLane(float dt)
    {
        float before = AlleyOffset();
        alleyT = Mathf.Min(1f, alleyT + dt / 0.3f);
        float s = alleyT * alleyT * (3f - 2f * alleyT);
        alleyX = Mathf.Lerp(alleyFrom, alleyTo, s);
        alleySpeed = (AlleyOffset() - before) / Mathf.Max(dt, 1e-4f);
    }

    // Sideways offset from the alley centre: the sub-lane, faded to 0 near both mouths so the turns stay centred.
    float AlleyOffset()
    {
        if (!inAlley)
            return 0f;
        float a = alleyDistance;
        float fade = Mathf.Clamp01((a - alley.MouthIn) / AlleyFade) * Mathf.Clamp01((alley.MouthOut - a) / AlleyFade);
        return alleyX * fade;
    }

    // Speed cap while pulling over: falls with the square root of the distance left, so braking is even.
    float StopSpeed()
    {
        if (stopAt < 0f)
            return float.MaxValue;
        float left = stopAt - Distance;
        if (left <= 0.05f)
        {
            Distance = stopAt;
            if (lanes.Lane != stopLane || lanes.Moving)  // not at the parking spot yet: wait here, still moving over
            {
                heldAtStop += Time.deltaTime;
                return 0f;
            }
            Stopped = true;
            return 0f;
        }
        return Mathf.Max(0.6f, speed * Mathf.Sqrt(left / stopLength));
    }

    // Puts the scooter on the road now (used before driving starts, while this component is still disabled).
    public void SnapToRoad() => Place();

    // Puts the scooter and the camera anchor on the road at the current distance and lane offset.
    // The anchor sits half a lane toward the road centre on the main road; on a shortcut it eases onto the path
    // over the lane runs, so the camera never jumps.
    void Place()
    {
        Vector3 center;
        Quaternion heading;
        float offset = lanes.Offset, anchorOffset = offset * 0.5f;
        if (inAlley)
        {
            center = alley.Path.Sample(alleyDistance, out heading, out float curvature);
            Curvature = curvature;
            offset = AlleyOffset();
            float toEnd = alley.Path.Length - alleyDistance;
            float blend = Mathf.Max(1f - alleyDistance / alley.LaneRunIn, 1f - toEnd / alley.LaneRunOut);
            anchorOffset = -0.5f * LaneWidth * alley.Side * Mathf.Clamp01(blend);
        }
        else if (route != null && route.Path != null)
        {
            center = route.Path.Sample(Distance, out heading, out float curvature);
            Curvature = curvature;
        }
        else
        {
            heading = Quaternion.identity;
            center = start + Vector3.forward * Distance;
            Curvature = 0f;
        }
        center.y = start.y;
        Vector3 right = heading * Vector3.right;
        transform.SetPositionAndRotation(center + right * offset, heading);
        if (cameraAnchor != null)
            cameraAnchor.SetPositionAndRotation(center + right * anchorOffset, heading);
    }
}
