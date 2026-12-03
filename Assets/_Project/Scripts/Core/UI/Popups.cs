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

    // 3, 2, 1 one second apart (game time), then 'done'.
    public IEnumerator Countdown(Action done)
    {
        HideAll();
        countdown.gameObject.SetActive(true);
        for (int n = 3; n > 0; n--)
        {
            countdown.text = n.ToString();
            yield return new WaitForSeconds(1f);
        }
        countdown.gameObject.SetActive(false);
        done?.Invoke();
    }
}
