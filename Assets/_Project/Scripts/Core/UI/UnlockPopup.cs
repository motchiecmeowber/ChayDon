using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Mở khu vực" (GDD 6.2): level needed, cards owned in the previous area, the full-card price and the price now;
// Mở (when the level and the coins are enough); the round close button, a tap outside or Back closes it.
public class UnlockPopup : MonoBehaviour
{
    public TMP_Text title;
    public TMP_Text level;
    public TMP_Text cards;
    public TMP_Text basePrice;
    public TMP_Text price;
    public TMP_Text status;
    public Button open;
    public Button close;
    public Button backdrop;

    public event Action OpenPressed;

    void Awake()
    {
        open.onClick.AddListener(() => OpenPressed?.Invoke());
        close.onClick.AddListener(() => gameObject.SetActive(false));
        backdrop.onClick.AddListener(() => gameObject.SetActive(false));
    }

    public void Show(string areaName, int levelNeeded, int playerLevel, int cardsOwned, int cardsNeeded, int fullPrice,
                     int priceNow, int coins)
    {
        gameObject.SetActive(true);
        title.text = $"Mở {areaName}";
        level.text = $"Cấp {playerLevel} / {levelNeeded}";
        cards.text = $"{Mathf.Min(cardsOwned, cardsNeeded)} / {cardsNeeded} thẻ";
        basePrice.text = $"{fullPrice:N0} xu";
        price.text = $"{priceNow:N0} xu";
        bool levelOk = playerLevel >= levelNeeded, coinsOk = coins >= priceNow;
        open.interactable = levelOk && coinsOk;
        status.text = !levelOk ? $"Cần đạt cấp {levelNeeded}." : !coinsOk ? $"Còn thiếu {priceNow - coins:N0} xu." :
                      cardsOwned < cardsNeeded ? "Có đủ thẻ thì giá thấp hơn." : "Đủ thẻ: giá thấp nhất.";
    }
}
