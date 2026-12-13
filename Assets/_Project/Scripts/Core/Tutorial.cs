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
    public const string Intro = "intro";        // the opening pictures (GDD 6.2.7 step 0)
    public const string Pothole = "pothole";
    public const string Card = "card";          // the first Memory Card
    public const string Summary = "summary";
    public const string Areas = "areas";        // the area being played and the areas under fog, on the main screen

    static readonly string[] All =
        { Intro, Welcome, FirstOrder, Lane, Pothole, Horn, Alley, Customer, Quiz, Card, Summary, Areas, Book, LongTurn };

    public static bool Seen(string step) => PlayerPrefs.GetInt("tutorial_" + step, 0) == 1;

    public static void Mark(string step)
    {
        PlayerPrefs.SetInt("tutorial_" + step, 1);
        PlayerPrefs.Save();
    }

    // The first order is an easy one with hints.
    public static bool InFirstOrder => !Seen(FirstOrder);

    // Bỏ qua: every step counts as seen (an order in progress stays easy until it ends).
    public static void SkipAll()
    {
        foreach (string step in All)
            PlayerPrefs.SetInt("tutorial_" + step, 1);
        PlayerPrefs.Save();
    }

    // Xem lại hướng dẫn (Cài đặt): every step shows again, from the opening pictures and the next order.
    public static void ResetAll()
    {
        foreach (string step in All)
            PlayerPrefs.DeleteKey("tutorial_" + step);
        PlayerPrefs.Save();
    }
}
