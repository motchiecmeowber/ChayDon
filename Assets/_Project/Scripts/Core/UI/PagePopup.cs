using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// After the question. Right answer, in three steps: the result alone, then the Memory Card (new card or one more
// page), then the page of that question. Wrong, skipped or out of time: result and page together (shown once).
// TODO(design): look at how other collection games reveal cards and info pages (flip, glow, sound, pacing) and
// polish this sequence; the current steps are a plain first pass.
public class PagePopup : MonoBehaviour
{
    public TMP_Text title;
    public TMP_Text result;
    [Tooltip("Card face shown in the card step: a coloured card with the street name.")]
    public GameObject cardFace;
    public TMP_Text cardName;
    public Image cardPicture;  // the street's scene on the card face (hidden if the street has none)
    public GameObject pageBox;
    public TMP_Text page;
    public TMP_Text note;
    public Button next;
    public TMP_Text nextLabel;

    Action onNext;
    bool wired;

    void Wire()
    {
        if (wired)
            return;
        wired = true;  // not in Awake: the popup may wake only when first shown
        next.onClick.AddListener(() => onNext?.Invoke());
    }

    // Step 1: just the result, with the customer's praise if any (no button; the caller moves on after a moment).
    public void ShowResult(string heading, Color color, string line = null)
    {
        Wire();
        Set(heading, color, line, null, null, null, null, null);
    }

    // Step 2: the card won, or the card that got one more page.
    public void ShowCard(string heading, Color color, string street, string line, Action then, Sprite picture = null)
    {
        Wire();
        Set(heading, color, line, street, null, null, "Xem thông tin", then);
        if (cardPicture != null)
        {
            cardPicture.sprite = picture;
            cardPicture.gameObject.SetActive(picture != null);
        }
    }

    // Step 3 (or the only step after a wrong answer): the question's page.
    public void ShowPage(string heading, Color color, string line, string pageText, string footnote, Action then)
    {
        Wire();
        Set(heading, color, line, null, pageText, footnote, "Tiếp tục", then);
    }

    void Set(string heading, Color color, string line, string card, string pageText, string footnote, string button,
             Action then)
    {
        title.text = heading;
        title.color = color;
        Show(result, line);
        cardFace.SetActive(card != null);
        cardName.text = card ?? "";
        pageBox.SetActive(pageText != null);
        page.text = pageText ?? "";
        Show(note, footnote);
        next.gameObject.SetActive(button != null);
        nextLabel.text = button ?? "";
        onNext = then;
    }

    static void Show(TMP_Text text, string value)
    {
        text.text = value ?? "";
        text.gameObject.SetActive(!string.IsNullOrEmpty(value));
    }
}
