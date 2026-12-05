using System.Collections.Generic;
using UnityEngine;

// Pedalling for AI bicycles: the model has one child mesh per crank angle (BanDap_00..11, built in Blender);
// only the frame for the current angle is shown. Cadence follows the bicycle's speed.
[RequireComponent(typeof(CarFollower))]
public class PedalAnimator : MonoBehaviour
{
    const string FramePrefix = "BanDap_";
    const float WheelRadius = 0.33f, GearRatio = 2.5f;  // crank turns 1 / 2.5 as fast as the wheel

    readonly List<GameObject> frames = new List<GameObject>();
    CarFollower car;
    float angle;
    int shown = -1;

    // True if the model has pedalling frames, so the spawner only adds this where it is needed.
    public static bool HasFrames(GameObject root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith(FramePrefix))
                return true;
        return false;
    }

    void Awake()
    {
        car = GetComponent<CarFollower>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith(FramePrefix))
                frames.Add(t.gameObject);
        frames.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        foreach (GameObject f in frames)
            f.SetActive(false);
    }

    void Update()
    {
        if (frames.Count == 0)
            return;
        angle += car.Speed / WheelRadius / GearRatio * Time.deltaTime;
        int index = Mathf.FloorToInt(Mathf.Repeat(angle, 2f * Mathf.PI) / (2f * Mathf.PI) * frames.Count) % frames.Count;
        if (index == shown)
            return;
        if (shown >= 0)
            frames[shown].SetActive(false);
        frames[index].SetActive(true);
        shown = index;
    }
}
