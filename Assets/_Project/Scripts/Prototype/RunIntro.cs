using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Before the countdown (GDD 6.2): a quick cut to the cargo's shop, where the owner speaks while the camera looks at the
// shop, then the HUD route map grows to the middle of the screen and shows the whole route for a moment. A tap skips
// each part.
public class RunIntro : MonoBehaviour
{
    const float ShopTime = 2.8f, OverviewTime = 2.5f, FadeTime = 0.3f, GrowTime = 0.35f;
    const float OverviewScale = 2.2f, OverviewStep = 25f, OverviewAlpha = 0.92f;

    [SerializeField] ChaseCamera chase;
    [SerializeField] RouteBuilder route;
    [SerializeField] Popups popups;
    [SerializeField] Hud hud;

    public IEnumerator Play(string shopName, string owner, string ownerLine)
    {
        if (route.ShopPoint != null)
            yield return ShopScene(shopName, owner, ownerLine);
        if (hud != null && hud.map != null)
            yield return Overview();
    }

    IEnumerator ShopScene(string shopName, string owner, string ownerLine)
    {
        Transform t = chase.transform;
        yield return popups.Fade(1f, FadeTime, $"Tới {shopName}");
        chase.enabled = false;
        Vector3 eye = route.Path.Sample(6f, out Quaternion heading) + heading * new Vector3(-1f, 2.2f, 0f);
        t.SetPositionAndRotation(eye, Quaternion.LookRotation(route.ShopPoint.position + Vector3.up * 1.8f - eye));
        yield return popups.Fade(0f, FadeTime, null);
        popups.Speak(owner, ownerLine);
        yield return Hold(ShopTime);
        popups.Show(null);
        yield return popups.Fade(1f, FadeTime, null);
        chase.enabled = true;
        yield return popups.Fade(0f, FadeTime, null);
    }

    // The HUD map card moves to the middle, grows and frames the whole route, then goes back to its corner.
    IEnumerator Overview()
    {
        var card = (RectTransform)hud.map.transform;
        Vector2 cornerPivot = card.pivot;
        SetPivot(card, new Vector2(0.5f, 0.5f));  // grow from the card's middle, so it sits in the screen's middle
        Vector3 cornerScale = card.localScale;
        Vector3 cornerPos = card.position;
        var points = new System.Collections.Generic.List<Vector3>();  // from the start to the customer, no further
        for (float s = 0f; s < route.DeliveryDistance; s += OverviewStep)
            points.Add(route.Path.Sample(s, out Quaternion _));
        points.Add(route.Path.Sample(route.DeliveryDistance, out Quaternion _));
        var background = card.GetComponent<UnityEngine.UI.Image>();
        Color cornerColor = background != null ? background.color : Color.clear;
        hud.map.SetOverview(points);
        Vector3 middle = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, cornerPos.z);
        Color solid = cornerColor;
        solid.a = OverviewAlpha;
        yield return Grow(card, cornerPos, middle, cornerScale, cornerScale * OverviewScale, background, cornerColor, solid);
        yield return Hold(OverviewTime);
        yield return Grow(card, middle, cornerPos, cornerScale * OverviewScale, cornerScale, background, solid, cornerColor);
        SetPivot(card, cornerPivot);
        hud.map.SetOverview(null);
    }

    // Changes the pivot without moving the card.
    static void SetPivot(RectTransform card, Vector2 pivot)
    {
        Vector2 shift = Vector2.Scale(pivot - card.pivot, card.rect.size);
        card.pivot = pivot;
        card.anchoredPosition += shift;
    }

    // Moves and scales the card, and blends its background from 'fromColor' to 'toColor' (more opaque in the middle).
    static IEnumerator Grow(RectTransform card, Vector3 fromPos, Vector3 toPos, Vector3 fromScale, Vector3 toScale,
                            UnityEngine.UI.Image background, Color fromColor, Color toColor)
    {
        float k = 0f;
        while (k < 1f)
        {
            k = Mathf.Min(1f, k + Time.unscaledDeltaTime / GrowTime);
            float s = k * k * (3f - 2f * k);
            card.position = Vector3.Lerp(fromPos, toPos, s);
            card.localScale = Vector3.Lerp(fromScale, toScale, s);
            if (background != null)
                background.color = Color.Lerp(fromColor, toColor, s);
            yield return null;
        }
    }

    // Waits 'seconds' or until a tap (not the tap still down from the button that started this).
    public static IEnumerator Hold(float seconds)
    {
        yield return null;
        for (float waited = 0f; waited < seconds; waited += Time.unscaledDeltaTime)
        {
            Pointer pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
                yield break;
            yield return null;
        }
    }
}
