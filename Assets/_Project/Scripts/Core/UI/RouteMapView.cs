using System.Collections.Generic;
using UnityEngine;

// Route map in the HUD, Google-Maps-like: heading-up, grey streets, the chosen route in blue with a white casing,
// traffic overlays (orange busy, red jam), player puck, destination pin or an edge arrow toward it.
// Near view follows the player; when SetFocus gets points (e.g. junction branches) it zooms out to frame them.
// Only the parts of each line inside the card are drawn, and the map sits on its own Canvas so redrawing it
// every frame does not rebuild the rest of the HUD.
public class RouteMapView : MonoBehaviour
{
    public class Edge
    {
        public readonly List<Vector3> points = new List<Vector3>();
        public int traffic;  // 0 free, 1 busy, 2 jam
        public int flow;     // side street: 1 merging in (more traffic ahead), -1 splitting off (less)
    }

    public RectTransform viewport;
    public RouteMapGraphic graphic;
    public RectTransform puck;
    public RectTransform pin;
    public RectTransform edgeArrow;
    [Tooltip("Zoom of the near view, metres per dp.")]
    public float nearScale = 1f;
    [Tooltip("Player position below the map center, as a fraction of the map height (near view).")]
    public float playerOffset = 0.3f;
    public float smoothTime = 0.45f;
    public float padding = 14f;

    // Opaque, pre-mixed with the dark card, so overlapping stroke pieces do not darken into beads.
    static readonly Color Street = new Color(0.5f, 0.5f, 0.53f, 1f);
    static readonly Color Casing = new Color(0.98f, 0.96f, 0.9f, 1f);
    const float ClipMargin = 12f;  // dp outside the card still drawn, so lines leave the edge cleanly
    static readonly Color RouteBlue = new Color32(0x3F, 0xA7, 0xD6, 0xFF);
    static readonly Color Busy = new Color32(0xFF, 0x8A, 0x3D, 0xFF);
    static readonly Color Jam = new Color32(0xE5, 0x39, 0x35, 0xFF);
    static readonly Color Lighter = new Color32(0x63, 0xBF, 0x5E, 0xFF);

    IList<Edge> edges = new List<Edge>();
    readonly List<Vector3> route = new List<Vector3>();
    readonly List<Vector3> focus = new List<Vector3>();
    bool overview;
    float playerLateral;
    const float LateralScale = 1.3f;  // dp per metre across the road: ±4 dp for the outer lanes (route line is 9 dp)  // SetOverview holds route and focus; the feed's updates wait
    readonly List<Vector2> scratch = new List<Vector2>();
    Vector3 player, destination;
    float playerYaw;
    bool hasDestination, hasPlayer, initialized;
    Vector3 center, centerVel;
    float scale, scaleVel, yaw, yawVel, flash;

    public void SetEdges(IList<Edge> mapEdges) => edges = mapEdges;
    public void SetDestination(Vector3 p) { destination = p; hasDestination = true; }
    // 'lateral': metres right of 'position' (the road's centre line), drawn exaggerated so lane changes show.
    public void SetPlayer(Vector3 position, float headingDeg, float lateral = 0f)
    {
        player = position;
        playerLateral = lateral;
        playerYaw = headingDeg;
        hasPlayer = true;
    }
    public void Flash() => flash = 1f;

    public void SetRoute(IList<Vector3> points)
    {
        if (overview || points == null)
            return;
        route.Clear();
        for (int i = 0; i < points.Count; i++)
            route.Add(points[i]);
    }

    // Empty list: near view around the player.
    public void SetFocus(IList<Vector3> points)
    {
        if (overview)
            return;
        focus.Clear();
        if (points == null)
            return;
        for (int i = 0; i < points.Count; i++)
            focus.Add(points[i]);
    }

    // Whole-route view before the run (GDD 6.2 "bản đồ tổng"): the given route in blue, framed whole, until cleared.
    public void SetOverview(IList<Vector3> points)
    {
        overview = false;
        if (points == null || points.Count == 0)  // back to the feed's near view
            return;
        SetRoute(points);
        SetFocus(points);
        overview = points != null && points.Count > 0;
    }

    void Awake()
    {
        if (GetComponent<Canvas>() == null)
            gameObject.AddComponent<Canvas>();
    }

    void LateUpdate()
    {
        if (!hasPlayer)  // nothing to centre on yet
            return;
        Rect r = viewport.rect;
        TargetView(r, out Vector3 targetCenter, out float targetScale);
        float dt = Time.deltaTime;
        if (!initialized)
        {
            center = targetCenter;
            scale = targetScale;
            yaw = playerYaw;
            initialized = true;
        }
        yaw = Mathf.SmoothDampAngle(yaw, playerYaw, ref yawVel, smoothTime * 0.6f, Mathf.Infinity, dt);
        center = Vector3.SmoothDamp(center, targetCenter, ref centerVel, smoothTime, Mathf.Infinity, dt);
        scale = Mathf.SmoothDamp(scale, targetScale, ref scaleVel, smoothTime, Mathf.Infinity, dt);
        flash = Mathf.Max(0f, flash - dt / 0.45f);
        Draw(r);
    }

