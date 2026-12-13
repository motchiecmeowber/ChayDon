using System.Collections.Generic;
using UnityEngine;

// Builds one order's route (GDD 4.1.2): straights and 30°/90° bends chained at their DiemNoi points, ending in a
// delivery straight with the customer's house, the customer waving and a glowing parking spot, then a dead end
// 100 or 200 m on. Houses line the straights; bends get corner buildings
// curved to fit them (row houses as a fallback); pieces far from the player are hidden.
// Junctions: T and cross junctions on the way, each side street merging into the road (more traffic after it) or
// splitting off it (less traffic); a warning sign stands 40 m before. The player always drives straight through.
// Shortcuts (GDD 4.1): the main road turns 90° around a block while an alley cuts across it diagonally.
// A yellow commit line lies 25 m before the alley mouth; the lane at that line decides alley or main road.
public class RouteBuilder : MonoBehaviour
{
    const float FacadeX = 6.5f, PropDepth = 1.4f, SidewalkY = 0.25f, StraightLength = 100f;
    const float DeliveryZ = 55f;  // the customer's door along the delivery straight
    const float LaneWidth = 3f;
    // Turn into an alley at full speed: from the side lane an arc of R 6.5 m to 76°, then R 6 m back to 45° where the
    // alley's first bend ends (about 1.1 s at 40 km/h). Points relative to the mouth (x toward the alley, y along the
    // road); the exit turn is the same, mirrored.
    const float TurnPeak = 76.113f;
    static readonly Vector2 TurnStart = new Vector2(-3.5f, -6.1347f);
    static readonly Vector2 TurnMid = new Vector2(1.44f, 0.1754f);
    static readonly Vector2 TurnEnd = new Vector2(4.2426f, 1.7574f);
    const float CommitDistance = 25f, LeadIn = 15f, Tail = 8f;     // GDD d_chot; lane run before and after the turns
    const float AlleyHalf = 1.75f, AlleyPiece = 50f, AlleyHouseMargin = 0.5f;
    const float GateScale = 0.8f;        // the gate model is 5.6 m wide; scaled so its posts stand at the alley's edges
    const float GapChance = 0.35f;       // share of alley houses followed by a narrow gap (0.4–1.4 m)
    const float FillerSpacing = 3f;
    const float EateryInset = 1.0f, EateryHalf = 1.2f;  // table this far out from the facade; stretch walkers avoid
    const float ShopFrontDepth = 1.5f;  // how far an alley shop's wares reach out from its facade
    const float ShopFrontClear = 6f;    // no other alley obstacle this close to a shop front (0.5 s at full speed)
    const float ShopFrontEdge = 1f;     // walkers on the shop's side keep this far off its wares
    const float ShopFrontGap = 6f;      // no shop front across the alley within this of another (0.5 s at full speed)
    const float AlleyShopShare = 0.3f;  // share of alley house spots meant for a shop or eatery
    const float GardenDepth = 8f;  // a front garden's depth; the building stands behind it
    const float ParkLength = 40f, ParkTile = 20f;  // a park: two 20 m lawn tiles along the road
    const int MaxMisfits = 3;            // shortcut tries that may fail before the route goes on without more
    const float WalkerClearDepth = 0.4f; // a shop reaching further onto the sidewalk than this is in the walkers' way
    const float MinWalk = 4f;            // shortest free stretch a walker paces      // sidewalk props where a main-road house cannot fit beside an alley

    // One alley shortcut: route distances on the main road and the alley's own path (main lane to main lane).
    public class Shortcut
    {
        public int Side;               // 1 alley on the right, -1 on the left
        public float CommitDistance;   // yellow line
        public float TurnDistance;     // where the path leaves the main road
        public float RejoinDistance;   // where it joins the main road again
        public RoutePath Path;         // lane run, turn in, alley, turn out, lane run
        public float LaneRunIn;        // metres of Path still in the main road's lane at the start
        public float LaneRunOut;       // and at the end
        public float MouthIn;          // Path distance of the entry mouth: the alley surface starts here
        public float MouthOut;         // and ends here

        // Main-road distance a point on Path stands for: within 2 m up to the entry mouth and from the exit mouth
        // (the scooter is still beside the main road there; the turn arcs are a little longer), spread evenly in between.
        public float MainDistance(float a)
        {
            float tail = Path.Length - MouthOut;
            if (a <= MouthIn)
                return TurnDistance + a;
            if (a >= MouthOut)
                return RejoinDistance - (Path.Length - a);
            return Mathf.Lerp(TurnDistance + MouthIn, RejoinDistance - tail, (a - MouthIn) / (MouthOut - MouthIn));
        }

        // The inverse of MainDistance.
        public float PathDistance(float s)
        {
            float tail = Path.Length - MouthOut;
            if (s <= TurnDistance + MouthIn)
                return Mathf.Max(0f, s - TurnDistance);
            if (s >= RejoinDistance - tail)
                return Mathf.Min(Path.Length, Path.Length - (RejoinDistance - s));
            float t = Mathf.InverseLerp(TurnDistance + MouthIn, RejoinDistance - tail, s);
            return Mathf.Lerp(MouthIn, MouthOut, t);
        }
    }

    [Header("Road pieces")]
    [SerializeField] GameObject straight;
    [Tooltip("30° bends: left, right.")]
    [SerializeField] GameObject[] gentleBends;
    [Tooltip("90° bends: left, right.")]
    [SerializeField] GameObject[] sharpBends;
    [Tooltip("Share of routes whose road ends 100 m past the customer; the rest end 200 m past it.")]
    [SerializeField, Range(0f, 1f)] float deadEndShare = 0.5f;
    [Tooltip("Customer waiting at the door, waving (model with Vay_ arm frames).")]
    [SerializeField] GameObject waitingCustomer;
    [Tooltip("Glowing outline of the parking spot in front of the customer's house.")]
    [SerializeField] Material beaconMaterial;
    [Tooltip("Ground under the whole route, so no sky shows through gaps between houses.")]
    [SerializeField] Material groundMaterial;
    [Tooltip("Straights with an alley mouth half way: mouth on the left, on the right.")]
    [SerializeField] GameObject[] alleyMouths;
    [Header("Alley")]
    [SerializeField] GameObject alleyStraight;
    [Tooltip("45° alley bends: left, right.")]
    [SerializeField] GameObject[] alleyBends;
    [SerializeField] GameObject alleyGate;
    [SerializeField] GameObject[] alleyHouses;
    [Tooltip("Small alley decor (shrine, parked scooters, plants) where no alley house fits, mostly near the mouths.")]
    [SerializeField] GameObject[] alleyFillers;
    [Tooltip("At each alley mouth: a convex traffic mirror on the corner.")]
    [SerializeField] GameObject mouthMirror;
    [Tooltip("Parked scooters on the sidewalk beside alley mouths.")]
    [SerializeField] GameObject[] parkedScooters;
    [SerializeField] Material commitLine;
    [Header("Street")]
    [SerializeField] GameObject[] houses;
    [SerializeField] GameObject[] tallProps;
    [SerializeField] GameObject[] shortProps;
    [Tooltip("Curved corner buildings, named NhaGoc_<style>_<n>_<bend>_<Ngoai|Trong> after the bend they fit.")]
    [SerializeField] GameObject[] cornerHouses;
    [SerializeField] GameObject customerHouse;
    [SerializeField] ObstacleSpawner obstacles;
    [Tooltip("Bus shelter on the right sidewalk, about every busStopSpacing metres.")]
    [SerializeField] GameObject busStop;
    [SerializeField] float busStopSpacing = 350f;
    [Header("Landmarks and parks (one side of some straights)")]
    [SerializeField, Range(0f, 1f)] float landmarkShare = 0.22f;
    [Tooltip("Odds of each kind when a straight gets one: big building, villa, tower, park.")]
    [SerializeField] int largeOdds = 2, smallOdds = 1, towerOdds = 1, parkOdds = 2;
    [Tooltip("A fence along the sidewalk in front of each villa's garden (an area's layout may turn it on).")]
    [SerializeField] bool fencedVillas;
    [Tooltip("Big buildings set 8 m back behind a 32 m front garden (museum, hospital, school...).")]
    [SerializeField] GameObject[] landmarksLarge;
    [Tooltip("Villas and garden houses behind a 20 m front garden.")]
    [SerializeField] GameObject[] landmarksSmall;
    [Tooltip("Buildings standing right on the facade line, no garden (glass tower).")]
    [SerializeField] GameObject[] landmarksTower;
    [SerializeField] GameObject garden20;
    [SerializeField] GameObject garden32;
    [Tooltip("Park pieces: 20 x 20 m lawn tile, fountain, bench, lamp, flower bed, tree, 4 m fence.")]
    [SerializeField] GameObject parkLawn;
    [SerializeField] GameObject parkFountain;
    [SerializeField] GameObject parkBench;
    [SerializeField] GameObject parkLamp;
    [SerializeField] GameObject parkFlowers;
    [SerializeField] GameObject parkTree;
    [SerializeField] GameObject parkFence;
    [Header("Sidewalk eateries (Asian Street Food pack, optional)")]
    [Tooltip("Low plastic stools; with tables, some houses get a little eatery on the sidewalk in front.")]
    [SerializeField] GameObject[] eateryStools;
    [SerializeField] GameObject[] eateryTables;
    [Tooltip("Bowls, chopsticks, sauces, herbs... set out on the table.")]
    [SerializeField] GameObject[] eateryTableTops;
    [SerializeField, Range(0f, 1f)] float eateryShare = 0.18f;
    [Tooltip("People walking on the main road's sidewalks (decoration).")]
    [SerializeField] GameObject[] pedestrians;
    [SerializeField] int walkersPerSide = 6;
    [Tooltip("Junction pieces: side street on the left, on the right, on both sides (40 m, side streets 12 m stubs).")]
    [SerializeField] GameObject[] junctionPieces = new GameObject[3];
    [Tooltip("Warning signs before a junction: side street merging in, splitting off, both (a cross junction).")]
    [SerializeField] GameObject[] junctionSigns = new GameObject[3];
    [Header("Layout")]
    [Tooltip("Main-road length in metres (GDD 3.2: 2000 coffee, 3000 flowers, 4000 pottery).")]
    [SerializeField] float length = 2000f;
    [SerializeField, Range(0f, 1f)] float bendShare = 0.3f;
    [Tooltip("Share of bends that are 90°.")]
    [SerializeField, Range(0f, 1f)] float sharpShare = 0.3f;
    [Tooltip("Largest heading away from the start direction, so the route never runs back into itself.")]
    [SerializeField] float maxHeading = 90f;
    [Tooltip("Alley shortcuts per route (GDD: 2–3 on Level 1).")]
    [SerializeField] int shortcuts = 2;
    [Tooltip("100 m straights on each leg of the block an alley cuts across.")]
    [SerializeField, Range(1, 3)] int shortcutLegs = 1;
    [SerializeField] int seed = 3;
    [Header("Visibility")]
    [SerializeField] Transform player;
    [SerializeField] float showAhead = 320f;
    [SerializeField] float showBehind = 60f;
    const float ShopZ = 20f;  // the pickup shop's middle along the first straight (the scooter starts at 8 m)
    GameObject shop;
    bool showAll;

