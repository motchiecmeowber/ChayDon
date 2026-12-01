using System.Collections.Generic;
using UnityEngine;

// Builds one order's route (GDD 4.1.2): straights and 30°/90° bends chained at their DiemNoi points, ending in a
// dead-end branch with the customer's house and flag. Houses line the straights; bends get corner buildings
// curved to fit them (row houses as a fallback); pieces far from the player are hidden.
public class RouteBuilder : MonoBehaviour
{
    const float FacadeX = 6.5f, PropDepth = 1.4f, SidewalkY = 0.25f, StraightLength = 100f, BranchLength = 30f;

    [Header("Road pieces")]
    [SerializeField] GameObject straight;
    [Tooltip("30° bends: left, right.")]
    [SerializeField] GameObject[] gentleBends;
    [Tooltip("90° bends: left, right.")]
    [SerializeField] GameObject[] sharpBends;
    [SerializeField] GameObject branchEnd;
    [Header("Street")]
    [SerializeField] GameObject[] houses;
    [SerializeField] GameObject[] tallProps;
    [SerializeField] GameObject[] shortProps;
    [Tooltip("Curved corner buildings, named NhaGoc_<style>_<n>_<bend>_<Ngoai|Trong> after the bend they fit.")]
    [SerializeField] GameObject[] cornerHouses;
    [SerializeField] GameObject customerHouse;
    [SerializeField] GameObject flag;
    [SerializeField] ObstacleSpawner obstacles;
    [Header("Layout")]
    [Tooltip("Main-road length in metres (GDD 3.2: 2000 coffee, 3000 flowers, 4000 pottery).")]
    [SerializeField] float length = 2000f;
    [SerializeField, Range(0f, 1f)] float bendShare = 0.3f;
    [Tooltip("Share of bends that are 90°.")]
    [SerializeField, Range(0f, 1f)] float sharpShare = 0.3f;
    [Tooltip("Largest heading away from the start direction, so the route never runs back into itself.")]
    [SerializeField] float maxHeading = 90f;
    [SerializeField] int seed = 3;
    [Header("Visibility")]
    [SerializeField] Transform player;
    [SerializeField] float showAhead = 320f;
    [SerializeField] float showBehind = 60f;

    struct Built
    {
        public GameObject root;
        public float start, end;
    }

    readonly List<Built> built = new List<Built>();
    System.Random random;
    IRouteFollower follower;
    Vector3 position;
    float yaw;

    public RoutePath Path { get; private set; }

    // Route distance of the delivery stop box and its lane (right lane).
    public float DeliveryDistance { get; private set; }
    public int DeliveryLane => 1;

    void Awake() => Build();

    void Start()
    {
        if (player != null)
            follower = player.GetComponent<IRouteFollower>();
    }

    void Update()
    {
        if (follower == null)
            return;
        float s = follower.RouteDistance;
        foreach (Built b in built)
            b.root.SetActive(b.end > s - showBehind && b.start < s + showAhead);
    }

    void Build()
    {
        random = new System.Random(seed);
        Path = new RoutePath();
        position = transform.position;
        yaw = 0f;
        PlaceStraight(true);
        PlaceStraight(true);
        while (Path.Length < length - StraightLength)
        {
            if (random.NextDouble() < bendShare)
                PlaceBend();
            else
                PlaceStraight(true);
        }
        PlaceStraight(false);  // calm last 100 m (GDD 4.2.1)
        PlaceBranchEnd();
    }

    void PlaceStraight(bool withObstacles)
    {
        float start = Path.Length;
        GameObject root = PlacePiece(straight);
        PlaceRow(root.transform, 1f);
        PlaceRow(root.transform, -1f);
        if (withObstacles && obstacles != null)
        {
            Transform container = new GameObject("Obstacles").transform;
            container.SetParent(root.transform, false);
            obstacles.Populate(container, start, StraightLength);
        }
    }

    // A 30° or 90° bend; the side is random unless it would turn the route too far from the start direction.
    void PlaceBend()
    {
        GameObject[] set = random.NextDouble() < sharpShare ? sharpBends : gentleBends;
        int side = random.Next(2);
        float turn = TurnOf(set[side]);
        if (Mathf.Abs(yaw + turn) > maxHeading)
            side = 1 - side;
        float start = Path.Length;
        GameObject root = PlacePiece(set[side]);
        float end = Path.Length;
        Path.Sample((start + end) * 0.5f, out _, out float curvature);
        float radius = 1f / Mathf.Abs(curvature);
        float outer = curvature > 0f ? -1f : 1f;  // turning right: the outside is on the left
        string bend = set[side].name.Replace("DuongLon_", "");
        if (!PlaceCorner(root.transform, bend, "Ngoai"))
            PlaceAlongBend(root.transform, start, end, outer);
        if (!PlaceCorner(root.transform, bend, "Trong") && radius >= 40f)
            PlaceAlongBend(root.transform, start, end, -outer);
    }

