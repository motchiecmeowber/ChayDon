using UnityEngine;

// One cargo type (GDD 3.2): how it breaks, its order time and pay, and its models on the scooter.
[CreateAssetMenu(menuName = "Chạy Đơn/Cargo")]
public class CargoData : ScriptableObject
{
    public string displayName;
    [Tooltip("Shop it is picked up from (GDD 3.2), shown on the order popup.")]
    public string shopName;
    [Tooltip("How it gets damaged, one short line for the order popup.")]
    public string damageHint;
    [Tooltip("Cô Ba's line on the order popup.")]
    [TextArea] public string orderLine;
    [Tooltip("Shop model at the start of the route, where the cargo is picked up.")]
    public GameObject shop;
    [Tooltip("Shop owner handing over the cargo (GDD 5.x), and her line.")]
    public string shopkeeper;
    [TextArea] public string pickupLine;
    public Sprite icon;
    [Tooltip("Player level from which this cargo is ordered.")]
    public int unlockLevel = 1;
    [Tooltip("Main-road length of its route in metres (GDD L).")]
    public float routeLength = 2000f;
    [Tooltip("Seconds until it spoils from time alone; 0 = never (GDD τ_decay).")]
    public float decayTime;
    [Tooltip("Q% lost per second per m/s² of road shake above 2 m/s² (GDD β_jolt).")]
    public float joltSensitivity;
    [Tooltip("Q% lost per hit (GDD D_hit).")]
    public float hitDamage;
    [Tooltip("Q% lost per pothole or puddle (GDD D_pot).")]
    public float potholeDamage;
    [Tooltip("Sound of this cargo taking damage (GDD SFX-11 ice, 12 paper, 13 ceramic).")]
    public Sfx damageSound = Sfx.Ice;
    [Tooltip("Order time limit in seconds (GDD T_limit).")]
    public float timeLimit;
    public int basePay;
    public int baseExp;
    [Tooltip("Carrier fitted behind the seat: box, basket or tray.")]
    public GameObject carrier;
    [Tooltip("Item models for Q ≥ 60%, Q ≥ 30% and below 30%.")]
    public GameObject[] stages = new GameObject[3];
    [Tooltip("Items on the carrier, e.g. two cups on the tray.")]
    public int count = 1;
}