    void TargetView(Rect r, out Vector3 targetCenter, out float targetScale)
    {
        Vector3 fwd = Quaternion.Euler(0f, playerYaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, playerYaw, 0f) * Vector3.right;
        if (focus.Count == 0)
        {
            targetScale = nearScale;
            targetCenter = player + fwd * (playerOffset * r.height * nearScale);
            return;
        }
        float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f;
        for (int i = 0; i < focus.Count; i++)
        {
            Vector3 d = focus[i] - player;
            float x = Vector3.Dot(d, right), y = Vector3.Dot(d, fwd);
            minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
            minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
        }
        targetScale = Mathf.Max(nearScale, (maxX - minX) / (r.width - 2f * padding), (maxY - minY) / (r.height - 2f * padding));
        targetCenter = player + right * ((minX + maxX) * 0.5f) + fwd * ((minY + maxY) * 0.5f);
    }

    Vector2 Map(Vector3 p)
    {
        Vector3 d = p - center;
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        return new Vector2(Vector3.Dot(d, q * Vector3.right), Vector3.Dot(d, q * Vector3.forward)) / scale;
    }

    // Draws the runs of the line that fall inside the card (plus a margin); points outside are dropped.
    void Stroke(List<Vector3> points, Rect r, float width, Color color)
    {
        Rect clip = new Rect(r.xMin - ClipMargin, r.yMin - ClipMargin, r.width + 2f * ClipMargin, r.height + 2f * ClipMargin);
        scratch.Clear();
        Vector2 previous = Vector2.zero;
        bool previousInside = false;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 p = Map(points[i]);
            bool inside = clip.Contains(p);
            if (inside && !previousInside && i > 0)
                scratch.Add(previous);  // keep the segment that enters the card
            if (inside || previousInside)
            {
                scratch.Add(p);
            }
            else
            {
                Flush(width, color);
                if (i > 0 && Crosses(previous, p, clip))  // both ends outside, but the segment cuts across the card
                {
                    scratch.Add(previous);
                    scratch.Add(p);
                    Flush(width, color);
                }
            }
            previous = p;
            previousInside = inside;
        }
        Flush(width, color);
    }

    // True if segment ab passes through rect r (Liang-Barsky clipping).
    static bool Crosses(Vector2 a, Vector2 b, Rect r)
    {
        float t0 = 0f, t1 = 1f;
        Vector2 d = b - a;
        return Clip(-d.x, a.x - r.xMin, ref t0, ref t1) && Clip(d.x, r.xMax - a.x, ref t0, ref t1) &&
               Clip(-d.y, a.y - r.yMin, ref t0, ref t1) && Clip(d.y, r.yMax - a.y, ref t0, ref t1);
    }

    static bool Clip(float p, float q, ref float t0, ref float t1)
    {
        if (Mathf.Abs(p) < 1e-6f)
            return q >= 0f;
        float t = q / p;
        if (p < 0f)
        {
            if (t > t1)
                return false;
            t0 = Mathf.Max(t0, t);
        }
        else
        {
            if (t < t0)
                return false;
            t1 = Mathf.Min(t1, t);
        }
        return true;
    }

    void Flush(float width, Color color)
    {
        graphic.AddStroke(scratch, width, color);
        scratch.Clear();
    }

    void Draw(Rect r)
    {
        graphic.Clear();
        for (int i = 0; i < edges.Count; i++)
            Stroke(edges[i].points, r, 5f, Street);
        if (route.Count > 1)
        {
            Stroke(route, r, 9f, Casing);
            Stroke(route, r, 6f, Color.Lerp(RouteBlue, Color.white, flash));
        }
        for (int i = 0; i < edges.Count; i++)
            if (edges[i].traffic > 0)
                Stroke(edges[i].points, r, 4.5f, edges[i].traffic > 1 ? Jam : Busy);
            else if (edges[i].flow != 0)
                Stroke(edges[i].points, r, 3.5f, edges[i].flow > 0 ? Busy : Lighter);

        Vector2 p = Map(player);
        puck.anchoredPosition = p + Vector2.right * (playerLateral * LateralScale);
        puck.localRotation = Quaternion.Euler(0f, 0f, yaw - playerYaw);

        if (!hasDestination)
        {
            pin.gameObject.SetActive(false);
            edgeArrow.gameObject.SetActive(false);
            return;
        }
        Vector2 d = Map(destination);
        Rect inner = new Rect(r.xMin + 10f, r.yMin + 10f, r.width - 20f, r.height - 34f);  // room for the pin height
        // Like Google Maps: the pin only shows once the destination is on the map (no arrow at the edge)
        bool inside = inner.Contains(d) || overview;  // the overview frames the destination right at its edge
        if (overview)
            d = new Vector2(Mathf.Clamp(d.x, inner.xMin, inner.xMax), Mathf.Clamp(d.y, inner.yMin, inner.yMax));
        pin.gameObject.SetActive(inside);
        edgeArrow.gameObject.SetActive(false);
        if (inside)
            pin.anchoredPosition = d;
    }
}
