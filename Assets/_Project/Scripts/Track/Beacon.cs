using UnityEngine;

// The delivery marker column: slowly pulses in width so it catches the eye.
public class Beacon : MonoBehaviour
{
    const float Rate = 1.5f, Swell = 0.25f;

    Vector3 baseScale;

    void Start() => baseScale = transform.localScale;

    void Update()
    {
        float k = 1f + Swell * Mathf.Sin(Time.time * Rate * 2f * Mathf.PI);
        transform.localScale = new Vector3(baseScale.x * k, baseScale.y, baseScale.z * k);
    }
}
