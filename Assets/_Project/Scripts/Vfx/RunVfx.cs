using UnityEngine;

// Hit effects on the scooter (particles built by VfxBuilder): a dust puff, and a few sparks when it is a crash.
public class RunVfx : MonoBehaviour
{
    [Tooltip("Soft grey-white puffs, left behind on the road (world space).")]
    public ParticleSystem dust;
    [Tooltip("Small yellow stars thrown out of a crash (world space).")]
    public ParticleSystem sparks;

    void OnEnable()
    {
        EventBus.Subscribe<VehicleHit>(OnHit);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<VehicleHit>(OnHit);
    }

    Vector3 Front => transform.position + transform.forward * 1.1f + Vector3.up * 0.5f;

    // Potholes and puddles only splash a little dust; barriers and vehicles also throw sparks.
    void OnHit(VehicleHit e)
    {
        bool light = e.Kind == ObstacleKind.Pothole || e.Kind == ObstacleKind.Puddle;
        Emit(dust, Front, light ? 6 : 14);
        if (!light)
            Emit(sparks, Front, 9);
    }

    static void Emit(ParticleSystem ps, Vector3 at, int count)
    {
        if (ps == null)
            return;
        var p = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
        ps.Emit(p, count);
    }
}
