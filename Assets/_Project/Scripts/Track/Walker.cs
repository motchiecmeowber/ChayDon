using UnityEngine;

// A person walking back and forth along its parent's +Z (a sidewalk or an alley) between 'from' and 'to', with a
// small bob. In an alley it can be an obstacle: when the scooter hits it, it steps aside to the wall.
public class Walker : MonoBehaviour
{
    const float BobHeight = 0.04f, StepRate = 2f, DodgeTime = 0.4f;
    const float MinRange = 1.5f;  // shortest stretch worth walking

    float from, to, speed, dir;

    public float From => from;  // local z range it moves over
    public float To => to;
    float dodgeFrom, dodgeTo, dodgeT = 1f;
    float baseY;
    float bob = BobHeight;
    Obstacle obstacle;

    // Walks between local z 'start' and 'end' at 'walkSpeed' m/s; 'forward' picks the first direction.
    // 'bobbing' false for riders (no steps).
    public void Begin(float start, float end, float walkSpeed, bool forward, bool bobbing = true)
    {
        bob = bobbing ? BobHeight : 0f;
        from = Mathf.Min(start, end);
        to = Mathf.Max(start, end);
        speed = walkSpeed;
        dir = forward ? 1f : -1f;
        baseY = transform.localPosition.y;
        obstacle = GetComponent<Obstacle>();
        if (obstacle != null)
            obstacle.Struck += OnStruck;
        Face();
    }

    // Keeps it off local z a .. b (a shop's wares): its range shrinks to the longer part left on either side. False if
    // too little is left to walk.
    public bool Avoid(float a, float b)
    {
        if (to <= a || from >= b)
            return true;
        float below = a - from, above = to - b;
        if (Mathf.Max(below, above) < MinRange)
            return false;
        if (below >= above)
            to = a;
        else
            from = b;
        Vector3 p = transform.localPosition;
        p.z = Mathf.Clamp(p.z, from, to);
        transform.localPosition = p;
        return true;
    }

    void OnDestroy()
    {
        if (obstacle != null)
            obstacle.Struck -= OnStruck;
    }

    void Update()
    {
        Vector3 p = transform.localPosition;
        p.z += dir * speed * Time.deltaTime;
        if (p.z > to || p.z < from)
        {
            p.z = Mathf.Clamp(p.z, from, to);
            dir = -dir;
            Face();
        }
        if (dodgeT < 1f)
        {
            dodgeT = Mathf.Min(1f, dodgeT + Time.deltaTime / DodgeTime);
            p.x = Mathf.Lerp(dodgeFrom, dodgeTo, dodgeT * dodgeT * (3f - 2f * dodgeT));
        }
        p.y = baseY + Mathf.Abs(Mathf.Sin(Time.time * StepRate * Mathf.PI)) * bob;
        transform.localPosition = p;
    }

    void Face() => transform.localRotation = Quaternion.Euler(0f, dir > 0f ? 0f : 180f, 0f);

    // Hit by the scooter: steps toward the nearer wall and stops being an obstacle.
    void OnStruck(Vector3 scooter)
    {
        float x = transform.localPosition.x;
        dodgeFrom = x;
        dodgeTo = Mathf.Sign(x == 0f ? 1f : x) * 1.45f;
        dodgeT = 0f;
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;
    }
}
