using System.Collections.Generic;
using UnityEngine;

// Centre line of a route as straight and circular pieces, measured in metres from the start.
// Sample(s) gives the position, heading and signed curvature (1/R, + = turning right) at any distance.
public class RoutePath
{
    struct Piece
    {
        public float start;     // route distance where the piece begins
        public float length;
        public Vector3 origin;  // start position
        public float yaw;       // start heading in degrees
        public float turn;      // 1 right, -1 left, 0 straight
        public float radius;
        public Vector3 center;
    }

    readonly List<Piece> pieces = new List<Piece>();

    public float Length { get; private set; }

    // Adds a piece between two poses; a heading change makes it a circular arc.
    public void Add(Vector3 from, float fromYaw, Vector3 to, float toYaw)
    {
        var p = new Piece { start = Length, origin = from, yaw = fromYaw };
        float delta = Mathf.DeltaAngle(fromYaw, toYaw);
        float chord = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
        if (Mathf.Abs(delta) < 0.5f)
        {
            p.length = chord;
        }
        else
        {
            p.turn = Mathf.Sign(delta);
            p.radius = chord / (2f * Mathf.Sin(Mathf.Abs(delta) * 0.5f * Mathf.Deg2Rad));
            p.length = p.radius * Mathf.Abs(delta) * Mathf.Deg2Rad;
            p.center = from + Quaternion.Euler(0f, fromYaw, 0f) * Vector3.right * (p.radius * p.turn);
        }
        pieces.Add(p);
        Length += p.length;
    }

    // Centre-line position at distance s (clamped to the route), with heading and signed curvature.
    public Vector3 Sample(float s, out Quaternion heading, out float curvature)
    {
        Piece p = pieces[Find(s)];
        float d = Mathf.Clamp(s - p.start, 0f, p.length);
        if (p.turn == 0f)
        {
            heading = Quaternion.Euler(0f, p.yaw, 0f);
            curvature = 0f;
            return p.origin + heading * Vector3.forward * d;
        }
        float turned = d / p.radius * Mathf.Rad2Deg * p.turn;
        heading = Quaternion.Euler(0f, p.yaw + turned, 0f);
        curvature = p.turn / p.radius;
        return p.center + Quaternion.Euler(0f, turned, 0f) * (p.origin - p.center);
    }

    public Vector3 Sample(float s, out Quaternion heading) => Sample(s, out heading, out _);

    // Index of the piece containing distance s.
    int Find(float s)
    {
        int lo = 0, hi = pieces.Count - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (pieces[mid].start <= s)
                lo = mid;
            else
                hi = mid - 1;
        }
        return lo;
    }
}

// Something that moves along the route: distance from the start and sideways offset from the centre line.
public interface IRouteFollower
{
    float RouteDistance { get; }
    float LateralOffset { get; }

    // Lane being driven or moved to (-1 left, 0 middle, 1 right).
    int Lane { get; }

    // True while the player has asked to turn into the next alley (swiped toward it from the lane beside it).
    bool WantsAlley { get; }

    // False while in an alley; RouteDistance then is only an estimate along the main road.
    bool OnMainRoad { get; }
}
