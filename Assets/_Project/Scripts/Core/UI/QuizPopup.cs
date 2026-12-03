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

    float left, limit;
    bool open;
    Color normal;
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
            answers[i].interactable = true;
        }
        skip.interactable = true;
        left = limit = seconds;
        open = true;
        ShowClock();
    }

    // Marks the right answer green and a wrong pick red.
    public void Reveal(int picked, int correct)
    {
        for (int i = 0; i < answers.Length; i++)
        {
            if (i == correct)
                answers[i].targetGraphic.color = Right;
            else if (i == picked)
                answers[i].targetGraphic.color = Wrong;
        }
    }

    void Update()
    {
        if (!open)
            return;
        left -= Time.unscaledDeltaTime;
        ShowClock();
        if (left <= 0f)
            Pick(TimedOut);
    }

    void ShowClock()
    {
        clock.text = Mathf.CeilToInt(Mathf.Max(0f, left)).ToString();
        clockFill.anchorMax = new Vector2(Mathf.Clamp01(left / limit), 1f);
    }

    void Pick(int answer)
    {
        if (!open)
            return;
        open = false;
        foreach (Button b in answers)
            b.interactable = false;
        skip.interactable = false;
        Answered?.Invoke(answer);
    }
}
