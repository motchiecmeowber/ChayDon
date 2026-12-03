using System;
using UnityEngine;
using UnityEngine.EventSystems;

// A horizontal swipe across this panel turns a page: right to left = next (+1), left to right = previous (-1).
public class SwipePager : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    const float Threshold = 0.08f;  // share of screen width

    public event Action<int> Swiped;

    Vector2 start;

    public void OnBeginDrag(PointerEventData e) => start = e.position;
    public void OnDrag(PointerEventData e) { }

    public void OnEndDrag(PointerEventData e)
    {
        float dx = e.position.x - start.x;
        if (Mathf.Abs(dx) > Threshold * Screen.width)
            Swiped?.Invoke(dx < 0f ? 1 : -1);
    }
}
