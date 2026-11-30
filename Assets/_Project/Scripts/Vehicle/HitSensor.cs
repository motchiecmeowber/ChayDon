using UnityEngine;

// On the scooter model, which owns the trigger and kinematic Rigidbody: forwards obstacle hits to CollisionHandler.
public class HitSensor : MonoBehaviour
{
    CollisionHandler handler;

    void Awake() => handler = GetComponentInParent<CollisionHandler>();

    void OnTriggerEnter(Collider other)
    {
        var obstacle = other.GetComponentInParent<Obstacle>();
        if (obstacle != null && handler != null)
            handler.Hit(obstacle);
    }
}
