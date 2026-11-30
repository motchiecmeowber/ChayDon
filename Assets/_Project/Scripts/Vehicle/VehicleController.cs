using UnityEngine;

// Player scooter: constant speed along +Z (GDD v0, no brake or boost), sideways position from LaneChanger.
[RequireComponent(typeof(LaneChanger), typeof(SwipeInput))]
public class VehicleController : MonoBehaviour
{
    [Tooltip("Forward speed in m/s (GDD v0 = 40 km/h).")]
    [SerializeField] float speed = 11.11f;
    [Tooltip("Camera follow point: on the road, half way toward the current lane.")]
    [SerializeField] Transform cameraAnchor;

    LaneChanger lanes;
    SwipeInput input;
    float startZ;

    public float Speed => speed;

    // Metres driven since the run started.
    public float Distance { get; private set; }

    void Awake()
    {
        lanes = GetComponent<LaneChanger>();
        input = GetComponent<SwipeInput>();
        startZ = transform.position.z;
    }

    void OnEnable() => input.Swiped += OnSwiped;
    void OnDisable() => input.Swiped -= OnSwiped;

    void OnSwiped(int direction) => lanes.Shift(direction);

    void Update()
    {
        float dt = Time.deltaTime;
        Distance += speed * dt;
        lanes.Step(dt);
        float z = startZ + Distance;
        transform.position = new Vector3(lanes.Offset, transform.position.y, z);
        if (cameraAnchor != null)
            cameraAnchor.position = new Vector3(lanes.Offset * 0.5f, transform.position.y, z);
    }
}
