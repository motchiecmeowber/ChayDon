using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Level up: on the "Lên cấp!" banner; when the summary reports a level up (Arm) and the banner shows, a burst of paper
// confetti in the game's colours shoots up from it and flutters down over the summary card, with the level-up sound.
// Unarmed (the popups switching on and off as the run scene loads) it stays silent.
public class UiConfetti : MonoBehaviour
{
    const int Pieces = 46;
    const float Life = 1.9f, Gravity = 900f;

    static readonly Color[] Colours =
    {
        new Color32(0xFF, 0xC6, 0x10, 0xFF), new Color32(0xFF, 0x65, 0x00, 0xFF), new Color32(0x3F, 0xA7, 0xD6, 0xFF),
        new Color32(0x63, 0xBF, 0x5E, 0xFF), new Color32(0xE7, 0x44, 0x1B, 0xFF), Color.white,
    };

    RectTransform[] pieces;
    bool armed;

    // The next time the banner shows is a real level up.
    public void Arm() => armed = true;

    void OnEnable()
    {
        if (!armed)
            return;
        armed = false;
        AudioManager.Play(Sfx.LevelUp);
        StartCoroutine(Burst());
    }

    void OnDisable() => Clear();  // the coroutine stops with the banner; its pieces go too

    void Clear()
    {
        if (pieces == null)
            return;
        foreach (RectTransform p in pieces)
            if (p != null)
                Destroy(p.gameObject);
        pieces = null;
    }

    IEnumerator Burst()
    {
        Clear();
        var self = (RectTransform)transform;
        pieces = new RectTransform[Pieces];
        var vel = new Vector2[Pieces];
        var spin = new float[Pieces];
        float top = self.rect.yMax;
        for (int i = 0; i < Pieces; i++)
        {
            var go = new GameObject("Confetti", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.GetComponent<LayoutElement>().ignoreLayout = true;  // the banner lays out its own children
            var img = go.GetComponent<Image>();
            img.color = Colours[i % Colours.Length];
            img.raycastTarget = false;
            pieces[i] = (RectTransform)go.transform;
            pieces[i].SetParent(self, false);
            pieces[i].sizeDelta = new Vector2(Random.Range(6f, 10f), Random.Range(10f, 16f));
            pieces[i].anchoredPosition = new Vector2(Random.Range(-40f, 40f), top - 20f);
            vel[i] = new Vector2(Random.Range(-260f, 260f), Random.Range(380f, 620f));
            spin[i] = Random.Range(-540f, 540f);
        }
        for (float t = 0f; t < Life; t += Time.unscaledDeltaTime)
        {
            float dt = Time.unscaledDeltaTime, fade = 1f - Mathf.Clamp01((t - Life * 0.7f) / (Life * 0.3f));
            for (int i = 0; i < Pieces; i++)
            {
                vel[i].y -= Gravity * dt;
                vel[i] *= 1f - 1.6f * dt;  // paper drag: it drifts rather than drops
                pieces[i].anchoredPosition += vel[i] * dt;
                pieces[i].Rotate(0f, 0f, spin[i] * dt);
                pieces[i].localScale = new Vector3(Mathf.Cos(t * 9f + i), 1f, 1f);  // flutter
                var img = pieces[i].GetComponent<Image>();
                Color c = img.color;
                c.a = fade;
                img.color = c;
            }
            yield return null;
        }
        Clear();
    }
}
