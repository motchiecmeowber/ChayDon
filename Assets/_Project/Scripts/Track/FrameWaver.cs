using System.Collections.Generic;
using UnityEngine;

// Waving: the model has one child mesh per arm pose (Vay_0..3, built in Blender); they are shown in turn.
public class FrameWaver : MonoBehaviour
{
    const string FramePrefix = "Vay_";
    const float FramesPerSecond = 6f;

    readonly List<GameObject> frames = new List<GameObject>();
    float time;
    int shown = -1;

    void Awake()
    {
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
        time += Time.deltaTime;
        int index = Mathf.FloorToInt(time * FramesPerSecond) % frames.Count;
        if (index == shown)
            return;
        if (shown >= 0)
            frames[shown].SetActive(false);
        frames[index].SetActive(true);
        shown = index;
    }
}
