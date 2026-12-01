using UnityEngine;

// Player scooter: constant cruise speed along the route (GDD v0, no brake or boost), sideways position from LaneChanger.
// Hits dip the speed and let it recover; a crash into a heavy barrier pushes the scooter back and holds it still.
// While staggering it wobbles and ignores repeat hits; swipes always work until it pulls over at the customer.
[RequireComponent(typeof(LaneChanger), typeof(SwipeInput))]
public class VehicleController : MonoBehaviour, IRouteFollower
{
    const float RecoilTime = 0.25f;

    [Tooltip("Cruise speed in m/s (GDD v0 = 40 km/h).")]
    [SerializeField] float speed = 11.11f;
    [Tooltip("Road to follow; without one the scooter drives along +Z.")]
    [SerializeField] RouteBuilder route;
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

    public float Speed => speed;

    // Metres driven since the run started.
    public float Distance { get; private set; }

    public float RouteDistance => Distance;
    public float LateralOffset => lanes.Offset;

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
    }

    void OnEnable() => input.Swiped += OnSwiped;
    void OnDisable() => input.Swiped -= OnSwiped;

    void OnSwiped(int direction)
    {
        if (stopAt < 0f)
            lanes.Shift(direction);
    }

    // Takes over the steering: moves to 'lane' and brakes evenly to stop at route distance 'distance'.
    public void PullOver(float distance, int lane)
    {
        stopAt = distance;
        stopLength = Mathf.Max(1f, distance - Distance);
        stopLane = lane;
    }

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
        if (recoilLeft > 0f)
        {
            float step = Mathf.Min(dt, recoilLeft);
            Distance -= recoilSpeed * step;
            recoilLeft -= step;
        }
        else if (holdLeft > 0f)
        {
            holdLeft -= dt;
        }
        else if (!Stopped)
        {
            Distance += Mathf.Min(speed * SpeedFactor, StopSpeed()) * dt;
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

        if (stopAt >= 0f && lanes.Lane != stopLane)
            lanes.Shift(stopLane > lanes.Lane ? 1 : -1);
        lanes.Step(dt);
        Place();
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
            Stopped = true;
            return 0f;
        }
        return Mathf.Max(0.6f, speed * Mathf.Sqrt(left / stopLength));
    }

    // Puts the scooter and the camera anchor on the road at the current distance and lane offset.
    void Place()
    {
        Vector3 center;
        Quaternion heading;
        if (route != null && route.Path != null)
        {
            center = route.Path.Sample(Distance, out heading, out float curvature);
            center.y = start.y;
            Curvature = curvature;
        }
        else
        {
            heading = Quaternion.identity;
            center = start + Vector3.forward * Distance;
            Curvature = 0f;
        }
        Vector3 right = heading * Vector3.right;
        transform.SetPositionAndRotation(center + right * lanes.Offset, heading);
        if (cameraAnchor != null)
            cameraAnchor.SetPositionAndRotation(center + right * (lanes.Offset * 0.5f), heading);
    }
}
