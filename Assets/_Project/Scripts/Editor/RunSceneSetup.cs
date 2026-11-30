using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Rebuilds the Run scene: player scooter with swipe lanes, chase camera, morning light and an endless street.
public static class RunSceneSetup
{
    const string ScenePath = "Assets/Scenes/Run.unity";
    const string Prefabs = "Assets/_Project/Prefabs";

    static readonly string[] Houses = { "Pho/NhaOng_1", "Pho/NhaOng_2", "Pho/NhaOng_3", "Pho/NhaOng_4", "Pho/NhaOng_5",
                                        "Pho/NhaOng_6", "Pho/NhaOng_7", "Pho/NhaOng_8", "Pho/NhaTret_1", "Pho/NhaTret_2",
                                        "Pho/NhaGara_1", "Pho/NhaGara_2", "Pho/NhaO_1", "Pho/NhaO_2", "Pho/KhachSan_Mini",
                                        "Pho/BietThu_HienDai", "Pho/ChungCu_Cu" };
    static readonly string[] TallProps = { "Pho/CayXanh_1", "Pho/CayMe", "Pho/CotDien", "Pho/CayXanh_2", "Pho/BienDung_SimThe",
                                           "Pho/CaySao_Cao", "Pho/BienDung_Photo" };
    static readonly string[] ShortProps = { "Pho/BienHopDen_Pho", "Pho/BienChuA_BanhMi", "Pho/BienHopDen_CaPhe",
                                            "Pho/BienChuA_TraSua", "Pho/BienHopDen_ComTam", "Pho/BienHopDen_GoiDau" };

    [MenuItem("Chạy Đơn/Build Run Scene")]
    static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play mode before building a scene.");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !EditorUtility.DisplayDialog("Build Run Scene", "Replace the content of Run.unity?", "Replace", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Load after NewScene: opening a scene unloads assets loaded before it.
        var morning = AssetDatabase.LoadAssetAtPath<LightingPreset>("Assets/_Project/Data/Lighting/Lighting_QuietMorning.asset");

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.farClipPlane = 250f;
        var chase = cam.gameObject.AddComponent<ChaseCamera>();

        var lighting = new GameObject("Lighting").AddComponent<LightingController>();
        lighting.sun = sun;
        lighting.targetCamera = cam;
        lighting.preset = morning;

        // Player: controller on the root, scooter model as a child so the animator can lean it.
        var player = new GameObject("Player").AddComponent<VehicleController>();
        var animator = player.gameObject.AddComponent<VehicleAnimator>();
        GameObject model = LightingSetup.Place("XeShipper/XeShipper", Vector3.zero, Quaternion.identity, player.transform);
        Transform anchor = new GameObject("CameraAnchor").transform;
        Set(animator, "model", model != null ? model.transform : null);
        Set(player, "cameraAnchor", anchor);
        chase.target = anchor;

        var track = new GameObject("Track").AddComponent<SegmentSpawner>();
        Set(track, "player", player.transform);
        Set(track, "road", Load("Duong/DuongLon_100m"));
        SetArray(track, "houses", Houses);
        SetArray(track, "tallProps", TallProps);
        SetArray(track, "shortProps", ShortProps);

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        lighting.Apply();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[RunSceneSetup] Built Run.unity. Press Play here; swipe or press A/D to change lanes.");
    }

    static GameObject Load(string prefab)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{prefab}.prefab");
        if (asset == null)
            Debug.LogWarning($"[RunSceneSetup] Prefab not found: {prefab}");
        return asset;
    }

    // Writes a private [SerializeField] reference.
    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(Object target, string field, string[] prefabs)
    {
        var so = new SerializedObject(target);
        SerializedProperty list = so.FindProperty(field);
        list.arraySize = prefabs.Length;
        for (int i = 0; i < prefabs.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = Load(prefabs[i]);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
