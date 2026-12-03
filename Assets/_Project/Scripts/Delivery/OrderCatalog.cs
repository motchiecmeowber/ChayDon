using UnityEngine;

// Everything orders are made from: the cargo types and the streets of the current area.
[CreateAssetMenu(menuName = "Chạy Đơn/Order Catalog")]
public class OrderCatalog : ScriptableObject
{
    public CargoData[] cargos;
    public StreetData[] streets;
}
