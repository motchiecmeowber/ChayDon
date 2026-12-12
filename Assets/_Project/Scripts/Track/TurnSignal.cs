using UnityEngine;

// Blinkers of a long vehicle (bus, truck): they flash on the side it turns to before a bend, the warning that its
// body will swing out over the next lane. If the player rides level with it on the outside of the bend, it gives one
// short horn.
public class TurnSignal : MonoBehaviour
{
    const float Blink = 0.4f;
    const float Beside = 3f;  // metres past either end of the vehicle that still count as level with it

    public CarFollower car;
    public Renderer[] left;
    public Renderer[] right;

    bool honked;

    void Update()
    {
        int signal = car.Signal;
        bool on = signal != 0 && Mathf.Repeat(Time.time, Blink * 2f) < Blink;
        foreach (Renderer r in left)
            r.enabled = on && signal < 0;
        foreach (Renderer r in right)
            r.enabled = on && signal > 0;
        if (signal == 0)
        {
            honked = false;
            return;
        }
        if (!honked && car.PlayerOnOutside())
        {
            honked = true;
            AudioManager.Play(Sfx.Horn, 0.5f);
        }
    }
}
