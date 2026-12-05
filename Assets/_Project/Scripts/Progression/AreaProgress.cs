using UnityEngine;

// Unlocked areas and the area being played (GDD 2.x, formula unlock), saved on the device.
// Area k (k >= 1) needs level c_k = 3k + 2 and costs P_k = G_k (1 + 2 max(0, T_k - n) / T_k) coins, where
// G_k = 700k + 100, T_k = 6k + 3 and n is the number of cards of area k - 1 only.
public static class AreaProgress
{
    const string CurrentKey = "area_current";

    public static int LevelNeeded(int k) => 3 * k + 2;
    public static int CardsNeeded(int k) => 6 * k + 3;
    public static int BasePrice(int k) => 700 * k + 100;

    public static int Price(int k, int cards)
    {
        int need = CardsNeeded(k);
        return Mathf.RoundToInt(BasePrice(k) * (1f + 2f * Mathf.Max(0, need - cards) / need));
    }

    public static bool IsOpen(AreaData area) => area.order == 0 || PlayerPrefs.GetInt("area_" + area.id, 0) == 1;

    // Cards owned in the area before 'area' in the list (the only ones that lower its price).
    public static int CardsBefore(AreaList list, AreaData area)
    {
        foreach (AreaData a in list.areas)
            if (a != null && a.order == area.order - 1 && a.catalog != null)
                return CardCollection.Count(a.catalog.streets);
        return 0;
    }

    // Pays and opens the area; false if the level or the coins are not enough.
    public static bool TryUnlock(AreaList list, AreaData area)
    {
        if (IsOpen(area) || PlayerProgress.Level < LevelNeeded(area.order))
            return false;
        int price = Price(area.order, CardsBefore(list, area));
        if (PlayerProgress.Coins < price)
            return false;
        PlayerProgress.AddCoins(-price);
        PlayerPrefs.SetInt("area_" + area.id, 1);
        PlayerPrefs.Save();
        return true;
    }

    // The area orders come from: the one chosen on the main screen if open, else the first.
    public static AreaData Current(AreaList list)
    {
        if (list == null || list.areas == null || list.areas.Length == 0)
            return null;
        string id = PlayerPrefs.GetString(CurrentKey, "");
        foreach (AreaData a in list.areas)
            if (a != null && a.id == id && IsOpen(a))
                return a;
        foreach (AreaData a in list.areas)
            if (a != null)
                return a;
        return null;
    }

    public static void Choose(AreaData area)
    {
        if (!IsOpen(area))
            return;
        PlayerPrefs.SetString(CurrentKey, area.id);
        PlayerPrefs.Save();
    }
}
