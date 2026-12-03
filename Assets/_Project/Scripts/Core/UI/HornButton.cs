using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Horn button: fires on touch-down (so a touch starting here never becomes a swipe).
// The radial ring shows the horn's real cooldown, started by HornUsed, so Space and the button share it;
// the glow hints that a slow vehicle blocks the lane. Ignored while the game is paused.
public class HornButton : MonoBehaviour, IPointerDownHandler
{
    public float cooldown = 3f;  // GDD t_cd; replaced by the horn's own value on each honk
    public Image face;
    public Image icon;
    public Image cooldownRing;
    public GameObject glow;

    public event Action Pressed;
    public bool Ready => left <= 0f;

    static readonly Color ReadyFace = new Color32(0xFB, 0xF4, 0xE6, 0xFF);
    static readonly Color CoolingFace = new Color32(0xCF, 0xC6, 0xB6, 0xFF);
    float left;
    bool hint;

    void OnEnable() => EventBus.Subscribe<HornUsed>(OnHornUsed);
    void OnDisable() => EventBus.Unsubscribe<HornUsed>(OnHornUsed);

    void Start() => Refresh();

    public void OnPointerDown(PointerEventData eventData)
    {
        if (Ready && Time.timeScale > 0f)
            Pressed?.Invoke();
    }

    void OnHornUsed(HornUsed e)
    {
        if (e.Cooldown > 0f)
            cooldown = e.Cooldown;
        left = cooldown;
        Refresh();
    }

    public void SetHint(bool on)
    {
        if (hint == on)
            return;
        hint = on;
        Refresh();
    }

    void Update()
    {
        if (left <= 0f)
            return;
        left -= Time.deltaTime;  // game time, like the horn's own cooldown
        Refresh();
    }

    void Refresh()
    {
        if (cooldownRing != null)
        {
            cooldownRing.enabled = !Ready;
            cooldownRing.fillAmount = 1f - left / cooldown;
        }
        if (face != null)
            face.color = Ready ? ReadyFace : CoolingFace;
        if (icon != null)
            icon.color = Ready ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        if (glow != null)
            glow.SetActive(Ready && hint);
    }
}
