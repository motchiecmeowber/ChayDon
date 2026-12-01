using UnityEngine;
using UnityEngine.InputSystem;

// Horn (GDD formula 4): AI scooters inside a ±30°, 15 m cone ahead swerve to a free lane and speed off; 3 s cooldown.
// Triggered by HornRequested (HUD button) or Space on a keyboard.
public class HornEmitter : MonoBehaviour
{
    [SerializeField] float range = 15f;
    [SerializeField] float halfAngle = 30f;
    [Tooltip("Seconds between honks (GDD t_cd).")]
    [SerializeField] float cooldown = 3f;

    float readyAt;
    IRouteFollower self;

    public bool Ready => Time.time >= readyAt;

    // Reach of the horn in metres; the HUD hint uses the same distance.
    public float Range => range;

    void Awake() => self = GetComponent<IRouteFollower>();

    void OnEnable() => EventBus.Subscribe<HornRequested>(OnRequested);
    void OnDisable() => EventBus.Unsubscribe<HornRequested>(OnRequested);

    void OnRequested(HornRequested e) => Honk();

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            Honk();
    }

    // Sounds the horn if ready; returns how many scooters swerved or sped up.
    public int Honk()
    {
        if (!Ready)
            return 0;
        readyAt = Time.time + cooldown;
        float minDot = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
        int moved = 0;
        foreach (CarFollower car in CarFollower.All)
        {
            Vector3 v = car.transform.position - transform.position;
            float d = v.magnitude;
            if (d <= 0.1f || d > range || Vector3.Dot(transform.forward, v / d) < minDot)
                continue;
            car.Swerve();
            car.Hurry();  // honked drivers also speed off, so they never linger in the lane the player swerves into
            moved++;
        }
        EventBus.Publish(new HornUsed { Moved = moved });
        return moved;
    }

    // True if a scooter blocks the player's lane within 'distance' metres of road; lights the horn button hint.
    public bool BlockedAhead(float distance)
    {
        if (self == null)
            return false;
        foreach (CarFollower car in CarFollower.All)
        {
            float ahead = car.RouteDistance - self.RouteDistance;
            if (ahead > 0f && ahead < distance && Mathf.Abs(car.LateralOffset - self.LateralOffset) < 1.2f)
                return true;
        }
        return false;
    }
}
