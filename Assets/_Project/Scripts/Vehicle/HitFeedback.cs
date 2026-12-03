using UnityEngine;

// Camera shake and phone vibration on hits: light for potholes, strong for staggers.
public class HitFeedback : MonoBehaviour
{
    [SerializeField] ChaseCamera chase;

    void OnEnable() => EventBus.Subscribe<VehicleHit>(OnHit);
    void OnDisable() => EventBus.Unsubscribe<VehicleHit>(OnHit);

    void OnHit(VehicleHit e)
    {
        if (e.Kind == ObstacleKind.Pothole)
        {
            if (chase != null)
                chase.Shake(0.08f, 0.2f);
            Haptics.ConfirmTick();
        }
        else
        {
            if (chase != null)
                chase.Shake(0.25f, 0.35f);
            Haptics.Impact();
        }
    }
}
