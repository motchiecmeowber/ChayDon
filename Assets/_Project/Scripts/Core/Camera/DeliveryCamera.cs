using UnityEngine;

// At the customer's door: as the scooter pulls over the last metres, the camera leaves the chase view and swings to
// the road side ahead of them, a three-quarter view that frames the shipper and the waving customer together (the
// greeting and the question follow). Smooth over BlendTime; the chase camera stays off for the rest of the run.
public class DeliveryCamera : MonoBehaviour
{
    const float StartBefore = 14f;  // starts when the scooter is this far from its stop
    const float BlendTime = 1.4f;
    const float Across = 5.5f, Ahead = 4.5f, Up = 2.4f, LookUp = 1.1f;  // framing, from the middle of the pair

    [SerializeField] ChaseCamera chase;
    [SerializeField] RouteBuilder route;
    [SerializeField] VehicleController vehicle;

    float blend = -1f;  // < 0: not started
    Vector3 fromPosition;
    Quaternion fromRotation;

    void LateUpdate()
    {
        if (route == null || vehicle == null || route.CustomerSpot == null)
            return;
        if (blend < 0f)
        {
            if (!vehicle.PullingOver || route.DeliveryDistance - vehicle.RouteDistance > StartBefore)
                return;
            blend = 0f;
            fromPosition = transform.position;
            fromRotation = transform.rotation;
            if (chase != null)
                chase.enabled = false;
        }
        blend = Mathf.Min(1f, blend + Time.deltaTime / BlendTime);
        float k = Mathf.SmoothStep(0f, 1f, blend);
        Frame(out Vector3 position, out Quaternion rotation);
        transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, position, k), Quaternion.Slerp(fromRotation, rotation, k));
    }

    // Between the scooter and the customer, pulled back across the road and a little ahead, looking at both.
    void Frame(out Vector3 position, out Quaternion rotation)
    {
        Vector3 shipper = vehicle.transform.position, customer = route.CustomerSpot.position;
        Vector3 middle = (shipper + customer) * 0.5f;
        Vector3 across = customer - shipper;
        across.y = 0f;
        across = across.sqrMagnitude > 0.01f ? across.normalized : vehicle.transform.right;
        Vector3 forward = vehicle.transform.forward;
        position = middle - across * Across + forward * Ahead + Vector3.up * Up;
        rotation = Quaternion.LookRotation(middle + Vector3.up * LookUp - position);
    }
}
