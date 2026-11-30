using System.Collections.Generic;
using UnityEngine;

// AI scooter on the main road (GDD 3.1.5, 4.3): keeps its lane below the player's speed, slows behind traffic
// (target speed (d - d0) / τ from a forward ray), swerves to a free lane around barriers, on the horn or when hit.
// It never cuts in just ahead of the player; with nowhere to swerve it hurries ahead instead, so the player always has a way out.
[RequireComponent(typeof(Obstacle))]
public class CarFollower : MonoBehaviour
{
    const float LaneWidth = 3f, RayRange = 25f, MinGap = 6f, Reaction = 1.2f;
    const float Brake = 4f, Accel = 2f, SwerveTime = 0.5f, BarrierLookAhead = 14f, LaneClearance = 7f;
    const float SwerveRest = 1f;  // seconds after a swerve before another barrier swerve
    const float HurrySpeed = 13f, HurryTime = 2.5f, HurryAccel = 9f;  // pulls away from the player within about 1 s
    const float YieldBehind = 20f, YieldAhead = 5f;    // never cut into the player's lane this close

    public static readonly List<CarFollower> All = new List<CarFollower>();

    // The player's scooter, so AI never cuts in right in front of it; set by TrafficSpawner.
    public static Transform Player;

    [SerializeField] float laneSpeed = 6f;

    readonly RaycastHit[] hits = new RaycastHit[8];
    readonly Collider[] overlaps = new Collider[16];
    Obstacle obstacle;
    float speed;
    float fromX, toX, swerve = 1f;
    float restLeft;
    float hurryLeft;
    float wobbleLeft;

    public int Lane { get; private set; }

    // Current forward speed in m/s.
    public float Speed => speed;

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

    // Places the scooter in a lane at a z position with its own cruise speed.
    public void Place(int lane, float z, float cruiseSpeed)
    {
        Lane = lane;
        laneSpeed = speed = cruiseSpeed;
        fromX = toX = lane * LaneWidth;
        swerve = 1f;
        wobbleLeft = hurryLeft = restLeft = 0f;
        transform.SetPositionAndRotation(new Vector3(toX, 0f, z), Quaternion.identity);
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
            fromX = transform.position.x;
            toX = target * LaneWidth;
            swerve = 0f;
            restLeft = SwerveTime + SwerveRest;
            SyncObstacle();
            return true;
        }
        return false;
    }

    // Speeds up past the player's speed for a moment to clear a choke (horn or hit with no lane to swerve into).
    public void Hurry() => hurryLeft = HurryTime;

    void Update()
    {
        float dt = Time.deltaTime;
        restLeft = Mathf.Max(0f, restLeft - dt);
        hurryLeft = Mathf.Max(0f, hurryLeft - dt);
        float gap = GapAhead(out bool barrier);
        if (barrier && gap < BarrierLookAhead && restLeft <= 0f)
            Swerve();
        bool hurrying = hurryLeft > 0f;
        float target = Mathf.Clamp((gap - MinGap) / Reaction, 0f, hurrying ? HurrySpeed : laneSpeed);
        speed += Mathf.Clamp(target - speed, -Brake * dt, (hurrying ? HurryAccel : Accel) * dt);

        swerve = Mathf.Min(1f, swerve + dt / SwerveTime);
        float s = swerve * swerve * (3f - 2f * swerve);
        Vector3 p = transform.position;
        p.x = Mathf.Lerp(fromX, toX, s);
        p.z += speed * dt;
        transform.position = p;

        wobbleLeft = Mathf.Max(0f, wobbleLeft - dt);
        float lean = (toX - fromX) * (1f - swerve) * -4f + Mathf.Sin(Time.time * 26f) * 16f * wobbleLeft;
        transform.rotation = Quaternion.Euler(0f, 0f, lean);
    }

    // Distance to the nearest vehicle, player or barrier ahead in this lane (potholes ignored).
    float GapAhead(out bool barrier)
    {
        barrier = false;
        Vector3 origin = transform.position + new Vector3(0f, 0.8f, 1.2f);
        int count = Physics.SphereCastNonAlloc(origin, 0.4f, Vector3.forward, hits, RayRange, ~0, QueryTriggerInteraction.Collide);
        float nearest = RayRange;
        for (int i = 0; i < count; i++)
        {
            var other = hits[i].collider.GetComponentInParent<Obstacle>();
            bool player = other == null && hits[i].rigidbody != null;  // the player's scooter: a Rigidbody, no Obstacle
            if (other == obstacle || (other == null && !player) || (other != null && other.kind == ObstacleKind.Pothole))
                continue;
            if (hits[i].distance < nearest)
            {
                nearest = hits[i].distance;
                barrier = other != null && other.kind != ObstacleKind.Vehicle;
            }
        }
        return nearest;
    }

    // True if no scooter is within ±7 m, no barrier lies in the next ~18 m and the player is not just behind in that lane.
    bool LaneClear(int lane)
    {
        float z = transform.position.z;
        if (Player != null && Mathf.Abs(Player.position.x - lane * LaneWidth) < LaneWidth * 0.5f)
        {
            float behind = z - Player.position.z;
            if (behind > -YieldAhead && behind < YieldBehind)
                return false;
        }
        foreach (CarFollower car in All)
            if (car != this && car.Lane == lane && Mathf.Abs(car.transform.position.z - z) < LaneClearance)
                return false;

        float zMin = z - 2f, zMax = z + BarrierLookAhead + 4f;
        var center = new Vector3(lane * LaneWidth, 1f, (zMin + zMax) * 0.5f);
        var half = new Vector3(1.2f, 1f, (zMax - zMin) * 0.5f);
        int count = Physics.OverlapBoxNonAlloc(center, half, overlaps, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            var other = overlaps[i].GetComponentInParent<Obstacle>();
            if (other != null && other.kind != ObstacleKind.Pothole && other.kind != ObstacleKind.Vehicle)
                return false;
        }
        return true;
    }

    // Hit by the player: wobble, lose speed and swerve away from the player's side.
    void OnStruck(Vector3 from)
    {
        wobbleLeft = 1f;
        speed *= 0.5f;
        if (!Swerve(transform.position.x >= from.x ? 1 : -1))
            Hurry();
    }

    void SyncObstacle() => obstacle.minLane = obstacle.maxLane = Lane;
}
