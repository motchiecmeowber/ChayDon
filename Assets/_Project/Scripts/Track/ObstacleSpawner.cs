using UnityEngine;

// Fills a street segment with potholes and barriers (GDD 4.1): rows at least 17 m apart, one lane always free.
// Alleys: rows about 20 m apart, one obstacle per row in one of the two sub-lanes (±0.85 m). Every other row is an
// electric pole against a wall (sides alternating), joined to the next by wires along the alley and with wires across
// to the houses; the rows between hold a pothole or small puddle (only ones narrow enough to pass beside), a parked
// scooter or street cart (with its seller) against a wall, a local scooter or someone walking, a scooter coming the
// other way, or nothing; now and then someone walks just past a pole in its sub-lane. Poles, scooters and carts count
// as heavy barriers. A scooter coming the other way keeps OncomingClear or more from the rows either side.
public class ObstacleSpawner : MonoBehaviour
{
    const float RiderRoam = 4f;     // an alley rider rolls this far either side of its row (rows are about 18 m apart)
    const float WideGap = 32f;  // rows next to a two-lane barrier: bus (about 12 m) plus room to change lane
    const float MinGap = 17f, LaneWidth = 3f, AlleyRowStep = 18f, AlleyRowJitter = 4f, AlleyEmptyShare = 0.15f;
    const float WireSpan = 5.2f;  // length of the wire bundle model
    const float AlleyLaneX = 0.85f, AlleyMaxWidth = 1.7f;  // same sub-lanes as VehicleController; widest that leaves room
    const float AlleyWallX = 1.1f;                          // centre of a parked scooter or cart, against the wall
    const float BlockWidth = 1.2f, BlockHeight = 1.4f, BlockLength = 1.4f;  // trigger box of alley blocks
    const float PoleWalkerReach = 4f;  // someone by a pole walks from 1.5 m past it to this far past it
    const float OncomingClear = 6f, OncomingMin = 8f, OncomingSpeed = 3.5f;  // gap to the rows either side; shortest stretch
    const float VendorBehind = 1.1f;  // a cart's seller stands this far past it
    const float PoleSize = 0.7f;  // pole trigger: covers the sub-lane edge at ±0.75 m when the pole stands at ±1.1 m

    [SerializeField] GameObject[] potholes;
    [SerializeField] GameObject[] puddles;
    [Tooltip("Light one-lane barriers that get knocked away (cones, plastic barriers).")]
    [SerializeField] GameObject[] lightBarriers;
    [Tooltip("Heavy one-lane barriers that stay put (concrete blocks).")]
    [SerializeField] GameObject[] heavyBarriers;
    [Tooltip("Heavy barriers blocking two lanes.")]
    [SerializeField] GameObject[] wideBarriers;
    [Tooltip("Alley blocks against a wall: parked scooters, street carts (body about 0.7–1.4 m wide).")]
    [SerializeField] GameObject[] alleyBlocks;
    [Tooltip("Share of alley rows between poles that are blocks rather than potholes or puddles.")]
    [SerializeField, Range(0f, 1f)] float alleyBlockShare = 0.4f;
    [SerializeField] GameObject alleyPole;
    [Tooltip("People walking in an alley sub-lane; hitting one slows the scooter, then they step aside.")]
    [SerializeField] GameObject[] alleyPeople;
    [SerializeField, Range(0f, 1f)] float alleyPersonShare = 0.75f;
    [Tooltip("Scooters ridden up and down the middle of an alley (decoration, 1–2 per alley).")]
    [SerializeField] GameObject[] alleyRiders;
    [Tooltip("Share of alley rows (not blocked by a stall or cart) holding a local scooter instead of a person.")]
    [SerializeField, Range(0f, 1f)] float alleyRiderShare = 0.3f;
    [Tooltip("Share of alley rows (not blocked) holding a scooter coming the other way over the stretch between rows.")]
    [SerializeField, Range(0f, 1f)] float alleyOncomingShare = 0.25f;
    [Tooltip("Share of poles with someone walking just past them, in the sub-lane the pole shuts.")]
    [SerializeField, Range(0f, 1f)] float alleyPoleWalkerShare = 0.4f;
    [Tooltip("Sellers standing by street carts in alleys.")]
    [SerializeField] GameObject[] alleyVendors;
    [Tooltip("Sagging wire bundle; stretched between poles and hung across the alley at each pole.")]
    [SerializeField] GameObject alleyWires;
    [Tooltip("Average obstacle rows per 100 m.")]
    [SerializeField] float rowsPer100m = 3f;
    [SerializeField, Range(0f, 1f)] float potholeShare = 0.4f;
    [Tooltip("Share of barrier rows that block two lanes.")]
    [SerializeField, Range(0f, 1f)] float wideShare = 0.25f;
    [Tooltip("Share of one-lane barriers that are light.")]
    [SerializeField, Range(0f, 1f)] float lightShare = 0.5f;
    [Tooltip("Obstacle-free road at the start of a run (GDD 4.2.1).")]
    [SerializeField] float clearStart = 200f;
    [SerializeField] int seed = 11;

