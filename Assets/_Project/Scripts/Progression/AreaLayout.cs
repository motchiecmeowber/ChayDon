using UnityEngine;

// How an area's main road looks (GDD 6.1.2): its houses, sidewalk trees and signs, and how often a landmark, villa or
// park takes one side of a straight. Empty lists keep the run scene's own (Quận 1); an area without a layout keeps all.
[CreateAssetMenu(menuName = "Chạy Đơn/Area Layout")]
public class AreaLayout : ScriptableObject
{
    [Tooltip("Row houses along the main road (empty: the scene's).")]
    public GameObject[] houses;
    [Tooltip("Tall sidewalk props: trees, poles, standing signs; repeat one to make it more frequent (empty: the scene's).")]
    public GameObject[] tallProps;
    [Tooltip("Big buildings behind a 32 m front garden (empty: the scene's).")]
    public GameObject[] landmarksLarge;
    [Tooltip("Villas and garden houses behind a 20 m front garden (empty: the scene's).")]
    public GameObject[] landmarksSmall;
    [Range(0f, 1f)] public float landmarkShare = 0.22f;
    [Tooltip("Odds of each kind when a straight gets one: big building, villa, tower, park.")]
    public int large = 2, small = 1, tower = 1, park = 2;
    [Tooltip("A fence along the sidewalk in front of each villa's garden, with a gate in the middle.")]
    public bool fencedVillas;
    [Range(0f, 1f)] public float eateryShare = 0.18f;
}
