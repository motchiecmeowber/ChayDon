using UnityEngine;

// Splash in the Boot scene: the logo in the middle, the game's cargo (coffee, flowers, cake, milk tea, vase, helmet)
// tossed around it, a new mess each launch (above and below the logo, any angle, drifting and turning
// slowly), and a loading bar that fills while GameFlow waits.
public class Splash : MonoBehaviour
{
    const float MinGap = 0.2f;  // between two items, share of the safe area's width
    const float Spin = 12f, Drift = 6f;
    // Where items may land (anchor space), above and below the logo; items take turns so both get some.
    static readonly Rect Above = new Rect(0.08f, 0.64f, 0.84f, 0.32f);
    static readonly Rect Below = new Rect(0.08f, 0.17f, 0.84f, 0.18f);

    public RectTransform fill;
    public RectTransform[] items;

    float start;
    float[] spin, phase;
    Vector2[] rest;

    void Start()
    {
        start = Time.unscaledTime;
        AudioManager.PlayMusic(Music.Home);  // the main screen's music from the first frame; Home carries it on
        for (int i = items.Length - 1; i > 0; i--)  // which item goes above or below changes too
        {
            int j = Random.Range(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
        var placed = new Vector2[items.Length];
        spin = new float[items.Length];
        phase = new float[items.Length];
        rest = new Vector2[items.Length];
        float aspect = ((RectTransform)transform).rect.height / Mathf.Max(1f, ((RectTransform)transform).rect.width);
        for (int i = 0; i < items.Length; i++)
        {
            Vector2 p = Vector2.zero;
            for (int tries = 0; tries < 60; tries++)  // a random spot clear of the others
            {
                Rect field = i % 2 == 0 ? Above : Below;
                p = new Vector2(Random.Range(field.xMin, field.xMax), Random.Range(field.yMin, field.yMax));
                bool near = false;
                for (int j = 0; j < i && !near; j++)
                    near = Vector2.Distance(new Vector2(p.x, p.y * aspect), new Vector2(placed[j].x, placed[j].y * aspect)) < MinGap;
                if (!near)
                    break;
            }
            placed[i] = p;
            RectTransform it = items[i];
            it.anchorMin = it.anchorMax = p;
            it.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
            it.localScale = Vector3.one * Random.Range(0.8f, 1.1f);
            spin[i] = Random.Range(-Spin, Spin);
            phase[i] = Random.value * Mathf.PI * 2f;
            rest[i] = Random.insideUnitCircle.normalized;
        }
    }

    void Update()
    {
        float now = Time.unscaledTime - start, dt = Time.unscaledDeltaTime;
        fill.anchorMax = new Vector2(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(now / GameFlow.SplashTime)), 1f);
        for (int i = 0; i < items.Length && i < spin.Length; i++)
        {
            items[i].Rotate(0f, 0f, spin[i] * dt);
            items[i].anchoredPosition = rest[i] * (Mathf.Sin(now * 1.6f + phase[i]) * Drift);
        }
    }
}
