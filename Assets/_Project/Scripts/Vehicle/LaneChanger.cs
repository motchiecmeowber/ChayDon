using UnityEngine;

// Three lanes; the sideways offset follows the GDD smoothstep x = x0 + (x1 - x0)(3s² - 2s³) over changeTime.
public class LaneChanger : MonoBehaviour
{
    [SerializeField] float laneWidth = 3f;
    [Tooltip("Seconds to move one lane (GDD t_lc, dry road).")]
    [SerializeField] float changeTime = 0.3f;

    float from, to, elapsed;

    // -1 left, 0 middle, 1 right.
    public int Lane { get; private set; }

    // Metres from the road centre line.
    public float Offset { get; private set; }

    // True while a lane change is under way.
    public bool Moving => elapsed < changeTime;

    // Sideways speed in m/s, used for the lean.
    public float LateralSpeed { get; private set; }

    // Starts a move one lane left (-1) or right (+1); false at the road edge.
    public bool Shift(int direction)
    {
        int next = Mathf.Clamp(Lane + direction, -1, 1);
        if (next == Lane)
            return false;
        Lane = next;
        from = Offset;
        to = Lane * laneWidth;
        elapsed = 0f;
        EventBus.Publish(new LaneChanged { Lane = Lane });
        return true;
    }

    // Puts the scooter straight into a lane with no move (leaving an alley).
    public void Snap(int lane)
    {
        Lane = Mathf.Clamp(lane, -1, 1);
        from = to = Offset = Lane * laneWidth;
        elapsed = changeTime;
        LateralSpeed = 0f;
    }

    // Advances the move; called by VehicleController so position and offset update in the same frame.
    public void Step(float dt)
    {
        float previous = Offset;
        elapsed += dt;
        float s = Mathf.Clamp01(elapsed / Mathf.Max(changeTime, 1e-3f));
        Offset = from + (to - from) * s * s * (3f - 2f * s);
        LateralSpeed = (Offset - previous) / Mathf.Max(dt, 1e-4f);
    }
}
