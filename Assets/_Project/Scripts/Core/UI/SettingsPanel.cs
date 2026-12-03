using System;
using UnityEngine;
using UnityEngine.UI;

// Cài đặt: switches for vibration, music and sound; in a run also Về nhà and Chơi lại. The close button, a tap
// outside or Back closes it (in a run that resumes the order). Opened from the gear on the main screen and from the
// pause button in a run.
public class SettingsPanel : MonoBehaviour
{
    [Serializable]
    public class Switch
    {
        public Button button;
        public Image track;
        public RectTransform knob;
    }

    static readonly Color On = new Color32(0xFF, 0x65, 0x00, 0xFF);   // palette "cam"
    static readonly Color Off = new Color32(0xC9, 0xCB, 0xD1, 0xFF);

    public Button close;
    public Button backdrop;
    public Switch vibrate, music, sound;
    public Button home;    // only in a run
    public Button replay;  // only in a run

    public event Action Closed;
    public event Action HomePressed;
    public event Action ReplayPressed;

    // Music and sound are kept for the audio still to come.
    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt("music_enabled", 1) == 1;
        set => PlayerPrefs.SetInt("music_enabled", value ? 1 : 0);
    }

    public static bool SoundOn
    {
        get => PlayerPrefs.GetInt("sound_enabled", 1) == 1;
        set => PlayerPrefs.SetInt("sound_enabled", value ? 1 : 0);
    }

    void Awake()
    {
        close.onClick.AddListener(Hide);
        backdrop.onClick.AddListener(Hide);
        vibrate.button.onClick.AddListener(() => { Haptics.Enabled = !Haptics.Enabled; Haptics.ConfirmTick(); Refresh(); });
        music.button.onClick.AddListener(() => { MusicOn = !MusicOn; Refresh(); });
        sound.button.onClick.AddListener(() => { SoundOn = !SoundOn; Refresh(); });
        if (home != null)
            home.onClick.AddListener(() => HomePressed?.Invoke());
        if (replay != null)
            replay.onClick.AddListener(() => ReplayPressed?.Invoke());
    }

    public void Show()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Refresh();
    }

    public void Hide()
    {
        if (!gameObject.activeSelf)
            return;
        PlayerPrefs.Save();
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    void Refresh()
    {
        Set(vibrate, Haptics.Enabled);
        Set(music, MusicOn);
        Set(sound, SoundOn);
    }

    static void Set(Switch s, bool on)
    {
        s.track.color = on ? On : Off;
        s.knob.anchorMin = s.knob.anchorMax = new Vector2(on ? 1f : 0f, 0.5f);
        s.knob.pivot = new Vector2(on ? 1f : 0f, 0.5f);
        s.knob.anchoredPosition = new Vector2(on ? -4f : 4f, 0f);
    }
}