    // Puts a random corner building made for this bend and side; it shares the bend's origin.
    bool PlaceCorner(Transform bendRoot, string bend, string side)
    {
        var fits = new List<GameObject>();
        foreach (GameObject corner in cornerHouses)
            if (corner != null && corner.name.EndsWith($"_{bend}_{side}"))
                fits.Add(corner);
        if (fits.Count == 0)
            return false;
        Instantiate(fits[random.Next(fits.Count)], bendRoot).transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        return true;
    }

    // The dead-end branch: stop box, customer's house and flag at its attach points.
    void PlaceBranchEnd()
    {
        float start = Path.Length;
        GameObject root = Instantiate(branchEnd, position, Quaternion.Euler(0f, yaw, 0f), transform);
        Vector3 end = position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * BranchLength;
        Path.Add(position, yaw, end, yaw);
        built.Add(new Built { root = root, start = start, end = Path.Length });

        var points = root.GetComponent<AttachPoints>();
        Transform stop = points != null ? points.Get("DiemGiao") : null;
        DeliveryDistance = stop != null ? start + Vector3.Dot(stop.position - position, root.transform.forward) : Path.Length - 10f;
        Spawn(customerHouse, points != null ? points.Get("DiemNhaKhach") : null, root.transform);
        Spawn(flag, points != null ? points.Get("DiemCoDich") : null, root.transform);
    }

    // Places a road piece at the current pose and advances the pose to its DiemNoi point.
    GameObject PlacePiece(GameObject prefab)
    {
        float start = Path.Length;
        GameObject root = Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f), transform);
        Transform next = root.GetComponent<AttachPoints>().Get("DiemNoi");
        float nextYaw = next.eulerAngles.y;
        Path.Add(position, yaw, next.position, nextYaw);
        position = next.position;
        yaw = Mathf.DeltaAngle(0f, nextYaw);
        built.Add(new Built { root = root, start = start, end = Path.Length });
        return root;
    }

    // Heading change of a bend prefab, from its DiemNoi point relative to the prefab root.
    static float TurnOf(GameObject prefab)
    {
        Transform next = prefab.GetComponent<AttachPoints>().Get("DiemNoi");
        Quaternion relative = Quaternion.Inverse(prefab.transform.rotation) * next.rotation;
        return Mathf.DeltaAngle(0f, relative.eulerAngles.y);
    }

    // Houses along one side of a straight (1 right, -1 left); tall props only where nothing overhangs the sidewalk.
    void PlaceRow(Transform parent, float side)
    {
        Quaternion houseRotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
        Quaternion propRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);  // canopies lean over the road
        float z = 0f;
        for (int tries = 0; tries < 40 && StraightLength - z >= 4f; tries++)
        {
            GameObject house = houses[random.Next(houses.Length)];
            float width = WidthOf(house, out StreetFrontage frontage);
            if (z + width > StraightLength)
                continue;
            float middle = z + width / 2f;
            SpawnLocal(house, parent, new Vector3(side * FacadeX, SidewalkY, middle), houseRotation);
            Vector3 propPosition = new Vector3(side * (FacadeX - PropDepth), SidewalkY, middle);
            if (frontage == null || frontage.AllowsTallProps)
                SpawnLocal(tallProps[random.Next(tallProps.Length)], parent, propPosition, propRotation);
            else if (random.Next(2) == 0)
                SpawnLocal(shortProps[random.Next(shortProps.Length)], parent, propPosition, propRotation);
            z += width;
        }
    }

    // Houses along one side of a bend, following the curve; widths are measured on the facade line.
    void PlaceAlongBend(Transform parent, float start, float end, float side)
    {
        Path.Sample((start + end) * 0.5f, out _, out float curvature);
        float facadeRadius = 1f / Mathf.Abs(curvature) + (curvature > 0f ? -side : side) * FacadeX;
        float scale = 1f / (Mathf.Abs(curvature) * facadeRadius);  // centre-line metres per facade metre
        float s = start;
        for (int tries = 0; tries < 40 && s < end - 2f; tries++)
        {
            GameObject house = houses[random.Next(houses.Length)];
            float width = WidthOf(house, out _) * scale;
            if (s + width > end)
                break;
            Vector3 c = Path.Sample(s + width / 2f, out Quaternion heading);
            Vector3 at = c + heading * new Vector3(side * FacadeX, SidewalkY, 0f);
            Instantiate(house, at, heading * Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f), parent);
            s += width;
        }
    }

    static float WidthOf(GameObject house, out StreetFrontage frontage)
    {
        frontage = house.GetComponent<StreetFrontage>();
        return frontage != null && frontage.width > 0f ? Mathf.Round(frontage.width * 2f) / 2f : 4f;
    }

    static void SpawnLocal(GameObject prefab, Transform parent, Vector3 localPosition, Quaternion localRotation)
    {
        if (prefab != null)
            Instantiate(prefab, parent).transform.SetLocalPositionAndRotation(localPosition, localRotation);
    }

    static void Spawn(GameObject prefab, Transform point, Transform parent)
    {
        if (prefab != null && point != null)
            Instantiate(prefab, point.position, point.rotation, parent);
    }
}