    struct Built
    {
        public GameObject root;
        public float start, end;
    }

    // A house's ground rectangle: centre, its own right and forward axes, half sizes (shrunk so touching walls pass).
    struct Footprint
    {
        public Vector2 center, axisX, axisZ;
        public float halfX, halfZ;
    }

    readonly List<Built> built = new List<Built>();
    readonly List<Shortcut> shortcutList = new List<Shortcut>();
    readonly List<SideStreet> sideStreets = new List<SideStreet>();
    int junctionCount = 1;
    float junctionMergeShare = 0.5f;
    const float JunctionLength = 40f, JunctionMouth = 6.5f, SignBefore = 40f;  // the side street's half width with sidewalks
    readonly List<float> busStops = new List<float>();
    readonly List<bool> busStopWaiting = new List<bool>();
    const float BusStopBusyShare = 0.7f;
    readonly Dictionary<GameObject, Bounds> localBoxes = new Dictionary<GameObject, Bounds>();
    readonly List<Footprint> blockers = new List<Footprint>();  // main-road houses and roads of the current shortcut block
    readonly List<Footprint> alleyRoad = new List<Footprint>(); // the current alley's road surface, mouth to mouth
    readonly List<Footprint> alleyPoles = new List<Footprint>(); // electric poles of the current alley, against the walls
    readonly List<Footprint> mouthProps = new List<Footprint>();
    readonly List<Footprint> rowProps = new List<Footprint>();  // sidewalk props of the current shortcut block
    // Stretches (local z from, to) of each sidewalk of the current straight where something stands in the walkers' way:
    // shop displays reaching out (tables, mannequins, book racks) and sidewalk props. [0] left, [1] right.
    readonly List<Vector2>[] sidewalkBlocks = { new List<Vector2>(), new List<Vector2>() }; // mirrors and parked scooters at the current alley's mouths
    bool recordHouses;
    Transform alleyRoot;  // alley being built: its diagonal, where alley houses go
    Transform alleyObstacles;  // that alley's obstacles (people, carts, potholes...), placed before its houses
    readonly List<Vector2> shopFronts = new List<Vector2>();  // that alley's shop fronts, z from .. to (both sides)
    Vector3 alleyStart;
    Quaternion alleyHeading;
    float alleyLength;
    System.Random random;
    IRouteFollower follower;
    Vector3 position;
    float yaw;
    bool lastSharp;  // the last piece was a 90° bend

    public RoutePath Path { get; private set; }

    // Route distance of the customer's door and the lane the player pulls over into (-1 left, 1 right: the house's side).
    public float DeliveryDistance { get; private set; }
    public int DeliveryLane { get; private set; } = 1;

    // The waving customer at the door (null if none), for the delivery camera.
    public Transform CustomerSpot { get; private set; }

    // World position of the stop, for the route map pin.
    public Vector3 DeliveryPoint { get; private set; }

    // Alley shortcuts in route order.
    public IReadOnlyList<Shortcut> Shortcuts => shortcutList;

    // Route distances of the bus stops (right side), in order; buses stop there.
    public IReadOnlyList<float> BusStops => busStops;

    // For each bus stop: whether people wait there (buses pass empty stops).
    public IReadOnlyList<bool> BusStopWaiting => busStopWaiting;

    // One side street of a junction: where it meets the road (route distance of the junction's middle), which side
    // (-1 left, 1 right), whether its traffic merges in or traffic splits off into it, and its line out from the road.
    public class SideStreet
    {
        public float Distance;
        public int Side;
        public bool Merge;
        public Vector3 Mouth;     // on the side street's centre line, at the main road's edge
        public Vector3 Outward;   // along the side street, away from the main road
        public float Length;      // how far the side street runs from the mouth
    }

    // Side streets in route order.
    public IReadOnlyList<SideStreet> SideStreets => sideStreets;

    // Junctions of this run (by its time slot), call before Awake: how many, and the share of side streets merging in.
    public void SetJunctions(int count, float mergeShare)
    {
        junctionCount = count;
        junctionMergeShare = mergeShare;
    }

    int leadStraights = 2;  // straights before the first shortcut or junction

    // The first order: a long opening straight for the tutorial's set pieces (barrier, pothole, slow vehicle), with no
    // random obstacles on it; call before Awake.
    public void SetTutorial()
    {
        leadStraights = 6;
        if (obstacles != null)
            obstacles.SetClearStart(leadStraights * StraightLength + 50f);
    }

    public ObstacleSpawner Obstacles => obstacles;

    void Awake()
    {
        Build();
        AreaPalette.Apply(gameObject);  // the area's colours (the run driver set them earlier)
    }

    // Main-road length of this run's order (GDD L by cargo); call before Awake (the run driver runs earlier).
    public void SetLength(float metres) => length = metres;

    // Shop of this run's cargo, on the right just ahead of the start; call before Awake.
    public void SetShop(GameObject prefab) => shop = prefab;

    // The run area's main-road look; what it leaves empty stays as set in the scene. Call before Awake.
    public void SetLayout(AreaLayout layout)
    {
        if (layout == null)
            return;
        houses = Pick(layout.houses, houses);
        tallProps = Pick(layout.tallProps, tallProps);
        landmarksLarge = Pick(layout.landmarksLarge, landmarksLarge);
        landmarksSmall = Pick(layout.landmarksSmall, landmarksSmall);
        landmarkShare = layout.landmarkShare;
        largeOdds = layout.large;
        smallOdds = layout.small;
        towerOdds = layout.tower;
        parkOdds = layout.park;
        fencedVillas = layout.fencedVillas;
        eateryShare = layout.eateryShare;
    }

    static GameObject[] Pick(GameObject[] wanted, GameObject[] fallback) =>
        wanted != null && wanted.Length > 0 ? wanted : fallback;

    // The shop placed at the start (null if none), for the pickup scene.
    public Transform ShopPoint { get; private set; }

    // Material of the glowing markers (parking spot), reused by the route overview.
    public Material MarkerMaterial => Glow.Of(beaconMaterial);

    // Shows every piece of the route (overview from above) or only those near the player.
    public void ShowAll(bool on)
    {
        showAll = on;
        if (on)
            foreach (Built b in built)
                b.root.SetActive(true);
    }

    void Start()
    {
        if (player != null)
            follower = player.GetComponent<IRouteFollower>();
    }

    void Update()
    {
        if (follower == null || showAll)
            return;
        float s = follower.RouteDistance;
        foreach (Built b in built)
        {
            bool show = b.end > s - showBehind && b.start < s + showAhead;
            if (b.root.activeSelf != show)
                b.root.SetActive(show);
        }
    }

