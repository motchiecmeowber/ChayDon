using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main screen (GDD 6.2, MVP): level with its EXP bar, coins, the Chạy đơn button, the Sổ Ký Ức, the leaderboard
// (trophy) and Cài đặt (gear, where the leaderboard name can be changed).
public class HomeScreen : MonoBehaviour
{
    public TMP_Text level;
    public RectTransform expFill;
    public TMP_Text coins;
    public Button run;        // under the chosen area on the map
    public Button quickRun;   // round ▶ in the corner while the map is scrolled away from it
    public Button book;
    public CardBook cardBook;
    public Button settingsButton;
    public SettingsPanel settings;
    public Button rankButton;
    public LeaderboardPanel leaderboard;
    public CanvasGroup toast;
    public TMP_Text toastText;

    Coroutine toastShown;

    void Awake()
    {
        run.onClick.AddListener(StartRun);
        if (quickRun != null)
            quickRun.onClick.AddListener(StartRun);
        if (rankButton != null && leaderboard != null)
            rankButton.onClick.AddListener(leaderboard.Open);
        book.onClick.AddListener(cardBook.Open);
        if (settingsButton != null && settings != null)
            settingsButton.onClick.AddListener(settings.Show);
        if (settings != null && leaderboard != null)
            settings.RenamePressed += leaderboard.AskName;
        if (settings != null)
            settings.ReplayTutorialPressed += ReplayTutorial;
    }

    void Start()
    {
        Refresh();
        AudioManager.PlayMusic(Music.Home);
    }

    // Xem lại hướng dẫn: every step again, the opening on this screen now and the easy first order next.
    void ReplayTutorial()
    {
        Tutorial.ResetAll();
        ScreenFade.Load(gameObject.scene.name);
    }

    // One press: the Run scene loads in the background.
    void StartRun()
    {
        run.interactable = false;
        if (quickRun != null)
            quickRun.interactable = false;
        GameFlow.Go(GameState.PreRun);
    }

    // A short message over the bottom sheet that fades away.
    public void Toast(string text)
    {
        if (toast == null)
            return;
        toastText.text = text;
        if (toastShown != null)
            StopCoroutine(toastShown);
        toastShown = StartCoroutine(ShowToast());
    }

    System.Collections.IEnumerator ShowToast()
    {
        toast.gameObject.SetActive(true);
        for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
        {
            toast.alpha = Mathf.Clamp01(Mathf.Min(t / 0.15f, (2f - t) / 0.3f));
            yield return null;
        }
        toast.gameObject.SetActive(false);
    }

    // Level, EXP bar and coins (again after an area is unlocked).
    public void Refresh()
    {
        int lv = PlayerProgress.Level, from = PlayerProgress.ExpForLevel(lv), to = PlayerProgress.ExpForLevel(lv + 1);
        level.text = lv.ToString();  // in the level badge, under "Cấp độ"
        expFill.anchorMax = new Vector2(Mathf.Clamp01((PlayerProgress.Exp - from) / (float)(to - from)), 1f);
        coins.text = PlayerProgress.Coins.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    }
}