    System.Random random;
    float lastRow = float.NegativeInfinity;  // route distance of the last main-road row
    bool lastWide;                            // it was a two-lane barrier

    // Replaces the obstacles in 'container' for a segment starting at route distance worldZ;
    // allowWide false keeps two-lane barriers out (the stretch before an alley's commit line, GDD d_trong).
    // clearHead: metres at the start of the segment left without obstacles.
    public void Populate(Transform container, float worldZ, float length, bool allowWide = true, float clearHead = 0f)
    {
        random ??= new System.Random(seed);
        for (int i = container.childCount - 1; i >= 0; i--)
            Destroy(container.GetChild(i).gameObject);

        float averageGap = 100f / Mathf.Max(rowsPer100m, 0.1f);
        float z = MinGap * 0.5f;
        while (z <= length - MinGap * 0.5f)  // half a gap at each end keeps rows 17 m apart across segments
        {
            float at = worldZ + z;
            if (at >= clearStart && z >= clearHead)
            {
                // Next to a two-lane barrier rows keep WideGap apart, longer than a bus plus its lane change
                bool farFromLast = at - lastRow >= WideGap;
                if (lastWide && !farFromLast)
                {
                    z += Mathf.Lerp(MinGap, Mathf.Max(MinGap, 2f * averageGap - MinGap), (float)random.NextDouble());
                    continue;
                }
                lastWide = PlaceRow(container, z, allowWide && farFromLast);
                lastRow = at;
            }
            z += Mathf.Lerp(MinGap, Mathf.Max(MinGap, 2f * averageGap - MinGap), (float)random.NextDouble());
        }
    }

    // No random obstacles before this route distance (the first order keeps its opening for the set pieces).
    public void SetClearStart(float metres) => clearStart = metres;

    // One obstacle on the road at route distance 's' in 'lane' (the first order's set pieces, GDD 6.2.7): a one-lane
    // heavy barrier or a pothole. Null if there is no such prefab.
    public GameObject PlaceOnRoute(RoutePath path, Transform parent, float s, int lane, ObstacleKind kind)
    {
        random ??= new System.Random(seed);
        GameObject go = Spawn(Pick(kind == ObstacleKind.Pothole ? potholes : heavyBarriers), parent, 0f, lane, lane, kind);
        if (go == null)
            return null;
        Vector3 at = path.Sample(s, out Quaternion heading) + heading * new Vector3(lane * LaneWidth, 0f, 0f);
        go.transform.SetPositionAndRotation(at, heading);
        return go;
    }

    // Obstacle rows along an alley of 'length' metres that runs along the container's +Z.
    // World positions of the poles placed by the last PopulateAlley (alley houses with awnings keep clear of them).
    public readonly System.Collections.Generic.List<Vector3> AlleyPoles = new System.Collections.Generic.List<Vector3>();

