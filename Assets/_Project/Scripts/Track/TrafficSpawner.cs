using System;
using System.Collections.Generic;
using UnityEngine;

// AI traffic around the player from the very start: a fixed pool, recycled from behind the player to ahead.
// Each vehicle type has its own cruise speed (all below the player's 11.11 m/s), varied ±10% per vehicle.
// Scooters use any lane, cars the middle and right lanes, buses the right lane (they stop at bus stops).
// No traffic near the customer's stop: vehicles that reach that point pull over at the kerb and are removed once
// behind the player. A recycled vehicle goes to a lane with nothing near its spot.
public class TrafficSpawner : MonoBehaviour
{
    [Serializable]
    public struct VehicleType
    {
        public GameObject prefab;
        [Tooltip("Cruise speed in m/s.")]
        public float speed;
        public TrafficKind kind;
        [Tooltip("Turn applied to the model so it faces +Z (the car pack's models are built along X).")]
        public float yawOffset;
        [Tooltip("How often this type is picked, relative to the others.")]
        public float weight;
    }

    [SerializeField] Transform player;
    [SerializeField] RouteBuilder route;
    [SerializeField] VehicleType[] types;
    [Tooltip("Vehicles per 100 m (4.5 quiet morning, 6 rush hour).")]
    [SerializeField] float density = 5.7f;
    [Tooltip("Glowing orange material for the blinkers of buses and trucks (none: no blinkers).")]
    [SerializeField] Material signalMaterial;
    [Tooltip("Scales every type's speed (1 quiet morning, about 0.75 rush hour).")]
    [SerializeField] float speedScale = 1f;
    [SerializeField] float spawnAhead = 220f;
    [SerializeField] float despawnBehind = 25f;
    [Tooltip("No AI right in front of the player at the start.")]
    [SerializeField] float startClear = 25f;
    [Tooltip("Traffic ends this far before the customer's stop.")]
    [SerializeField] float endClear = 80f;
    [SerializeField] int seed = 5;

    const float MinSpacing = 8f;
    const float WallReach = 9f;              // no vehicle placed level with one in each of the other two lanes
    const float WayFrom = 6f, WayTo = 45f;   // ahead of the player: some lane must be passable in this stretch
    const float SlowFor = 6f;                // m/s; slower than this (the player runs at 11) blocks a lane
    const float WayEvery = 0.25f;
    float wayIn;
    static readonly int[] AnyLane = { -1, 0, 1 }, CarLanes = { 0, 1 }, OuterLanes = { -1, 1 };
    const float BarrierFreeAhead = 45f;
    const float VanishBeforeEnd = 40f;  // vehicles leave this far before the road's end (beyond the customer)
    float vanishAt = float.PositiveInfinity;  // new vehicles go to a lane with no barrier this far ahead when one is free

    readonly List<CarFollower> cars = new List<CarFollower>();
    readonly List<VehicleType> carTypes = new List<VehicleType>();
    readonly List<float> halfLengths = new List<float>();
    System.Random random;
    IRouteFollower follower;
    float front;
    float end = float.MaxValue;

    // Traffic of the order's time slot; call before Start (the run driver does it in Awake).
    public void SetLevel(float vehiclesPer100m, float speedFactor)
    {
        density = vehiclesPer100m;
        speedScale = speedFactor;
    }

    void Start()
    {
        random = new System.Random(seed);
        follower = player.GetComponent<IRouteFollower>();
        CarFollower.Player = follower;
        CarFollower.BusStops = null;
        CarFollower.DeliverySide = 1;
        CarFollower.ParkLimit = float.PositiveInfinity;
        CarFollower.BusStopWaiting = null;
        if (route != null)
        {
            CarFollower.Route = route.Path;
            CarFollower.BusStops = route.BusStops;
            CarFollower.BusStopWaiting = route.BusStopWaiting;
            CarFollower.DeliverySide = route.DeliveryLane;
            end = route.DeliveryDistance - endClear;
            vanishAt = route.Path.Length - VanishBeforeEnd;
        }
        // Scooters already riding in the outer lanes beside and just ahead of the player at the start
        for (float b = follower.RouteDistance - 10f; b < follower.RouteDistance + startClear; b += 2.5f + 2.5f * (float)random.NextDouble())
            Spawn(b, true);
        float s = follower.RouteDistance + startClear;
        while (s < follower.RouteDistance + spawnAhead && s < end)
        {
            Spawn(s);
            s += Gap();
        }
        front = s;
        Debug.Log($"[TrafficSpawner] {cars.Count} vehicles at the start (density {density}/100 m).");
    }

