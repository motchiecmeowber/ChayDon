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
        if (Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            Honk();
    }

    // Sounds the horn if ready; returns how many scooters swerved or sped up.
    public int Honk()
    {
        if (!Ready || Time.timeScale <= 0f)
            return 0;
        readyAt = Time.time + cooldown;
        float minDot = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
        int moved = 0;
        if (self != null && !self.OnMainRoad)  // in an alley the horn sounds but no traffic is near
        {
            EventBus.Publish(new HornUsed { Moved = 0, Cooldown = cooldown });
            return 0;
        }
        foreach (CarFollower car in CarFollower.All)
        {
            Vector3 v = car.transform.position - transform.position;
            float d = v.magnitude;
            if (car.Parked || d <= 0.1f || d > range || Vector3.Dot(transform.forward, v / d) < minDot)
                continue;
            if (!car.Yields)  // cars and buses do not swerve for a horn, but they and the queue ahead of them move off
            {
                if (car.ClearWay())
                    moved++;
                continue;
            }
            bool swerved = car.Swerve();
            if (car.Hurry() || swerved)  // honked drivers also speed off, so they never linger in the lane the player takes
                moved++;
        }
        EventBus.Publish(new HornUsed { Moved = moved, Cooldown = cooldown });
        return moved;
    }

    // True if a scooter blocks the player's lane within 'distance' metres of road; lights the horn button hint.
    public bool BlockedAhead(float distance)
    {
        if (self == null || !self.OnMainRoad)
            return false;
        foreach (CarFollower car in CarFollower.All)
        {
            float ahead = car.RouteDistance - self.RouteDistance;
            if (car.Yields && ahead > 0f && ahead < distance && Mathf.Abs(car.LateralOffset - self.LateralOffset) < 1.2f)
                return true;
        }
        return false;
    }
}
