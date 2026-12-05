using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Delivered: a handful of coins pop up where the customer is and fly in an arc to the HUD's coin pill, which bumps as
// each lands while the number counts up to the new total.
public class CoinFly : MonoBehaviour
{
    const int Coins = 8;
    const float Spread = 46f, FlyTime = 0.55f, Stagger = 0.06f, Size = 30f;

    public Sprite coin;
    public RectTransform target;   // the coin pill
    public Hud hud;

    RectTransform self;

    void Awake() => self = (RectTransform)transform;

    // 'from' in world space (seen by 'cam'); the HUD shows 'before' and counts up to 'after'.
    public void Fly(Vector3 from, Camera cam, int before, int after)
    {
        hud.SetCoins(before);
        Vector2 start = Vector2.zero;
        if (cam != null)
            RectTransformUtility.ScreenPointToLocalPointInRectangle(self, cam.WorldToScreenPoint(from), null, out start);
        StartCoroutine(Run(start, before, after));
    }

    IEnumerator Run(Vector2 start, int before, int after)
    {
        Vector2 end = self.InverseTransformPoint(target.TransformPoint(new Vector3(-target.rect.width * 0.5f + 20f, 0f, 0f)));
        for (int i = 0; i < Coins; i++)
            StartCoroutine(One(start + Random.insideUnitCircle * Spread, end, i * Stagger, i, before, after));
        yield return new WaitForSecondsRealtime(Coins * Stagger + FlyTime + 0.2f);
        hud.SetCoins(after);
        target.localScale = Vector3.one;
    }

    IEnumerator One(Vector2 from, Vector2 to, float delay, int index, int before, int after)
    {
        var go = new GameObject("Coin", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(self, false);
        rt.sizeDelta = Vector2.one * Size;
        var img = go.GetComponent<Image>();
        img.sprite = coin;
        img.raycastTarget = false;
        rt.anchoredPosition = from;
        rt.localScale = Vector3.zero;
        for (float t = 0f; t < delay + 0.12f; t += Time.unscaledDeltaTime)  // pop in
        {
            rt.localScale = Vector3.one * Mathf.Clamp01((t - delay) / 0.12f) * 1.2f;
            yield return null;
        }
        Vector2 bend = (from + to) * 0.5f + new Vector2(-60f, 80f);  // arc up and over
        for (float t = 0f; t < FlyTime; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / FlyTime);
            rt.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, bend, k), Vector2.Lerp(bend, to, k), k);
            rt.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.7f, k);
            yield return null;
        }
        Destroy(go);
        AudioManager.Play(Sfx.Coin, 0.5f);
        hud.SetCoins(Mathf.RoundToInt(Mathf.Lerp(before, after, (index + 1f) / Coins)));
        target.localScale = Vector3.one * 1.12f;  // bump; eased back below
        for (float t = 0f; t < 0.12f; t += Time.unscaledDeltaTime)
        {
            target.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, t / 0.12f);
            yield return null;
        }
    }
}
