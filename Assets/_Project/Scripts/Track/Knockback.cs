using UnityEngine;

// Simple ballistic flight for a knocked obstacle: arcs away spinning, then removes itself.
public class Knockback : MonoBehaviour
{
    const float Gravity = 18f, Life = 1.4f;

    Vector3 velocity, spin;
    float age;

    public void Launch(Vector3 initialVelocity)
    {
        velocity = initialVelocity;
        spin = new Vector3(Random.Range(-540f, 540f), Random.Range(-360f, 360f), Random.Range(-540f, 540f));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        velocity.y -= Gravity * dt;
        transform.position += velocity * dt;
        transform.Rotate(spin * dt, Space.World);
        if (age >= Life)
            Destroy(gameObject);
    }
}
