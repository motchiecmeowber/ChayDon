using System.Collections.Generic;
using UnityEngine;

// Main-road traffic kinds: scooters weave (swerve on the horn or when hit); cars and buses keep their lane except for
// barriers, never yield to the horn, and buses stop at bus stops in the right lane.
public enum TrafficKind
{
    Scooter,
    Car,
    Bus
}

// AI vehicle on the main road (GDD 3.1.5, 4.3): keeps its lane below the player's speed, slows behind traffic
// (target speed (d - d0) / τ), swerves to a free lane around barriers (scooters also on the horn or when hit).
// It never cuts in just ahead of the player; with nowhere to swerve it hurries ahead instead, so the player always has a way out.
// Positions are route distance and lane offset; gaps to other vehicles are measured along the route, so bends work.
// Speed is always low enough to stop (at Brake) before the player and before barriers; a hurrying scooter may close
// up on other scooters but still keeps a stopping distance to them.
[RequireComponent(typeof(Obstacle))]
public class CarFollower : MonoBehaviour, IRouteFollower
{
    const float LaneWidth = 3f, RayRange = 35f, MinGap = 6f, Reaction = 1.2f;  // 35 m: stop from 13 m/s
    const float PlayerHalf = 1f;    // half the player's scooter length
    const int BusLane = 1;          // buses pull over into the right lane for a stop
    const float BusDwell = 4f, StopReach = 1f;  // seconds at a stop
    const float StoppedSpeed = 0.5f, SqueezeWait = 2f, SqueezeGap = 1.5f;  // scooters squeeze after waiting 2 s
    const float QueueWait = 3f, QueueReach = 40f, OutOfSight = 120f;
    const int QueueCap = 4;           // at most about 4 vehicles stand in a queue
    const float EarlyLook = 50f;      // sees barriers this far ahead and changes lane early while gaps are easy
    const float ZipperReach = 25f;    // lets a blocked vehicle this far ahead in the next lane merge in front
    const float ZipperPlayerBehind = 70f;  // but not with the player this close behind: it could not pull away in time
    const int NoMerge = int.MinValue;
    const float OnlyWayBehind = 35f, OnlyWayReach = 15f;  // player this close behind; lanes checked this far around
    const float BusApproach = 150f, BusLineShare = 0.75f;  // moves right this far before a stop; share of stops on its line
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

    public static readonly List<CarFollower> All = new List<CarFollower>();
    static readonly Collider[] spotOverlaps = new Collider[64];

    // The player's scooter, so AI never cuts in right in front of it; set by TrafficSpawner.
    public static IRouteFollower Player;

    // The road everyone drives on; set by TrafficSpawner.
    public static RoutePath Route;

    // Route distances of the bus stops (right side), in order; set by TrafficSpawner.
    public static IReadOnlyList<float> BusStops;

    // Side the player pulls over to at the customer (RouteBuilder.DeliveryLane); set by TrafficSpawner.
    public static int DeliverySide = 1;

    // Route distance traffic stops and parks before (short of the customer's door); set by TrafficSpawner.
    public static float ParkLimit = float.PositiveInfinity;

    float EndLimit => Mathf.Min(Route.Length - EndMargin, ParkLimit);

    // Whether people wait at each bus stop; set by TrafficSpawner.
    public static IReadOnlyList<bool> BusStopWaiting;

    [SerializeField] float laneSpeed = 6f;

    readonly RaycastHit[] hits = new RaycastHit[64];
    readonly Collider[] overlaps = new Collider[64];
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
    float halfLength = 1f;                  // half the vehicle's length along the road
    const float LongHalf = 3.2f;            // longer than 6.4 m: a long vehicle
    const float SignalAhead = 25f, SignalCurve = 1f / 40f;  // blinks this far before a bend tighter than R 40 m
    const float CurveSlowAhead = 8f, CurveSlowCurve = 1f / 25f, CurveSlow = 0.6f;  // slows in bends tighter than R 25 m
    float dwellLeft;                        // bus: seconds still to wait at a stop
    int nextStop;                           // bus: index of the next bus stop
    float onlyWayIn;                        // car or bus: seconds until the next only-way check
    int mergeLane = NoMerge;
    float waited;                           // seconds standing still (not at a bus stop)                // lane it waits to merge into (a barrier ahead in its own), or NoMerge
    bool stopsNext;                         // bus: it stops at the next stop (people wait and it is on its line)

    public TrafficKind Kind { get; private set; }

