using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The main screen's map (GDD 6.2): a road winding up a tall picture, scrolled vertically, with one low-poly scene
// per area (rendered from the game's own models) and a one-line name plate under it. Open areas are in colour; locked
// ones are grey under a light cloud, with a padlock on the plate; the next ones ("Sắp có") stay grey. The area being
// played has a yellow plate and ring; what a locked area needs shows only in its unlock popup. Tapping an open area makes it the area orders come from
// (yellow ring); tapping a locked one opens the unlock popup, and on unlocking the cloud lifts and the colour returns.
public class AreaMap : MonoBehaviour
{
    [Serializable]
    public class Tile
    {
        public AreaData area;          // null: an area still to come
        public string comingName;      // its name then
        public RectTransform rect;
        public Button button;
        public Image picture;
        public Sprite colour;
        public Sprite grey;
        public CanvasGroup cloud;      // light cloud and padlock over a locked area
        public GameObject ring;        // shown under the area being played
        public TMP_Text label;
        public Image plate;            // the plate's fill: yellow for the area being played
        public GameObject padlock;     // on the plate of a locked area
    }

    static readonly Color Playing = new Color32(0xFF, 0xC6, 0x10, 0xFF);  // palette "vang"
    static readonly Color Open = new Color32(0xFB, 0xF4, 0xE6, 0xFF);
    static readonly Color Locked = new Color32(0xE4, 0xE0, 0xD8, 0xFF);

    const float LiftTime = 1.2f, EdgeMargin = 10f;

    public AreaList list;
    public Tile[] tiles;
    public UnlockPopup unlock;
    [Tooltip("Called after coins change (unlock) so the main screen can refresh.")]
    public HomeScreen home;
    public ScrollRect scroll;
    [Tooltip("Chạy đơn under the chosen area's plate; it moves with the map.")]
    public RectTransform runButton;
    public TMP_Text runInfo;      // "Quận 1 · 3/9 thẻ"
    [Tooltip("Round ▶ in the corner, shown while runButton is scrolled out of view.")]
    public GameObject quickRun;

    Tile pending;

    void Start()
    {
        unlock.OpenPressed += OnOpen;
        foreach (Tile t in tiles)
        {
            Tile tile = t;
            t.button.onClick.AddListener(() => Tap(tile));
            t.picture.alphaHitTestMinimumThreshold = 0.2f;  // taps on the scene's transparent corners pass through
            if (t.cloud != null)
                t.cloud.gameObject.SetActive(t.area == null || !AreaProgress.IsOpen(t.area));
        }
        Refresh();
        StartCoroutine(ScrollToCurrent());
    }

    // Back to the area being played.
    public void Recentre() => StartCoroutine(ScrollToCurrent());

    // After the first layout pass, centre the area being played and its Chạy đơn button.
    IEnumerator ScrollToCurrent()
    {
        yield return null;
        yield return null;  // MapContentFit sizes the content in LateUpdate
        AreaData current = AreaProgress.Current(list);
        foreach (Tile t in tiles)
            if (t.area != null && t.area == current)
            {
                RectTransform content = scroll.content, view = scroll.viewport;
                float travel = content.rect.height - view.rect.height;
                if (travel > 0f)
                {
                    float fromTop = -content.InverseTransformPoint(t.rect.TransformPoint(t.rect.rect.center)).y;
                    float top = fromTop + 40f - view.rect.height * 0.5f;  // a little low: the button is under the plate
                    scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(top / travel);
                }
            }
    }

    void Tap(Tile t)
    {
        if (t.area == null)
            return;  // still to come
        if (AreaProgress.IsOpen(t.area))
        {
            AreaProgress.Choose(t.area);
            Haptics.ConfirmTick();
            Refresh();
            return;
        }
        pending = t;
        int k = t.area.order;
        int cards = AreaProgress.CardsBefore(list, t.area);
        unlock.Show(t.area.displayName, AreaProgress.LevelNeeded(k), PlayerProgress.Level, cards, AreaProgress.CardsNeeded(k),
                    AreaProgress.BasePrice(k), AreaProgress.Price(k, cards), PlayerProgress.Coins);
    }

    void OnOpen()
    {
        if (pending == null || !AreaProgress.TryUnlock(list, pending.area))
            return;
        unlock.gameObject.SetActive(false);
        AudioManager.Play(Sfx.Unlock);
        AreaProgress.Choose(pending.area);
        if (pending.cloud != null)
            StartCoroutine(Lift(pending.cloud));
        pending = null;
        Haptics.ConfirmTick();
        Refresh();
        if (home != null)
            home.Refresh();
    }

    // The cloud rises, swells and fades, then goes.
    static IEnumerator Lift(CanvasGroup cloud)
    {
        var rt = (RectTransform)cloud.transform;
        Vector2 start = rt.anchoredPosition;
        for (float t = 0f; t < LiftTime; t += Time.deltaTime)
        {
            float k = t / LiftTime;
            cloud.alpha = 1f - k;
            rt.anchoredPosition = start + Vector2.up * (40f * k);
            rt.localScale = Vector3.one * (1f + 0.3f * k);
            yield return null;
        }
        cloud.gameObject.SetActive(false);
    }

    void Update()
    {
        if (runButton == null || quickRun == null)
            return;
        KeepInside(runButton, (RectTransform)runButton.parent);
        var b = new Vector3[4];
        var v = new Vector3[4];
        runButton.GetWorldCorners(b);
        scroll.viewport.GetWorldCorners(v);
        quickRun.SetActive(b[1].y < v[0].y || b[0].y > v[1].y);  // wholly below or above the view
    }

    // Slides the button sideways so it never reaches past the map's edges (areas near the edge).
    static void KeepInside(RectTransform button, RectTransform area)
    {
        Vector3 local = area.InverseTransformPoint(button.position);
        float half = button.rect.width * 0.5f;
        float x = Mathf.Clamp(local.x, area.rect.xMin + half + EdgeMargin, area.rect.xMax - half - EdgeMargin);
        if (!Mathf.Approximately(x, local.x))
            button.anchoredPosition += new Vector2(x - local.x, 0f);
    }

    void Refresh()
    {
        AreaData current = AreaProgress.Current(list);
        for (int i = 0; i < tiles.Length; i++)
        {
            Tile t = tiles[i];
            bool open = t.area != null && AreaProgress.IsOpen(t.area);
            t.picture.sprite = open ? t.colour : t.grey;
            t.picture.enabled = t.picture.sprite != null;  // the mystery stop is drawn in the background
            if (t.ring != null)
                t.ring.SetActive(t.area != null && t.area == current);
            bool playing = t.area != null && t.area == current;
            t.label.text = t.area != null ? t.area.displayName : t.comingName;
            if (t.plate != null)
                t.plate.color = playing ? Playing : open ? Open : Locked;
            if (t.padlock != null)
                t.padlock.SetActive(!open);
            if (playing && runButton != null)  // just under the plate
            {
                runButton.anchorMin = runButton.anchorMax = new Vector2((t.rect.anchorMin.x + t.rect.anchorMax.x) * 0.5f,
                                                                        t.rect.anchorMin.y);
                runButton.anchoredPosition = new Vector2(0f, -26f);
                StreetData[] streets = t.area.catalog != null ? t.area.catalog.streets : null;
                runInfo.text = streets != null
                    ? $"{t.area.displayName} · {CardCollection.Count(streets)}/{streets.Length} thẻ"
                    : t.area.displayName;
            }
        }
    }
}
