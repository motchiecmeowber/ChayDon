using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Traffic at the side streets (RouteBuilder.SideStreets) as the player comes near. Where a side street merges in, a few
// vehicles queue at its mouth, each waits for a gap and turns into the nearest lane: they join the traffic, so the road
// ahead is busier. Where one splits off, vehicles in the nearest lane turn into it and are gone: the road ahead is
// quieter. The vehicles are the spawner's own (SpawnLoose, Adopt, Release).
public class JunctionTraffic : MonoBehaviour
{
    const float Trigger = 150f;        // starts this far before the junction
    const float StopLine = 7f;         // the queue's head waits this far up the side street
    const float QueueGap = 7f;
    const float LaneOffset = 3f;       // right-hand lane of the side street, from its centre line
    const float StreetSpeed = 6f, TurnSpeed = 5f;
    const float MergeAhead = 10f;      // a merging vehicle joins the lane this far past the junction's middle
    const float PlayerClear = 22f;     // ... and never with the player this close to that spot
    const float SplitFrom = 70f, SplitTurn = 3f, GoneAt = 45f;  // picks leavers this far before; turns; vanishes up the street

    [SerializeField] RouteBuilder route;
    [SerializeField] TrafficSpawner traffic;
    [SerializeField] Transform player;
    [Tooltip("Vehicles per side street (set by the run for its time slot).")]
    [SerializeField] int perStreet = 3;

    IRouteFollower follower;
    int next;  // first side street not started yet

    // Vehicles per side street for this run's time slot; call before Start.
    public void SetVehicles(int count) => perStreet = count;

    void Start()
    {
        follower = player != null ? player.GetComponent<IRouteFollower>() : null;
        if (route == null || traffic == null || follower == null)
            enabled = false;
    }

    void Update()
    {
        IReadOnlyList<RouteBuilder.SideStreet> streets = route.SideStreets;
        while (next < streets.Count && follower.RouteDistance > streets[next].Distance - Trigger)
        {
            RouteBuilder.SideStreet street = streets[next++];
            StartCoroutine(street.Merge ? Merge(street) : Split(street));
        }
    }

    // ---------- merging in ----------

    IEnumerator Merge(RouteBuilder.SideStreet street)
    {
        Vector3 inward = -street.Outward, right = Vector3.Cross(Vector3.up, inward);
        Vector3 Spot(float d) => street.Mouth + street.Outward * d + right * LaneOffset;  // d: metres up the side street
        var queue = new List<(CarFollower car, float cruise, float half)>();
        for (int i = 0; i < perStreet; i++)
        {
            CarFollower car = traffic.SpawnLoose(out float cruise, out float half);
            if (car == null)
                continue;
            car.transform.SetPositionAndRotation(Spot(StopLine + i * QueueGap), Quaternion.LookRotation(inward));
            queue.Add((car, cruise, half));
        }
        int lane = street.Side;
        float joinAt = street.Distance + MergeAhead, wait = 0f;
        while (queue.Count > 0)
        {
            queue.RemoveAll(q => q.car == null);
            for (int k = 0; k < queue.Count; k++)  // each moves up to its place in the queue
                Step(queue[k].car.transform, Spot(StopLine + k * QueueGap), inward, StreetSpeed);
            wait -= Time.deltaTime;
            if (queue.Count == 0 || wait > 0f || (queue[0].car.transform.position - Spot(StopLine)).sqrMagnitude > 0.25f)
            {
                yield return null;
                continue;
            }
            // The head turns in once the nearest lane has a gap and the player is clear of the spot
            var head = queue[0];
            float p = follower.RouteDistance;
            bool playerNear = follower.Lane == lane && p > joinAt - PlayerClear && p < joinAt + 4f;
            if (!playerNear && CarFollower.SpotClear(lane, joinAt, head.cruise, head.half))
            {
                queue.RemoveAt(0);
                StartCoroutine(TurnIn(head.car, Spot(StopLine), lane, joinAt, head.cruise));
                wait = 1.2f;
            }
            yield return null;
        }
    }

    // One frame's move toward a spot, facing 'facing' once there (queued vehicles).
    static void Step(Transform t, Vector3 to, Vector3 facing, float speed)
    {
        Vector3 step = Vector3.MoveTowards(t.position, to, speed * Time.deltaTime) - t.position;
        t.position += step;
        t.rotation = Quaternion.LookRotation(step.sqrMagnitude > 1e-6f ? step : facing);
    }

