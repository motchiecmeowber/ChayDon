using System.Collections.Generic;
using UnityEngine;

// Endless straight street: a pool of 100 m segments (road, houses, sidewalk props) moved ahead of the player.
public class SegmentSpawner : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] GameObject road;
    [SerializeField] GameObject[] houses;
    [SerializeField] GameObject[] tallProps;
    [SerializeField] GameObject[] shortProps;
    [Tooltip("Optional: refills each segment's obstacles when it is placed.")]
    [SerializeField] ObstacleSpawner obstacles;
    [SerializeField] float segmentLength = 100f;
    [Tooltip("Segments kept in front of the player.")]
    [SerializeField] int ahead = 3;
    [SerializeField] int seed = 7;

    // Facade line, prop setback and sidewalk height, as in the road model.
    const float FacadeX = 6.5f, PropDepth = 1.4f, SidewalkY = 0.25f;

    readonly Queue<Transform> segments = new Queue<Transform>();
    System.Random random;
    float nextZ;

    void Start()
    {
        random = new System.Random(seed);
        for (int i = 0; i < ahead + 2; i++)
        {
            segments.Enqueue(Build(i, nextZ));
            nextZ += segmentLength;
        }
    }

    // Moves the segment behind the player to the front once it is out of view.
    void Update()
    {
        if (player == null)
            return;
        Transform first = segments.Peek();
        if (player.position.z - (first.position.z + segmentLength) < segmentLength * 0.5f)
            return;
        segments.Dequeue();
        first.position = new Vector3(0f, 0f, nextZ);
        Refill(first);
        nextZ += segmentLength;
        segments.Enqueue(first);
    }

    Transform Build(int index, float z)
    {
        Transform root = new GameObject($"Segment {index}").transform;
        root.SetParent(transform, false);
        root.localPosition = new Vector3(0f, 0f, z);
        Instantiate(road, root);
        PlaceRow(root, 1f);
        PlaceRow(root, -1f);
        new GameObject("Obstacles").transform.SetParent(root, false);
        Refill(root);
        return root;
    }

    void Refill(Transform segment)
    {
        if (obstacles != null)
            obstacles.Populate(segment.Find("Obstacles"), segment.position.z, segmentLength);
    }

    // One row of houses along a side (1 right, -1 left); tall props only where nothing overhangs the sidewalk.
    void PlaceRow(Transform parent, float side)
    {
        Quaternion houseRotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
        Quaternion propRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);  // canopies lean over the road
        float z = 0f;
        for (int tries = 0; tries < 40 && segmentLength - z >= 4f; tries++)
        {
            GameObject house = houses[random.Next(houses.Length)];
            var frontage = house.GetComponent<StreetFrontage>();
            float width = frontage != null && frontage.width > 0f ? Mathf.Round(frontage.width * 2f) / 2f : 4f;
            if (z + width > segmentLength)
                continue;
            float middle = z + width / 2f;
            Spawn(house, parent, new Vector3(side * FacadeX, SidewalkY, middle), houseRotation);
            Vector3 propPosition = new Vector3(side * (FacadeX - PropDepth), SidewalkY, middle);
            if (frontage == null || frontage.AllowsTallProps)
                Spawn(tallProps[random.Next(tallProps.Length)], parent, propPosition, propRotation);
            else if (random.Next(2) == 0)
                Spawn(shortProps[random.Next(shortProps.Length)], parent, propPosition, propRotation);
            z += width;
        }
    }

    static void Spawn(GameObject prefab, Transform parent, Vector3 localPosition, Quaternion localRotation)
    {
        if (prefab != null)
            Instantiate(prefab, parent).transform.SetLocalPositionAndRotation(localPosition, localRotation);
    }
}
