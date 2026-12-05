using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Popups of a run (GDD 6.2.4): new order, order cancelled, question, card page, delivery summary, and the 3-2-1
// countdown. One at a time, over a dim layer that also blocks touches to the game. Display only: the run driver fills them and hears the buttons.
public class Popups : MonoBehaviour
{
    public Image dim;
    public OrderPopup order;
    public CancelPopup cancel;
    public SummaryPopup summary;
    public QuizPopup quiz;
    public PagePopup page;
    public SpeechPopup speech;
    public SettingsPanel settings;  // Cài đặt, opened by the pause button
    [Tooltip("Full-screen black layer for quick cuts, with a caption in the middle.")]
    public Image fade;
    public TMP_Text fadeCaption;
    public TMP_Text countdown;

    void Awake() => HideAll();

    public void HideAll()
    {
        dim.gameObject.SetActive(false);
        order.gameObject.SetActive(false);
        cancel.gameObject.SetActive(false);
        summary.gameObject.SetActive(false);
        quiz.gameObject.SetActive(false);
        page.gameObject.SetActive(false);
        speech.gameObject.SetActive(false);
        if (settings != null)
            settings.gameObject.SetActive(false);
        countdown.gameObject.SetActive(false);
    }

    // Shows one popup (or none) over the dim layer.
    public void Show(GameObject popup)
    {
        HideAll();
        dim.gameObject.SetActive(popup != null);
        if (popup != null)
            popup.SetActive(true);
    }

    // A speech bubble alone (no dim, the scene stays visible).
    public void Speak(string who, string line)
    {
        HideAll();
        speech.Fill(who, line);
        speech.gameObject.SetActive(true);
    }

    // Fades the black layer to 'alpha' (0 clear, 1 black) over 'seconds' of real time; 'caption' shows while it is dark.
    public IEnumerator Fade(float alpha, float seconds, string caption)
    {
        if (fade == null || fadeCaption == null)  // prefab built before the fade layer existed: cut without fading
            yield break;
        fade.gameObject.SetActive(true);
        fadeCaption.text = caption ?? "";
        Color c = fade.color;
        float from = c.a;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            c.a = Mathf.Lerp(from, alpha, t / seconds);
            fade.color = c;
            fadeCaption.alpha = c.a;
            yield return null;
        }
        c.a = alpha;
        fade.color = c;
        fadeCaption.alpha = alpha;
        fade.gameObject.SetActive(alpha > 0f);
    }

    // 3, 2, 1 one second apart (game time), then 'done'.
    public IEnumerator Countdown(Action done)
    {
        HideAll();
        countdown.gameObject.SetActive(true);
        for (int n = 3; n > 0; n--)
        {
            countdown.text = n.ToString();
            AudioManager.Play(Sfx.Countdown);
            yield return new WaitForSeconds(1f);
        }
        countdown.gameObject.SetActive(false);
        AudioManager.Play(Sfx.CountdownGo);
        done?.Invoke();
    }
}
