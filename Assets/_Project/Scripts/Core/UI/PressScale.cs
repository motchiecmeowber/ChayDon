using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Touch feedback for a button: it shrinks a little while pressed and springs back (mobile style, no hover state),
// with a click.
[RequireComponent(typeof(Selectable))]
public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    const float Pressed = 0.94f, Speed = 18f;

    Selectable selectable;
    float target = 1f;

    void Awake() => selectable = GetComponent<Selectable>();

    void OnDisable()
    {
        target = 1f;
        transform.localScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (!selectable.IsInteractable())
            return;
        target = Pressed;
        AudioManager.Play(Sfx.Button, 0.7f);
    }

    public void OnPointerUp(PointerEventData e) => target = 1f;
    public void OnPointerExit(PointerEventData e) => target = 1f;

    void Update()
    {
        float s = Mathf.MoveTowards(transform.localScale.x, target, Speed * Time.unscaledDeltaTime * (1f - Pressed) * 4f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
