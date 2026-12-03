using System;
using UnityEngine;

// What a hit does: potholes jolt; puddles slow; light barriers fly off; heavy barriers bounce the scooter back
// and stay; vehicles swerve aside.
public enum ObstacleKind
{
    Pothole,
    Puddle,
    LightBarrier,
    HeavyBarrier,
    Vehicle
}

// Marks something the scooter can hit and the lanes it blocks (-1 left .. 1 right).
public class Obstacle : MonoBehaviour
{
    public ObstacleKind kind;
    public int minLane;
    public int maxLane;
    [Tooltip("Vehicle that a hit treats like a heavy barrier (cars, buses).")]
    public bool heavy;

    // Raised when the scooter hits it, with the scooter's position; AI vehicles use it to swerve.
    public event Action<Vector3> Struck;

    public void Strike(Vector3 from) => Struck?.Invoke(from);

    // Sends a light obstacle flying off the road; its colliders turn off so it cannot hit twice.
    public void KnockAway(Vector3 from, float speed)
    {
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;
        Vector3 right = transform.right, forward = transform.forward;  // obstacles face along the road
        float side = Vector3.Dot(transform.position - from, right) >= 0f ? 1f : -1f;
        gameObject.AddComponent<Knockback>().Launch(right * (side * 3f) + Vector3.up * 5f + forward * (speed * 0.9f));
    }
}
