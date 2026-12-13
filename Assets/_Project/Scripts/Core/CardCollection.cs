using System.Collections.Generic;
using UnityEngine;

// Memory Cards the player owns (GDD 2.x): per street key, a bitmask of the pages unlocked (page i = question i).
// A card is owned once it has one page.
public static class CardCollection
{
    static string KeyOf(StreetData street) => "card_" + street.Key;

    public static int Pages(StreetData street) => PlayerPrefs.GetInt(KeyOf(street), 0);

    public static bool Has(StreetData street) => Pages(street) != 0;

    public static bool HasPage(StreetData street, int page) => (Pages(street) & (1 << page)) != 0;

    public static int PageCount(StreetData street)
    {
        int count = 0;
        for (int bits = Pages(street); bits != 0; bits &= bits - 1)
            count++;
        return count;
    }

    // Unlocks one page; true if this gave the player a new card.
    public static bool Unlock(StreetData street, int page)
    {
        int pages = Pages(street);
        PlayerPrefs.SetInt(KeyOf(street), pages | (1 << page));
        PlayerPrefs.Save();
        return pages == 0;
    }

    public static int Count(IEnumerable<StreetData> streets)
    {
        int count = 0;
        foreach (StreetData s in streets)
            if (s != null && Has(s))
                count++;
        return count;
    }

    // A question for this street whose page is still missing (random among them); -1 when every page is open
    // (GDD 4.5.2: no more questions until the street gets new ones).
    public static int PickQuestion(StreetData street)
    {
        int n = street.questions?.Length ?? 0;
        if (n == 0)
            return -1;
        var missing = new List<int>();
        for (int i = 0; i < n; i++)
            if (!HasPage(street, i))
                missing.Add(i);
        return missing.Count > 0 ? missing[Random.Range(0, missing.Count)] : -1;
    }
}
