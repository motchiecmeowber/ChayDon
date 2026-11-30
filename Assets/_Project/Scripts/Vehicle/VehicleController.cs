using UnityEngine;

// Player scooter: constant cruise speed along +Z (GDD v0, no brake or boost), sideways position from LaneChanger.
// Hits dip the speed and let it recover; a crash into a heavy barrier pushes the scooter back and holds it still.
// While staggering it wobbles and ignores repeat hits; swipes always work.
[RequireComponent(typeof(LaneChanger), typeof(SwipeInput))]
public class VehicleController : MonoBehaviour
{
    const float RecoilTime = 0.25f;

    [Tooltip("Cruise speed in m/s (GDD v0 = 40 km/h).")]
    [SerializeField] float speed = 11.11f;
    [Tooltip("Camera follow point: on the road, half way toward the current lane.")]
    [SerializeField] Transform cameraAnchor;

    LaneChanger lanes;
    SwipeInput input;
    float startZ;
    float recoilLeft, recoilSpeed;          // pushed backwards
    float holdLeft;                         // held still
    float slowLeft, slowTime, slowest = 1f; // recovering toward cruise speed
    float staggerLeft, staggerTime;         // wobble and hit immunity

    public float Speed => speed;

    // Metres driven since the run started.
    public float Distance { get; private set; }

    public bool Staggering => staggerLeft > 0f;

    // 1 when a stagger starts, falling to 0 when it ends.
    public float StaggerProgress => Staggering ? staggerLeft / staggerTime : 0f;

    // Current speed as a share of cruise speed.
    public float SpeedFactor =>
        recoilLeft > 0f || holdLeft > 0f ? 0f : slowLeft > 0f ? Mathf.Lerp(1f, slowest, slowLeft / slowTime) : 1f;

    void Awake()
    {
        lanes = GetComponent<LaneChanger>();
        input = GetComponent<SwipeInput>();
        startZ = transform.position.z;
    }

    void OnEnable() => input.Swiped += OnSwiped;
    void OnDisable() => input.Swiped -= OnSwiped;

    void OnSwiped(int direction) => lanes.Shift(direction);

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
        else
        {
            Distance += speed * SpeedFactor * dt;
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

        lanes.Step(dt);
        float z = startZ + Distance;
        transform.position = new Vector3(lanes.Offset, transform.position.y, z);
        if (cameraAnchor != null)
            cameraAnchor.position = new Vector3(lanes.Offset * 0.5f, transform.position.y, z);
    }
}