    public void PopulateAlley(Transform container, float length)
    {
        random ??= new System.Random(seed);
        AlleyPoles.Clear();
        // Row positions first: an oncoming rider's stretch is bounded by the rows either side of its own
        var rows = new System.Collections.Generic.List<float>();
        for (float z = MinGap; z <= length - MinGap; z += AlleyRowStep + AlleyRowJitter * (float)random.NextDouble())
            rows.Add(z);
        float poleSide = random.Next(2) == 0 ? -1f : 1f;
        bool hasPole = false;
        Vector3 lastPole = Vector3.zero;
        for (int row = 0; row < rows.Count; row++)
        {
            float z = rows[row];
            if (PoleRow(row))
            {
                Vector3 at = new Vector3(poleSide * AlleyWallX, 0f, z);
                PlacePole(container, at, hasPole ? lastPole : (Vector3?)null);
                AlleyPoles.Add(container.TransformPoint(at));
                lastPole = at;
                hasPole = true;
                // Now and then someone just past the pole in its sub-lane, which the pole shuts anyway
                if (alleyPeople != null && alleyPeople.Length > 0 && random.NextDouble() < alleyPoleWalkerShare)
                    Walk(container, Pick(alleyPeople), poleSide, z + 1.5f, z + PoleWalkerReach, 0.8f, true);
                poleSide = -poleSide;
                continue;
            }
            if (random.NextDouble() < AlleyEmptyShare)
                continue;
            float side = random.Next(2) == 0 ? -1f : 1f;
            if (alleyBlocks != null && alleyBlocks.Length > 0 && random.NextDouble() < alleyBlockShare)
            {
                GameObject prefab = Pick(alleyBlocks);
                GameObject block = Spawn(prefab, container, z, 0, 0, ObstacleKind.HeavyBarrier);
                if (block != null)
                {
                    // Mirrored on the left side, so the bánh mì cart's side handle points into the alley, not the wall.
                    block.transform.SetLocalPositionAndRotation(new Vector3(side * AlleyWallX, 0f, z),
                                                                Quaternion.Euler(0f, side < 0f ? 180f : 0f, 0f));
                    AddTrigger(block, new Vector3(BlockWidth, BlockHeight, BlockLength));
                    if (!prefab.name.StartsWith("XeMayDau"))
                        PlaceVendor(container, side, z);
                }
                continue;
            }
            if (alleyRiders != null && alleyRiders.Length > 0 && random.NextDouble() < alleyOncomingShare &&
                OncomingStretch(rows, row, length, out float from, out float to))
            {
                // A local scooter coming the other way down its sub-lane, over the stretch clear of the rows either side
                Walk(container, Pick(alleyRiders), side, from, to, OncomingSpeed, false, true);
                continue;
            }
            if (alleyRiders != null && alleyRiders.Length > 0 && random.NextDouble() < alleyRiderShare)
            {
                // A local scooter rolling to and fro in this row's sub-lane: a real obstacle, and as with every row only
                // one sub-lane is taken, so the other one is always clear
                Walk(container, Pick(alleyRiders), side, z - RiderRoam, z + RiderRoam, 2f, false);
                continue;
            }
            if (alleyPeople != null && alleyPeople.Length > 0 && random.NextDouble() < alleyPersonShare)
            {
                Walk(container, Pick(alleyPeople), side, z - 3f, z + 3f, 0.8f, true);
                continue;
            }
            bool puddle = random.NextDouble() < 0.35;
            GameObject hole = PickNarrow(puddle ? puddles : potholes);
            if (hole == null)
            {
                puddle = !puddle;
                hole = PickNarrow(puddle ? puddles : potholes);
            }
            GameObject go = Spawn(hole, container, z, 0, 0, puddle ? ObstacleKind.Puddle : ObstacleKind.Pothole);
            if (go != null)
                go.transform.localPosition = new Vector3(side * AlleyLaneX, 0f, z);
        }
    }

    bool PoleRow(int row) => row % 2 == 0 && alleyPole != null;

    // The stretch an oncoming rider may use in the row 'row': from OncomingClear past the reach of the row before to
    // OncomingClear short of the reach of the row after, so whatever stands in the other sub-lane is that far away.
    bool OncomingStretch(System.Collections.Generic.List<float> rows, int row, float length, out float from, out float to)
    {
        float before = row > 0 ? rows[row - 1] + (PoleRow(row - 1) ? PoleWalkerReach : RiderRoam) : 0f;
        float after = row + 1 < rows.Count ? rows[row + 1] - (PoleRow(row + 1) ? 0f : RiderRoam) : length;
        from = before + OncomingClear;
        to = after - OncomingClear;
        return to - from >= OncomingMin;
    }

    // Someone or a scooter moving along the sub-lane on 'side' between local z 'from' and 'to' (an obstacle: hit, it
    // steps aside); 'oncoming' starts it at the far end heading toward the player.
    void Walk(Transform container, GameObject prefab, float side, float from, float to, float speed, bool bobbing,
              bool oncoming = false)
    {
        bool forward = random.Next(2) == 0;
        float start = (from + to) * 0.5f;
        if (oncoming)
        {
            forward = false;
            start = to;
        }
        GameObject go = Spawn(prefab, container, start, 0, 0, ObstacleKind.Vehicle);
        if (go == null)
            return;
        go.transform.localPosition = new Vector3(side * AlleyLaneX, 0f, start);
        go.AddComponent<Walker>().Begin(from, to, speed, forward, bobbing);
    }

