using UnityEngine;

// Sizes the map's scroll content to the picture's height (from its width and shape) plus room under it, so the
// Chạy đơn button of the lowest area can scroll fully into view.
[ExecuteAlways]
public class MapContentFit : MonoBehaviour
{
    public RectTransform picture;   // top-stretched child holding the map picture and the areas
    public float aspect = 1080f / 2340f;
    public float bottomRoom = 100f;

    void LateUpdate()
    {
        var content = (RectTransform)transform;
        float h = content.rect.width / aspect;
        if (!Mathf.Approximately(picture.sizeDelta.y, h))
            picture.sizeDelta = new Vector2(0f, h);
        float total = h + bottomRoom;
        if (!Mathf.Approximately(content.sizeDelta.y, total))
            content.sizeDelta = new Vector2(content.sizeDelta.x, total);
    }
}
