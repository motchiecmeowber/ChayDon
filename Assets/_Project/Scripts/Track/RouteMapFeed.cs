using System.Collections.Generic;
using UnityEngine;

// Feeds the HUD route map from the built route (GDD 6.2.3): grey streets (main road and alleys), the route ahead in blue
// through the alley when the scooter is in the alley's lane (or committed to it), the customer's pin, a zoom-out to
// show both branches before each commit line, a flash when the choice locks, and busy (orange) or jammed (red) stretches.
// Runs before the map view each frame; the blue line covers the next 700 m and is rebuilt only when it changes.
[DefaultExecutionOrder(-10)]
public class RouteMapFeed : MonoBehaviour
{
    const float MainStep = 5f, AlleyStep = 3f, FocusBefore = 70f, LineAhead = 700f, Rebuild = 1f;
    const float TrafficEvery = 0.5f, SlowSpeed = 2.5f, JamSpeed = 0.5f, ClusterGap = 15f;
    const int MinCluster = 3;  // three or more slow vehicles close together make a busy (or jammed) stretch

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
    List<RouteMapView.Edge> mapEdges;
    int streetCount;
    float trafficIn;
    readonly List<(float s, bool stopped)> distances = new List<(float s, bool stopped)>();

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
        foreach (RouteBuilder.SideStreet street in route.SideStreets)  // a short stub, tinted by its traffic
        {
            var stub = new RouteMapView.Edge { flow = street.Merge ? 1 : -1 };
            stub.points.Add(street.Mouth);
            stub.points.Add(street.Mouth + street.Outward * 40f);
            edges.Add(stub);
        }
        map.SetEdges(edges);
        mapEdges = edges;
        streetCount = edges.Count;
        map.SetDestination(route.DeliveryPoint);
    }

    void LateUpdate()
    {
        trafficIn -= Time.deltaTime;
        if (trafficIn <= 0f)
        {
            trafficIn = TrafficEvery;
            ShowTraffic();
        }
        // On the main road the map follows the road's centre line and the puck moves across it by lane (Google Maps
        // keeps the road still and the dot moves); in an alley it follows the scooter itself
        if (follower != null && follower.OnMainRoad)
            map.SetPlayer(route.Path.Sample(follower.RouteDistance, out Quaternion _), player.eulerAngles.y, follower.LateralOffset);
        else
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
        float stop = Mathf.Min(route.DeliveryDistance, s + LineAhead);  // the blue line ends at the customer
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

    // Main-road stretches where vehicles stand (red) or crawl (orange), as overlays after the streets (GDD 6.2.3).
    void ShowTraffic()
    {
        mapEdges.RemoveRange(streetCount, mapEdges.Count - streetCount);
        distances.Clear();
        foreach (CarFollower car in CarFollower.All)
            if (!car.Parked && car.Speed < SlowSpeed)
                distances.Add((car.RouteDistance, car.Speed < JamSpeed));
        distances.Sort((a, b) => a.s.CompareTo(b.s));
        int i = 0;
        while (i < distances.Count)
        {
            int j = i, stopped = 0;
            while (j + 1 < distances.Count && distances[j + 1].s - distances[j].s < ClusterGap)
                j++;
            for (int k = i; k <= j; k++)
                if (distances[k].stopped)
                    stopped++;
            int count = j - i + 1;
            if (count >= MinCluster)
            {
                RouteMapView.Edge edge = Edge(route.Path, Mathf.Max(0f, distances[i].s - 6f),
                                              Mathf.Min(route.Path.Length, distances[j].s + 6f), MainStep);
                edge.traffic = stopped * 2 >= count ? 2 : 1;
                mapEdges.Add(edge);
            }
            i = j + 1;
        }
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
