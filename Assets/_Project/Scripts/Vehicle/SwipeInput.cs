using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Turns horizontal swipes (or A/D, arrow keys) into lane steps; one step per swipe, UI and screen edges ignored.
// Only a press that starts while this component runs can swipe (a finger still down from a restart tap cannot).
public class SwipeInput : MonoBehaviour
{
    [Tooltip("Swipe length for one lane step, as a fraction of screen width.")]
    [SerializeField] float threshold = 0.06f;

    // -1 left, +1 right.
    public event Action<int> Swiped;

    Vector2 pressStart;
    bool used = true;  // no swipe until a fresh press

    void OnEnable() => used = true;

    void Update()
    {
        if (Time.timeScale <= 0f)  // paused
            return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
                Swiped?.Invoke(-1);
            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                Swiped?.Invoke(1);
        }

        Pointer pointer = Pointer.current;
        if (pointer == null)
            return;
        if (pointer.press.wasPressedThisFrame)
        {
            pressStart = pointer.position.ReadValue();
            used = UiPointer.IsOverUi(pressStart) || UiPointer.IsAtEdge(pressStart);
        }
        else if (pointer.press.isPressed && !used)
        {
            float dx = pointer.position.ReadValue().x - pressStart.x;
            if (Mathf.Abs(dx) > threshold * Screen.width)
            {
                used = true;
                Swiped?.Invoke(dx > 0f ? 1 : -1);
            }
        }
    }
}
