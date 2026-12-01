using System.Collections.Generic;
using UnityEngine;

// AI scooter on the main road (GDD 3.1.5, 4.3): keeps its lane below the player's speed, slows behind traffic
// (target speed (d - d0) / τ), swerves to a free lane around barriers, on the horn or when hit.
// It never cuts in just ahead of the player; with nowhere to swerve it hurries ahead instead, so the player always has a way out.
// Positions are route distance and lane offset; gaps to other vehicles are measured along the route, so bends work.
[RequireComponent(typeof(Obstacle))]
public class CarFollower : MonoBehaviour, IRouteFollower
{
    const float LaneWidth = 3f, RayRange = 25f, MinGap = 6f, Reaction = 1.2f, BodyLength = 2f;
    const float Brake = 4f, Accel = 2f, SwerveTime = 0.5f, BarrierLookAhead = 14f, LaneClearance = 7f;
    const float SwerveRest = 1f;  // seconds after a swerve before another barrier swerve
    const float HurrySpeed = 13f, HurryTime = 2.5f, HurryAccel = 9f;  // pulls away from the player within about 1 s
    const float HurryKick = 9f;                     // speed reached at once when told to hurry
    const float HurryGap = 2.5f, HurryReaction = 0.5f;  // tailgates while hurrying, so a slow car ahead does not hold it back
    const float YieldBehind = 20f, YieldAhead = 5f;    // never cut into the player's lane this close
    const float Gravity = 9.81f, CurveLeanScale = 0.6f, MaxCurveLean = 25f;  // same curve lean as the player

    public static readonly List<CarFollower> All = new List<CarFollower>();

    // The player's scooter, so AI never cuts in right in front of it; set by TrafficSpawner.
    public static IRouteFollower Player;

    // The road everyone drives on; set by TrafficSpawner.
    public static RoutePath Route;

    [SerializeField] float laneSpeed = 6f;

    readonly RaycastHit[] hits = new RaycastHit[8];
    readonly Collider[] overlaps = new Collider[16];
    Obstacle obstacle;
    float speed;
    float distance;
    float fromX, toX, offset, swerve = 1f;
    float restLeft;
    float hurryLeft;
    float wobbleLeft;
    float lean;

    public int Lane { get; private set; }

    // Current forward speed in m/s.
    public float Speed => speed;

    public float RouteDistance => distance;
    public float LateralOffset => offset;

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

    // Places the scooter in a lane at a route distance with its own cruise speed.
    public void Place(int lane, float routeDistance, float cruiseSpeed)
    {
        Lane = lane;
        laneSpeed = speed = cruiseSpeed;
        distance = routeDistance;
        offset = fromX = toX = lane * LaneWidth;
        swerve = 1f;
        wobbleLeft = hurryLeft = restLeft = lean = 0f;
        Pose(0f, 1f);
        SyncObstacle();
    }

    // Moves to a neighbouring lane that is clear of scooters and barriers, preferring 'preferred' (-1 or 1, 0 = either).
    // Stays (and brakes behind the obstacle) when neither side is clear.
    public bool Swerve(int preferred = 0)
    {
        int first = preferred != 0 ? preferred : (Random.value < 0.5f ? -1 : 1);
        foreach (int side in new[] { first, -first })
        {
            int target = Lane + side;
            if (target < -1 || target > 1 || !LaneClear(target))
                continue;
            Lane = target;
            fromX = offset;
            toX = target * LaneWidth;
            swerve = 0f;
            restLeft = SwerveTime + SwerveRest;
            SyncObstacle();
            return true;
        }
        return false;
    }

