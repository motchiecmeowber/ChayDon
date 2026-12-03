using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Đơn bị hủy": the reason (time out or cargo broken), pay 0, the coin penalty and 0 EXP; Thử lại (a new
// order) or Về màn hình chính.
public class CancelPopup : MonoBehaviour
{
    public TMP_Text reason;
    public TMP_Text penalty;
    public Button next;
    public Button home;

    public event Action NextPressed;
    public event Action HomePressed;

    void Awake()
    {
        next.onClick.AddListener(() => NextPressed?.Invoke());
        home.onClick.AddListener(() => HomePressed?.Invoke());
    }

    public void Fill(string why, int coinsLost)
    {
        reason.text = why;
        penalty.text = coinsLost > 0 ? $"-{coinsLost} xu" : "0 xu";
    }
}