    // The seller of a street cart, standing at the wall just past it and facing the alley (in the cart's sub-lane).
    void PlaceVendor(Transform container, float side, float z)
    {
        if (alleyVendors == null || alleyVendors.Length == 0)
            return;
        GameObject vendor = Spawn(Pick(alleyVendors), container, z, 0, 0, ObstacleKind.Vehicle);
        if (vendor != null)
            vendor.transform.SetLocalPositionAndRotation(new Vector3(side * AlleyWallX, 0f, z + VendorBehind),
                                                         Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f));
    }

    // An electric pole as a heavy barrier, wires across the alley at it and wires along the alley from the last pole.
    void PlacePole(Transform container, Vector3 at, Vector3? previous)
    {
        GameObject pole = Spawn(alleyPole, container, at.z, 0, 0, ObstacleKind.HeavyBarrier);
        if (pole == null)
            return;
        pole.transform.SetLocalPositionAndRotation(at, Quaternion.identity);  // cross-arms across the alley
        AddTrigger(pole, new Vector3(PoleSize, 2f, PoleSize));
        if (alleyWires == null)
            return;
        Instantiate(alleyWires, container).transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, at.z), Quaternion.identity);
        if (previous == null)
            return;
        Vector3 span = at - previous.Value;
        GameObject along = Instantiate(alleyWires, container);
        along.transform.SetLocalPositionAndRotation((at + previous.Value) * 0.5f,
                                                    Quaternion.LookRotation(span) * Quaternion.Euler(0f, -90f, 0f));
        along.transform.localScale = new Vector3(span.magnitude / WireSpan, 1f, 1f);  // the bundle runs along its local X
    }

    // Gives a prop without colliders (alley models) a trigger box of 'size' on the ground, centred on its origin;
    // cart umbrellas (about 2 m wide, 2.6 m up, above the rider) must not count.
    static void AddTrigger(GameObject go, Vector3 size)
    {
        if (go.GetComponentInChildren<Collider>() != null)
            return;
        var trigger = go.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, size.y * 0.5f, 0f);
        trigger.size = size;
    }

    // Returns true if it placed a two-lane barrier.
    bool PlaceRow(Transform container, float z, bool allowWide)
    {
        if (random.NextDouble() < potholeShare)
        {
            int lane = random.Next(-1, 2);
            Spawn(Pick(potholes), container, z, lane, lane, ObstacleKind.Pothole);
        }
        else if (allowWide && random.NextDouble() < wideShare)
        {
            int left = random.Next(-1, 1);  // blocks lanes left and left + 1
            Spawn(Pick(wideBarriers), container, z, left, left + 1, ObstacleKind.HeavyBarrier);
            return true;
        }
        else
        {
            int lane = random.Next(-1, 2);
            bool light = random.NextDouble() < lightShare;
            Spawn(Pick(light ? lightBarriers : heavyBarriers), container, z, lane, lane,
                  light ? ObstacleKind.LightBarrier : ObstacleKind.HeavyBarrier);
        }
        return false;
    }

    GameObject Pick(GameObject[] list) => list != null && list.Length > 0 ? list[random.Next(list.Length)] : null;

    // A random obstacle from 'list' no wider than AlleyMaxWidth (by its root BoxCollider), or null.
    GameObject PickNarrow(GameObject[] list)
    {
        if (list == null)
            return null;
        int start = random.Next(Mathf.Max(1, list.Length));
        for (int k = 0; k < list.Length; k++)
        {
            GameObject prefab = list[(start + k) % list.Length];
            var box = prefab != null ? prefab.GetComponent<BoxCollider>() : null;
            if (prefab != null && (box == null || box.size.x <= AlleyMaxWidth))
                return prefab;
        }
        return null;
    }

    static GameObject Spawn(GameObject prefab, Transform container, float z, int minLane, int maxLane, ObstacleKind kind)
    {
        if (prefab == null)
            return null;
        GameObject go = Instantiate(prefab, container);
        go.transform.localPosition = new Vector3((minLane + maxLane) * 0.5f * LaneWidth, 0f, z);
        var obstacle = go.AddComponent<Obstacle>();
        obstacle.kind = kind;
        obstacle.minLane = minLane;
        obstacle.maxLane = maxLane;
        return go;
    }
}
