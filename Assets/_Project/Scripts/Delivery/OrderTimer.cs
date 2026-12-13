using UnityEngine;

// Order countdown (GDD T_limit); publishes OrderTimeUp once at zero. Read Remaining each frame instead of events.
public class OrderTimer : MonoBehaviour
{
    public float Limit { get; private set; }
    public float Remaining { get; private set; }
    public bool Running { get; private set; }

    // The first order (GDD 6.2.7): the clock shows its limit but does not run, so the order cannot run out of time.
    public bool Frozen { get; set; }

    // Starts a new countdown.
    public void Begin(float seconds)
    {
        Limit = Remaining = seconds;
        Running = true;
    }

    public void Stop() => Running = false;

    void Update()
    {
        if (!Running || Frozen)
            return;
        Remaining -= Time.deltaTime;
        if (Remaining > 0f)
            return;
        Remaining = 0f;
        Running = false;
        EventBus.Publish(new OrderTimeUp());
    }
}
