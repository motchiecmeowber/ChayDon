using UnityEngine;

// Fills a street segment with potholes and barriers (GDD 4.1): rows at least 17 m apart, one lane always free.
public class ObstacleSpawner : MonoBehaviour
{
    const float MinGap = 17f, LaneWidth = 3f;

    [SerializeField] GameObject[] potholes;
    [Tooltip("Light one-lane barriers that get knocked away (cones, plastic barriers).")]
    [SerializeField] GameObject[] lightBarriers;
    [Tooltip("Heavy one-lane barriers that stay put (concrete blocks).")]
    [SerializeField] GameObject[] heavyBarriers;
    [Tooltip("Heavy barriers blocking two lanes.")]
    [SerializeField] GameObject[] wideBarriers;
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

    // Replaces the obstacles in 'container' for a segment starting at worldZ.
    public void Populate(Transform container, float worldZ, float length)
    {
        random ??= new System.Random(seed);
        for (int i = container.childCount - 1; i >= 0; i--)
            Destroy(container.GetChild(i).gameObject);

        float averageGap = 100f / Mathf.Max(rowsPer100m, 0.1f);
        float z = MinGap * 0.5f;
        while (z < length)
        {
            if (worldZ + z >= clearStart)
                PlaceRow(container, z);
            z += Mathf.Lerp(MinGap, Mathf.Max(MinGap, 2f * averageGap - MinGap), (float)random.NextDouble());
        }
    }

    void PlaceRow(Transform container, float z)
    {
        if (random.NextDouble() < potholeShare)
        {
            int lane = random.Next(-1, 2);
            Spawn(Pick(potholes), container, z, lane, lane, ObstacleKind.Pothole);
        }
        else if (random.NextDouble() < wideShare)
        {
            int left = random.Next(-1, 1);  // blocks lanes left and left + 1
            Spawn(Pick(wideBarriers), container, z, left, left + 1, ObstacleKind.HeavyBarrier);
        }
        else
        {
            int lane = random.Next(-1, 2);
            bool light = random.NextDouble() < lightShare;
            Spawn(Pick(light ? lightBarriers : heavyBarriers), container, z, lane, lane,
                  light ? ObstacleKind.LightBarrier : ObstacleKind.HeavyBarrier);
        }
    }

    GameObject Pick(GameObject[] list) => list != null && list.Length > 0 ? list[random.Next(list.Length)] : null;

    static void Spawn(GameObject prefab, Transform container, float z, int minLane, int maxLane, ObstacleKind kind)
    {
        if (prefab == null)
            return;
        GameObject go = Instantiate(prefab, container);
        go.transform.localPosition = new Vector3((minLane + maxLane) * 0.5f * LaneWidth, 0f, z);
        var obstacle = go.AddComponent<Obstacle>();
        obstacle.kind = kind;
        obstacle.minLane = minLane;
        obstacle.maxLane = maxLane;
    }
}
