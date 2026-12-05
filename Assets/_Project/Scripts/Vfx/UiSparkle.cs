using UnityEngine;
using UnityEngine.UI;

// Twinkling stars around a Memory Card while it is shown: each star grows, turns and fades in its own rhythm just
// outside the card's edge.
public class UiSparkle : MonoBehaviour
{
    const int Stars = 7;
    const float Period = 1.4f;

    public Sprite star;
    public Color color = new Color32(0xFF, 0xD5, 0x4F, 0xFF);

    RectTransform[] stars;
    float[] phase, size;

    void OnEnable()
    {
        if (stars == null)
            Build();
        for (int i = 0; i < Stars; i++)  // new spots each time the card shows
            Place(i);
    }

    void Build()
    {
        stars = new RectTransform[Stars];
        phase = new float[Stars];
        size = new float[Stars];
        for (int i = 0; i < Stars; i++)
        {
            var go = new GameObject("Star", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            var img = go.GetComponent<Image>();
            img.sprite = star;
            img.color = color;
            img.raycastTarget = false;
            stars[i] = (RectTransform)go.transform;
            stars[i].SetParent(transform, false);
        }
    }

    // A random spot on a ring just outside the card.
    void Place(int i)
    {
        var card = (RectTransform)transform;
        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector2 half = card.rect.size * 0.5f + Vector2.one * 14f;
        stars[i].anchorMin = stars[i].anchorMax = new Vector2(0.5f, 0.5f);
        stars[i].anchoredPosition = new Vector2(Mathf.Cos(a) * half.x, Mathf.Sin(a) * half.y);
        phase[i] = Random.value;
        size[i] = Random.Range(16f, 30f);
    }

    void Update()
    {
        for (int i = 0; i < Stars; i++)
        {
            float k = Mathf.Repeat(Time.unscaledTime / Period + phase[i], 1f);
            float s = Mathf.Sin(k * Mathf.PI);  // 0 → 1 → 0
            stars[i].sizeDelta = Vector2.one * size[i] * s;
            stars[i].localEulerAngles = new Vector3(0f, 0f, k * 90f);
            if (k < Time.unscaledDeltaTime / Period)
                Place(i);  // a fresh spot at the start of each twinkle
        }
    }
}
