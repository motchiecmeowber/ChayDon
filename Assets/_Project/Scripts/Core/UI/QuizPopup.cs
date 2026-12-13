using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Question after a delivery (GDD 2.x): three answers, its own 15 s clock and Bỏ qua. Raises Answered once with the
// answer index, Skipped or TimedOut (the clock ran out: skipped automatically, counted as not answered).
public class QuizPopup : MonoBehaviour
{
    public const int Skipped = -1, TimedOut = -2;

    static readonly Color Right = new Color32(0x1C, 0x9B, 0x3E, 0xFF);
    static readonly Color Wrong = new Color32(0xE7, 0x44, 0x1B, 0xFF);

    public TMP_Text street;
    [Tooltip("The customer's lead-in, above the question.")]
    public TMP_Text lead;
    public TMP_Text prompt;
    public TMP_Text clock;
    public RectTransform clockFill;
    public Button[] answers;
    public TMP_Text[] answerTexts;
    public Button skip;

    public event Action<int> Answered;

    const float TickFrom = 5f;  // seconds left when the clock starts ticking (GDD SFX-19)

    float left, limit;
    bool open;
    int hint = -1;  // answer pulsing as a hint (the first order's question), -1: none
    Color normal, textColor;
    bool ready;

    // Wired on the first question, not in Awake: the popup may wake only when first shown, after Ask.
    void Init()
    {
        if (ready)
            return;
        ready = true;
        for (int i = 0; i < answers.Length; i++)
        {
            int index = i;
            answers[i].onClick.AddListener(() => Pick(index));
        }
        skip.onClick.AddListener(() => Pick(Skipped));
        normal = answers[0].targetGraphic.color;
        textColor = answerTexts[0].color;
        foreach (Button b in answers)  // locked answers keep their own colour (Reveal sets it), no grey wash
        {
            ColorBlock c = b.colors;
            c.disabledColor = Color.white;
            b.colors = c;
        }
    }

    public void Ask(string streetName, string question, string[] options, float seconds, string leadIn = null)
    {
        Init();
        street.text = $"Câu hỏi về đường {streetName}";
        lead.text = leadIn ?? "";
        lead.gameObject.SetActive(!string.IsNullOrEmpty(leadIn));
        prompt.text = question;
        for (int i = 0; i < answers.Length; i++)
        {
            answerTexts[i].text = i < options.Length ? options[i] : "";
            answers[i].targetGraphic.color = normal;
            answerTexts[i].color = textColor;
            answers[i].interactable = true;
        }
        skip.interactable = true;
        hint = -1;
        left = limit = seconds;
        open = true;
        ShowClock();
    }

    // Marks the right answer green and a wrong pick red, both with white text; the other answers fade back.
    public void Reveal(int picked, int correct)
    {
        for (int i = 0; i < answers.Length; i++)
        {
            bool marked = i == correct || i == picked;
            answers[i].targetGraphic.color = i == correct ? Right : i == picked ? Wrong : Faded(normal);
            answerTexts[i].color = marked ? Color.white : Faded(textColor);
        }
    }

    // The first order's question (GDD 6.2.7 step 8): this answer pulses gently as a hint.
    public void Highlight(int answer) => hint = answer >= 0 && answer < answers.Length ? answer : -1;

    static Color Faded(Color c) => new Color(c.r, c.g, c.b, c.a * 0.4f);

    void Update()
    {
        if (!open)
            return;
        left -= Time.unscaledDeltaTime;
        ShowClock();
        if (hint >= 0)
            answers[hint].transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f));
        AudioManager.Loop(Sfx.Tick, left <= TickFrom, 0.7f);  // GDD SFX-19: the last 5 s
        if (left <= 0f)
            Pick(TimedOut);
    }

    void ShowClock()
    {
        clock.text = Mathf.CeilToInt(Mathf.Max(0f, left)).ToString();
        clockFill.anchorMax = new Vector2(Mathf.Clamp01(left / limit), 1f);
    }

    void OnDisable() => AudioManager.Loop(Sfx.Tick, false);

    void Pick(int answer)
    {
        if (!open)
            return;
        open = false;
        AudioManager.Loop(Sfx.Tick, false);
        if (hint >= 0)
            answers[hint].transform.localScale = Vector3.one;
        hint = -1;
        foreach (Button b in answers)
            b.interactable = false;
        skip.interactable = false;
        Answered?.Invoke(answer);
    }
}