    IEnumerator TurnIn(CarFollower car, Vector3 from, int lane, float joinAt, float cruise)
    {
        Vector3 Lane(float s) => route.Path.Sample(s, out Quaternion h) + h * new Vector3(lane * LaneOffset, 0f, 0f);
        Vector3 corner = route.Path.Sample(joinAt - MergeAhead, out Quaternion _);
        Vector3 c1 = Vector3.Lerp(from, corner, 0.55f);
        Vector3 c2 = Lane(joinAt - 5f);
        yield return Curve(car.transform, from, c1, c2, Lane(joinAt), TurnSpeed);
        if (car != null)
            TrafficSpawner.Adopt(car, lane, joinAt, cruise);
    }

    // ---------- splitting off ----------

    IEnumerator Split(RouteBuilder.SideStreet street)
    {
        int lane = street.Side, left = perStreet;
        var leaving = new HashSet<CarFollower>();
        Vector3 right = Vector3.Cross(Vector3.up, street.Outward);
        Vector3 Spot(float d) => street.Mouth + street.Outward * d + right * LaneOffset;
        while (follower.RouteDistance < street.Distance + 5f && (left > 0 || leaving.Count > 0))
        {
            foreach (CarFollower car in CarFollower.All.ToArray())
            {
                if (car.Parked || car.Kind == TrafficKind.Bus)
                    continue;
                float d = street.Distance - car.RouteDistance;
                if (leaving.Contains(car))
                {
                    if (d <= SplitTurn)  // at the corner: off the road, along a curve into the side street
                    {
                        leaving.Remove(car);
                        TrafficSpawner.Release(car);
                        StartCoroutine(TurnOut(car, Spot(4f), Spot(12f), Spot(GoneAt), Mathf.Max(TurnSpeed, car.Speed * 0.6f)));
                    }
                    continue;
                }
                if (left <= 0 || d < SplitTurn + 4f || d > SplitFrom)
                    continue;
                if (car.Lane == lane)
                {
                    leaving.Add(car);  // already beside the side street: it will turn
                    left--;
                }
                else if (car.Lane == 0 && Random.value < 0.02f)
                {
                    car.Swerve(lane, true);  // the middle lane moves over first, when there is room
                }
            }
            yield return null;
        }
    }

    IEnumerator TurnOut(CarFollower car, Vector3 c2, Vector3 end, Vector3 gone, float speed)
    {
        Transform t = car.transform;
        Vector3 from = t.position, c1 = from + t.forward * 5f;
        yield return Curve(t, from, c1, c2, end, speed);
        yield return Drive(t, gone, StreetSpeed);
        if (car != null)
            car.gameObject.SetActive(false);  // gone for good (not dropped, so the spawner does not bring it back)
    }

    // ---------- moving along a line or a curve, facing the way it goes ----------

    static IEnumerator Drive(Transform t, Vector3 to, float speed)
    {
        while (t != null && (t.position - to).sqrMagnitude > 0.01f)
        {
            Vector3 step = Vector3.MoveTowards(t.position, to, speed * Time.deltaTime) - t.position;
            if (step.sqrMagnitude > 1e-6f)
                t.rotation = Quaternion.LookRotation(step);
            t.position += step;
            yield return null;
        }
    }

    static IEnumerator Curve(Transform t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float speed)
    {
        float length = 0f;
        Vector3 last = a;
        for (int i = 1; i <= 20; i++)
        {
            Vector3 p = Bezier(a, b, c, d, i / 20f);
            length += Vector3.Distance(last, p);
            last = p;
        }
        for (float s = 0f; s < length && t != null; s += speed * Time.deltaTime)
        {
            float k = s / length;
            t.position = Bezier(a, b, c, d, k);
            Vector3 ahead = Bezier(a, b, c, d, Mathf.Min(1f, k + 0.02f)) - t.position;
            if (ahead.sqrMagnitude > 1e-6f)
                t.rotation = Quaternion.LookRotation(ahead);
            yield return null;
        }
    }

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float k)
    {
        float u = 1f - k;
        return u * u * u * a + 3f * u * u * k * b + 3f * u * k * k * c + k * k * k * d;
    }
}
