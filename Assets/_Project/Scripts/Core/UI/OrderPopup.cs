using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Đơn mới": cargo and how it gets damaged, pickup shop, address, time limit, pay, time slot, the shop owner's line.
// Nhận đơn accepts it, Đổi đơn draws another one (free), the close button goes back to the main screen.
public class OrderPopup : MonoBehaviour
{
    public Image icon;
    public TMP_Text cargoName;
    public TMP_Text damageHint;
    public TMP_Text pickup;
    public TMP_Text address;
    public TMP_Text time;
    public TMP_Text pay;
    public TMP_Text slot;
    public TMP_Text line;
    public Button accept;
    public Button change;
    public Button close;

    public event Action Accepted;
    public event Action ChangePressed;
    public event Action ClosePressed;

    void Awake()
    {
        accept.onClick.AddListener(() => Accepted?.Invoke());
        change.onClick.AddListener(() => ChangePressed?.Invoke());
        close.onClick.AddListener(() => ClosePressed?.Invoke());
    }

    public void Fill(string cargo, string hint, Sprite cargoIcon, string shop, string streetAddress, float seconds, int coins,
                     string slotName, string speech)
    {
        cargoName.text = cargo;
        damageHint.text = hint;
        if (cargoIcon != null)
            icon.sprite = cargoIcon;
        pickup.text = shop;
        address.text = streetAddress;
        int s = Mathf.CeilToInt(seconds);
        time.text = $"{s / 60:00}:{s % 60:00}";
        pay.text = $"{coins} xu";
        slot.text = slotName;
        line.text = speech;
    }
}
