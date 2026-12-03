using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Android Back (Escape in the Editor) presses 'press' of the panel opened last, so Back closes the top panel first.
public class BackButton : MonoBehaviour
{
    static readonly List<BackButton> open = new List<BackButton>();

    public Button press;

    void OnEnable() => open.Add(this);
    void OnDisable() => open.Remove(this);

    void Update()
    {
        if (open.Count == 0 || open[open.Count - 1] != this)
            return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && press.IsInteractable())
            press.onClick.Invoke();
    }
}