    void Build()
    {
        random = new System.Random(seed);
        Path = new RoutePath();
        position = transform.position;
        yaw = 0f;
        for (int i = 0; i < leadStraights; i++)
            PlaceStraight(true);
        float module = 3f * StraightLength + 2f * shortcutLegs * StraightLength + 24f;
        // Every route gets at least one shortcut (the alley choice is the core decision): short routes get as many
        // as fit, and a route too short for one is lengthened to hold it.
        length = Mathf.Max(length, 2f * StraightLength + module + 2f * StraightLength);
        int wanted = Mathf.Clamp(Mathf.FloorToInt((length - 3f * StraightLength) / (module + 50f)), 1, Mathf.Max(1, shortcuts));
        float spacing = (length - wanted * module) / (wanted + 1);
        int placed = 0, misfits = 0, junctions = 0;
        float junctionSpacing = (length - 3f * StraightLength) / (junctionCount + 1);
        while (Path.Length < length - StraightLength)
        {
            bool due = placed < wanted && Path.Length >= spacing * (placed + 1) + module * placed;
            bool fits = Path.Length + module < length - StraightLength || placed == 0;  // the first one always tries
            bool junctionDue = junctions < junctionCount && HasJunctions && !lastSharp &&
                               Path.Length >= 2f * StraightLength + junctionSpacing * junctions;
            if (junctionDue && !due)
            {
                PlaceJunction();
                junctions++;
            }
            else if (due && fits && misfits < MaxMisfits && HasAlleyMouths)
            {
                if (PlaceShortcut())
                    placed++;
                else
                    misfits++;  // a misfit (its block of road stays, without the alley): try again further on
            }
            else if (random.NextDouble() < bendShare)
            {
                PlaceBend();
            }
            else
            {
                PlaceStraight(true);
            }
        }
        if (placed < wanted)
            Debug.LogWarning($"[RouteBuilder] Only {placed} of {wanted} shortcuts fit in {length:0} m.");
        PlaceStraight(false);  // calm last 100 m (GDD 4.2.1)
        PlaceDeliveryStretch();
        PlaceGround();
    }

    bool HasJunctions => junctionPieces != null && junctionPieces.Length == 3 && junctionPieces[0] != null &&
                         junctionPieces[1] != null && junctionPieces[2] != null;

    // A T junction (side street left or right) or, one time in three, a cross junction. Each side street gets a 100 m
    // street with houses and a row of houses across its far end; the main road's houses leave its mouth open. The sign
    // stands on the right sidewalk 40 m before.
    void PlaceJunction()
    {
        int kind = random.NextDouble() < 0.33 ? 2 : random.Next(2);
        float start = Path.Length;
        GameObject root = PlacePiece(junctionPieces[kind]);
        lastSharp = false;
        var points = root.GetComponent<AttachPoints>();
        Transform middle = points.Get("DiemGiaoLo");
        bool anyMerge = false, anySplit = false;
        var open = new[] { false, false };  // [0] left side has a side street, [1] right
        foreach (string name in new[] { "DiemNhanhTrai", "DiemNhanhPhai" })
        {
            Transform end = points.Get(name);
            if (end == null)
                continue;
            int side = Vector3.Dot(end.position - middle.position, root.transform.right) > 0f ? 1 : -1;
            bool merge = random.NextDouble() < junctionMergeShare;
            anyMerge |= merge;
            anySplit |= !merge;
            open[side > 0 ? 1 : 0] = true;
            GameObject street = Instantiate(straight, end.position, end.rotation, root.transform);
            var houseLine = new GameObject("Houses").transform;  // houses start a little out, clear of the corner
            houseLine.SetParent(street.transform, false);
            houseLine.localPosition = new Vector3(0f, 0f, 6f);
            PlaceRow(houseLine, 1f);
            PlaceRow(houseLine, -1f);
            PlaceCrossWall(street.transform, StraightLength);
            Vector3 outward = end.forward;
            sideStreets.Add(new SideStreet
            {
                Distance = start + JunctionLength * 0.5f,
                Side = side,
                Merge = merge,
                Mouth = middle.position + outward * (FacadeX - 2f),
                Outward = outward,
                Length = Vector3.Distance(middle.position, end.position) + StraightLength,
            });
        }
        for (int k = 0; k < 2; k++)  // the main road's houses, around the mouth where there is a side street
        {
            float side = k == 0 ? -1f : 1f;
            if (open[k])
            {
                PlaceSegment(root.transform, side, 0f, JunctionLength * 0.5f - JunctionMouth);
                PlaceSegment(root.transform, side, JunctionLength * 0.5f + JunctionMouth, JunctionLength);
            }
            else
            {
                PlaceSegment(root.transform, side, 0f, JunctionLength);
            }
        }
        GameObject sign = junctionSigns != null && junctionSigns.Length == 3
            ? junctionSigns[anyMerge && anySplit ? 2 : anyMerge ? 0 : 1] : null;
        GameObject placed = sign != null
            ? SpawnLocal(sign, root.transform, new Vector3(FacadeX - 1.6f, SidewalkY, -SignBefore), Quaternion.identity) : null;
        if (placed != null && open[0] && !open[1])
            placed.transform.localScale = new Vector3(-1f, 1f, 1f);  // the signs show the side street on the right
    }

    // Houses along one side of a stretch [z0, z1] of a piece, no props (junction pieces).
    void PlaceSegment(Transform parent, float side, float z0, float z1)
    {
        Quaternion rotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
        float z = z0;
        for (int tries = 0; tries < 40 && z1 - z >= 4f; tries++)
        {
            GameObject house = houses[random.Next(houses.Length)];
            float width = WidthOf(house, out _);
            if (z + width > z1)
                continue;
            SpawnLocal(house, parent, new Vector3(side * FacadeX, SidewalkY, z + width / 2f), rotation);
            z += width;
        }
    }

    // Houses side by side across a street at 'distance' along it, facing back down the street.
    void PlaceCrossWall(Transform street, float distance)
    {
        var wall = new GameObject("EndWall").transform;
        wall.SetParent(street, false);
        wall.localPosition = new Vector3(0f, 0f, distance);
        float halfWidth = FacadeX + 6f, x = -halfWidth;
        for (int tries = 0; tries < 40 && x < halfWidth; tries++)
        {
            GameObject house = houses[random.Next(houses.Length)];
            float width = WidthOf(house, out _);
            SpawnLocal(house, wall, new Vector3(x + width / 2f, SidewalkY, 1f), Quaternion.Euler(0f, 180f, 0f));
            x += width;
        }
    }

    bool HasAlleyMouths => alleyMouths != null && alleyMouths.Length == 2 && alleyMouths[0] != null && alleyMouths[1] != null;

    // After a 90° bend the first 20 m stay clear: AI scooters cast straight ahead and would see a barrier there late.
    void PlaceStraight(bool withObstacles, bool allowWide = true)
    {
        float start = Path.Length;
        float clearHead = lastSharp ? 20f : 0f;
        GameObject root = PlacePiece(straight);
        lastSharp = false;
        RecordRoad(root.transform);
        List<Footprint> stop = PlaceBusStop(root.transform, start);
        if (start == 0f && shop != null)
            stop = PlaceShop(root.transform);
        // Now and then one side gets a landmark or a park instead of part of its row (never beside a stop or the shop)
        Vector2 rightFree = Vector2.zero, leftFree = Vector2.zero;
        if (start > 0f && random.NextDouble() < landmarkShare)
        {
            float side = stop != null || random.Next(2) == 0 ? -1f : 1f;
            Vector2 taken = PlaceLandmark(root.transform, side);
            if (side > 0f)
                rightFree = taken;
            else
                leftFree = taken;
        }
        PlaceRow(root.transform, 1f, stop, rightFree);
        PlaceRow(root.transform, -1f, null, leftFree);
        if (stop == null)  // walkers would pass through the bus shelter or the shop's front
            PlaceWalkers(root.transform, 1f);
        PlaceWalkers(root.transform, -1f);
        if (withObstacles && obstacles != null)
        {
            Transform container = new GameObject("Obstacles").transform;
            container.SetParent(root.transform, false);
            // No two-lane barrier beside a bus stop: a waiting bus plus a wide barrier would shut all three lanes.
            obstacles.Populate(container, start, StraightLength, allowWide && stop == null, clearHead);
        }
    }

    // A 30° or 90° bend; the side is random unless it would turn the route too far from the start direction.
    // Two 90° bends are never back to back: turning the same way twice makes a U with facing houses 30 m apart.
    void PlaceBend()
    {
        GameObject[] set = random.NextDouble() < sharpShare && !lastSharp ? sharpBends : gentleBends;
        int side = random.Next(2);
        float turn = TurnOf(set[side]);
        if (Mathf.Abs(yaw + turn) > maxHeading)
            side = 1 - side;
        PlaceBend(set[side]);
    }

    void PlaceBend(GameObject prefab)
    {
        float start = Path.Length;
        GameObject root = PlacePiece(prefab);
        float end = Path.Length;
        lastSharp = System.Array.IndexOf(sharpBends, prefab) >= 0;
        Path.Sample((start + end) * 0.5f, out _, out float curvature);
        float radius = 1f / Mathf.Abs(curvature);
        float outer = curvature > 0f ? -1f : 1f;  // turning right: the outside is on the left
        string bend = prefab.name.Replace("DuongLon_", "");
        if (!PlaceCorner(root.transform, bend, "Ngoai"))
            PlaceAlongBend(root.transform, start, end, outer);
        if (!PlaceCorner(root.transform, bend, "Trong") && radius >= 40f)
            PlaceAlongBend(root.transform, start, end, -outer);
    }

