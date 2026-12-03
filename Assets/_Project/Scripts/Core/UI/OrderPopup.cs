using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// "Đơn mới": cargo and how it gets damaged, pickup shop, full address, time limit, pay, time slot, Cô Ba's line;
// the Nhận đơn button accepts it.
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

    public event Action Accepted;

    void Awake() => accept.onClick.AddListener(() => Accepted?.Invoke());

    public void Fill(string cargo, string hint, Sprite cargoIcon, string shop, string fullAddress, float seconds, int coins,
                     string slotName, string speech)
    {
        cargoName.text = cargo;
        damageHint.text = hint;
        if (cargoIcon != null)
            icon.sprite = cargoIcon;
        pickup.text = shop;
        address.text = fullAddress;
        int s = Mathf.CeilToInt(seconds);
        time.text = $"{s / 60:00}:{s % 60:00}";
        pay.text = $"{coins} xu";
        slot.text = slotName;
        line.text = speech;
    }
}
