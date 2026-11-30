using System;
using System.Collections.Generic;
using UnityEngine;

// AI scooters around the player from the very start: a fixed pool, recycled from behind the player to ahead.
// Each vehicle type has its own cruise speed (all below the player's 11.11 m/s), varied ±10% per vehicle.
public class TrafficSpawner : MonoBehaviour
{
    [Serializable]
    public struct VehicleType
    {
        public GameObject prefab;
        [Tooltip("Cruise speed in m/s.")]
        public float speed;
    }

    [SerializeField] Transform player;
    [SerializeField] VehicleType[] types;
    [Tooltip("Vehicles per 100 m (GDD 3.4: 3 quiet morning, 4 rush hour).")]
    [SerializeField] float density = 3f;
    [Tooltip("Scales every type's speed (1 quiet morning, about 0.75 rush hour).")]
    [SerializeField] float speedScale = 1f;
    [SerializeField] float spawnAhead = 220f;
    [SerializeField] float despawnBehind = 25f;
    [Tooltip("No AI right in front of the player at the start.")]
    [SerializeField] float startClear = 25f;
    [SerializeField] int seed = 5;

    readonly List<CarFollower> cars = new List<CarFollower>();
    readonly List<float> baseSpeeds = new List<float>();
    System.Random random;
    float frontZ;

    void Start()
    {
        random = new System.Random(seed);
        CarFollower.Player = player;
        float z = player.position.z + startClear;
        while (z < player.position.z + spawnAhead)
        {
            Spawn(z);
            z += Gap();
        }
        frontZ = z;
    }

    // Moves scooters that fell behind the player to the front of the traffic.
    void Update()
    {
        float limit = player.position.z - despawnBehind;
        frontZ = Mathf.Max(frontZ, player.position.z + spawnAhead * 0.6f);
        for (int i = 0; i < cars.Count; i++)
        {
            if (cars[i].transform.position.z > limit)
                continue;
            cars[i].Place(random.Next(-1, 2), frontZ, Vary(baseSpeeds[i]));
            frontZ += Gap();
        }
    }

    void Spawn(float z)
    {
        VehicleType type = types[random.Next(types.Length)];
        GameObject go = Instantiate(type.prefab, transform);
        var obstacle = go.AddComponent<Obstacle>();
        obstacle.kind = ObstacleKind.Vehicle;
        var car = go.AddComponent<CarFollower>();
        if (PedalAnimator.HasFrames(go))
            go.AddComponent<PedalAnimator>();
        car.Place(random.Next(-1, 2), z, Vary(type.speed));
        cars.Add(car);
        baseSpeeds.Add(type.speed);
    }

    float Gap() => 100f / Mathf.Max(density, 0.1f) * (0.6f + 0.8f * (float)random.NextDouble());
    float Vary(float speed) => speed * speedScale * (0.9f + 0.2f * (float)random.NextDouble());
}