    // A block with an alley shortcut: lead-in, straight with the alley mouth, legs around a 90° corner toward the alley
    // side, straight with the exit mouth. The side is chosen so the heading stays within maxHeading.
    bool PlaceShortcut()
    {
        int side = yaw > 0.5f ? -1 : yaw < -0.5f ? 1 : (random.Next(2) == 0 ? -1 : 1);
        GameObject mouth = alleyMouths[side > 0 ? 1 : 0];
        blockers.Clear();
        alleyRoad.Clear();
        alleyPoles.Clear();
        mouthProps.Clear();
        rowProps.Clear();
        recordHouses = true;  // the block's main-road houses, which alley houses must not overlap
        PlaceStraight(true, false);  // no two-lane barriers in the 45 m before the commit line (GDD d_trong)
        float entryStart = Path.Length;
        GameObject entry = PlacePiece(mouth);
        RecordRoad(entry.transform);
        PlaceRow(entry.transform, -side);
        for (int i = 0; i < shortcutLegs; i++)
            PlaceStraight(true);
        PlaceBend(sharpBends[side > 0 ? 1 : 0]);
        for (int i = 0; i < shortcutLegs; i++)
            PlaceStraight(true);
        float exitStart = Path.Length;
        GameObject exit = PlacePiece(mouth);
        RecordRoad(exit.transform);
        PlaceRow(exit.transform, -side);
        bool alley = PlaceAlley(entry, entryStart, exit, exitStart, side);
        // The alley side is filled last: houses go everywhere except over the alley road (none recorded if no alley).
        PlaceRow(entry.transform, side, alleyRoad);
        PlaceRow(exit.transform, side, alleyRoad);
        recordHouses = false;
        if (alley)
        {
            PlaceAlleyHouses(1f);
            PlaceAlleyHouses(-1f);
        }
        return alley;
    }

    // The alley path and its pieces: lane run, turn into the mouth, 45° bend, diagonal straight sized to reach the exit
    // mouth, 45° bend back, short straight, turn out into the main road's lane on the same side, lane run.
    bool PlaceAlley(GameObject entry, float entryStart, GameObject exit, float exitStart, int side)
    {
        Transform mouthIn = entry.GetComponent<AttachPoints>().Get("DiemVaoHem");
        Transform mouthOut = exit.GetComponent<AttachPoints>().Get("DiemVaoHem");
        if (mouthIn == null || mouthOut == null || alleyBends == null || alleyBends.Length < 2 || alleyStraight == null)
        {
            Debug.LogWarning("[RouteBuilder] Alley pieces or DiemVaoHem missing; shortcut skipped.");
            return false;
        }
        float inS = entryStart + Vector3.Dot(mouthIn.position - entry.transform.position, entry.transform.forward);
        float outS = exitStart + Vector3.Dot(mouthOut.position - exit.transform.position, exit.transform.forward);
        float yawIn = entry.transform.eulerAngles.y, yawOut = exit.transform.eulerAngles.y;
        Quaternion hIn = Quaternion.Euler(0f, yawIn, 0f), hOut = Quaternion.Euler(0f, yawOut, 0f);
        Vector3 f = hIn * Vector3.forward, right = hIn * Vector3.right;

        Transform root = new GameObject("Alley").transform;
        root.SetParent(transform, false);
        float yaw0 = yawIn + 90f * side;
        Quaternion h0 = Quaternion.Euler(0f, yaw0, 0f);
        Vector3 m0 = mouthIn.position;
        GameObject bend = alleyBends[side > 0 ? 0 : 1];  // turns back toward the main road's direction
        GameObject first = Instantiate(bend, m0, h0, root);
        var firstPoints = first.GetComponent<AttachPoints>();  // no ?. on Unity objects: a missing one is a fake null
        Transform firstEnd = firstPoints != null ? firstPoints.Get("DiemNoi") : null;
        if (firstEnd == null)
        {
            Debug.LogWarning("[RouteBuilder] Alley bend has no DiemNoi; shortcut skipped.");
            Destroy(root.gameObject);
            return false;
        }
        Vector3 p1 = firstEnd.position;
        float yaw1 = firstEnd.eulerAngles.y;
        Quaternion h1 = Quaternion.Euler(0f, yaw1, 0f);
        Vector3 d = h1 * Vector3.forward;
        Vector3 bendOffset = h1 * first.transform.InverseTransformPoint(p1);  // the second bend, same shape, from p2

        float diagonal = Vector3.Dot(mouthOut.position - p1 - bendOffset, right) / Vector3.Dot(d, right);
        Vector3 p2 = p1 + d * diagonal, p3 = p2 + bendOffset;
        float straightOn = Vector3.Dot(mouthOut.position - p3, f);
        if (diagonal < 5f || straightOn < -0.05f)  // the exit arc needs the alley to reach the exit mouth
        {
            Debug.LogWarning($"[RouteBuilder] Alley does not fit (diagonal {diagonal:0.0} m, end {straightOn:0.0} m); shortcut skipped.");
            Destroy(root.gameObject);
            return false;
        }
        Vector3 m1 = straightOn > 0.01f ? mouthOut.position : p3;

        // Driving path: lane run, wide turn in, the diagonal, the mirrored turn out, lane run. The alley pieces above stay
        // as they are; the path cuts their bends by at most 0.35 m.
        Vector3 aIn = right * side, fBack = -(hOut * Vector3.forward), aOut = hOut * Vector3.right * side;
        Vector3 turnIn = AtMouth(mouthIn.position, f, aIn, TurnStart), midIn = AtMouth(mouthIn.position, f, aIn, TurnMid);
        Vector3 endIn = AtMouth(mouthIn.position, f, aIn, TurnEnd);
        Vector3 endOut = AtMouth(mouthOut.position, fBack, aOut, TurnEnd);
        Vector3 midOut = AtMouth(mouthOut.position, fBack, aOut, TurnMid), turnOut = AtMouth(mouthOut.position, fBack, aOut, TurnStart);
        float offLine = Vector3.Cross(d, endOut - endIn).magnitude;  // the exit turn must start on the diagonal
        if (offLine > 0.05f)  // the diagonal straight is exact, so the exit turn must start on it
        {
            Debug.LogWarning($"[RouteBuilder] Alley exit is {offLine:0.00} m off the diagonal; shortcut skipped.");
            Destroy(root.gameObject);
            return false;
        }
        float peakIn = yawIn + TurnPeak * side;
        float peakOut = YawOf(-(fBack * Mathf.Cos(TurnPeak * Mathf.Deg2Rad) + aOut * Mathf.Sin(TurnPeak * Mathf.Deg2Rad)));
        var alley = new RoutePath();
        alley.Add(turnIn - f * LeadIn, yawIn, turnIn, yawIn);
        alley.Add(turnIn, yawIn, midIn, peakIn);
        float mouthInAt = alley.Length;
        alley.Add(midIn, peakIn, endIn, yaw1);
        alley.Add(endIn, yaw1, endOut, yaw1);
        alley.Add(endOut, yaw1, midOut, peakOut);
        float mouthOutAt = alley.Length;
        alley.Add(midOut, peakOut, turnOut, yawOut);
        alley.Add(turnOut, yawOut, turnOut + hOut * Vector3.forward * Tail, yawOut);

        for (float a = mouthInAt; a <= mouthOutAt; a += 1.5f)  // the alley road, for houses to keep clear of
        {
            Vector3 c = alley.Sample(a, out Quaternion h);
            alleyRoad.Add(Rectangle(c, h, AlleyHalf + 0.25f, 1f));
        }

        Instantiate(bend, p2, h1, root);
        Tile(root, p1, h1, diagonal);
        if (straightOn > 0.01f)
            Tile(root, p3, hIn, straightOn);
        if (alleyGate != null)
        {
            Instantiate(alleyGate, m0 + h0 * Vector3.forward * 1.5f, h0, root).transform.localScale = Vector3.one * GateScale;
            Instantiate(alleyGate, m1 - f * 1.5f, hIn, root).transform.localScale = Vector3.one * GateScale;
            // Gate posts reach 2.05 m from the alley centre: keep main-road houses beside the mouths clear of them.
            alleyRoad.Add(Rectangle(m0 + h0 * Vector3.forward * 1.5f, h0, 2.4f, 0.6f));
            alleyRoad.Add(Rectangle(m1 - f * 1.5f, hIn, 2.4f, 0.6f));
        }
        alleyRoot = root;
        alleyObstacles = null;
        shopFronts.Clear();
        alleyStart = p1;
        alleyHeading = h1;
        alleyLength = diagonal;
        if (obstacles != null)
        {
            Transform container = new GameObject("Obstacles").transform;
            container.SetParent(root, false);
            container.SetPositionAndRotation(p1, h1);
            obstacles.PopulateAlley(container, diagonal);
            alleyObstacles = container;
            alleyPoles.Clear();
            foreach (Vector3 pole in obstacles.AlleyPoles)
                alleyPoles.Add(Rectangle(pole, h1, 0.3f, 0.3f));
        }
        // The sidewalk openings (6 m, model DuongLon_100m_Hem*) stay clear of houses and sidewalk props.
        alleyRoad.Add(Rectangle(AtMouth(mouthIn.position, f, aIn, new Vector2(-1f, 0f)), hIn, 1.3f, 3f));
        alleyRoad.Add(Rectangle(AtMouth(mouthOut.position, fBack, aOut, new Vector2(-1f, 0f)), hOut, 1.3f, 3f));
        PlaceMouthProps(root, mouthIn.position, f, aIn);
        PlaceMouthProps(root, mouthOut.position, fBack, aOut);
        PlaceCommitLine(entry.transform, inS - CommitDistance);
        built.Add(new Built { root = root.gameObject, start = inS - 30f, end = outS + 30f });
        shortcutList.Add(new Shortcut
        {
            Side = side,
            CommitDistance = inS - CommitDistance,
            TurnDistance = inS + TurnStart.y - LeadIn,
            RejoinDistance = outS - TurnStart.y + Tail,
            Path = alley,
            LaneRunIn = LeadIn,
            LaneRunOut = Tail,
            MouthIn = mouthInAt,
            MouthOut = mouthOutAt,
        });
        return true;
    }

