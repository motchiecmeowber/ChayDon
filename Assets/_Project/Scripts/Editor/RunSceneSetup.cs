using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Rebuilds the Run scene: scooter with swipe lanes, cargo, hits and horn, chase camera, morning light, a route with bends,
// corner buildings and alley shortcuts, obstacles, AI traffic and the customer's stop, HUD with the route map and a
// temporary run driver. Also creates the three MVP cargo assets and the commit-line material if missing.
public static class RunSceneSetup
{
    const string ScenePath = "Assets/Scenes/Run.unity";
    const string Prefabs = "Assets/_Project/Prefabs";
    const string CargoFolder = "Assets/_Project/Data/Cargo";

    static readonly string[] Potholes = { "VatCan/OGa_1", "VatCan/OGa_2", "VatCan/OGa_Cum" };
    static readonly string[] LightBarriers = { "VatCan/RaoChan_SocDo", "VatCan/NonGiaoThong" };
    static readonly string[] HeavyBarriers = { "VatCan/LoCot_1Lan" };
    static readonly string[] WideBarriers = { "VatCan/LoCot_2Lan" };
    static readonly string[] GentleBends = { "Duong/DuongLon_CongTrai_30", "Duong/DuongLon_CongPhai_30" };
    static readonly string[] SharpBends = { "Duong/DuongLon_CongTrai_90", "Duong/DuongLon_CongPhai_90" };
    static readonly string[] Puddles = { "VatCan/VungNuoc_Nho", "VatCan/VungNuoc_Lon" };
    static readonly string[] ParkedScooters = { "Hem/XeMayDau_1", "Hem/XeMayDau_2" };
    // Alley blocks: parked scooters and street carts, about 0.7–1.3 m wide, placed against a wall.
    static readonly string[] AlleyBlocks = { "Hem/XeMayDau_1", "Hem/XeMayDau_2", "Hem/XeBanhMi", "Hem/XeNuocMia",
                                             "Hem/XeHuTieu", "Hem/XeTraiCay" };
    static readonly string[] AlleyMouths = { "Duong/DuongLon_100m_HemTrai", "Duong/DuongLon_100m_HemPhai" };
    static readonly string[] AlleyBends = { "Duong/Hem_CongTrai_45", "Duong/Hem_CongPhai_45" };
    // Alley houses: only ones with nothing in front reaching into the alley (no parked scooters, tables, barber
    // chairs, goods or hanging snacks), so both alley sub-lanes stay clear.
    static readonly string[] AlleyHouses = { "Hem/NhaHem_1", "Hem/NhaHem_2", "Hem/NhaHem_3", "Hem/NhaHem_4", "Hem/NhaHem_5",
                                             "Hem/NhaHem_Co", "Hem/NhaHem_Tret_1", "Hem/NhaHem_Tret_2" };
    const string CommitLinePath = "Assets/_Project/Art/Materials/M_CommitLine.mat";
    const string PaletteMaterialPath = "Assets/_Project/Art/Materials/M_Palette_LowPoly.mat";
    static readonly Vector2 YellowCell = new Vector2(0.6875f, 0.6875f);  // centre of palette cell 21 "vang" (8 x 8 grid)
    // AI vehicle types and cruise speeds in m/s (all below the player's 11.11).
    static readonly (string prefab, float speed)[] Traffic =
    {
        ("XeAI/XeDap_1", 3.5f), ("XeAI/XeDap_2", 3.5f), ("XeAI/XeBaGac_1", 4f), ("XeAI/XeBaGac_2", 4f),
        ("XeAI/XeChoHang_1", 4.5f), ("XeAI/XeChoHang_2", 4.5f),
        ("XeAI/XeHaiNguoi_A1", 5.5f), ("XeAI/XeHaiNguoi_B1", 5.5f), ("XeAI/XeSo_A1", 6f), ("XeAI/XeSo_A2", 6f),
        ("XeAI/XeSo_B1", 6f), ("XeAI/XeSo_B2", 6f), ("XeAI/XeMayAI_1", 6.5f), ("XeAI/XeMayAI_2", 6.5f),
        ("XeAI/XeTayGaLon_1", 7.5f), ("XeAI/XeTayGaLon_2", 7.5f), ("XeAI/XeShipperKhac_1", 8.5f), ("XeAI/XeShipperKhac_2", 8.5f),
    };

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
        CreateCargo();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Load after NewScene: opening a scene unloads assets loaded before it.
        var morning = AssetDatabase.LoadAssetAtPath<LightingPreset>("Assets/_Project/Data/Lighting/Lighting_QuietMorning.asset");
        var coffee = AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/CaPheSuaDa.asset");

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