    // Moves vehicles that fell behind the player to the front of the traffic; removes those that reach the far end.
    void Update()
    {
        float s = follower.RouteDistance;
        if ((wayIn -= Time.deltaTime) <= 0f)
        {
            wayIn = WayEvery;
            KeepAWayOpen(s);
        }
        front = Mathf.Max(front, s + spawnAhead * 0.6f);
        for (int i = 0; i < cars.Count; i++)
        {
            CarFollower car = cars[i];
            if (car.gameObject.activeSelf && !car.enabled)
                continue;  // on a side street, driven by JunctionTraffic
            if (!car.gameObject.activeSelf)
            {
                // A vehicle dropped from a queue comes back ahead (others stay gone: they left past the customer)
                float again = Vary(carTypes[i].speed);
                if (car.Dropped && front < end && TryLane(carTypes[i].kind, front, again, halfLengths[i], false, out int back))
                {
                    car.Dropped = false;
                    car.gameObject.SetActive(true);
                    car.Place(back, front, again);
                    front += Gap();
                }
                continue;
            }
            // Near the customer traffic just drives on (GDD: no pulling over); it leaves well past the customer
            if (car.RouteDistance >= vanishAt)
            {
                car.gameObject.SetActive(false);
                continue;
            }
            if (car.RouteDistance >= s - despawnBehind)
                continue;
            float cruise = Vary(carTypes[i].speed);
            if (front < end && TryLane(carTypes[i].kind, front, cruise, halfLengths[i], false, out int lane))
            {
                car.Place(lane, front, cruise);
                front += Gap();
            }
            else if (front >= end || car.Parked)
            {
                car.gameObject.SetActive(false);
            }
            else
            {
                front += MinSpacing;  // spot taken: try further ahead next frame
            }
        }
    }

    // A vehicle for a side street (JunctionTraffic drives it until it joins the road): made like the others but not
    // placed, its route follower off. It joins the pool, so once on the road it is recycled like any other. Null if the
    // type picked has no prefab.
    public CarFollower SpawnLoose(out float cruise, out float halfLength)
    {
        VehicleType type = PickType();
        for (int tries = 0; type.kind == TrafficKind.Bus && tries < 20; tries++)  // buses keep to their line
            type = PickType();
        cruise = Vary(type.speed);
        halfLength = 1f;
        if (type.prefab == null || type.kind == TrafficKind.Bus)
            return null;
        CarFollower car = Make(type, out halfLength);
        cars.Add(car);
        carTypes.Add(type);
        halfLengths.Add(halfLength);
        return car;
    }

    // A side-street vehicle joins the road: from now on it follows the route like the rest of the traffic.
    public static void Adopt(CarFollower car, int lane, float routeDistance, float cruise)
    {
        car.enabled = true;
        car.Place(lane, routeDistance, cruise);
    }

    // A vehicle turning off into a side street: JunctionTraffic drives it from here, then puts it away for good.
    public static void Release(CarFollower car) => car.enabled = false;

