using UnityEngine;

// The player's coins and EXP, kept in PlayerPrefs (GDD 3.x). Level c needs a total of 20·c·(c−1) EXP.
public static class PlayerProgress
{
    const string CoinsKey = "coins", EarnedKey = "coins_earned", ExpKey = "exp";

    public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);

    // All coins ever earned (for the leaderboard); penalties do not lower it.
    public static int CoinsEarned => PlayerPrefs.GetInt(EarnedKey, 0);

    public static int Exp => PlayerPrefs.GetInt(ExpKey, 0);

    public static int Level => LevelFor(Exp);

    // Level reached with 'exp' total EXP: the largest c with 20·c·(c−1) ≤ exp.
    public static int LevelFor(int exp) => Mathf.Max(1, Mathf.FloorToInt((1f + Mathf.Sqrt(1f + exp / 5f)) / 2f + 1e-4f));

    // Total EXP needed to reach level c.
    public static int ExpForLevel(int c) => 20 * c * (c - 1);

    // Adds (or with a negative amount takes away) coins; the balance never goes below 0.
    public static void AddCoins(int amount)
    {
        PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, Coins + amount));
        if (amount > 0)
            PlayerPrefs.SetInt(EarnedKey, CoinsEarned + amount);
        PlayerPrefs.Save();
    }

    public static void AddExp(int amount)
    {
        PlayerPrefs.SetInt(ExpKey, Exp + Mathf.Max(0, amount));
        PlayerPrefs.Save();
    }
}
