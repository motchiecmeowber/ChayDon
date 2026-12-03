using UnityEngine;

// The customer's stop at the end of the route (DiemGiao): near it the scooter pulls over into the lane on the house's side by itself,
// then ArrivedAtCustomer is raised once it stands still.
public class DeliveryStop : MonoBehaviour
{
    [SerializeField] RouteBuilder route;
    [SerializeField] VehicleController vehicle;
    [Tooltip("Metres before the stop where the scooter takes over and brakes.")]
    [SerializeField] float approach = 60f;

    bool approaching, arrived;

    void Update()
    {
        if (arrived || route == null || vehicle == null || !vehicle.enabled)
            return;
        if (!approaching && !vehicle.OnShortcut && vehicle.RouteDistance >= route.DeliveryDistance - approach)
        {
            approaching = true;
            vehicle.PullOver(route.DeliveryDistance, route.DeliveryLane);
            EventBus.Publish(new CustomerApproaching());
        }
        if (approaching && vehicle.Stopped)
        {
            arrived = true;
            EventBus.Publish(new ArrivedAtCustomer());
        }
    }
}