        // Hits: the model owns the trigger and kinematic Rigidbody, so the sensor sits on it.
        var cargo = player.gameObject.AddComponent<CargoComponent>();
        Set(cargo, "cargo", coffee);
        var mount = model != null ? model.GetComponent<AttachPoints>()?.Get("DiemGanThung") : null;
        Set(cargo, "mount", mount);
        var collisions = player.gameObject.AddComponent<CollisionHandler>();
        Set(collisions, "cargo", cargo);
        if (model != null)
            model.AddComponent<HitSensor>();
        var feedback = player.gameObject.AddComponent<HitFeedback>();
        Set(feedback, "chase", chase);
        var horn = player.gameObject.AddComponent<HornEmitter>();

        var traffic = new GameObject("Traffic").AddComponent<TrafficSpawner>();
        Set(traffic, "player", player.transform);
        SetTraffic(traffic);

        var obstacles = new GameObject("Obstacles").AddComponent<ObstacleSpawner>();
        SetArray(obstacles, "potholes", Potholes);
        SetArray(obstacles, "lightBarriers", LightBarriers);
        SetArray(obstacles, "heavyBarriers", HeavyBarriers);
        SetArray(obstacles, "wideBarriers", WideBarriers);
        SetArray(obstacles, "puddles", Puddles);
        SetArray(obstacles, "alleyBlocks", AlleyBlocks);
        Set(obstacles, "alleyPole", Load("Pho/CotDien"));
        Set(obstacles, "alleyWires", Load("Hem/DayDien_Hem"));

        // Route: straights and bends ending at the customer's branch; the scooter and traffic follow its centre line.
        var track = new GameObject("Track").AddComponent<RouteBuilder>();
        Set(track, "player", player.transform);
        Set(track, "straight", Load("Duong/DuongLon_100m"));
        SetArray(track, "gentleBends", GentleBends);
        SetArray(track, "sharpBends", SharpBends);
        Set(track, "branchEnd", Load("Duong/DuongLon_CuoiNhanh_30m"));
        SetArray(track, "alleyMouths", AlleyMouths);
        Set(track, "alleyStraight", Load("Duong/Hem_50m"));
        SetArray(track, "alleyBends", AlleyBends);
        Set(track, "alleyGate", Load("Hem/CongHem"));
        Set(track, "mouthMirror", Load("Hem/GuongCauLoi"));
        SetArray(track, "parkedScooters", ParkedScooters);
        SetArray(track, "alleyHouses", AlleyHouses);
        Set(track, "commitLine", CommitLineMaterial());
        SetArray(track, "houses", Houses);
        SetArray(track, "tallProps", TallProps);
        SetArray(track, "shortProps", ShortProps);
        SetFolder(track, "cornerHouses", "PhoGoc");
        Set(track, "customerHouse", Load("Pho/NhaOng_4"));
        Set(track, "flag", Load("DiaDiem/CoDich"));
        Set(track, "obstacles", obstacles);
        Set(player, "route", track);
        Set(traffic, "route", track);
        var stop = player.gameObject.AddComponent<DeliveryStop>();
        Set(stop, "route", track);
        Set(stop, "vehicle", player);

        // HUD and a temporary run driver (order clock, Q%, cancel and restart) until the Delivery module.
        var hudAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/UI/Hud.prefab");
        var hud = hudAsset != null ? ((GameObject)PrefabUtility.InstantiatePrefab(hudAsset)).GetComponent<Hud>() : null;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var timer = new GameObject("OrderTimer").AddComponent<OrderTimer>();
        var session = timer.gameObject.AddComponent<RunSession>();
        Set(session, "hud", hud);
        Set(session, "timer", timer);
        Set(session, "cargo", cargo);
        Set(session, "vehicle", player);
        Set(session, "horn", horn);
        var mapFeed = timer.gameObject.AddComponent<RouteMapFeed>();
        Set(mapFeed, "route", track);
        Set(mapFeed, "hud", hud);
        Set(mapFeed, "player", player.transform);

