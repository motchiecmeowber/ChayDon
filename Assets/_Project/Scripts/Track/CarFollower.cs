using System.Collections.Generic;
using UnityEngine;

// AI scooter on the main road (GDD 3.1.5, 4.3): keeps its lane below the player's speed, slows behind traffic
// (target speed (d - d0) / τ), swerves to a free lane around barriers, on the horn or when hit.
// It never cuts in just ahead of the player; with nowhere to swerve it hurries ahead instead, so the player always has a way out.
// Positions are route distance and lane offset; gaps to other vehicles are measured along the route, so bends work.
// Speed is always low enough to stop (at Brake) before the player and before barriers; a hurrying scooter may close
// up on other scooters but still keeps a stopping distance to them.
[RequireComponent(typeof(Obstacle))]
public class CarFollower : MonoBehaviour, IRouteFollower
{
    const float LaneWidth = 3f, RayRange = 35f, MinGap = 6f, Reaction = 1.2f, BodyLength = 2f;  // 35 m: stop from 13 m/s
    const float None = float.PositiveInfinity;  // gap when nothing is in range
    const float Brake = 4f, Accel = 2f, SwerveTime = 0.5f, BarrierLookAhead = 14f, LaneClearance = 7f;
    const float SwerveRest = 1f;  // seconds after a swerve before another barrier swerve
    const float SwerveRetry = 0.4f;  // seconds before trying again when no lane was clear
    const float HurrySpeed = 13f, HurryTime = 2.5f, HurryAccel = 9f;  // pulls away from the player within about 1 s
    const float HurryKick = 9f;                     // speed reached at once when told to hurry, if there is room
    const float HurryGap = 2.5f, HurryReaction = 0.5f;  // tailgates other scooters while hurrying
    const float PlayerKeep = 8f;                    // never closer than this behind the player, even hurrying
    const float YieldBehind = 20f, YieldAhead = 5f;    // never cut into the player's lane this close
    const float Gravity = 9.81f, CurveLeanScale = 0.6f, MaxCurveLean = 25f;  // same curve lean as the player
    const float ParkOffset = 5.6f, SpotBehind = 8f, EndMargin = 35f;  // stop this far before the route's end
    const int DeliverySide = 1;  // the player pulls over into the right lane (RouteBuilder.DeliveryLane)

    public static readonly List<CarFollower> All = new List<CarFollower>();
    static readonly Collider[] spotOverlaps = new Collider[16];

    // The player's scooter, so AI never cuts in right in front of it; set by TrafficSpawner.
    public static IRouteFollower Player;

    // The road everyone drives on; set by TrafficSpawner.
    public static RoutePath Route;

    [SerializeField] float laneSpeed = 6f;

    readonly RaycastHit[] hits = new RaycastHit[16];
    readonly Collider[] overlaps = new Collider[16];
    Obstacle obstacle;
    float speed;
    float distance;
    float parkAt;                           // route distance of its kerb spot once parked
    bool leaving;                           // past the park point: only enters the right lane to park there
    float kerbFrom;                         // route distance past which it may move to the kerb
    float fromX, toX, offset, swerve = 1f;
    float restLeft;
    float hurryLeft;
    float wobbleLeft;
    float lean;

    public int Lane { get; private set; }

    // Pulled over at the kerb near the end of the route, out of traffic.
    public bool Parked { get; private set; }

    // Current forward speed in m/s.
    public float Speed => speed;

    public float RouteDistance => distance;
    public float LateralOffset => offset;
    public bool OnMainRoad => true;
    public bool WantsAlley => false;

    void Awake() => obstacle = GetComponent<Obstacle>();

    void OnEnable()
    {
        All.Add(this);
        obstacle.Struck += OnStruck;
    }

    void OnDisable()
    {
        All.Remove(this);
        obstacle.Struck -= OnStruck;
    }

