using UnityEngine;

// First-time help: each step (welcome on the main screen, the hints of the first order, the Sổ Ký Ức) shows once per
// player and is remembered in PlayerPrefs.
public static class Tutorial
{
    public const string Welcome = "welcome";        // shipper's greeting and the Chạy đơn button
    public const string FirstOrder = "first_order"; // set once the first order has ended (delivered or cancelled)
    public const string Lane = "lane";
    public const string Alley = "alley";
    public const string Horn = "horn";
    public const string Customer = "customer";
    public const string Quiz = "quiz";
    public const string Book = "book";
    public const string LongTurn = "long_turn";  // riding level with a bus or truck on the outside of a bend

    public static bool Seen(string step) => PlayerPrefs.GetInt("tutorial_" + step, 0) == 1;

    public static void Mark(string step)
    {
        PlayerPrefs.SetInt("tutorial_" + step, 1);
        PlayerPrefs.Save();
    }

    // The first order is an easy one with hints.
    public static bool InFirstOrder => !Seen(FirstOrder);
}