    // Root with the model (turned by yawOffset, lifted onto its wheels), the obstacle and the route follower.
    CarFollower Make(VehicleType type, out float half)
    {
        var root = new GameObject(type.prefab.name);
        root.transform.SetParent(transform, false);
        GameObject model = Instantiate(type.prefab, root.transform);
        AreaPalette.Apply(model);
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, type.yawOffset, 0f));
        Bounds body = LocalBounds(root.transform, model);
        if (type.kind != TrafficKind.Scooter && Mathf.Abs(body.min.y) > 0.01f)
        {
            model.transform.localPosition = new Vector3(0f, -body.min.y, 0f);  // car pack pivots are not at the wheels
            body.center += new Vector3(0f, -body.min.y, 0f);
        }
        half = body.extents.z;
        if (model.GetComponentInChildren<Collider>() == null)
        {
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = body.center;
            box.size = body.size;
        }
        var obstacle = root.AddComponent<Obstacle>();
        obstacle.kind = ObstacleKind.Vehicle;
        obstacle.heavy = type.kind != TrafficKind.Scooter;  // crashing into a car or bus is like a concrete block
        var car = root.AddComponent<CarFollower>();
        car.enabled = false;  // not in the traffic (CarFollower.All) until placed: an unplaced one sits at 0 m, lane 0
        car.Configure(type.kind, body.size.z);
        if (PedalAnimator.HasFrames(model))
            root.AddComponent<PedalAnimator>();
        if (car.IsLong && signalMaterial != null)
            AddBlinkers(root, car, body);
        return car;
    }

    // Four small orange lamps at the corners of a long vehicle's body, flashed by TurnSignal.
    void AddBlinkers(GameObject root, CarFollower car, Bounds body)
    {
        var signal = root.AddComponent<TurnSignal>();
        signal.car = car;
        signal.left = new Renderer[2];
        signal.right = new Renderer[2];
        float x = body.extents.x - 0.05f, y = body.min.y + 0.9f;
        for (int end = 0; end < 2; end++)
        {
            float z = body.center.z + (end == 0 ? 1f : -1f) * (body.extents.z - 0.1f);
            signal.left[end] = Lamp(root.transform, new Vector3(body.center.x - x, y, z));
            signal.right[end] = Lamp(root.transform, new Vector3(body.center.x + x, y, z));
        }
    }

    Renderer Lamp(Transform parent, Vector3 at)
    {
        GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(lamp.GetComponent<Collider>());
        lamp.name = "Blinker";
        lamp.transform.SetParent(parent, false);
        lamp.transform.localPosition = at;
        lamp.transform.localScale = Vector3.one * 0.28f;
        var r = lamp.GetComponent<Renderer>();
        r.sharedMaterial = Glow.Of(signalMaterial);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.enabled = false;
        return r;
    }

    // The player never meets a road shut side to side: if every lane just ahead has a barrier or a slow or stopped
    // vehicle, the vehicles in the best lane without a barrier (the player's own, else the nearest to it) speed off,
    // the whole queue with them. Horn or not, cooldown or not, there is always a way.
    void KeepAWayOpen(float s)
    {
        if (!follower.OnMainRoad || s >= end)
            return;
        int best = int.MinValue;
        for (int lane = -1; lane <= 1; lane++)
        {
            bool barrier = CarFollower.BarrierWithin(lane, s + WayFrom, WayTo - WayFrom);
            CarFollower slow = CarFollower.SlowestIn(lane, s + WayFrom, s + WayTo);
            if (!barrier && (slow == null || slow.Speed >= SlowFor))
                return;  // this lane is open
            if (!barrier && (best == int.MinValue || Mathf.Abs(lane - follower.Lane) < Mathf.Abs(best - follower.Lane)))
                best = lane;
        }
        if (best == int.MinValue)
            return;  // barriers in every lane: never built that way (ObstacleSpawner keeps a lane free)
        foreach (CarFollower car in CarFollower.All)
            if (car.Lane == best && car.RouteDistance > s + 2f && car.RouteDistance < s + WayTo + 20f && car.Speed < SlowFor)
                car.ClearWay();
    }

    // A random lane allowed for 'kind' and free at route distance s for a vehicle at 'speed', if any.
    bool TryLane(TrafficKind kind, float s, float speed, float half, bool outerOnly, out int lane)
    {
        int[] lanes = outerOnly ? OuterLanes : kind == TrafficKind.Scooter ? AnyLane : CarLanes;
        int first = random.Next(lanes.Length);
        for (int pass = 0; pass < 2; pass++)  // first a lane with no barrier coming up, then any free one
            for (int k = 0; k < lanes.Length; k++)
            {
                lane = lanes[(first + k) % lanes.Length];
                if ((pass > 0 || !CarFollower.BarrierWithin(lane, s, BarrierFreeAhead)) && CarFollower.SpotClear(lane, s, speed, half) &&
                    !CarFollower.WallAt(lane, s, WallReach))
                    return true;
            }
        lane = 0;
        return false;
    }

    // A new vehicle at route distance s, in a free lane; none if every allowed lane is taken there. The model sits
    // under a root that carries the AI, turned by the type's yawOffset; a model without colliders gets a trigger box.
    // 'besideStart': a scooter in an outer lane (the player starts in the middle one).
    void Spawn(float routeDistance, bool besideStart = false)
    {
        VehicleType type = PickType();
        for (int tries = 0; besideStart && type.kind != TrafficKind.Scooter && tries < 20; tries++)
            type = PickType();
        if (besideStart && type.kind != TrafficKind.Scooter)
            return;
        if (type.prefab == null)
            return;
        float cruise = Vary(type.speed);
        CarFollower car = Make(type, out float half);
        if (!TryLane(type.kind, routeDistance, cruise, half, besideStart, out int lane))
        {
            Destroy(car.gameObject);
            return;
        }
        car.enabled = true;  // joins the traffic only now, in its lane
        car.Place(lane, routeDistance, cruise);
        cars.Add(car);
        carTypes.Add(type);
        halfLengths.Add(half);
    }

    // Box around the model's renderers in the root's space (the root is still at rest when this runs).
    // Assumes the spawner sits at the world origin with no rotation (vehicles are its children).
    static Bounds LocalBounds(Transform root, GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(new Vector3(0f, 0.8f, 0f), new Vector3(0.8f, 1.6f, 2f));
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers)
            b.Encapsulate(r.bounds);
        b.center = root.InverseTransformPoint(b.center);
        return b;
    }

    // A type at random by weight (a weight of 0 or less counts as 1).
    VehicleType PickType()
    {
        float total = 0f;
        foreach (VehicleType t in types)
            total += t.weight > 0f ? t.weight : 1f;
        float pick = (float)random.NextDouble() * total;
        foreach (VehicleType t in types)
        {
            pick -= t.weight > 0f ? t.weight : 1f;
            if (pick < 0f)
                return t;
        }
        return types[types.Length - 1];
    }

    float Gap() => 100f / Mathf.Max(density, 0.1f) * (0.8f + 0.4f * (float)random.NextDouble());  // fairly even spacing
    float Vary(float speed) => speed * speedScale * (0.9f + 0.2f * (float)random.NextDouble());
}
