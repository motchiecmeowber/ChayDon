using UnityEngine;

// A street orders are delivered to (GDD 5.x). Its key for the Memory Card is area + street, so a street of the same
// name in another area is a different entry. Cards and questions are added to it in a later step.
[CreateAssetMenu(menuName = "Chạy Đơn/Street")]
public class StreetData : ScriptableObject
{
    [Tooltip("Area (map) the street belongs to, e.g. Quận 1.")]
    public string area;
    public string streetName;
    [Tooltip("House numbers used for addresses on this street.")]
    public Vector2Int houseNumbers = new Vector2Int(1, 200);

    public string Key => $"{area}/{streetName}";
}
