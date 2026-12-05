using UnityEngine;

// All areas in unlock order (Quận 1, Quận 3, ...).
[CreateAssetMenu(menuName = "Chạy Đơn/Area List")]
public class AreaList : ScriptableObject
{
    public AreaData[] areas;
}