    // Speeds up past the player's speed for a moment to clear a choke (horn or hit with no lane to swerve into).
    // The slow scooter just ahead in the same lane hurries too, so the whole queue clears.
    public void Hurry()
    {
        if (hurryLeft > HurryTime * 0.5f)
            return;
        hurryLeft = HurryTime;
        speed = Mathf.Max(speed, HurryKick);
        CarFollower ahead = null;
        foreach (CarFollower car in All)
        {
            float d = car.distance - distance;
            if (car != this && car.Lane == Lane && d > 0f && d < RayRange && (ahead == null || d < ahead.distance - distance))
                ahead = car;
        }
        if (ahead != null)
            ahead.Hurry();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        restLeft = Mathf.Max(0f, restLeft - dt);
        hurryLeft = Mathf.Max(0f, hurryLeft - dt);
        float barrierGap = BarrierAhead();
        if (barrierGap < BarrierLookAhead && restLeft <= 0f)
            Swerve();
        bool hurrying = hurryLeft > 0f;
        float gap = Mathf.Min(barrierGap, VehicleAhead());
        float target = hurrying
            ? Mathf.Clamp((gap - HurryGap) / HurryReaction, 0f, HurrySpeed)
            : Mathf.Clamp((gap - MinGap) / Reaction, 0f, laneSpeed);
        speed += Mathf.Clamp(target - speed, -Brake * dt, (hurrying ? HurryAccel : Accel) * dt);
        distance += speed * dt;

        swerve = Mathf.Min(1f, swerve + dt / SwerveTime);
        float s = swerve * swerve * (3f - 2f * swerve);
        offset = Mathf.Lerp(fromX, toX, s);
        wobbleLeft = Mathf.Max(0f, wobbleLeft - dt);
        Pose((toX - fromX) * (1f - swerve) * -4f, 1f - Mathf.Exp(-12f * dt));
    }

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

    // Route gap to the nearest scooter or the player ahead in this lane.
    float VehicleAhead()
    {
        float nearest = RayRange;
        foreach (CarFollower car in All)
            if (car != this && Mathf.Abs(car.offset - offset) < LaneWidth * 0.5f)
                nearest = Gap(car.distance, nearest);
        if (Player != null && Mathf.Abs(Player.LateralOffset - offset) < LaneWidth * 0.5f)
            nearest = Gap(Player.RouteDistance, nearest);
        return nearest;
    }

    float Gap(float otherDistance, float nearest)
    {
        float d = otherDistance - distance;
        return d > 0f ? Mathf.Min(nearest, Mathf.Max(0f, d - BodyLength)) : nearest;
    }

    // Distance to the nearest barrier ahead in this lane (potholes and vehicles ignored); barriers sit on straights only.
    float BarrierAhead()
    {
        Vector3 origin = transform.position + Vector3.up * 0.8f + Heading * Vector3.forward * 1.2f;
        int count = Physics.SphereCastNonAlloc(origin, 0.4f, Heading * Vector3.forward, hits, RayRange, ~0, QueryTriggerInteraction.Collide);
        float nearest = RayRange;
        for (int i = 0; i < count; i++)
        {
            var other = hits[i].collider.GetComponentInParent<Obstacle>();
            if (other != null && other.kind != ObstacleKind.Pothole && other.kind != ObstacleKind.Vehicle)
                nearest = Mathf.Min(nearest, hits[i].distance);
        }
        return nearest;
    }

    // True if no scooter is within ±7 m, no barrier lies in the next ~18 m and the player is not just behind in that lane.
    bool LaneClear(int lane)
    {
        if (Player != null && Mathf.Abs(Player.LateralOffset - lane * LaneWidth) < LaneWidth * 0.5f)
        {
            float behind = distance - Player.RouteDistance;
            if (behind > -YieldAhead && behind < YieldBehind)
                return false;
        }
        foreach (CarFollower car in All)
            if (car != this && car.Lane == lane && Mathf.Abs(car.distance - distance) < LaneClearance)
                return false;

        float near = -2f, far = BarrierLookAhead + 4f;
        Quaternion heading = Heading;
        Vector3 center = transform.position + heading * new Vector3(lane * LaneWidth - offset, 1f - transform.position.y, (near + far) * 0.5f);
        var half = new Vector3(1.2f, 1f, (far - near) * 0.5f);
        int count = Physics.OverlapBoxNonAlloc(center, half, overlaps, heading, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            var other = overlaps[i].GetComponentInParent<Obstacle>();
            if (other != null && other.kind != ObstacleKind.Pothole && other.kind != ObstacleKind.Vehicle)
                return false;
        }
        return true;
    }

    // Road direction without the lean.
    Quaternion Heading => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

    // Hit by the player: wobble, lose speed and swerve away from the player's side.
    void OnStruck(Vector3 from)
    {
        wobbleLeft = 1f;
        speed *= 0.5f;
        float side = Vector3.Dot(transform.position - from, Heading * Vector3.right);
        if (!Swerve(side >= 0f ? 1 : -1))
            Hurry();
    }

    void SyncObstacle() => obstacle.minLane = obstacle.maxLane = Lane;
}
