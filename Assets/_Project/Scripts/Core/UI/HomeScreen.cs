using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main screen (GDD 6.2, MVP): level with its EXP bar, coins and the Chạy đơn button. The area map, card book,
// leaderboard and settings come later.
public class HomeScreen : MonoBehaviour
{
    public TMP_Text level;
    public RectTransform expFill;
    public TMP_Text coins;
    public Button run;

    void Awake() => run.onClick.AddListener(() =>
    {
        run.interactable = false;  // one press: the Run scene loads in the background
        GameFlow.Go(GameState.PreRun);
    });

    void Start()
    {
        int lv = PlayerProgress.Level, from = PlayerProgress.ExpForLevel(lv), to = PlayerProgress.ExpForLevel(lv + 1);
        level.text = $"Cấp {lv}";
        expFill.anchorMax = new Vector2(Mathf.Clamp01((PlayerProgress.Exp - from) / (float)(to - from)), 1f);
        coins.text = PlayerProgress.Coins.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    }
}