    // True if a scooter at 'speed' can be put in 'lane' at route distance s: no scooter or barrier from 8 m behind
    // to its stopping distance ahead, and no faster scooter behind that could not stop for it.
    public static bool SpotClear(int lane, float s, float speed)
    {
        float ahead = MinGap + BodyLength + speed * speed / (2f * Brake);
        foreach (CarFollower car in All)
        {
            float d = car.distance - s;
            bool inLane = car.Parked ? Mathf.Abs(car.offset - lane * LaneWidth) < LaneWidth * 0.5f : car.Lane == lane;
            if (inLane && d < ahead && -d < Mathf.Max(SpotBehind, BehindNeeded(car.speed, speed)))
                return false;
        }
        if (Route == null)
            return true;
        float middle = (ahead - SpotBehind) * 0.5f;
        Vector3 center = Route.Sample(s + middle, out Quaternion heading) + heading * new Vector3(lane * LaneWidth, 1f, 0f);
        int count = Physics.OverlapBoxNonAlloc(center, new Vector3(1.2f, 1f, (ahead + SpotBehind) * 0.5f), spotOverlaps,
                                               heading, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
            if (IsBarrier(spotOverlaps[i].GetComponentInParent<Obstacle>()))
                return false;
        return true;
    }

    // Places the scooter in a lane at a route distance with its own cruise speed.
    public void Place(int lane, float routeDistance, float cruiseSpeed)
    {
        Lane = lane;
        Parked = false;
        leaving = false;
        laneSpeed = speed = cruiseSpeed;
        distance = routeDistance;
        offset = fromX = toX = lane * LaneWidth;
        swerve = 1f;
        wobbleLeft = hurryLeft = restLeft = lean = 0f;
        Pose(0f, 1f);
        SyncObstacle();
    }

    // Leaves traffic near the end of the route: from an outer lane, stops at a kerb spot on its side past every scooter
    // already parked there, staying in its lane until it has passed them (so it never drives through one). A middle-lane
    // scooter first swerves out (called again each frame); one that never gets out stops before the end of the road.
    public void Park()
    {
        if (Parked)
            return;
        hurryLeft = 0f;  // no more hurrying near the end
        leaving = true;
        if (Lane == 0)
        {
            int first = Random.value < 0.5f ? -1 : 1;
            if (restLeft <= 0f && !(KerbSpot(first, out _, out _) && Swerve(first, true)))
                if (KerbSpot(-first, out _, out _))
                    Swerve(-first, true);
            return;
        }
        int side = Lane;
        if (!KerbSpot(side, out float spot, out float from))
        {
            // Kerb full: wait before the end of the road, but never in the right lane, where the player pulls over
            // with swipes locked. If the middle lane is not free either, it leaves (rare: about 13 parked already).
            if (side == DeliverySide && restLeft <= 0f && !Swerve(-side, true))
                gameObject.SetActive(false);
            return;
        }
        parkAt = spot;
        kerbFrom = from;
        Parked = true;
        Lane = 2 * side;  // outside the three lanes, so lane checks ignore it (its offset still shows it to others)
        SyncObstacle();
        MoveToKerb();
    }

    // Kerb spot on 'side' for this scooter: where it can stop, past every scooter parked there; false if that is beyond
    // the end of the road. 'from' is where it may leave its lane (past the parked ones).
    bool KerbSpot(int side, out float spot, out float from)
    {
        spot = distance + speed * speed / (2f * Brake);
        from = float.NegativeInfinity;
        foreach (CarFollower car in All)
        {
            if (!car.Parked || car.Lane != 2 * side)
                continue;
            spot = Mathf.Max(spot, car.parkAt + BodyLength + 2f);
            from = Mathf.Max(from, car.parkAt + BodyLength);
        }
        return Route == null || spot <= Route.Length - EndMargin;
    }

    // Starts the move to the kerb once past the scooters parked there; until then it stays in its lane.
    void MoveToKerb()
    {
        float kerb = Mathf.Sign(Lane) * ParkOffset;
        if (toX == kerb || distance < kerbFrom)
            return;
        fromX = offset;
        toX = kerb;
        swerve = 0f;
    }

    // Moves to a free lane, preferring 'preferred' (-1 or 1, 0 = either): a neighbour first, or two lanes over when
    // the middle lane has no scooter and no player close. Stays (and brakes behind the obstacle) when nothing is clear.
    // 'only' limits it to the neighbouring lane on the preferred side.
    public bool Swerve(int preferred = 0, bool only = false)
    {
        if (Parked)
            return false;
        int first = preferred != 0 ? preferred : (Random.value < 0.5f ? -1 : 1);
        for (int step = 1; step <= 2; step++)
        {
            for (int k = 0; k < 2; k++)
            {
                if (only && (k > 0 || step > 1))
                    continue;
                int side = k == 0 ? first : -first;
                int target = Lane + side * step;
                if (target < -1 || target > 1 || !LaneClear(target))
                    continue;
                if (leaving && target == DeliverySide && !KerbSpot(DeliverySide, out _, out _))  // keep the pull-over lane free
                    continue;
                if (step == 2 && (!CarsClear(Lane + side) || PlayerClose(Lane + side)))
                    continue;
                Lane = target;
                fromX = offset;
                toX = target * LaneWidth;
                swerve = 0f;
                restLeft = SwerveTime + SwerveRest;
                SyncObstacle();
                return true;
            }
        }
        restLeft = Mathf.Max(restLeft, SwerveRetry);
        return false;
    }

    // Speeds up past the player's speed for a moment to clear a choke (horn or hit with no lane to swerve into).
    // The slow scooter just ahead in the same lane hurries too, so the whole queue clears. False for a parked scooter.
    public bool Hurry()
    {
        if (Parked)
            return false;
        if (hurryLeft > HurryTime * 0.5f)
            return true;
        hurryLeft = HurryTime;
        speed = Mathf.Max(speed, Mathf.Min(HurryKick, Allowed(true, Barrier())));
        CarFollower ahead = null;
        foreach (CarFollower car in All)
        {
            float d = car.distance - distance;
            if (car != this && car.Lane == Lane && d > 0f && d < RayRange && (ahead == null || d < ahead.distance - distance))
                ahead = car;
        }
        if (ahead != null)
            ahead.Hurry();
        return true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        restLeft = Mathf.Max(0f, restLeft - dt);
        hurryLeft = Mathf.Max(0f, hurryLeft - dt);
        if (Parked)
            MoveToKerb();
        float barrier = Barrier();
        // Swerves only for real barriers; the end of the road is not something to swerve around.
        if (!Parked && restLeft <= 0f && BarrierAhead() < BarrierLookAhead && Swerve())
            barrier = Barrier();
        bool hurrying = hurryLeft > 0f;
        float target = Mathf.Clamp(Allowed(hurrying, barrier), 0f, hurrying ? HurrySpeed : laneSpeed);
        speed += Mathf.Clamp(target - speed, -Brake * dt, (hurrying ? HurryAccel : Accel) * dt);
        distance += speed * dt;

        swerve = Mathf.Min(1f, swerve + dt / SwerveTime);
        float s = swerve * swerve * (3f - 2f * swerve);
        offset = Mathf.Lerp(fromX, toX, s);
        wobbleLeft = Mathf.Max(0f, wobbleLeft - dt);
        Pose((toX - fromX) * (1f - swerve) * -4f, 1f - Mathf.Exp(-12f * dt));
    }

    // Highest speed the gaps ahead allow: scooters (tailgated while hurrying), the player and barriers (always with
    // normal spacing), each also capped so it can still stop in time.
    // Gaps are None (infinite) when nothing is within range, so they do not cap the speed.
    float Allowed(bool hurrying, float barrier)
    {
        float cars = VehicleAhead();
        float carSpeed = hurrying
            ? Mathf.Min((cars - HurryGap) / HurryReaction, StopSpeed(cars, HurryGap))
            : (cars - MinGap) / Reaction;
        float player = PlayerAhead();
        float playerSpeed = Mathf.Min((player - MinGap) / Reaction, StopSpeed(player, PlayerKeep));
        float barrierSpeed = Mathf.Min((barrier - MinGap) / Reaction, StopSpeed(barrier, MinGap));
        return Mathf.Min(carSpeed, Mathf.Min(playerSpeed, barrierSpeed));
    }

    // How far behind a scooter at 'own' speed one at 'behind' speed must be to stop for it (both braking at Brake).
    static float BehindNeeded(float behind, float own) =>
        MinGap + BodyLength + Mathf.Max(0f, behind * behind - own * own) / (2f * Brake);

    // Highest speed that can still stop, braking at Brake, 'keep' metres short of something 'gap' metres ahead.
    static float StopSpeed(float gap, float keep) => Mathf.Sqrt(2f * Brake * Mathf.Max(0f, gap - keep));

    // Puts the scooter on the road at its distance and offset; leans for swerves and curves, eased by 'blend' (0..1).
    void Pose(float swerveLean, float blend)
    {
        Vector3 center;
        Quaternion heading;
        float curvature = 0f;
        if (Route != null)
        {
            center = Route.Sample(distance, out heading, out curvature);
        }
        else
        {
            center = new Vector3(0f, 0f, distance);
            heading = Quaternion.identity;
        }
        lean = Mathf.Lerp(lean, Mathf.Clamp(CurveLean(curvature) + swerveLean, -MaxCurveLean, MaxCurveLean), blend);
        float wobble = Mathf.Sin(Time.time * 26f) * 16f * wobbleLeft;
        transform.SetPositionAndRotation(center + heading * Vector3.right * offset, heading * Quaternion.Euler(0f, 0f, lean + wobble));
    }

    // Lean into the road's curve: atan(v²/gR) scaled down, R measured at this lane (as VehicleAnimator does for the player).
    float CurveLean(float curvature)
    {
        if (Mathf.Abs(curvature) < 1e-4f)
            return 0f;
        float radius = Mathf.Max(1f, 1f / Mathf.Abs(curvature) - Mathf.Sign(curvature) * offset);
        float physical = Mathf.Atan(speed * speed / (Gravity * radius)) * Mathf.Rad2Deg;
        return -Mathf.Sign(curvature) * Mathf.Min(physical * CurveLeanScale, MaxCurveLean);
    }

    // True if something at lateral offset x shares road with this scooter, counting both lanes during a swerve.
    bool Overlaps(float x, float xTo) =>
        Mathf.Abs(x - offset) < LaneWidth * 0.5f || Mathf.Abs(x - toX) < LaneWidth * 0.5f ||
        Mathf.Abs(xTo - offset) < LaneWidth * 0.5f;

    // Route gap to the nearest scooter ahead on this scooter's road (current and target lane).
    float VehicleAhead()
    {
        float nearest = None;
        foreach (CarFollower car in All)
            if (car != this && Overlaps(car.offset, car.toX))
                nearest = Gap(car.distance, nearest);
        return nearest;
    }

    // Route gap to the player if it is ahead on this scooter's road (counting the lane it is moving to).
    float PlayerAhead()
    {
        if (Player == null || !Player.OnMainRoad || !Overlaps(Player.LateralOffset, Player.Lane * LaneWidth))
            return None;
        return Gap(Player.RouteDistance, None);
    }

    // Nearer of 'nearest' and the gap to something at otherDistance, if that is ahead within RayRange.
    float Gap(float otherDistance, float nearest)
    {
        float d = otherDistance - distance;
        return d > 0f && d < RayRange ? Mathf.Min(nearest, Mathf.Max(0f, d - BodyLength)) : nearest;
    }

    // What this scooter must stop for besides vehicles: its kerb spot once parked, else barriers ahead and the end of
    // the road (so no scooter enters the dead-end branch). Each is a gap measured like a barrier's (stop MinGap short).
    float Barrier()
    {
        if (Parked)
            return Mathf.Max(0f, parkAt - distance + MinGap);
        float gap = BarrierAhead();
        if (Route != null)
            gap = Mathf.Min(gap, Mathf.Max(0f, Route.Length - EndMargin - distance + MinGap));
        return gap;
    }

    // Distance to the nearest barrier ahead in this lane (potholes and vehicles ignored); barriers sit on straights only.
    float BarrierAhead()
    {
        Vector3 origin = transform.position + Vector3.up * 0.8f + Heading * Vector3.forward * 1.2f;
        int count = Physics.SphereCastNonAlloc(origin, 0.4f, Heading * Vector3.forward, hits, RayRange, ~0, QueryTriggerInteraction.Collide);
        float nearest = None;
        for (int i = 0; i < count; i++)
            if (IsBarrier(hits[i].collider.GetComponentInParent<Obstacle>()))
                nearest = Mathf.Min(nearest, hits[i].distance);
        return nearest;
    }

    static bool IsBarrier(Obstacle o) => o != null && o.kind != ObstacleKind.Pothole && o.kind != ObstacleKind.Vehicle;

    // True if 'lane' has no scooter closer ahead than this scooter's stopping distance, and none behind closer than
    // 7 m or than it needs to stop for this one.
    bool CarsClear(int lane)
    {
        float ahead = Mathf.Max(LaneClearance, BodyLength + MinGap * 0.5f + speed * speed / (2f * Brake));
        foreach (CarFollower car in All)
        {
            float d = car.distance - distance;
            bool inLane = car.Lane == lane || (car.Parked && Mathf.Abs(car.offset - lane * LaneWidth) < LaneWidth * 0.5f);
            if (car != this && inLane && d < ahead && -d < Mathf.Max(LaneClearance, BehindNeeded(car.speed, speed)))
                return false;
        }
        return true;
    }

    // True if the player is in 'lane' (or moving to it) just behind or barely ahead of this scooter.
    bool PlayerClose(int lane)
    {
        if (Player == null || !Player.OnMainRoad)
            return false;
        float x = lane * LaneWidth;
        if (Mathf.Abs(Player.LateralOffset - x) >= LaneWidth * 0.5f && Player.Lane != lane)
            return false;
        float behind = distance - Player.RouteDistance;
        return behind > -YieldAhead && behind < YieldBehind;
    }

    // True if no scooter is too close, no barrier lies in the next ~18 m and the player is not just behind in that lane.
    bool LaneClear(int lane)
    {
        if (PlayerClose(lane) || !CarsClear(lane))
            return false;
        float near = -2f, far = BarrierLookAhead + 4f;
        Quaternion heading = Heading;
        Vector3 center = transform.position + heading * new Vector3(lane * LaneWidth - offset, 1f - transform.position.y, (near + far) * 0.5f);
        var half = new Vector3(1.2f, 1f, (far - near) * 0.5f);
        int count = Physics.OverlapBoxNonAlloc(center, half, overlaps, heading, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
            if (IsBarrier(overlaps[i].GetComponentInParent<Obstacle>()))
                return false;
        return true;
    }

    // Road direction without the lean.
    Quaternion Heading => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

    // Hit by the player: wobble, lose speed and swerve away from the player's side. Only a scooter ahead of the player
    // hurries off; one level with or behind it brakes instead, so it never runs into the slowed player.
    void OnStruck(Vector3 from)
    {
        wobbleLeft = 1f;
        speed *= 0.5f;
        float side = Vector3.Dot(transform.position - from, Heading * Vector3.right);
        if (Swerve(side >= 0f ? 1 : -1))
            return;
        bool ahead = Player == null || distance > Player.RouteDistance + 0.5f;
        if (ahead)
            Hurry();
        else
            speed *= 0.5f;
    }

    void SyncObstacle() => obstacle.minLane = obstacle.maxLane = Lane;
}