    // A bus or truck: its straight body swings out over the next lane in a bend (about 0.9 m in a 90° bend).
    public bool IsLong => halfLength > LongHalf;

    // Blinker of a long vehicle: -1 left, 1 right before and in a bend, 0 otherwise (see TurnSignal).
    public int Signal { get; private set; }

    // Removed from a long queue; TrafficSpawner places it again ahead.
    public bool Dropped { get; set; }

    // Scooters swerve and hurry on the horn or when hit; cars and buses keep going.
    public bool Yields => Kind == TrafficKind.Scooter;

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

    // Sets what this vehicle is and its length; called once by TrafficSpawner.
    public void Configure(TrafficKind kind, float length)
    {
        Kind = kind;
        halfLength = Mathf.Max(0.5f, length * 0.5f);
    }

    // True if a vehicle 'half' metres half-long at 'speed' can be put in 'lane' at route distance s: no vehicle or
    // barrier from 8 m behind to its stopping distance ahead, and no faster vehicle behind that could not stop for it.
    public static bool SpotClear(int lane, float s, float speed, float half = 1f)
    {
        float ahead = MinGap + 2f * half + speed * speed / (2f * Brake);
        foreach (CarFollower car in All)
        {
            float d = car.distance - s;
            bool inLane = car.Parked ? Mathf.Abs(car.offset - lane * LaneWidth) < LaneWidth * 0.5f : car.Lane == lane;
            float reach = half + car.halfLength;
            if (inLane && d < ahead + reach && -d < Mathf.Max(SpotBehind + reach, BehindNeeded(car.speed, speed, reach)))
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
        wobbleLeft = hurryLeft = restLeft = lean = dwellLeft = waited = 0f;
        nextStop = 0;
        while (BusStops != null && nextStop < BusStops.Count && BusStops[nextStop] < distance)
            nextStop++;
        ChooseStop();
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
            spot = Mathf.Max(spot, car.parkAt + car.halfLength + halfLength + 2f);
            from = Mathf.Max(from, car.parkAt + car.halfLength + halfLength);
        }
        return Route == null || spot <= EndLimit;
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
    public bool Hurry() => Yields && Rush();

    // The player pulls over across this lane: leave it (away from 'playerLane' side if possible), else speed off.
    public void MakeWay(int playerLane)
    {
        if (Parked)
            return;
        int away = Lane == playerLane ? 0 : (Lane > playerLane ? 1 : -1);
        if (!Swerve(away, false))
            Rush();
    }

    // True if the player rides level with this long vehicle in the next lane on the outside of the bend it signals:
    // where its body swings out.
    public bool PlayerOnOutside()
    {
        if (Signal == 0 || Player == null || !Player.OnMainRoad)
            return false;
        float d = Player.RouteDistance - distance;
        return Player.Lane == Lane - Signal && Mathf.Abs(d) < halfLength + 3f;
    }

    // Speeds off with the queue ahead of it, any kind of vehicle (horn on a car, or the player's only way through).
    public bool ClearWay() => Rush();

    // True if both lanes other than 'lane' have a vehicle within 'reach' metres of route distance s: a vehicle put in
    // 'lane' there would close the road side to side.
    public static bool WallAt(int lane, float s, float reach)
    {
        var taken = new bool[3];
        foreach (CarFollower car in All)
            if (!car.Parked && car.Lane != lane && Mathf.Abs(car.distance - s) <= reach + car.halfLength)
                taken[car.Lane + 1] = true;
        int others = 0;
        for (int other = -1; other <= 1; other++)
            if (other != lane && taken[other + 1])
                others++;
        return others == 2;
    }

    // The slowest vehicle in 'lane' between route distances 'from' and 'to' (null if none).
    public static CarFollower SlowestIn(int lane, float from, float to)
    {
        CarFollower slowest = null;
        foreach (CarFollower car in All)
            if (car.Lane == lane && car.distance > from && car.distance < to && (slowest == null || car.speed < slowest.speed))
                slowest = car;
        return slowest;
    }

    // Ran into the player from behind: drops back and stops hurrying.
    public void GiveWay()
    {
        hurryLeft = 0f;
        speed *= 0.4f;
    }

    // Hurry for any kind: also used by cars and buses that are the player's only way through (see OtherLanesBlocked).
    bool Rush()
    {
        if (Parked || dwellLeft > 0f)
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
            ahead.Rush();  // the whole queue moves, cars included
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
        // A bus waiting at or heading for its stop keeps the old short look, so it does not leave the kerb lane
        bool busStopping = Kind == TrafficKind.Bus && (dwellLeft > 0f || stopsNext);
        float ahead = Parked ? None : BarrierAhead(busStopping ? BarrierLookAhead : EarlyLook);
        if (Parked || ahead >= EarlyLook)
            mergeLane = NoMerge;
        if (!Parked && ahead < EarlyLook && dwellLeft <= 0f && restLeft <= 0f)
        {
            // Changes lane toward one free of barriers as soon as there is a safe gap; until then asks that lane to
            // let it in (zipper). With no free lane it only swerves at the last moment, as before.
            int free = FreeNeighbour(ahead);
            bool swerved = free != NoMerge ? Swerve(free - Lane, true) : ahead < BarrierLookAhead && Swerve();
            mergeLane = swerved ? NoMerge : free;
            if (swerved)
                barrier = Barrier();
        }
        else if (!Parked && restLeft <= 0f && StoppedBusAhead() && Swerve())
        {
            barrier = Barrier();
        }
        if (Kind == TrafficKind.Bus)
            barrier = Mathf.Min(barrier, BusStopGap(dt));
        onlyWayIn -= dt;
        if (!Yields && onlyWayIn <= 0f)
        {
            onlyWayIn = 0.25f;
            if (PlayerClosingIn() && OtherLanesBlocked())
            {
                Rush();
                foreach (CarFollower car in All)  // the cars and buses shutting the other lanes move off too
                    if (car != this && !car.Yields && car.Lane != Lane && Mathf.Abs(car.distance - distance) < OnlyWayReach)
                        car.Rush();
            }
        }
        bool hurrying = hurryLeft > 0f;
        float cruise = hurrying ? HurrySpeed : laneSpeed;
        if (IsLong && Route != null)
        {
            Route.Sample(distance + SignalAhead, out Quaternion _, out float soon);
            Route.Sample(distance, out Quaternion _, out float now);
            float bend = Mathf.Abs(now) > Mathf.Abs(soon) ? now : soon;
            Signal = Mathf.Abs(bend) > SignalCurve ? (bend > 0f ? 1 : -1) : 0;
            Route.Sample(distance + CurveSlowAhead, out Quaternion _, out float near);
            if (Mathf.Abs(near) > CurveSlowCurve || Mathf.Abs(now) > CurveSlowCurve)
                cruise *= CurveSlow;  // a bus takes a sharp corner slowly
        }
        float target = Mathf.Clamp(Allowed(hurrying, barrier), 0f, cruise);
        speed += Mathf.Clamp(target - speed, -Brake * dt, (hurrying ? HurryAccel : Accel) * dt);
        waited = speed < StoppedSpeed && !Parked && dwellLeft <= 0f ? waited + dt : 0f;
        if (waited > QueueWait && FarFromPlayer() && QueueAhead() >= QueueCap)
        {
            Dropped = true;  // a long queue out of the player's sight thins out; the spawner reuses this vehicle
            gameObject.SetActive(false);
            return;
        }
        distance += speed * dt;

        if (Kind == TrafficKind.Bus && stopsNext && !Parked && Lane != BusLane && restLeft <= 0f &&
            BusStops[nextStop] - distance < BusApproach)
            Swerve(BusLane - Lane > 0 ? 1 : -1, true);  // toward the kerb for its stop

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

    void NextStop()
    {
        nextStop++;
        dwellLeft = 0f;
        ChooseStop();
    }

    // A bus stops at the next stop only if people wait there and it is on its line.
    void ChooseStop() =>
        stopsNext = Kind == TrafficKind.Bus && BusStopWaiting != null && nextStop < BusStopWaiting.Count &&
                    BusStopWaiting[nextStop] && Random.value < BusLineShare;

    // True if a bus waiting at a stop is in this lane within BarrierLookAhead (others swerve around it).
    bool StoppedBusAhead()
    {
        foreach (CarFollower car in All)
        {
            float d = car.distance - distance;
            if (car != this && car.dwellLeft > 0f && car.Lane == Lane && d > 0f && d < BarrierLookAhead)
                return true;
        }
        return false;
    }

    // Bus in the right lane: the next stop counts as a barrier until it has waited there BusDwell seconds.
    float BusStopGap(float dt)
    {
        if (BusStops == null || nextStop >= BusStops.Count)
            return None;
        float left = BusStops[nextStop] - distance;
        if (left < -StopReach || (Lane != BusLane && left < MinGap))
        {
            NextStop();  // passed it: not stopping there, or could not reach the kerb lane
            return None;
        }
        if (!stopsNext || Lane != BusLane)
        {
            dwellLeft = 0f;
            return None;
        }
        if (PlayerClosingIn() && OtherLanesBlocked())
        {
            NextStop();  // the player could not get past a waiting bus: it skips this stop
            return None;
        }
        if (left <= StopReach && speed < 0.3f)
        {
            if (dwellLeft <= 0f)
                dwellLeft = BusDwell;
            dwellLeft -= dt;
            if (dwellLeft <= 0f)
            {
                NextStop();
                return None;
            }
        }
        return Mathf.Max(0f, left + MinGap);
    }

    // How far behind a vehicle at 'own' speed one at 'behind' speed must be to stop for it (both braking at Brake);
    // 'reach' is the two half lengths.
    static float BehindNeeded(float behind, float own, float reach) =>
        MinGap + reach + Mathf.Max(0f, behind * behind - own * own) / (2f * Brake);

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
        bool leans = Kind == TrafficKind.Scooter;  // cars and buses stay upright
        float target = leans ? Mathf.Clamp(CurveLean(curvature) + swerveLean, -MaxCurveLean, MaxCurveLean) : 0f;
        lean = Mathf.Lerp(lean, target, blend);
        float wobble = leans ? Mathf.Sin(Time.time * 26f) * 16f * wobbleLeft : 0f;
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
        bool yieldToMerge = !PlayerRightBehind();
        foreach (CarFollower car in All)
        {
            if (car == this)
                continue;
            if (Overlaps(car.offset, car.toX))
                nearest = Gap(car.distance, car.halfLength, nearest);
            else if (yieldToMerge && car.mergeLane == Lane && car.distance - distance < ZipperReach)
                nearest = Gap(car.distance, car.halfLength + LaneClearance, nearest);  // room for it to merge in front (zipper)
        }
        return nearest;
    }

    // Route gap to the player if it is ahead on this scooter's road (counting the lane it is moving to).
    float PlayerAhead()
    {
        if (Player == null || !Player.OnMainRoad || !Overlaps(Player.LateralOffset, Player.Lane * LaneWidth))
            return None;
        return Gap(Player.RouteDistance, PlayerHalf, None);
    }

    // Nearer of 'nearest' and the bumper-to-bumper gap to something 'otherHalf' half-long at otherDistance, if ahead
    // within RayRange.
    float Gap(float otherDistance, float otherHalf, float nearest)
    {
        float d = otherDistance - distance;
        return d > 0f && d < RayRange + halfLength ? Mathf.Min(nearest, Mathf.Max(0f, d - halfLength - otherHalf)) : nearest;
    }

    // What this scooter must stop for besides vehicles: its kerb spot once parked, else barriers ahead and the end of
    // the road (so no scooter enters the dead-end branch). Each is a gap measured like a barrier's (stop MinGap short).
    float Barrier()
    {
        if (Parked)
            return Mathf.Max(0f, parkAt - distance + MinGap);
        float gap = BarrierAhead();
        if (Route != null)
            gap = Mathf.Min(gap, Mathf.Max(0f, EndLimit - distance + MinGap));
        return gap;
    }

    // Distance to the nearest barrier ahead in this lane (potholes and vehicles ignored); barriers sit on straights only.
    float BarrierAhead(float range = RayRange)
    {
        Vector3 origin = transform.position + Vector3.up * 0.8f + Heading * Vector3.forward * (halfLength + 0.2f);
        int count = Physics.SphereCastNonAlloc(origin, 0.4f, Heading * Vector3.forward, hits, range, ~0, QueryTriggerInteraction.Collide);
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
        foreach (CarFollower car in All)
        {
            float d = car.distance - distance, reach = halfLength + car.halfLength;
            float ahead = Mathf.Max(LaneClearance, reach + MinGap * 0.5f + speed * speed / (2f * Brake));
            float behind = Mathf.Max(LaneClearance + reach - 2f, BehindNeeded(car.speed, speed, reach));
            if (Squeezing)  // a scooter that has waited squeezes into a much smaller gap, as riders do
            {
                ahead = reach + SqueezeGap;
                behind = Mathf.Max(reach + SqueezeGap, 0.5f * BehindNeeded(car.speed, speed, reach));
            }
            bool inLane = car.Lane == lane || (car.Parked && Mathf.Abs(car.offset - lane * LaneWidth) < LaneWidth * 0.5f);
            if (car != this && inLane && d < ahead && -d < behind)
                return false;
        }
        return true;
    }

    // True if the player is in 'lane' (or moving to it) just behind or barely ahead of this scooter.
    // The player is close behind in this lane (it never brakes, so it would run into this car or bus).
    bool PlayerClosingIn()
    {
        if (Player == null || !Player.OnMainRoad || Mathf.Abs(Player.LateralOffset - offset) >= LaneWidth * 0.75f)
            return false;
        float behind = distance - halfLength - Player.RouteDistance;
        return behind > 0f && behind < OnlyWayBehind;
    }

    // True if every other lane is shut near this vehicle by a barrier or a car or bus, so the player cannot get past:
    // then this car or bus speeds off instead (the horn does not move it).
    bool OtherLanesBlocked()
    {
        for (int lane = -1; lane <= 1; lane++)
        {
            if (lane == Lane)
                continue;
            bool shut = false;
            foreach (CarFollower car in All)
            {
                float d = car.distance - distance;
                if (car != this && !car.Yields && !car.Parked && car.Lane == lane && Mathf.Abs(d) < OnlyWayReach)
                    shut = true;
            }
            if (!shut)
            {
                Quaternion heading = Heading;
                Vector3 center = transform.position + heading * new Vector3(lane * LaneWidth - offset, 1f - transform.position.y, 0f);
                var half = new Vector3(1.2f, 1f, OnlyWayReach);
                int count = Physics.OverlapBoxNonAlloc(center, half, overlaps, heading, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count && !shut; i++)
                    shut = IsBarrier(overlaps[i].GetComponentInParent<Obstacle>());
            }
            if (!shut)
                return false;
        }
        return true;
    }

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
    // A scooter that has waited a while squeezes into small gaps.
    bool Squeezing => Yields && waited > SqueezeWait;

    // Vehicles standing in this lane within QueueReach ahead (the queue this one would add to).
    int QueueAhead()
    {
        int count = 0;
        foreach (CarFollower car in All)
        {
            float d = car.distance - distance;
            if (car != this && car.Lane == Lane && d > 0f && d < QueueReach && car.speed < StoppedSpeed)
                count++;
        }
        return count;
    }

    // Behind the player, or far enough ahead that it is out of sight.
    bool FarFromPlayer() =>
        Player == null || distance < Player.RouteDistance - 10f || distance > Player.RouteDistance + OutOfSight;

    // A neighbouring lane with no barrier from here to just past 'ahead' metres, or NoMerge.
    int FreeNeighbour(float ahead)
    {
        for (int k = 0; k < 2; k++)
        {
            int lane = Lane + (k == 0 ? (Lane >= 0 ? -1 : 1) : (Lane >= 0 ? 1 : -1));
            if (lane >= -1 && lane <= 1 && !BarrierWithin(lane, distance, ahead + 10f))
                return lane;
        }
        return NoMerge;
    }

    // The player is right behind in this lane: never slow down for a merge then (it cannot brake).
    bool PlayerRightBehind()
    {
        if (Player == null || !Player.OnMainRoad || Mathf.Abs(Player.LateralOffset - offset) >= LaneWidth * 0.75f)
            return false;
        float behind = distance - Player.RouteDistance;
        return behind > 0f && behind < ZipperPlayerBehind;
    }

    // True if a barrier stands in 'lane' between route distances s and s + length (checked in 10 m boxes, bends too).
    public static bool BarrierWithin(int lane, float s, float length)
    {
        if (Route == null)
            return false;
        for (float a = 0f; a < length; a += 10f)
        {
            float step = Mathf.Min(10f, length - a);
            Vector3 center = Route.Sample(s + a + step * 0.5f, out Quaternion heading) + heading * new Vector3(lane * LaneWidth, 1f, 0f);
            int count = Physics.OverlapBoxNonAlloc(center, new Vector3(1.2f, 1f, step * 0.5f), spotOverlaps, heading, ~0,
                                                   QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (IsBarrier(spotOverlaps[i].GetComponentInParent<Obstacle>()))
                    return true;
        }
        return false;
    }

    bool LaneClear(int lane)
    {
        if (PlayerClose(lane) || !CarsClear(lane))
            return false;
        float near = -1f - halfLength, far = halfLength + BarrierLookAhead + 3f;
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
        if (!Yields)
            return;  // cars and buses: the player crashed into them, nothing changes for them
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
