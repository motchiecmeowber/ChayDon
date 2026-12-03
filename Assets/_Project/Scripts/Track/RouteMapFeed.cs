using System.Collections.Generic;
using UnityEngine;

// Feeds the HUD route map from the built route (GDD 6.2.3): grey streets (main road and alleys), the route ahead in blue
// through the alley when the scooter is in the alley's lane (or committed to it), the customer's pin, a zoom-out to
// show both branches before each commit line, and a flash when the choice locks.
// Runs before the map view each frame; the blue line covers the next 700 m and is rebuilt only when it changes.
[DefaultExecutionOrder(-10)]
public class RouteMapFeed : MonoBehaviour
{
    const float MainStep = 5f, AlleyStep = 3f, FocusBefore = 70f, LineAhead = 700f, Rebuild = 1f;

    [SerializeField] RouteBuilder route;
    [SerializeField] Hud hud;
    [SerializeField] Transform player;

    readonly List<Vector3> line = new List<Vector3>();
    readonly List<Vector3> focus = new List<Vector3>();
    readonly List<bool> chosen = new List<bool>();  // per shortcut passed: true if the alley was taken
    IRouteFollower follower;
    RouteMapView map;
    float builtAt = float.MinValue;
    int builtLane = int.MinValue, builtChosen = -1;
    bool builtWants;

    void OnEnable() => EventBus.Subscribe<TurnCommitted>(OnCommitted);
    void OnDisable() => EventBus.Unsubscribe<TurnCommitted>(OnCommitted);

    void OnCommitted(TurnCommitted e)
    {
        chosen.Add(e.Alley);
        if (map != null)
            map.Flash();
    }

    void Start()
    {
        map = hud != null ? hud.map : null;
        if (map == null || route == null || route.Path == null || player == null)
        {
            enabled = false;
            return;
        }
        follower = player.GetComponent<IRouteFollower>();
        var edges = new List<RouteMapView.Edge>();
        edges.Add(Edge(route.Path, 0f, route.Path.Length, MainStep));
        foreach (RouteBuilder.Shortcut shortcut in route.Shortcuts)
            edges.Add(Edge(shortcut.Path, 0f, shortcut.Path.Length, AlleyStep));
        map.SetEdges(edges);
        map.SetDestination(route.DeliveryPoint);
    }

    void LateUpdate()
    {
        map.SetPlayer(player.position, player.eulerAngles.y);
        float s = follower != null ? follower.RouteDistance : 0f;
        int lane = follower != null ? follower.Lane : 0;
        bool wants = follower != null && follower.WantsAlley;
        if (Mathf.Abs(s - builtAt) < Rebuild && lane == builtLane && wants == builtWants && chosen.Count == builtChosen)
            return;
        builtAt = s;
        builtLane = lane;
        builtWants = wants;
        builtChosen = chosen.Count;
        BuildLine(s);
        map.SetRoute(line);
        map.SetFocus(focus);
    }

    // The blue route ahead of the scooter, taking each alley that is chosen (or that the current lane would take).
    void BuildLine(float s)
    {
        line.Clear();
        focus.Clear();
        float stop = Mathf.Min(route.Path.Length, s + LineAhead);
        var shortcuts = route.Shortcuts;
        for (int i = 0; i < shortcuts.Count; i++)
        {
            RouteBuilder.Shortcut sc = shortcuts[i];
            if (sc.RejoinDistance <= s)
                continue;
            if (sc.TurnDistance > stop)
                break;
            bool takeAlley = i < chosen.Count ? chosen[i] : WouldTurnIn(sc);
            if (i >= chosen.Count && s > sc.CommitDistance - FocusBefore)
                Frame(sc);
            if (!takeAlley)
                continue;
            Add(route.Path, s, sc.TurnDistance, MainStep);
            Add(sc.Path, sc.PathDistance(s), sc.Path.Length, AlleyStep);
            s = sc.RejoinDistance;
        }
        Add(route.Path, s, Mathf.Max(s, stop), MainStep);
    }

    // True if the player has asked for the alley and is in the lane beside it; the same test as the commit line.
    bool WouldTurnIn(RouteBuilder.Shortcut sc) => follower != null && follower.WantsAlley && follower.Lane == sc.Side;

    // Zoom out to show the scooter, the alley and the main road up to where they meet again.
    void Frame(RouteBuilder.Shortcut sc)
    {
        if (focus.Count > 0)
            return;
        focus.Add(player.position);
        focus.Add(sc.Path.Sample(sc.Path.Length * 0.5f, out _));
        focus.Add(route.Path.Sample(sc.RejoinDistance, out _));
        focus.Add(route.Path.Sample((sc.TurnDistance + sc.RejoinDistance) * 0.5f, out _));
    }

    void Add(RoutePath path, float from, float to, float step)
    {
        if (to <= from)
            return;
        for (float a = from; a < to; a += step)
            line.Add(path.Sample(a, out _));
        line.Add(path.Sample(to, out _));
    }

    static RouteMapView.Edge Edge(RoutePath path, float from, float to, float step)
    {
        var edge = new RouteMapView.Edge();
        for (float a = from; a < to; a += step)
            edge.points.Add(path.Sample(a, out _));
        edge.points.Add(path.Sample(to, out _));
        return edge;
    }
}
