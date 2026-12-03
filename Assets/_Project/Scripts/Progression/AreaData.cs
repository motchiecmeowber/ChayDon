using UnityEngine;

// One area of the map (GDD 4.x): its order catalog (cargos, streets) and its place in the unlock order.
[CreateAssetMenu(menuName = "Chạy Đơn/Area")]
public class AreaData : ScriptableObject
{
    public string id = "Q1";
    public string displayName = "Quận 1";
    [Tooltip("Unlock order k (GDD formula unlock): 0 = open from the start.")]
    public int order;
    public OrderCatalog catalog;
}
