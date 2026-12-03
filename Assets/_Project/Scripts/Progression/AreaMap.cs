using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The main screen's map (GDD 6.2): a road winding up a tall picture, scrolled vertically, with one low-poly scene
// per area (rendered from the game's own models). Open areas are in colour; locked ones are grey under a light cloud
// with a padlock; the next ones ("Sắp có") stay grey. Tapping an open area makes it the area orders come from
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
    }

    const float LiftTime = 1.2f;

    public AreaList list;
    public Tile[] tiles;
    public UnlockPopup unlock;
    [Tooltip("Called after coins change (unlock) so the main screen can refresh.")]
    public HomeScreen home;
    public ScrollRect scroll;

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

    // After the first layout pass, centre the area being played.
    IEnumerator ScrollToCurrent()
    {
        yield return null;
        AreaData current = AreaProgress.Current(list);
        foreach (Tile t in tiles)
            if (t.area != null && t.area == current)
            {
                RectTransform content = scroll.content, view = scroll.viewport;
                float travel = content.rect.height - view.rect.height;
                if (travel > 0f)
                {
                    float centre = 1f - (t.rect.anchorMin.y + t.rect.anchorMax.y) * 0.5f;  // from the top, share of content
                    float fromTop = centre * content.rect.height - view.rect.height * 0.5f;
                    scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(fromTop / travel);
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
            string name = $"{i + 1}. {(t.area != null ? t.area.displayName : t.comingName)}";
            if (t.area == null)
                t.label.text = $"<b>{name}</b>\n<size=80%>Sắp có</size>";
            else if (open)
                t.label.text = $"<b>{name}</b>\n<size=80%>{(t.area == current ? "Đang chơi" : "Chạm để chọn")}</size>";
            else
                t.label.text = $"<b>{name}</b>\n<size=80%>Cấp {AreaProgress.LevelNeeded(t.area.order)} · " +
                               $"{AreaProgress.CardsNeeded(t.area.order)} thẻ</size>";
        }
    }
}