    // A point near an alley mouth: 'local' x toward the alley ('toAlley'), y along 'forward'.
    static Vector3 AtMouth(Vector3 mouth, Vector3 forward, Vector3 toAlley, Vector2 local) =>
        mouth + toAlley * local.x + forward * local.y;

    static float YawOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

    // Alley straights from 'start' along 'heading': 50 m pieces, the last one shortened.
    void Tile(Transform parent, Vector3 start, Quaternion heading, float total)
    {
        for (float z = 0f; z < total - 0.01f; z += AlleyPiece)
        {
            GameObject piece = Instantiate(alleyStraight, start + heading * Vector3.forward * z, heading, parent);
            float part = Mathf.Min(AlleyPiece, total - z);
            if (part < AlleyPiece)
                piece.transform.localScale = new Vector3(1f, 1f, part / AlleyPiece);
        }
    }

    // Alley houses facing the alley along one side (1 right, -1 left) of the diagonal, right up to the mouths.
    // At each spot the house types are tried in random order and the first that fits without overlapping a main-road
    // house, the main road or the alley road is used (near the mouths often a shallow one); if none fits, the next
    // spot is 1 m further. Most houses stand wall to wall, some with a narrow gap.
    void PlaceAlleyHouses(float side)
    {
        if (alleyHouses == null || alleyHouses.Length == 0 || alleyRoot == null)
            return;
        Quaternion face = alleyHeading * Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
        float z = AlleyHouseMargin;
        for (int tries = 0; tries < 200 && z < alleyLength - AlleyHouseMargin - 3f; tries++)
        {
            int first = random.Next(alleyHouses.Length);
            bool wantShop = random.NextDouble() < AlleyShopShare;  // mostly homes, a shop now and then
            GameObject chosen = null;
            Vector3 at = Vector3.zero;
            float width = 0f;
            for (int k = 0; k < 2 * alleyHouses.Length && chosen == null; k++)
            {
                GameObject prefab = alleyHouses[(first + k) % alleyHouses.Length];
                if (prefab == null)
                    continue;
                bool shop = IsAlleyShop(prefab);
                if (k < alleyHouses.Length && shop != wantShop)
                    continue;  // first pass: the kind wanted; second pass: any that fits
                if (shop && FrontClash(side, z, AlleyWidthOf(prefab)))
                    continue;  // a shop front or pole across the alley here: both sub-lanes would be shut
                width = AlleyWidthOf(prefab);
                at = alleyStart + alleyHeading * new Vector3(side * AlleyHalf, 0f, z + width / 2f);
                if (z + width <= alleyLength - AlleyHouseMargin && !Blocked(FootprintOf(prefab, at, face, true)) &&
                    !Hits(FootprintOf(prefab, at, face), alleyPoles))  // an awning would swallow a pole
                    chosen = prefab;
            }
            if (chosen == null)
            {
                z += PlaceAlleyFiller(side, face, z) ? 2f : 1f;
                continue;
            }
            Instantiate(chosen, at, face, alleyRoot);
            if (IsAlleyShop(chosen))
                AddShopFront(side, z, width);
            z += width;
            if (random.NextDouble() < GapChance)
                z += 0.4f + (float)random.NextDouble();
        }
    }

    // An alley shop's wares out front (tables and stools, a counter, plants, tyres, a parked scooter: part of its model)
    // reach about 1.5 m into the alley, into the player's sub-lane on that side. An invisible box over them makes them a
    // heavy obstacle (it stays put, like the wares) to swerve around; no shop stands opposite another (FrontClash); so that the other sub-lane is always free there, the alley's other obstacles near
    // that stretch go (its electric poles stay: they stand against the wall).
    static bool IsAlleyShop(GameObject prefab) => prefab.name.StartsWith("HemQuan") || prefab.name.StartsWith("HemTiem");

    // True if a shop front already placed in this alley (either side) comes within ShopFrontGap of z .. z + width, or
    // any obstacle across the alley (pole, cart, pothole, or the whole stretch a walker or rider moves over) within
    // ShopFrontClear: the other sub-lane must stay open there. The shop is then left out, not the obstacle.
    bool FrontClash(float side, float z, float width)
    {
        foreach (Vector2 f in shopFronts)
            if (z < f.y + ShopFrontGap && z + width > f.x - ShopFrontGap)
                return true;
        if (alleyObstacles == null)
            return false;
        foreach (Obstacle o in alleyObstacles.GetComponentsInChildren<Obstacle>())
        {
            Vector3 local = alleyObstacles.InverseTransformPoint(o.transform.position);
            if (local.x * side >= 0f)
                continue;  // on the shop's own side: see AddShopFront
            var walker = o.GetComponent<Walker>();
            float lo = walker != null ? walker.From : local.z, hi = walker != null ? walker.To : local.z;
            if (hi > z - ShopFrontClear && lo < z + width + ShopFrontClear)
                return true;
        }
        return false;
    }

