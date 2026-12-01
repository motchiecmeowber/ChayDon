using System;
using System.Collections.Generic;
using UnityEngine;

// AI scooters around the player from the very start: a fixed pool, recycled from behind the player to ahead.
// Each vehicle type has its own cruise speed (all below the player's 11.11 m/s), varied ±10% per vehicle.
// No traffic near the customer's stop: scooters past that point are parked out of sight.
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
    [SerializeField] RouteBuilder route;
    [SerializeField] VehicleType[] types;
    [Tooltip("Vehicles per 100 m (GDD 3.4: 3 quiet morning, 4 rush hour).")]
    [SerializeField] float density = 3f;
    [Tooltip("Scales every type's speed (1 quiet morning, about 0.75 rush hour).")]
    [SerializeField] float speedScale = 1f;
    [SerializeField] float spawnAhead = 220f;
    [SerializeField] float despawnBehind = 25f;
    [Tooltip("No AI right in front of the player at the start.")]
    [SerializeField] float startClear = 25f;
    [Tooltip("Traffic ends this far before the customer's stop.")]
    [SerializeField] float endClear = 80f;
    [SerializeField] int seed = 5;

    readonly List<CarFollower> cars = new List<CarFollower>();
    readonly List<float> baseSpeeds = new List<float>();
    System.Random random;
    IRouteFollower follower;
    float front;
    float end = float.MaxValue;

    void Start()
    {
        random = new System.Random(seed);
        follower = player.GetComponent<IRouteFollower>();
        CarFollower.Player = follower;
        if (route != null)
        {
            CarFollower.Route = route.Path;
            end = route.DeliveryDistance - endClear;
        }
        float s = follower.RouteDistance + startClear;
        while (s < follower.RouteDistance + spawnAhead && s < end)
        {
            Spawn(s);
            s += Gap();
        }
        front = s;
    }

    // Moves scooters that fell behind the player to the front of the traffic; parks those past the end.
    void Update()
    {
        float s = follower.RouteDistance;
        front = Mathf.Max(front, s + spawnAhead * 0.6f);
        for (int i = 0; i < cars.Count; i++)
        {
            CarFollower car = cars[i];
            if (!car.gameObject.activeSelf)
                continue;
            bool behind = car.RouteDistance < s - despawnBehind;
            if (!behind && car.RouteDistance < end)
                continue;
            if (front < end)
            {
                car.Place(random.Next(-1, 2), front, Vary(baseSpeeds[i]));
                front += Gap();
            }
            else
            {
                car.gameObject.SetActive(false);
            }
        }
    }

    void Spawn(float routeDistance)
    {
        VehicleType type = types[random.Next(types.Length)];
        GameObject go = Instantiate(type.prefab, transform);
        var obstacle = go.AddComponent<Obstacle>();
        obstacle.kind = ObstacleKind.Vehicle;
        var car = go.AddComponent<CarFollower>();
        if (PedalAnimator.HasFrames(go))
            go.AddComponent<PedalAnimator>();
        car.Place(random.Next(-1, 2), routeDistance, Vary(type.speed));
        cars.Add(car);
        baseSpeeds.Add(type.speed);
    }

    float Gap() => 100f / Mathf.Max(density, 0.1f) * (0.6f + 0.8f * (float)random.NextDouble());
    float Vary(float speed) => speed * speedScale * (0.9f + 0.2f * (float)random.NextDouble());
}
