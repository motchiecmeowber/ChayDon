using UnityEngine;

// Applies hits by obstacle kind: speed dip, stagger, cargo damage and what happens to the obstacle.
// Heavy barriers stay put: a player who does not swipe away drives into them again and is punished again.
[RequireComponent(typeof(VehicleController))]
public class CollisionHandler : MonoBehaviour
{
    [Header("Pothole: speed share and recovery time, no stagger")]
    [SerializeField] float potholeSpeed = 0.75f;
    [SerializeField] float potholeTime = 0.5f;
    [Header("Puddle: speed share, recovery and stagger time")]
    [SerializeField] float puddleSpeed = 0.45f;
    [SerializeField] float puddleTime = 1.2f;
    [Header("Light barrier: knocked away")]
    [SerializeField] float lightSpeed = 0.4f;
    [SerializeField] float lightTime = 1f;
    [Header("Heavy barrier: push back (m), hold and recovery time")]
    [SerializeField] float heavyRecoil = 2f;
    [SerializeField] float heavyHold = 1f;
    [SerializeField] float heavyRecover = 0.8f;
    [Header("Vehicle: swerves aside")]
    [SerializeField] float vehicleSpeed = 0.3f;
    [SerializeField] float vehicleTime = 1.5f;
    [SerializeField] CargoComponent cargo;

    const float BehindMargin = 0.3f;  // an AI vehicle whose centre is this far behind the player's counts as behind

    VehicleController vehicle;

    void Awake() => vehicle = GetComponent<VehicleController>();

    // Called by HitSensor when the scooter touches an obstacle.
    public void Hit(Obstacle obstacle)
    {
        if (!vehicle.enabled)  // order already over
            return;
        if (obstacle.kind == ObstacleKind.Pothole)
        {
            vehicle.Slow(potholeTime, potholeSpeed, 0f);
            Report(obstacle.kind, Pothole());
            return;
        }
        if (vehicle.Staggering)
            return;
        if (obstacle.kind == ObstacleKind.Vehicle && obstacle.TryGetComponent(out CarFollower car) &&
            (car.RouteDistance < vehicle.RouteDistance - BehindMargin || vehicle.PullingOver))
        {
            // Came from behind out of sight, or the scooter is steering itself at the customer: not the player's hit
            car.GiveWay();
            return;
        }

        switch (obstacle.kind)
        {
            case ObstacleKind.Puddle:
                vehicle.Slow(puddleTime, puddleSpeed, puddleTime);
                Report(obstacle.kind, Pothole());
                break;
            case ObstacleKind.LightBarrier:
                vehicle.Slow(lightTime, lightSpeed, lightTime);
                obstacle.KnockAway(transform.position, vehicle.Speed);
                Report(obstacle.kind, Crash());
                break;
            case ObstacleKind.HeavyBarrier:
                vehicle.Crash(heavyRecoil, heavyHold, heavyRecover);
                Report(obstacle.kind, Crash());
                break;
            case ObstacleKind.Vehicle when obstacle.heavy:  // car or bus: like a concrete block
                vehicle.Crash(heavyRecoil, heavyHold, heavyRecover);
                Report(obstacle.kind, Crash());
                break;
            case ObstacleKind.Vehicle:
                vehicle.Slow(vehicleTime, vehicleSpeed, vehicleTime);
                obstacle.Strike(transform.position);
                Report(obstacle.kind, Crash());
                break;
        }
    }

    float Pothole() => cargo != null ? cargo.ApplyPothole() : 0f;
    float Crash() => cargo != null ? cargo.ApplyHit() : 0f;

    static void Report(ObstacleKind kind, float damage) =>
        EventBus.Publish(new VehicleHit { Kind = kind, Damage = damage });
}
