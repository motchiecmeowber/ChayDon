using UnityEngine;

// Fills a street segment with potholes and barriers (GDD 4.1): rows at least 17 m apart, one lane always free.
// Alleys: rows about 20 m apart, one obstacle per row in one of the two sub-lanes (±0.85 m). Every other row is an
// electric pole against a wall (sides alternating), joined to the next by wires along the alley and with wires across
// to the houses; the rows between hold a pothole or small puddle (only ones narrow enough to pass beside), a parked
// scooter or street cart against a wall, or nothing. Poles, scooters and carts count as heavy barriers.
public class ObstacleSpawner : MonoBehaviour
{
    const float RiderMargin = 12f;  // alley riders stay this far from the alley's ends
    const float WideGap = 32f;  // rows next to a two-lane barrier: bus (about 12 m) plus room to change lane
    const float MinGap = 17f, LaneWidth = 3f, AlleyRowStep = 18f, AlleyRowJitter = 4f, AlleyEmptyShare = 0.3f;
    const float WireSpan = 5.2f;  // length of the wire bundle model
    const float AlleyLaneX = 0.85f, AlleyMaxWidth = 1.7f;  // same sub-lanes as VehicleController; widest that leaves room
    const float AlleyWallX = 1.1f;                          // centre of a parked scooter or cart, against the wall
    const float BlockWidth = 1.2f, BlockHeight = 1.4f, BlockLength = 1.4f;  // trigger box of alley blocks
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

    // Obstacle rows along an alley of 'length' metres that runs along the container's +Z.
    // World positions of the poles placed by the last PopulateAlley (alley houses with awnings keep clear of them).
    public readonly System.Collections.Generic.List<Vector3> AlleyPoles = new System.Collections.Generic.List<Vector3>();

    public void PopulateAlley(Transform container, float length)
    {
        random ??= new System.Random(seed);
        AlleyPoles.Clear();
        float poleSide = random.Next(2) == 0 ? -1f : 1f;
        bool hasPole = false;
        Vector3 lastPole = Vector3.zero;
        int row = 0;
        for (float z = MinGap; z <= length - MinGap; z += AlleyRowStep + AlleyRowJitter * (float)random.NextDouble(), row++)
        {
            if (row % 2 == 0 && alleyPole != null)
            {
                Vector3 at = new Vector3(poleSide * AlleyWallX, 0f, z);
                PlacePole(container, at, hasPole ? lastPole : (Vector3?)null);
                AlleyPoles.Add(container.TransformPoint(at));
                lastPole = at;
                hasPole = true;
                poleSide = -poleSide;
                continue;
            }
            if (random.NextDouble() < AlleyEmptyShare)
                continue;
            float side = random.Next(2) == 0 ? -1f : 1f;
            if (alleyBlocks != null && alleyBlocks.Length > 0 && random.NextDouble() < alleyBlockShare)
            {
                GameObject block = Spawn(Pick(alleyBlocks), container, z, 0, 0, ObstacleKind.HeavyBarrier);
                if (block != null)
                {
                    // Mirrored on the left side, so the bánh mì cart's side handle points into the alley, not the wall.
                    block.transform.SetLocalPositionAndRotation(new Vector3(side * AlleyWallX, 0f, z),
                                                                Quaternion.Euler(0f, side < 0f ? 180f : 0f, 0f));
                    AddTrigger(block, new Vector3(BlockWidth, BlockHeight, BlockLength));
                }
                continue;
            }
            if (alleyPeople != null && alleyPeople.Length > 0 && random.NextDouble() < alleyPersonShare)
            {
                GameObject person = Spawn(Pick(alleyPeople), container, z, 0, 0, ObstacleKind.Vehicle);
                if (person != null)
                {
                    person.transform.localPosition = new Vector3(side * AlleyLaneX, 0f, z);
                    person.AddComponent<Walker>().Begin(z - 3f, z + 3f, 0.8f, random.Next(2) == 0);
                }
                continue;
            }
            bool puddle = random.NextDouble() < 0.35;
            GameObject prefab = PickNarrow(puddle ? puddles : potholes);
            if (prefab == null)
            {
                puddle = !puddle;
                prefab = PickNarrow(puddle ? puddles : potholes);
            }
            GameObject go = Spawn(prefab, container, z, 0, 0, puddle ? ObstacleKind.Puddle : ObstacleKind.Pothole);
            if (go != null)
                go.transform.localPosition = new Vector3(side * AlleyLaneX, 0f, z);
        }
        PlaceAlleyRiders(container, length);
    }

    // Locals riding up or down the middle of the alley (decoration: the player's sub-lanes at ±0.85 m stay clear, and
    // they keep away from the mouths, where the player crosses the middle).
    void PlaceAlleyRiders(Transform container, float length)
    {
        if (alleyRiders == null || alleyRiders.Length == 0 || length < 2f * RiderMargin + 10f)
            return;
        int count = 1 + random.Next(2);
        for (int i = 0; i < count; i++)
        {
            GameObject prefab = Pick(alleyRiders);
            if (prefab == null)
                continue;
            float z = RiderMargin + (float)random.NextDouble() * (length - 2f * RiderMargin);
            GameObject rider = Instantiate(prefab, container);
            rider.transform.localPosition = new Vector3(0f, 0f, z);
            foreach (Obstacle o in rider.GetComponentsInChildren<Obstacle>())
                Destroy(o);
            rider.AddComponent<Walker>().Begin(RiderMargin, length - RiderMargin, 3f + (float)random.NextDouble(),
                                               random.Next(2) == 0, false);
        }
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
