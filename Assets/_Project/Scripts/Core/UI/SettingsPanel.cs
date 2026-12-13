using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Cài đặt: switches for vibration, music and sound; in a run also Về nhà and Chơi lại, each asked once more in a small
// confirm card first (the order in progress is dropped). The close button, a tap outside or Back closes it (in a run
// that resumes the order). Opened from the gear on the main screen and from the pause button in a run. On the main
// screen it also has Đổi tên, the name shown on the leaderboard.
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
    public Button rename;  // only on the main screen
    public Button replayTutorial;  // only on the main screen

    [Header("Confirm card (only in a run)")]
    public GameObject confirm;
    public TMP_Text confirmTitle;
    public TMP_Text confirmText;
    public TMP_Text confirmYesLabel;
    public Button confirmYes;
    public Button confirmNo;

    Action confirmed;

    public event Action Closed;
    public event Action HomePressed;
    public event Action ReplayPressed;
    public event Action RenamePressed;
    public event Action ReplayTutorialPressed;

    // Music and sound switches, read by AudioManager.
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
        music.button.onClick.AddListener(() => { MusicOn = !MusicOn; Refresh(); AudioManager.Refresh(); });
        sound.button.onClick.AddListener(() => { SoundOn = !SoundOn; Refresh(); AudioManager.Refresh(); });
        if (home != null)
            home.onClick.AddListener(() => Ask("Về nhà?", "Đơn đang chạy sẽ bị bỏ. Bạn không mất xu nhưng cũng không " +
                                               "nhận được gì.", "Về nhà", () => HomePressed?.Invoke()));
        if (replay != null)
            replay.onClick.AddListener(() => Ask("Chơi lại đơn này?", "Đơn sẽ bắt đầu lại từ đầu, thời gian và hàng " +
                                                 "như lúc mới nhận.", "Chơi lại", () => ReplayPressed?.Invoke()));
        if (rename != null)
            rename.onClick.AddListener(() =>
            {
                Hide();
                RenamePressed?.Invoke();
            });
        if (replayTutorial != null)
            replayTutorial.onClick.AddListener(() =>
            {
                Hide();
                ReplayTutorialPressed?.Invoke();
            });
        if (confirm != null)
        {
            confirmNo.onClick.AddListener(() => confirm.SetActive(false));
            confirmYes.onClick.AddListener(() =>
            {
                confirm.SetActive(false);
                confirmed?.Invoke();
            });
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);
        if (confirm != null)
            confirm.SetActive(false);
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

    // The confirm card over the panel: title, what happens, Ở lại / the action.
    void Ask(string title, string text, string yes, Action then)
    {
        if (confirm == null)
        {
            then();
            return;
        }
        confirmTitle.text = title;
        confirmText.text = text;
        confirmYesLabel.text = yes;
        confirmed = then;
        confirm.SetActive(true);
        confirm.transform.SetAsLastSibling();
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