    void AddShopFront(float side, float z, float width)
    {
        shopFronts.Add(new Vector2(z, z + width));
        var front = new GameObject("ShopFront");
        front.transform.SetParent(alleyRoot, false);
        front.transform.SetPositionAndRotation(
            alleyStart + alleyHeading * new Vector3(side * (AlleyHalf - ShopFrontDepth * 0.5f), 0f, z + width * 0.5f), alleyHeading);
        var box = front.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.6f, 0f);
        box.size = new Vector3(ShopFrontDepth, 1.2f, Mathf.Max(1f, width - 0.4f));
        front.AddComponent<Obstacle>().kind = ObstacleKind.HeavyBarrier;  // the wares do not fly off: no driving through
        if (alleyObstacles == null)
            return;
        // On the shop's own side (the same sub-lane, so the other one stays open): walkers and riders keep off the
        // wares, and what stands on them goes
        float from = z - ShopFrontEdge, to = z + width + ShopFrontEdge;
        foreach (Obstacle o in alleyObstacles.GetComponentsInChildren<Obstacle>())
        {
            Vector3 local = alleyObstacles.InverseTransformPoint(o.transform.position);
            if (local.x * side <= 0f || Hits(Rectangle(o.transform.position, alleyHeading, 0.3f, 0.3f), alleyPoles))
                continue;
            var walker = o.GetComponent<Walker>();
            if (walker != null ? !walker.Avoid(from, to) : local.z > from && local.z < to)
                Destroy(o.gameObject);
        }
    }

    // Small decor against the alley's edge at z if it stays off the main road, its houses and the alley road.
    bool PlaceAlleyFiller(float side, Quaternion face, float z)
    {
        if (alleyFillers == null || alleyFillers.Length == 0)
            return false;
        GameObject prefab = alleyFillers[random.Next(alleyFillers.Length)];
        if (prefab == null)
            return false;
        Vector3 at = alleyStart + alleyHeading * new Vector3(side * (AlleyHalf + 0.6f), 0f, z + 1f);
        Footprint spot = Rectangle(at, alleyHeading, 0.5f, 0.8f);
        if (Blocked(spot) || Hits(spot, alleyPoles) || Hits(spot, mouthProps))
            return false;
        Instantiate(prefab, at, face, alleyRoot);
        return true;
    }

    // Corner furniture of an alley mouth: a convex mirror facing out of the alley, a couple of parked scooters on the
    // sidewalk just before the mouth. 'forward' is the main road's direction of travel toward the mouth.
    void PlaceMouthProps(Transform parent, Vector3 mouth, Vector3 forward, Vector3 toAlley)
    {
        if (mouthMirror != null)
        {
            Vector3 mirror = AtMouth(mouth, forward, toAlley, new Vector2(-0.6f, 3.6f));  // just past the opening
            Instantiate(mouthMirror, mirror + Vector3.up * SidewalkY, Quaternion.LookRotation(toAlley), parent);
            mouthProps.Add(Rectangle(mirror, Quaternion.LookRotation(toAlley), 0.5f, 0.5f));
        }
        if (parkedScooters == null || parkedScooters.Length == 0)
            return;
        Quaternion parked = Quaternion.LookRotation(-toAlley);  // nose to the road, as scooters park on a sidewalk
        for (int i = 0; i < 2; i++)
        {
            GameObject prefab = parkedScooters[random.Next(parkedScooters.Length)];
            Vector3 at = AtMouth(mouth, forward, toAlley, new Vector2(-1f, -4.2f - i * 1f)) + Vector3.up * SidewalkY;
            Footprint spot = Rectangle(at, parked, 0.35f, 0.9f);
            if (prefab == null || Hits(spot, alleyRoad) || Hits(spot, rowProps))
                continue;
            Instantiate(prefab, at, parked, parent);
            mouthProps.Add(spot);
        }
    }

    // While building a shortcut block: the straight's road and sidewalks (facade to facade) as a blocker, so alley
    // houses never reach onto the main road where its house row is left open for the alley.
    void RecordRoad(Transform piece)
    {
        if (!recordHouses)
            return;
        Vector3 c = piece.position + piece.rotation * new Vector3(0f, 0f, StraightLength * 0.5f);
        // FacadeX + 0.3 matches the 0.3 m shrink of house footprints, so houses stop at the facade line.
        blockers.Add(Rectangle(c, piece.rotation, FacadeX + 0.3f, StraightLength * 0.5f));
    }

    // True if the footprint overlaps a recorded main-road house or road, or the alley road.
    bool Blocked(Footprint f) => Hits(f, blockers) || Hits(f, alleyRoad);

    static bool Hits(Footprint f, List<Footprint> list)
    {
        foreach (Footprint other in list)
            if (Overlap(f, other))
                return true;
        return false;
    }

    // Rectangle centred at 'center', axes from 'heading', half sizes across and along.
    static Footprint Rectangle(Vector3 center, Quaternion heading, float halfAcross, float halfAlong)
    {
        Vector3 x = heading * Vector3.right, z = heading * Vector3.forward;
        return new Footprint
        {
            center = new Vector2(center.x, center.z),
            axisX = new Vector2(x.x, x.z).normalized,
            axisZ = new Vector2(z.x, z.z).normalized,
            halfX = halfAcross,
            halfZ = halfAlong,
        };
    }

    // Ground rectangle of 'prefab' placed at 'position' facing 'rotation', 0.3 m smaller on each side.
    // bodyOnly: drop what sticks out in front of the facade (awnings, balconies), which may hang over a road.
    Footprint FootprintOf(GameObject prefab, Vector3 position, Quaternion rotation, bool bodyOnly = false)
    {
        Bounds local = LocalBoxOf(prefab);
        if (bodyOnly && local.max.z > 0f)
            local.SetMinMax(local.min, new Vector3(local.max.x, local.max.y, Mathf.Max(local.min.z, 0f)));
        Vector3 c = position + rotation * local.center;
        Vector3 x = rotation * Vector3.right, z = rotation * Vector3.forward;
        return new Footprint
        {
            center = new Vector2(c.x, c.z),
            axisX = new Vector2(x.x, x.z).normalized,
            axisZ = new Vector2(z.x, z.z).normalized,
            halfX = Mathf.Max(0f, local.extents.x - 0.3f),
            halfZ = Mathf.Max(0f, local.extents.z - 0.3f),
        };
    }

    // Separating-axis test for two rectangles.
    static bool Overlap(Footprint a, Footprint b) =>
        !Separated(a, b, a.axisX) && !Separated(a, b, a.axisZ) && !Separated(a, b, b.axisX) && !Separated(a, b, b.axisZ);

    static bool Separated(Footprint a, Footprint b, Vector2 axis)
    {
        float ra = a.halfX * Mathf.Abs(Vector2.Dot(a.axisX, axis)) + a.halfZ * Mathf.Abs(Vector2.Dot(a.axisZ, axis));
        float rb = b.halfX * Mathf.Abs(Vector2.Dot(b.axisX, axis)) + b.halfZ * Mathf.Abs(Vector2.Dot(b.axisZ, axis));
        return Mathf.Abs(Vector2.Dot(b.center - a.center, axis)) > ra + rb;
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(go.transform.position, Vector3.zero);
        foreach (Renderer r in renderers)
            b.Encapsulate(r.bounds);
        return b;
    }

    // Wall width of an alley house (StreetFrontage, measured by PrefabBuilder; else its whole box), to 0.25 m.
    float AlleyWidthOf(GameObject prefab)
    {
        var frontage = prefab.GetComponent<StreetFrontage>();
        float width = frontage != null && frontage.width > 0f ? frontage.width : LocalBoxOf(prefab).size.x;
        return Mathf.Max(3f, Mathf.Round(width * 4f) / 4f);
    }

    // Box around a prefab's renderers when placed at the origin facing +Z; measured once per prefab.
    Bounds LocalBoxOf(GameObject prefab)
    {
        if (localBoxes.TryGetValue(prefab, out Bounds box))
            return box;
        GameObject probe = Instantiate(prefab, Vector3.zero, Quaternion.identity);
        box = BoundsOf(probe);
        DestroyImmediate(probe);  // build time only, before the first frame
        localBoxes[prefab] = box;
        return box;
    }

    // Thin yellow bar across the road at the commit line (GDD colour #FFD54F).
    void PlaceCommitLine(Transform parent, float distance)
    {
        Vector3 at = Path.Sample(distance, out Quaternion heading);
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bar.GetComponent<Collider>());
        bar.name = "CommitLine";
        bar.transform.SetParent(parent, true);
        bar.transform.SetPositionAndRotation(at + Vector3.up * 0.02f, heading);
        bar.transform.localScale = new Vector3(9f, 0.02f, 0.4f);
        if (commitLine != null)
            bar.GetComponent<Renderer>().sharedMaterial = commitLine;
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
        // On the sidewalk (0.25 m up), like row houses: the corner models stand on z = 0
        Instantiate(fits[random.Next(fits.Count)], bendRoot).transform.SetLocalPositionAndRotation(
            new Vector3(0f, SidewalkY, 0f), Quaternion.identity);
        return true;
    }

    // The customer's straight: their house on a random side, the customer waving at the kerb and a glowing parking spot.
    // Then the road runs on 100 or 200 m and ends in a row of houses across it.
    void PlaceDeliveryStretch()
    {
        DeliveryLane = random.Next(2) == 0 ? -1 : 1;
        float side = DeliveryLane;
        float start = Path.Length;
        GameObject root = PlacePiece(straight);
        lastSharp = false;
        RecordRoad(root.transform);
        Transform piece = root.transform;
        var keepClear = new List<Footprint>();
        if (customerHouse != null)
        {
            GameObject house = SpawnLocal(customerHouse, piece, new Vector3(side * FacadeX, SidewalkY, DeliveryZ),
                                          Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f));
            keepClear.Add(FootprintOf(customerHouse, house.transform.position, house.transform.rotation));
        }
        var kerb = new Vector3(side * (FacadeX - 1.2f), SidewalkY, DeliveryZ);
        float frontage = customerHouse != null ? WidthOf(customerHouse, out _) * 0.5f + 1f : 4f;
        keepClear.Add(Rectangle(piece.TransformPoint(kerb), piece.rotation, 1.2f, Mathf.Max(4f, frontage)));  // no props
        PlaceParkingSpot(piece, new Vector3(side * LaneWidth, 0f, DeliveryZ));
        if (waitingCustomer != null)
        {
            // At the kerb edge of the sidewalk (clear of awnings), turned toward the road and the coming scooter
            GameObject customer = SpawnLocal(waitingCustomer, piece, new Vector3(side * (FacadeX - 1.6f), SidewalkY, DeliveryZ),
                                             Quaternion.Euler(0f, side > 0f ? -120f : 120f, 0f));
            customer.AddComponent<FrameWaver>();
            CustomerSpot = customer.transform;
        }
        PlaceRow(piece, side, keepClear);
        PlaceRow(piece, -side);
        PlaceWalkers(piece, -side);
        DeliveryDistance = start + DeliveryZ;
        DeliveryPoint = piece.TransformPoint(new Vector3(side * LaneWidth, 0f, DeliveryZ));
        // At least 100 m of road past the customer, so traffic can drive on out of sight before it leaves
        PlaceStraight(false);
        if (random.NextDouble() >= deadEndShare)
            PlaceStraight(false);
        PlaceEndWall();
    }

    // A softly glowing outline on the lane in front of the door, where the scooter stops (no colliders).
    void PlaceParkingSpot(Transform piece, Vector3 centre)
    {
        const float halfWidth = 1.2f, halfLength = 3.5f, bar = 0.18f;
        var spot = new GameObject("ParkingSpot").transform;
        spot.SetParent(piece, false);
        spot.localPosition = centre + Vector3.up * 0.03f;
        for (int i = 0; i < 4; i++)
        {
            bool side = i < 2;
            float sign = i % 2 == 0 ? -1f : 1f;
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(spot, false);
            b.transform.localPosition = side ? new Vector3(sign * halfWidth, 0f, 0f) : new Vector3(0f, 0f, sign * halfLength);
            b.transform.localScale = side ? new Vector3(bar, 0.02f, 2f * halfLength + bar) : new Vector3(2f * halfWidth, 0.02f, bar);
            if (beaconMaterial != null)
                b.GetComponent<Renderer>().sharedMaterial = Glow.Of(beaconMaterial);
            b.AddComponent<GlowPulse>();
        }
    }

    // Houses side by side across the road where it ends, facing back down the road.
    void PlaceEndWall()
    {
        Built last = built[built.Count - 1];
        var wall = new GameObject("EndWall").transform;
        wall.SetParent(last.root.transform, false);
        wall.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        float halfWidth = FacadeX + 6f, x = -halfWidth;
        for (int tries = 0; tries < 40 && x < halfWidth; tries++)
        {
            GameObject house = houses[random.Next(houses.Length)];
            float width = WidthOf(house, out _);
            SpawnLocal(house, wall, new Vector3(x + width / 2f, SidewalkY, 1f), Quaternion.Euler(0f, 180f, 0f));
            x += width;
        }
    }

    // One plane under everything built, a little below the road.
    void PlaceGround()
    {
        if (groundMaterial == null)
            return;
        Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
        for (float s = 0f; s <= Path.Length; s += 10f)
        {
            Vector3 p = Path.Sample(s, out Quaternion _);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Destroy(ground.GetComponent<Collider>());
        ground.name = "Ground";
        ground.transform.SetParent(transform, true);
        ground.transform.position = new Vector3((min.x + max.x) * 0.5f, -0.05f, (min.z + max.z) * 0.5f);
        const float margin = 120f;  // the plane is 10 m across at scale 1
        ground.transform.localScale = new Vector3((max.x - min.x + margin) / 10f, 1f, (max.z - min.z + margin) / 10f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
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
    // Beside an alley ('avoid' = its road), every house type is tried at a spot and the first that stays off the alley
    // is used; where none fits, a sidewalk prop stands instead and the next spot is tried 1 m further.
    void PlaceRow(Transform parent, float side, List<Footprint> avoid = null, Vector2 reserved = default)
    {
        Quaternion houseRotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
        Quaternion propRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);  // canopies lean over the road
        float z = 0f, lastFiller = float.MinValue;
        List<Vector2> blocks = sidewalkBlocks[side > 0f ? 1 : 0];
        blocks.Clear();
        for (int tries = 0; tries < 200 && StraightLength - z >= 4f; tries++)
        {
            if (reserved.y > reserved.x && z >= reserved.x - 0.5f && z < reserved.y)
            {
                z = reserved.y;  // a landmark or a park stands here
                continue;
            }
            GameObject house = houses[random.Next(houses.Length)];
            float width = WidthOf(house, out StreetFrontage frontage);
            if (z + width > StraightLength)
                continue;
            if (reserved.y > reserved.x && z < reserved.x && z + width > reserved.x)
            {
                z += 1f;  // would run into the landmark: the gap before it stays a little garden strip
                continue;
            }
            if (avoid != null && avoid.Count > 0 && !FitsBeside(parent, side, houseRotation, avoid, z, ref house, ref width))
            {
                if (z - lastFiller >= FillerSpacing && PlaceFiller(parent, side, z + 0.5f, propRotation, avoid))
                    lastFiller = z;
                z += 1f;
                continue;
            }
            frontage = house.GetComponent<StreetFrontage>();
            float middle = z + width / 2f;
            GameObject placed = SpawnLocal(house, parent, new Vector3(side * FacadeX, SidewalkY, middle), houseRotation);
            if (recordHouses && placed != null)
                blockers.Add(FootprintOf(house, placed.transform.position, placed.transform.rotation));
            if (frontage != null && frontage.groundDepth > WalkerClearDepth)
                blocks.Add(new Vector2(z, z + width));
            Vector3 propPosition = new Vector3(side * (FacadeX - PropDepth), SidewalkY, middle);
            if (avoid != null && Hits(Rectangle(parent.TransformPoint(propPosition), parent.rotation, 0.6f, 0.6f), avoid))
            {
                z += width;  // a bus stop or an alley stands where the prop would go
                continue;
            }
            if (HasEateries && width >= 3f && (frontage == null || frontage.groundDepth <= WalkerClearDepth) &&
                random.NextDouble() < eateryShare)
            {
                PlaceEatery(parent, side, middle);
                blocks.Add(new Vector2(middle - EateryHalf, middle + EateryHalf));  // walkers turn back before it
                z += width;
                continue;
            }
            GameObject prop = null;
            if (frontage == null || frontage.AllowsTallProps)
                prop = SpawnLocal(tallProps[random.Next(tallProps.Length)], parent, propPosition, propRotation);
            else if (random.Next(2) == 0)
                prop = SpawnLocal(shortProps[random.Next(shortProps.Length)], parent, propPosition, propRotation);
            if (prop != null)
            {
                blocks.Add(new Vector2(middle - 1f, middle + 1f));
                if (recordHouses)
                    rowProps.Add(Rectangle(prop.transform.position, prop.transform.rotation, 0.8f, 0.8f));
            }
            z += width;
        }
    }

    // One side of a straight: a big building behind its front garden, a tower on the facade line, or a 40 m park.
    // Returns the stretch (local z from, to) it takes; zero if nothing could be placed.
    Vector2 PlaceLandmark(Transform parent, float side)
    {
        Quaternion face = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);  // like the houses: front to the road
        bool large = landmarksLarge != null && landmarksLarge.Length > 0 && garden32 != null;
        bool small = landmarksSmall != null && landmarksSmall.Length > 0 && garden20 != null;
        bool tower = landmarksTower != null && landmarksTower.Length > 0;
        bool park = parkLawn != null;
        var kinds = new List<int>();
        for (int k = 0; k < (large ? largeOdds : 0); k++) kinds.Add(0);
        for (int k = 0; k < (small ? smallOdds : 0); k++) kinds.Add(1);
        for (int k = 0; k < (tower ? towerOdds : 0); k++) kinds.Add(2);
        for (int k = 0; k < (park ? parkOdds : 0); k++) kinds.Add(3);
        if (kinds.Count == 0)
            return Vector2.zero;
        int kind = kinds[random.Next(kinds.Count)];
        if (kind == 3)
            return PlacePark(parent, side, face);
        GameObject building = kind == 0 ? landmarksLarge[random.Next(landmarksLarge.Length)]
                            : kind == 1 ? landmarksSmall[random.Next(landmarksSmall.Length)]
                            : landmarksTower[random.Next(landmarksTower.Length)];
        float length = kind == 0 ? 32f : kind == 1 ? 20f : Mathf.Max(8f, WidthOf(building, out _));
        float z0 = 8f + (float)random.NextDouble() * (StraightLength - length - 16f);
        float middle = z0 + length * 0.5f;
        if (kind < 2)
        {
            SpawnLocal(kind == 0 ? garden32 : garden20, parent, new Vector3(side * FacadeX, SidewalkY, middle), face);
            SpawnLocal(building, parent, new Vector3(side * (FacadeX + GardenDepth), SidewalkY, middle), face);
            if (kind == 1 && fencedVillas && parkFence != null)
                PlaceVillaFence(parent, side, z0, length);
        }
        else
        {
            SpawnLocal(building, parent, new Vector3(side * FacadeX, SidewalkY, middle), face);
        }
        return new Vector2(z0, z0 + length);
    }

    // A villa's fence along the sidewalk, 4 m panels with the middle one left open as its gate.
    void PlaceVillaFence(Transform parent, float side, float z0, float length)
    {
        Quaternion along = Quaternion.Euler(0f, 90f, 0f);  // the fence model runs along its own X
        float gate = z0 + length * 0.5f;
        for (float f = z0; f + 4f <= z0 + length + 0.01f; f += 4f)
            if (Mathf.Abs(f + 2f - gate) >= 2f)
                SpawnLocal(parkFence, parent, new Vector3(side * (FacadeX + 0.2f), SidewalkY, f + 2f), along);
    }

    // A 40 m park beside the sidewalk: two lawn tiles, a fence along the sidewalk with an opening at each path, a
    // fountain, benches, lamps, flower beds and a few shade trees.
    Vector2 PlacePark(Transform parent, float side, Quaternion face)
    {
        float z0 = 8f + (float)random.NextDouble() * (StraightLength - ParkLength - 16f);
        float x = side * (FacadeX + ParkTile * 0.5f);  // centre line of the lawn tiles
        for (int k = 0; k < 2; k++)
            SpawnLocal(parkLawn, parent, new Vector3(x, SidewalkY - 0.1f, z0 + ParkTile * (k + 0.5f)), Quaternion.identity);
        Quaternion along = Quaternion.Euler(0f, 90f, 0f);  // the fence model runs along its own X
        for (float f = z0 + 2f; f < z0 + ParkLength - 2f; f += 4f)
        {
            float tileMiddle = Mathf.Floor((f - z0) / ParkTile) * ParkTile + z0 + ParkTile * 0.5f;
            if (Mathf.Abs(f + 2f - tileMiddle) < 2.5f)
                continue;  // opening onto the tile's cross path
            SpawnLocal(parkFence, parent, new Vector3(side * (FacadeX + 0.2f), SidewalkY, f + 2f), along);
        }
        float centre = z0 + ParkTile * 0.5f + (random.Next(2) == 0 ? 0f : ParkTile);
        SpawnLocal(parkFountain, parent, new Vector3(x, SidewalkY, centre), Quaternion.identity);
        foreach (float dz in new[] { -4.5f, 4.5f })
        {
            SpawnLocal(parkBench, parent, new Vector3(x - side * 2.2f, SidewalkY, centre + dz), face);
            SpawnLocal(parkBench, parent, new Vector3(x + side * 2.2f, SidewalkY, centre + dz), Quaternion.Inverse(face));
            SpawnLocal(parkFlowers, parent, new Vector3(x + side * 5f, SidewalkY, centre + dz),
                       Quaternion.Euler(0f, 45f, 0f));
        }
        for (int k = 0; k < 4; k++)
            SpawnLocal(parkLamp, parent, new Vector3(x - side * 1.6f, SidewalkY, z0 + 5f + k * 10f), Quaternion.identity);
        for (int k = 0; k < 4; k++)
            SpawnLocal(parkTree, parent,
                       new Vector3(x + side * (3f + (float)random.NextDouble() * 5f), SidewalkY,
                                   z0 + 4f + k * 10f + (float)random.NextDouble() * 3f),
                       Quaternion.Euler(0f, random.Next(360), 0f));
        return new Vector2(z0, z0 + ParkLength);
    }

    bool HasEateries => eateryStools != null && eateryStools.Length > 0 && eateryTables != null && eateryTables.Length > 0;

    // A little sidewalk eatery in front of a house: a low table in the middle of the sidewalk, two to four plastic
    // stools around it, a few bowls and bottles on top. Decoration only (no colliders), clear of the kerb.
    void PlaceEatery(Transform parent, float side, float middle)
    {
        var spot = new GameObject("QuanViaHe").transform;
        spot.SetParent(parent, false);
        spot.localPosition = new Vector3(side * (FacadeX - EateryInset), SidewalkY, middle);
        spot.localRotation = Quaternion.Euler(0f, random.Next(4) * 90f, 0f);  // tables stand any way round
        GameObject table = eateryTables[random.Next(eateryTables.Length)];
        Decor(SpawnLocal(table, spot, Vector3.zero, Quaternion.identity));
        var seats = new[] { new Vector3(0f, 0f, 0.62f), new Vector3(0f, 0f, -0.62f), new Vector3(0.55f, 0f, 0f), new Vector3(-0.55f, 0f, 0f) };
        int stools = 2 + random.Next(3);
        int first = random.Next(seats.Length);
        for (int i = 0; i < stools; i++)
            Decor(SpawnLocal(eateryStools[random.Next(eateryStools.Length)], spot, seats[(first + i) % seats.Length],
                             Quaternion.Euler(0f, random.Next(360), 0f)));
        if (eateryTableTops == null || eateryTableTops.Length == 0)
            return;
        float top = LocalBoxOf(table).max.y;
        int items = 2 + random.Next(3);
        for (int i = 0; i < items; i++)
        {
            var at = new Vector3((float)random.NextDouble() * 0.4f - 0.2f, top, (float)random.NextDouble() * 0.4f - 0.2f);
            Decor(SpawnLocal(eateryTableTops[random.Next(eateryTableTops.Length)], spot, at,
                             Quaternion.Euler(0f, random.Next(360), 0f)));
        }
    }

    // Decoration never stops the scooter: its colliders go.
    static void Decor(GameObject go)
    {
        if (go == null)
            return;
        foreach (Collider c in go.GetComponentsInChildren<Collider>())
            Destroy(c);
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

    // Whether a house can stand at z without touching the alley road: the chosen one, else the first other type that fits.
    bool FitsBeside(Transform parent, float side, Quaternion rotation, List<Footprint> avoid, float z, ref GameObject house,
                    ref float width)
    {
        int first = random.Next(houses.Length);
        for (int k = -1; k < houses.Length; k++)
        {
            GameObject candidate = k < 0 ? house : houses[(first + k) % houses.Length];
            float w = WidthOf(candidate, out _);
            if (z + w > StraightLength)
                continue;
            Vector3 local = new Vector3(side * FacadeX, SidewalkY, z + w / 2f);
            if (Hits(FootprintOf(candidate, parent.TransformPoint(local), parent.rotation * rotation), avoid))
                continue;
            house = candidate;
            width = w;
            return true;
        }
        return false;
    }

    // A tree or sign on the sidewalk at z, if it stays off the alley road.
    bool PlaceFiller(Transform parent, float side, float z, Quaternion rotation, List<Footprint> avoid)
    {
        Vector3 local = new Vector3(side * (FacadeX - PropDepth), SidewalkY, z);
        Footprint spot = Rectangle(parent.TransformPoint(local), parent.rotation, 0.6f, 0.6f);
        if (Hits(spot, avoid) || Hits(spot, mouthProps))
            return false;
        GameObject[] set = random.Next(2) == 0 ? tallProps : shortProps;
        SpawnLocal(set[random.Next(set.Length)], parent, local, rotation);
        return true;
    }

    // A bus shelter half way along this straight's right sidewalk, if one is due; returns its footprint for the row's
    // props to keep clear of (null if none).
    List<Footprint> PlaceBusStop(Transform piece, float start)
    {
        float at = start + StraightLength * 0.5f;
        bool due = busStop != null && at >= 200f && at < length - 300f &&
                   (busStops.Count == 0 || at - busStops[busStops.Count - 1] >= busStopSpacing);
        if (!due)
            return null;
        var local = new Vector3(FacadeX - 1.1f, SidewalkY, StraightLength * 0.5f);
        SpawnLocal(busStop, piece, local, Quaternion.Euler(0f, -90f, 0f));
        busStops.Add(at);
        bool waiting = pedestrians != null && pedestrians.Length > 0 && random.NextDouble() < BusStopBusyShare;
        busStopWaiting.Add(waiting);
        for (int i = 0, count = waiting ? 1 + random.Next(3) : 0; i < count; i++)  // people waiting beside the shelter
        {
            GameObject prefab = pedestrians[random.Next(pedestrians.Length)];
            if (prefab != null)
                SpawnLocal(prefab, piece, new Vector3(FacadeX - 1.4f, SidewalkY, local.z + 2.4f + i * 0.8f),
                           Quaternion.Euler(0f, -90f, 0f));
        }
        return new List<Footprint> { Rectangle(piece.TransformPoint(local), piece.rotation, 1f, 3f) };
    }

    // The cargo's shop on the right sidewalk of the first straight; returns its footprint and front for the row to avoid.
    List<Footprint> PlaceShop(Transform piece)
    {
        GameObject placed = SpawnLocal(shop, piece, new Vector3(FacadeX, SidewalkY, ShopZ), Quaternion.Euler(0f, -90f, 0f));
        ShopPoint = placed.transform;
        float half = WidthOf(shop, out _) * 0.5f + 1f;
        return new List<Footprint>
        {
            FootprintOf(shop, placed.transform.position, placed.transform.rotation),
            Rectangle(piece.TransformPoint(new Vector3(FacadeX - 1.2f, SidewalkY, ShopZ)), piece.rotation, 1.2f, half),
        };
    }

    // People walking up and down one sidewalk of a straight (decoration, no collisions with the scooter).
    void PlaceWalkers(Transform piece, float side)
    {
        if (pedestrians == null || pedestrians.Length == 0)
            return;
        // Free stretches between the things in the way; each walker paces one of them
        var blocks = new List<Vector2>(sidewalkBlocks[side > 0f ? 1 : 0]);
        blocks.Sort((a, b) => a.x.CompareTo(b.x));
        var free = new List<Vector2>();
        float from = 2f;
        foreach (Vector2 b in blocks)
        {
            if (b.x - from >= MinWalk)
                free.Add(new Vector2(from, b.x));
            from = Mathf.Max(from, b.y);
        }
        if (StraightLength - 2f - from >= MinWalk)
            free.Add(new Vector2(from, StraightLength - 2f));
        for (int i = 0; i < walkersPerSide && free.Count > 0; i++)
        {
            GameObject prefab = pedestrians[random.Next(pedestrians.Length)];
            if (prefab == null)
                continue;
            Vector2 span = free[random.Next(free.Count)];
            float z = span.x + (float)random.NextDouble() * (span.y - span.x);
            GameObject person = SpawnLocal(prefab, piece, new Vector3(side * (FacadeX - 0.35f), SidewalkY, z), Quaternion.identity);
            person.AddComponent<Walker>().Begin(span.x, span.y, 1f + 0.4f * (float)random.NextDouble(), random.Next(2) == 0);
        }
    }

    static float WidthOf(GameObject house, out StreetFrontage frontage)
    {
        frontage = house.GetComponent<StreetFrontage>();
        return frontage != null && frontage.width > 0f ? Mathf.Round(frontage.width * 2f) / 2f : 4f;
    }

    static GameObject SpawnLocal(GameObject prefab, Transform parent, Vector3 localPosition, Quaternion localRotation)
    {
        if (prefab == null)
            return null;
        GameObject go = Instantiate(prefab, parent);
        go.transform.SetLocalPositionAndRotation(localPosition, localRotation);
        return go;
    }

}
