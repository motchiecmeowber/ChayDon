using System.Collections.Generic;
using UnityEngine;

// Order levels (time slots, GDD 2.x): coin and EXP multipliers and when they start to appear.
public enum TimeSlot
{
    QuietMorning,
    RushHour
}

// One delivery order: what, from where, to which address, in which time slot.
public class Order
{
    public CargoData Cargo;
    public StreetData Street;
    public int HouseNumber;
    public TimeSlot Slot;

    public string Address => $"{HouseNumber} {Street.streetName}";
    public string FullAddress => $"{Address}, {Street.area}";

    public string SlotName => Slot == TimeSlot.RushHour ? "Tan tầm" : "Sáng vắng";
    public float CoinFactor => Slot == TimeSlot.RushHour ? 1.6f : 1f;  // GDD m_xu
    public float ExpFactor => Slot == TimeSlot.RushHour ? 2.5f : 1f;   // GDD m_exp

    // Coins for a delivery with integrity q (%) and timeLeft of the time limit (GDD formula: B_c·m_xu·f_Q·f_time).
    public int Pay(float q, float timeLeft)
    {
        float quality = 0.6f + 0.4f * Mathf.Clamp(q, 0f, 100f) / 100f;
        float early = timeLeft >= 0.25f * Cargo.timeLimit ? 1.15f : 1f;  // delivered early: +15%
        return Mathf.RoundToInt(Cargo.basePay * CoinFactor * quality * early);
    }

    public int Exp => Mathf.RoundToInt(Cargo.baseExp * ExpFactor);

    // Coins taken when the order is cancelled (GDD P_fail = 0.4·B_c).
    public int Penalty => Mathf.RoundToInt(0.4f * Cargo.basePay);

    // A random order for a player of 'level': cargo unlocked at that level, rush hour from level 2 with
    // probability min(0.5, 0.1·(level − 1)), a random street and house number. Null if the catalog has no usable cargo
    // or street.
    // GDD formula street: a street without its card yet is three times as likely as one already collected.
    static StreetData Pick(List<StreetData> streets)
    {
        float total = 0f;
        foreach (StreetData s in streets)
            total += CardCollection.Has(s) ? 1f : 3f;
        float pick = UnityEngine.Random.value * total;
        foreach (StreetData s in streets)
        {
            pick -= CardCollection.Has(s) ? 1f : 3f;
            if (pick < 0f)
                return s;
        }
        return streets[streets.Count - 1];
    }

    // The first order (GDD 4.2.2): the first cargo of level 1 (cà phê sữa đá), the first street of the area, a quiet
    // morning and always the same house. Null like Random.
    public static Order Tutorial(OrderCatalog catalog)
    {
        CargoData cargo = null;
        foreach (CargoData c in catalog.cargos ?? new CargoData[0])
            if (c != null && c.unlockLevel <= 1)
            {
                cargo = c;
                break;
            }
        StreetData street = null;
        foreach (StreetData s in catalog.streets ?? new StreetData[0])
            if (s != null)
            {
                street = s;
                break;
            }
        if (cargo == null || street == null)
            return null;
        return new Order { Cargo = cargo, Street = street, HouseNumber = 12, Slot = TimeSlot.QuietMorning };
    }

    public static Order Random(OrderCatalog catalog, int level)
    {
        var cargos = new List<CargoData>();
        foreach (CargoData c in catalog.cargos ?? new CargoData[0])
            if (c != null && c.unlockLevel <= level)
                cargos.Add(c);
        var streets = new List<StreetData>();
        foreach (StreetData s in catalog.streets ?? new StreetData[0])
            if (s != null)
                streets.Add(s);
        if (cargos.Count == 0 || streets.Count == 0)
            return null;
        StreetData street = Pick(streets);
        float rush = Mathf.Min(0.5f, 0.1f * (level - 1));
        return new Order
        {
            Cargo = cargos[UnityEngine.Random.Range(0, cargos.Count)],
            Street = street,
            HouseNumber = UnityEngine.Random.Range(street.houseNumbers.x, street.houseNumbers.y + 1),
            Slot = UnityEngine.Random.value < rush ? TimeSlot.RushHour : TimeSlot.QuietMorning,
        };
    }
}
