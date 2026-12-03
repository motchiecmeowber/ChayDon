using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main screen (GDD 6.2, MVP): level with its EXP bar, coins, the Chạy đơn button and the Sổ Thẻ. The area map,
// leaderboard and settings come later.
public class HomeScreen : MonoBehaviour
{
    public TMP_Text level;
    public RectTransform expFill;
    public TMP_Text coins;
    public Button run;
    public Button book;
    public CardBook cardBook;

    void Awake()
    {
        run.onClick.AddListener(() =>
        {
            run.interactable = false;  // one press: the Run scene loads in the background
            GameFlow.Go(GameState.PreRun);
        });
        book.onClick.AddListener(cardBook.Open);
    }

    void Start() => Refresh();

    // Level, EXP bar and coins (again after an area is unlocked).
    public void Refresh()
    {
        int lv = PlayerProgress.Level, from = PlayerProgress.ExpForLevel(lv), to = PlayerProgress.ExpForLevel(lv + 1);
        level.text = $"Cấp {lv}";
        expFill.anchorMax = new Vector2(Mathf.Clamp01((PlayerProgress.Exp - from) / (float)(to - from)), 1f);
        coins.text = PlayerProgress.Coins.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    }
}
