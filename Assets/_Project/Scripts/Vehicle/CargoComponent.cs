using System.Collections.Generic;
using UnityEngine;

// Cargo integrity Q (GDD formula 3): time decay, road shake, hits and potholes; shows the model for the current Q band.
public class CargoComponent : MonoBehaviour
{
    const float SafeShake = 2f;   // GDD a_safe in m/s²
    const float AlleyShake = 3f;  // GDD a_env in alleys

    [SerializeField] CargoData cargo;
    [Tooltip("Attach point on the scooter where the carrier goes (DiemGanThung).")]
    [SerializeField] Transform mount;

    readonly List<GameObject> items = new List<GameObject>();
    readonly List<Transform> slots = new List<Transform>();
    int stage = -1;
    bool broken;

    public CargoData Data => cargo;

    // Sets the cargo of this run's order; call before Start (the run driver does it in Awake).
    public void SetCargo(CargoData data) => cargo = data;

    // Integrity in percent, 100 at pick-up.
    public float Q { get; private set; } = 100f;

    // Road shake in m/s²: 0 on the main road, 3 in alleys (GDD a_env), from RoadChanged.
    public float RoadShake { get; set; }

    void OnEnable() => EventBus.Subscribe<RoadChanged>(OnRoadChanged);
    void OnDisable() => EventBus.Unsubscribe<RoadChanged>(OnRoadChanged);

    void OnRoadChanged(RoadChanged e) => RoadShake = e.Alley ? AlleyShake : 0f;

    void Start()
    {
        Mount();
        ShowStage();
    }

    // False before the run starts and after it ends: no wear, no damage (the cargo still shows on the scooter).
    public bool Wearing { get; set; } = true;

    // Lowest Q the cargo can reach: above 0 in the first order (GDD 6.2.7), so it cannot break there.
    public float Floor { get; set; }

    void Update()
    {
        if (broken || cargo == null || !Wearing)
            return;
        float loss = cargo.joltSensitivity * Mathf.Max(0f, RoadShake - SafeShake) * Time.deltaTime;
        if (cargo.decayTime > 0f)
            loss += 100f / cargo.decayTime * Time.deltaTime;
        Damage(loss);
    }

    // Q% lost to a hit; returns the amount.
    public float ApplyHit() => cargo != null ? Sounded(Damage(cargo.hitDamage)) : 0f;

    // Q% lost to a pothole or puddle; returns the amount.
    public float ApplyPothole() => cargo != null ? Sounded(Damage(cargo.potholeDamage)) : 0f;

    // The cargo's own sound on a knock (ice clinks, paper rustles, pottery cracks); not for the slow wear each frame.
    float Sounded(float lost)
    {
        if (lost > 0f)
            AudioManager.Play(cargo.damageSound, 0.8f);
        return lost;
    }

    float Damage(float amount)
    {
        if (broken || !enabled || !Wearing || amount <= 0f)  // not during the order popup or after the order
            return 0f;
        float before = Q;
        Q = Mathf.Max(Floor, Q - amount);
        ShowStage();
        if (Q <= 0f)
        {
            broken = true;
            EventBus.Publish(new CargoBroken());
        }
        return before - Q;
    }

    // Puts the carrier on the scooter and picks the item slots, spread over the carrier's attach points.
    void Mount()
    {
        if (cargo == null || mount == null || cargo.carrier == null)
            return;
        GameObject carrier = Instantiate(cargo.carrier, mount);
        var points = carrier.GetComponent<AttachPoints>();
        var found = new List<Transform>();
        if (points != null)
            foreach (Transform p in points.All)
                if (p != null && p.name.StartsWith("DiemGanHang"))
                    found.Add(p);
        if (found.Count == 0)
            found.Add(carrier.transform);
        int count = Mathf.Clamp(cargo.count, 1, found.Count);
        for (int i = 0; i < count; i++)
            slots.Add(found[count == 1 ? 0 : Mathf.RoundToInt(i * (found.Count - 1f) / (count - 1))]);
    }

    // Swaps the item models when Q crosses 60% or 30%, the same bands as the HUD colours.
    void ShowStage()
    {
        int next = Q >= 60f ? 0 : Q >= 30f ? 1 : 2;
        if (next == stage || cargo == null || slots.Count == 0)
            return;
        stage = next;
        foreach (GameObject item in items)
            Destroy(item);
        items.Clear();
        GameObject prefab = cargo.stages != null && cargo.stages.Length > stage ? cargo.stages[stage] : null;
        if (prefab == null)
            return;
        foreach (Transform slot in slots)
            items.Add(Instantiate(prefab, slot));
    }
}
