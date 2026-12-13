using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Giao thành công": coins earned, level with its EXP bar and the EXP gained, the new Memory Card if any;
// Màn kế or Về màn hình chính.
public class SummaryPopup : MonoBehaviour
{
    public TMP_Text coins;
    public TMP_Text level;
    [Tooltip("\"Lên cấp!\" banner, shown only when this order raised the level (GDD 6.2).")]
    public GameObject levelUp;
    public TMP_Text exp;
    public RectTransform expFill;
    [Tooltip("Shown only when the delivery earned a new card.")]
    public GameObject card;
    public TMP_Text cardName;
    public Image cardPicture;  // the new card's street scene
    public Button next;
    public Button home;

    public event Action NextPressed;
    public event Action HomePressed;

    void Awake()
    {
        next.onClick.AddListener(() => NextPressed?.Invoke());
        home.onClick.AddListener(() => HomePressed?.Invoke());
    }

    // 'progress' is the share of the current level's EXP already earned (0..1); newCard null = no card.
    public void Fill(int coinsEarned, int playerLevel, int expGained, float progress, string newCard, bool leveledUp = false,
                     Sprite cardFront = null)
    {
        var confetti = levelUp.GetComponent<UiConfetti>();
        if (leveledUp && confetti != null)
            confetti.Arm();  // its sound and burst play when the summary shows the banner
        levelUp.SetActive(leveledUp);
        coins.text = $"+{coinsEarned} xu";
        level.text = $"Cấp {playerLevel}";
        exp.text = $"+{expGained} EXP";
        expFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
        card.SetActive(!string.IsNullOrEmpty(newCard));
        if (cardName != null)
            cardName.text = newCard ?? "";
        if (cardPicture != null)
        {
            cardPicture.sprite = cardFront;
            cardPicture.gameObject.SetActive(cardFront != null);
        }
    }
}
