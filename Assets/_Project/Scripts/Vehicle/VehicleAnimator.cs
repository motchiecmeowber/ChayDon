using UnityEngine;

// Procedural scooter motion on the model child: lean from lane changes and road curvature, plus a soft bob.
[RequireComponent(typeof(LaneChanger), typeof(VehicleController))]
public class VehicleAnimator : MonoBehaviour
{
    const float Gravity = 9.81f;

    [SerializeField] Transform model;
    [Tooltip("Lane change lean in degrees per m/s of sideways speed (peak sideways speed is about 15 m/s).")]
    [SerializeField] float laneLeanPerSpeed = 0.5f;
    [SerializeField] float maxLaneLean = 6f;
    [Tooltip("Share of the physical curve lean atan(v²/gR) that is shown.")]
    [SerializeField] float curveLeanScale = 0.6f;
    [SerializeField] float maxCurveLean = 25f;
    [Tooltip("Side-to-side wobble in degrees at the start of a stagger.")]
    [SerializeField] float staggerWobble = 14f;
    [Tooltip("Bob height in metres and bobs per second.")]
    [SerializeField] float bobHeight = 0.025f;
    [SerializeField] float bobRate = 1.6f;

    LaneChanger lanes;
    VehicleController vehicle;
    Vector3 basePosition;
    float lean;
    float curveLean;

    void Awake()
    {
        lanes = GetComponent<LaneChanger>();
        vehicle = GetComponent<VehicleController>();
        if (model != null)
            basePosition = model.localPosition;
    }

    // Current curve: direction -1 left, 1 right, 0 straight; radius in metres. Set by the road-following code (M2).
    public void SetCurve(int direction, float radius)
    {
        if (direction == 0 || radius <= 0f)
        {
            curveLean = 0f;
            return;
        }
        float v = vehicle.Speed;
        float physical = Mathf.Atan(v * v / (Gravity * radius)) * Mathf.Rad2Deg;
        curveLean = -direction * Mathf.Min(physical * curveLeanScale, maxCurveLean);
    }

    void LateUpdate()
    {
        if (model == null)
            return;
        float laneLean = Mathf.Clamp(-lanes.LateralSpeed * laneLeanPerSpeed, -maxLaneLean, maxLaneLean);
        float target = Mathf.Clamp(curveLean + laneLean, -maxCurveLean, maxCurveLean);
        lean = Mathf.Lerp(lean, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
        float wobble = Mathf.Sin(Time.time * 28f) * staggerWobble * vehicle.StaggerProgress;  // fades out with the stagger
        model.localRotation = Quaternion.Euler(0f, 0f, lean + wobble);
        float bob = Mathf.Sin(Time.time * bobRate * 2f * Mathf.PI) * bobHeight;
        model.localPosition = basePosition + new Vector3(0f, bob, 0f);
    }
}
