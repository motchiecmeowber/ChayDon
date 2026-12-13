using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// First-time hint overlay: a bubble with a line, optionally a dim around one button (which stays tappable) with a
// pulsing ring on it, or a sliding arrow that shows a swipe. Runs on unscaled time, so it also moves in slow motion.
public class Coach : MonoBehaviour
{
    const float Pad = 6f, RingGrow = 20f, SwipeTravel = 110f, SwipeCycle = 1.1f;

    public RectTransform top, bottom, left, right;  // dim pieces around the hole
    public Button catcher;                          // full-screen tap to go on
    public RectTransform bubble;
    public TMP_Text speaker;
    public TMP_Text line;
    public GameObject tapHint;
    public RectTransform ring;
    public Image swipe;
    public Button skip;     // Bỏ qua hướng dẫn, shown while 'Skippable'
    public Image picture;   // an opening picture above the bubble

    // True while the first-time tutorial runs: the Bỏ qua button shows.
    public bool Skippable { get; set; }

    public event Action Skipped;

    RectTransform self, target;
    int swipeDir;
    bool tapped;
    bool holed;  // Show or Point: the dim follows the target

    void Awake()
    {
        self = (RectTransform)transform;
        catcher.onClick.AddListener(() => tapped = true);
        if (skip != null)
            skip.onClick.AddListener(() =>
            {
                Tutorial.SkipAll();
                Skippable = false;
                Hide();
                Skipped?.Invoke();
            });
        gameObject.SetActive(false);
    }

    // A line from someone over a dim screen; a tap goes on (see WaitTap).
    public void Say(string who, string text)
    {
        Open(who, text);
        Hole(Vector2.zero, Vector2.zero);
        catcher.gameObject.SetActive(true);
        tapHint.SetActive(true);
        Bubble(false, 0f);
    }

    // An opening picture with a line under it, over a dim screen; a tap goes on.
    public void Picture(Sprite sprite, string who, string text)
    {
        Say(who, text);
        if (picture == null || sprite == null)
            return;
        picture.sprite = sprite;
        picture.gameObject.SetActive(true);
        Bubble(false, ((RectTransform)picture.transform).anchoredPosition.y - 170f);
    }

    // Dims all but 'at', which gets a ring; a tap anywhere goes on (see WaitTap).
    public void Show(string who, string text, RectTransform at)
    {
        Open(who, text);
        target = at;
        holed = true;
        Frame();
        catcher.gameObject.SetActive(true);
        tapHint.SetActive(true);
    }

    // Dims all but 'at'; only it can be tapped. The bubble sits beside it, where there is more room.
    public void Point(string who, string text, RectTransform at)
    {
        Open(who, text);
        target = at;
        holed = true;
        Frame();
    }

    // The hole round the target and the bubble beside it, on the side with more room; done every frame, since the
    // target may still move (the map scrolls to the area being played).
    void Frame()
    {
        Corners(target, out Vector2 min, out Vector2 max);
        Hole(min, max);
        Rect r = self.rect;
        bool above = r.yMax - max.y > min.y - r.yMin;
        Bubble(above, above ? max.y + RingGrow + 12f : min.y - RingGrow - 12f);
    }

    // A hint during play: no dim, nothing blocks touches. 'at' gets a ring; 'swipeTo' -1/1 slides an arrow that way,
    // 2 slides it both ways in turn.
    public void Hint(string who, string text, RectTransform at, int swipeTo)
    {
        Open(who, text);
        target = at;
        swipeDir = swipeTo;
        swipe.gameObject.SetActive(swipeTo != 0);
        Bubble(false, self.rect.yMax - 90f);
    }

    public void Hide()
    {
        target = null;
        gameObject.SetActive(false);
    }

    public IEnumerator WaitTap()
    {
        tapped = false;
        while (!tapped && gameObject.activeSelf)
            yield return null;
    }

    void Open(string who, string text)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        target = null;
        holed = false;
        swipeDir = 0;
        speaker.gameObject.SetActive(!string.IsNullOrEmpty(who));
        speaker.text = who;
        line.text = text;
        tapHint.SetActive(false);
        catcher.gameObject.SetActive(false);
        swipe.gameObject.SetActive(false);
        if (picture != null)
            picture.gameObject.SetActive(false);
        if (skip != null)
        {
            skip.gameObject.SetActive(Skippable);
            skip.transform.SetAsLastSibling();
        }
        foreach (RectTransform d in new[] { top, bottom, left, right })
            d.gameObject.SetActive(false);
    }

    // Bubble above (pivot at its bottom) or below (pivot at its top) the height 'y'; y 0 with 'above' false: centre.
    void Bubble(bool above, float y)
    {
        bubble.pivot = new Vector2(0.5f, above ? 0f : y == 0f ? 0.5f : 1f);
        bubble.anchoredPosition = new Vector2(0f, y);
    }

    void Corners(RectTransform at, out Vector2 min, out Vector2 max)
    {
        var c = new Vector3[4];
        at.GetWorldCorners(c);
        min = (Vector2)self.InverseTransformPoint(c[0]) - Vector2.one * Pad;
        max = (Vector2)self.InverseTransformPoint(c[2]) + Vector2.one * Pad;
    }

    // Four dim pieces around the hole min..max (a zero hole: the whole screen dim).
    void Hole(Vector2 min, Vector2 max)
    {
        Rect r = self.rect;
        if (min == max)
            min = max = r.center;
        Piece(top, new Vector2(r.xMin, max.y), r.max);
        Piece(bottom, r.min, new Vector2(r.xMax, min.y));
        Piece(left, new Vector2(r.xMin, min.y), new Vector2(min.x, max.y));
        Piece(right, new Vector2(max.x, min.y), new Vector2(r.xMax, max.y));
    }

    static void Piece(RectTransform rt, Vector2 a, Vector2 b)
    {
        rt.gameObject.SetActive(true);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = a;
        rt.sizeDelta = Vector2.Max(Vector2.zero, b - a);
    }

    void Update()
    {
        float t = Time.unscaledTime;
        ring.gameObject.SetActive(target != null);
        if (target != null && holed)
            Frame();
        if (target != null)
        {
            Corners(target, out Vector2 min, out Vector2 max);
            float pulse = Mathf.Sin(t * 5f) * 0.5f + 0.5f;
            ring.anchoredPosition = (min + max) * 0.5f;
            ring.sizeDelta = max - min + Vector2.one * (RingGrow * (0.6f + 0.4f * pulse));
        }
        if (swipeDir != 0)
        {
            int cycle = Mathf.FloorToInt(t / SwipeCycle);
            float k = t / SwipeCycle - cycle;
            float dir = swipeDir == 2 ? (cycle % 2 == 0 ? 1f : -1f) : swipeDir;
            var rt = (RectTransform)swipe.transform;
            rt.anchoredPosition = new Vector2(dir * SwipeTravel * Mathf.SmoothStep(0f, 1f, k), -40f);
            rt.localEulerAngles = new Vector3(0f, 0f, dir > 0f ? -90f : 90f);
            swipe.color = new Color(1f, 1f, 1f, 1f - k * k);
        }
    }
}