        lighting.Apply();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[RunSceneSetup] Built Run.unity. Press Play here; swipe or press A/D to change lanes.");
    }

    // Cargo data from GDD tables 3.2 and 3.3; never overwrites an existing asset.
    static void CreateCargo()
    {
        System.IO.Directory.CreateDirectory(CargoFolder);
        CreateCargo("CaPheSuaDa", "Cà phê sữa đá", 720f, 0.10f, 8f, 3f, 220f, 25, 10, "KhayLy", "CaPhe", "Nguyen", "HuMotPhan", "SapHong", 2);
        CreateCargo("BoHoa", "Bó hoa", 0f, 0.20f, 15f, 5f, 325f, 40, 16, "GioSau", "BoHoa", "Nguyen", "HuMotPhan", "SapHong", 1);
        CreateCargo("DoGom", "Đồ gốm", 0f, 0.25f, 20f, 6f, 435f, 60, 24, "ThungHang", "BinhGom", "Nguyen", "Nut", "Vo", 1);
        AssetDatabase.SaveAssets();
    }

    static void CreateCargo(string file, string name, float decay, float jolt, float hit, float pothole, float time,
                            int pay, int exp, string carrier, string item, string good, string worn, string bad, int count)
    {
        string path = $"{CargoFolder}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<CargoData>(path) != null)
            return;
        var c = ScriptableObject.CreateInstance<CargoData>();
        c.displayName = name;
        c.decayTime = decay;
        c.joltSensitivity = jolt;
        c.hitDamage = hit;
        c.potholeDamage = pothole;
        c.timeLimit = time;
        c.basePay = pay;
        c.baseExp = exp;
        c.carrier = Load($"XeShipper/{carrier}");
        c.stages = new[] { Load($"HangHoa/{item}_{good}"), Load($"HangHoa/{item}_{worn}"), Load($"HangHoa/{item}_{bad}") };
        c.count = count;
        AssetDatabase.CreateAsset(c, path);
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

    static void SetTraffic(TrafficSpawner target)
    {
        var so = new SerializedObject(target);
        SerializedProperty list = so.FindProperty("types");
        list.arraySize = Traffic.Length;
        for (int i = 0; i < Traffic.Length; i++)
        {
            SerializedProperty item = list.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("prefab").objectReferenceValue = Load(Traffic[i].prefab);
            item.FindPropertyRelative("speed").floatValue = Traffic[i].speed;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Commit-line material: the palette material reading only the "vang" cell (palette colour standard); created once,
    // refreshed from the palette material and saved on every build.
    static Material CommitLineMaterial()
    {
        var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
        if (palette == null)
        {
            Debug.LogWarning("[RunSceneSetup] Palette material missing; run Chạy Đơn/Build Prefabs From Models first.");
            return null;
        }
        var m = AssetDatabase.LoadAssetAtPath<Material>(CommitLinePath);
        bool created = m == null;
        if (created)
            m = new Material(palette);
        else
        {
            m.shader = palette.shader;  // CopyPropertiesFromMaterial keeps the old shader
            m.CopyPropertiesFromMaterial(palette);  // follow palette changes
        }
        m.SetTextureScale("_BaseMap", Vector2.zero);  // every UV maps to one texel
        m.SetTextureOffset("_BaseMap", YellowCell);
        if (created)
        {
            PrefabBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(CommitLinePath).Replace('\\', '/'));
            AssetDatabase.CreateAsset(m, CommitLinePath);
        }
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    // Fills an array with every prefab in a Prefabs subfolder.
    static void SetFolder(Object target, string field, string folder)
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { $"{Prefabs}/{folder}" });
        if (guids.Length == 0)
            Debug.LogWarning($"[RunSceneSetup] No prefabs in {Prefabs}/{folder}; run Chạy Đơn/Build Prefabs From Models first.");
        var so = new SerializedObject(target);
        SerializedProperty list = so.FindProperty(field);
        list.arraySize = guids.Length;
        for (int i = 0; i < guids.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[i]));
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
