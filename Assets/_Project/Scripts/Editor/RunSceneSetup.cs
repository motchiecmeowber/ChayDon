using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Rebuilds the Run scene: scooter with swipe lanes, cargo, hits and horn, chase camera, morning light, a route with bends,
// corner buildings and alley shortcuts, obstacles, AI traffic and the customer's stop, HUD with the route map and a
// temporary run driver. Also creates the three MVP cargo assets and the commit-line material if missing.
public static class RunSceneSetup
{
    const string ScenePath = "Assets/Scenes/Run.unity";
    const string Prefabs = "Assets/_Project/Prefabs";
    const string CargoFolder = "Assets/_Project/Data/Cargo";
    const string StreetFolder = "Assets/_Project/Data/Streets/Quan1";
    const string CatalogPath = "Assets/_Project/Data/OrderCatalog.asset";
    const string Area = "Quận 1";
    const string AreasPath = "Assets/_Project/Data/Areas.asset";
    const string Q3Folder = "Assets/_Project/Data/Streets/Quan3";
    const string Q3CatalogPath = "Assets/_Project/Data/OrderCatalog_Q3.asset";
    // Quận 3, MVP minimum (GDD 7.4): real street names, no cards or questions yet (mở rộng), so no quiz there.
    static readonly (string file, string name)[] Q3Streets =
    {
        ("VoVanTan", "Võ Văn Tần"), ("NamKyKhoiNghia", "Nam Kỳ Khởi Nghĩa"), ("LyChinhThang", "Lý Chính Thắng"),
        ("TranQuocThao", "Trần Quốc Thảo"), ("NguyenDinhChieu", "Nguyễn Đình Chiểu"),
        ("CachMangThangTam", "Cách Mạng Tháng Tám"), ("BaHuyenThanhQuan", "Bà Huyện Thanh Quan"), ("KyDong", "Kỳ Đồng"),
    };

    // The 12 MVP streets of Quận 1 (GDD 5.x, "Khách quen ứng với từng đường"): asset name, street name.
    static readonly (string file, string name)[] Streets =
    {
        ("LeDuan", "Lê Duẩn"), ("LyTuTrong", "Lý Tự Trọng"), ("Pasteur", "Pasteur"), ("LeLoi", "Lê Lợi"),
        ("DongKhoi", "Đồng Khởi"), ("NguyenHue", "Nguyễn Huệ"), ("HaiBaTrung", "Hai Bà Trưng"), ("HamNghi", "Hàm Nghi"),
        ("TonDucThang", "Tôn Đức Thắng"), ("TranHungDao", "Trần Hưng Đạo"), ("PhamNguLao", "Phạm Ngũ Lão"),
        ("ThaiVanLung", "Thái Văn Lung"),
    };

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
    // Alley houses, with the small shops and eateries of an alley among them (coffee, cơm tấm, barber, repairs, grocery)
    static readonly string[] AlleyHouses = { "Hem/NhaHem_1", "Hem/NhaHem_2", "Hem/NhaHem_3", "Hem/NhaHem_4", "Hem/NhaHem_5",
                                             "Hem/NhaHem_Co", "Hem/NhaHem_Tret_1", "Hem/NhaHem_Tret_2",
                                             "Hem/HemQuan_CaPhe", "Hem/HemQuan_CaPhe_MaiBang", "Hem/HemQuan_ComTam",
                                             "Hem/HemQuan_ComTam_Rong", "Hem/HemQuan_ComTam_Tret", "Hem/HemTiem_CatToc",
                                             "Hem/HemTiem_CatToc_MaiBang", "Hem/HemTiem_SuaXe", "Hem/HemTiem_SuaXe_Tret",
                                             "Hem/HemTiem_TapHoa", "Hem/HemTiem_TapHoa_Tret" };
    const string CommitLinePath = "Assets/_Project/Art/Materials/M_CommitLine.mat";
    const string PaletteMaterialPath = "Assets/_Project/Art/Materials/M_Palette_LowPoly.mat";
    const string BeaconPath = "Assets/_Project/Art/Materials/M_Beacon.mat";
    const string PalettePath = "Assets/_Project/Art/Materials/M_Palette_LowPoly.mat";
    const string Q3PalettePath = "Assets/_Project/Art/Materials/M_Palette_District3.mat";  // GDD 7.4: Quận 3's colours
    const string Q3LayoutPath = "Assets/_Project/Data/Layout_Q3.asset";
    // Quận 3 (GDD 6.1.2): French villas and low houses behind fences, streets shaded by rows of tall trees, few shophouses.
    static readonly string[] Q3Houses = { "Pho/NhaTret_1", "Pho/NhaTret_2", "Pho/NhaO_1", "Pho/NhaO_2", "Pho/NhaGara_1",
                                          "Pho/NhaGara_2", "Pho/BietThu_HienDai", "Pho/KhachSan_Mini", "Pho/NhaOng_6", "Pho/NhaOng_7" };
    static readonly string[] Q3TallProps = { "Pho/CayDau_Cao", "Pho/CaySao_Cao", "Pho/CayDau_Cao", "Pho/CaySao_Cao", "Pho/CayXanh_1",
                                             "Pho/CayXanh_2", "Pho/CayMe", "Pho/CotDien" };
    static readonly string[] Q3Large = { "Pho/ToaNha_PhapThuoc", "Pho/BaoTang", "Pho/TruongHoc", "Pho/BenhVien" };
    static readonly string[] Q3Small = { "Pho/BietThu_Phap", "Pho/BietThu_Phap_2", "Pho/BietThu_Phap_3", "Pho/BietThu_Phap_4",
                                         "Pho/NhaSanVuon", "Pho/NhaSanVuon_2" };
    const string GroundPath = "Assets/_Project/Art/Materials/M_Ground.mat";
    static readonly Vector2 OrangeCell = new Vector2(0.8125f, 0.6875f);    // palette cell 22 "cam"
    static readonly Vector2 SidewalkCell = new Vector2(0.0625f, 0.3125f);  // palette cell 40 "via_he"
    static readonly Vector2 YellowCell = new Vector2(0.6875f, 0.6875f);  // centre of palette cell 21 "vang" (8 x 8 grid)
    // AI two-wheelers and three-wheelers: cruise speed in m/s (all below the player's 11.11) and how common each is
    // among them (plain scooters most, bicycles and cargo three-wheelers few).
    static readonly (string prefab, float speed, float weight)[] Traffic =
    {
        ("XeAI/XeDap_1", 3.5f, 0.4f), ("XeAI/XeDap_2", 3.5f, 0.4f), ("XeAI/XeBaGac_1", 4f, 0.2f), ("XeAI/XeBaGac_2", 4f, 0.2f),
        ("XeAI/XeChoHang_1", 4.5f, 0.35f), ("XeAI/XeChoHang_2", 4.5f, 0.35f),
        ("XeAI/XeHaiNguoi_A1", 5.5f, 0.4f), ("XeAI/XeHaiNguoi_B1", 5.5f, 1.2f), ("XeAI/XeSo_A1", 6f, 1.5f),
        ("XeAI/XeSo_A2", 6f, 1.5f), ("XeAI/XeSo_B1", 6f, 1.5f), ("XeAI/XeSo_B2", 6f, 1.5f), ("XeAI/XeMayAI_1", 6.5f, 1.5f),
        ("XeAI/XeMayAI_2", 6.5f, 1.5f), ("XeAI/XeTayGaLon_1", 7.5f, 1f), ("XeAI/XeTayGaLon_2", 7.5f, 1f),
        ("XeAI/XeShipperKhac_1", 8.5f, 0.5f), ("XeAI/XeShipperKhac_2", 8.5f, 0.5f),
    };
    // Cars, trucks and buses from the Low Poly Cars pack (Asset Store, not in git): speed in m/s. Every model of the pack
    // is built along X with its front at −X in the source file, which is +X once Unity imports it, so all are turned
    // −90° to face +Z (checked on side renders of each model). Every colour of each model is used.
    const string CarPack = "Assets/BrokenVector/LowPolyCarPack/Prefabs";
    const float CarPackYaw = -90f;
    static readonly string[] CarColours = { "Blue", "Green", "Purple", "Red", "Silver", "Yellow" };
    static readonly (string model, float speed, TrafficKind kind, float yaw)[] BigTraffic =
    {
        ("Car_1", 8f, TrafficKind.Car, CarPackYaw), ("Car_2", 8f, TrafficKind.Car, CarPackYaw), ("Car_3", 8f, TrafficKind.Car, CarPackYaw),
        ("Car_4", 8f, TrafficKind.Car, CarPackYaw), ("Car_5", 8f, TrafficKind.Car, CarPackYaw), ("Car_6", 8f, TrafficKind.Car, CarPackYaw),
        ("Truck_1", 6.5f, TrafficKind.Car, CarPackYaw), ("Truck_2", 6.5f, TrafficKind.Car, CarPackYaw), ("Bus", 6f, TrafficKind.Bus, CarPackYaw),
    };
    // Share of each kind in the traffic (Sài Gòn: mostly scooters), split evenly between that kind's prefabs.
    const float ScooterShare = 0.779f, CarShare = 0.174f, BusShare = 0.047f;
    static readonly string[] Pedestrians = { "Nguoi/NguoiDiBo_1", "Nguoi/NguoiDiBo_2", "Nguoi/HocSinh", "Nguoi/NhanVienVanPhong",
                                             "Nguoi/NuSinhAoDai", "Nguoi/OngCu", "Nguoi/TreEm", "Nguoi/NguoiGanhHang",
                                             "Nguoi/NguoiBanVeSo", "Nguoi/NguoiTapTheDuc", "Nguoi/NguoiDiBo_3",
                                             "Nguoi/NguoiDiBo_4", "Nguoi/NguoiDiBo_5", "Nguoi/NguoiDiBo_6", "Nguoi/HocSinh_2",
                                             "Nguoi/NuSinhAoDai_2", "Nguoi/BaCu", "Nguoi/TreEm_2" };
    static readonly string[] AlleyPeople = { "Nguoi/NguoiDiBo_1", "Nguoi/NguoiDiBo_2", "Nguoi/OngCu", "Nguoi/TreEm",
                                             "Nguoi/NguoiGanhHang", "Nguoi/NguoiBanVeSo", "Nguoi/NguoiDiBo_3",
                                             "Nguoi/NguoiDiBo_5", "Nguoi/BaCu", "Nguoi/TreEm_2", "Nguoi/HocSinh" };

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
        CreateCatalog();
        CreateAreas();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Load after NewScene: opening a scene unloads assets loaded before it.
        var morning = AssetDatabase.LoadAssetAtPath<LightingPreset>("Assets/_Project/Data/Lighting/Lighting_QuietMorning.asset");
        var coffee = AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/CaPheSuaDa.asset");
        var catalog = AssetDatabase.LoadAssetAtPath<OrderCatalog>(CatalogPath);
        var areas = AssetDatabase.LoadAssetAtPath<AreaList>(AreasPath);

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.farClipPlane = 250f;
        var chase = cam.gameObject.AddComponent<ChaseCamera>();
        chase.maxVerticalFov = 82f;  // 1080x2340 and taller: keep the scooter close instead of showing more sky and road

        var lighting = new GameObject("Lighting").AddComponent<LightingController>();
        lighting.sun = sun;
        lighting.targetCamera = cam;
        lighting.preset = morning;

        // Player: controller on the root, scooter model as a child so the animator can lean it.
        var player = new GameObject("Player").AddComponent<VehicleController>();
        var animator = player.gameObject.AddComponent<VehicleAnimator>();
        GameObject model = LightingSetup.Place("XeShipper/XeShipper", Vector3.zero, Quaternion.identity, player.transform);
        VfxBuilder.Build(player.transform);  // dust, crash sparks, horn ring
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
        var junctionTraffic = traffic.gameObject.AddComponent<JunctionTraffic>();  // vehicles merging in or turning off
        Set(junctionTraffic, "traffic", traffic);
        Set(junctionTraffic, "player", player.transform);
        SetTraffic(traffic);

        var obstacles = new GameObject("Obstacles").AddComponent<ObstacleSpawner>();
        SetArray(obstacles, "potholes", Potholes);
        SetArray(obstacles, "lightBarriers", LightBarriers);
        SetArray(obstacles, "heavyBarriers", HeavyBarriers);
        SetArray(obstacles, "wideBarriers", WideBarriers);
        SetArray(obstacles, "puddles", Puddles);
        SetArray(obstacles, "alleyBlocks", AlleyBlocks);
        SetArray(obstacles, "alleyPeople", AlleyPeople);
        SetArray(obstacles, "alleyVendors", new[] { "Nguoi/NguoiDiBo_4", "Nguoi/NguoiDiBo_6", "Nguoi/NguoiGanhHang" });
        SetArray(obstacles, "alleyRiders", new[] { "XeAI/XeSo_A1", "XeAI/XeSo_B2", "XeAI/XeMayAI_1", "XeAI/XeMayAI_2", "XeAI/XeTayGaLon_1",
                                                   "XeAI/XeHaiNguoi_A2", "XeAI/XeHaiNguoi_B2", "XeAI/XeDap_1", "XeAI/XeDap_2" });
        Set(obstacles, "alleyPole", Load("Pho/CotDien"));
        Set(obstacles, "alleyWires", Load("Hem/DayDien_Hem"));

        // Route: straights and bends ending at the customer's branch; the scooter and traffic follow its centre line.
        var track = new GameObject("Track").AddComponent<RouteBuilder>();
        Set(track, "player", player.transform);
        Set(track, "straight", Load("Duong/DuongLon_100m"));
        SetArray(track, "junctionPieces", new[] { "Duong/DuongLon_NgaBaTrai", "Duong/DuongLon_NgaBaPhai", "Duong/DuongLon_NgaTu" });
        SetObjects(track, "junctionSigns", JunctionSignBuilder.Build());
        SetArray(track, "gentleBends", GentleBends);
        SetArray(track, "sharpBends", SharpBends);
        SetArray(track, "alleyMouths", AlleyMouths);
        Set(track, "alleyStraight", Load("Duong/Hem_50m"));
        SetArray(track, "alleyBends", AlleyBends);
        Set(track, "alleyGate", Load("Hem/CongHem"));
        Set(track, "mouthMirror", Load("Hem/GuongCauLoi"));
        SetArray(track, "parkedScooters", ParkedScooters);
        SetArray(track, "alleyHouses", AlleyHouses);
        Set(track, "commitLine", CommitLineMaterial());
        Set(track, "beaconMaterial", CellMaterial(BeaconPath, OrangeCell, new Color(1f, 0.54f, 0.24f) * 1.5f));
        Set(traffic, "signalMaterial", AssetDatabase.LoadAssetAtPath<Material>(BeaconPath));  // bus and truck blinkers
        Set(track, "groundMaterial", CellMaterial(GroundPath, SidewalkCell, null));
        SetArray(track, "houses", Houses);
        SetArray(track, "tallProps", TallProps);
        SetArray(track, "shortProps", ShortProps);
        SetFolder(track, "cornerHouses", "PhoGoc");
        Set(track, "customerHouse", Load("Pho/NhaOng_4"));
        Set(track, "obstacles", obstacles);
        Set(track, "busStop", Load("Pho/TramXeBuyt"));
        Set(track, "waitingCustomer", Load("Nguoi/KhachVayTay"));
        SetArray(track, "alleyFillers", new[] { "Hem/MieuNho", "Hem/XeMayDau_1", "Hem/XeMayDau_2", "Hem/XeNuocMia",
                                                "Nguoi/NguoiNgoiGhe_1", "Nguoi/NguoiNgoiGhe_2" });
        SetArray(track, "pedestrians", Pedestrians);
        SetArray(track, "landmarksLarge", new[] { "Pho/BaoTang", "Pho/BenhVien", "Pho/TruongHoc", "Pho/ToaNha_PhapThuoc", "Pho/TTTM_Plaza" });
        SetArray(track, "landmarksSmall", new[] { "Pho/BietThu_Phap", "Pho/BietThu_Phap_2", "Pho/BietThu_Phap_3", "Pho/BietThu_Phap_4",
                                                  "Pho/NhaSanVuon", "Pho/NhaSanVuon_2", "Pho/NhaSanVuon_3", "Pho/NhaSanVuon_4" });
        SetArray(track, "landmarksTower", new[] { "Pho/CaoOc_Kinh" });
        Set(track, "garden20", Load("Duong/KhuonVien_20m"));
        Set(track, "garden32", Load("Duong/KhuonVien_32m"));
        Set(track, "parkLawn", Load("CongVien/ThamCo_20m"));
        Set(track, "parkFountain", Load("CongVien/DaiPhunNuoc"));
        Set(track, "parkBench", Load("CongVien/GheDa"));
        Set(track, "parkLamp", Load("CongVien/DenCongVien"));
        Set(track, "parkFlowers", Load("CongVien/BonHoa"));
        Set(track, "parkTree", Load("CongVien/CayBang"));
        Set(track, "parkFence", Load("CongVien/HangRao_4m"));
        // Sidewalk eateries from the Asian Street Food pack (Asset Store sampler, not in git: none if not imported)
        SetObjects(track, "eateryStools", Pack("Furniture/SM_Furniture_StoolLow_Blue_01", "Furniture/SM_Furniture_StoolLow_Cyan_01",
                                               "Furniture/SM_Furniture_StoolLow_Red_01", "Furniture/SM_Furniture_StoolLow_Yellow_01"));
        SetObjects(track, "eateryTables", Pack("Furniture/SM_Furniture_TableLow_Blue_01", "Furniture/SM_Furniture_TableLow_Red_01",
                                               "Furniture/SM_Furniture_TableLow_Rectangular_Blue_01"));
        SetObjects(track, "eateryTableTops", Pack("Cook/SM_Cook_PhoBowl_Full_01", "Cook/SM_Cook_PhoBowl_Empty_01",
                                                  "Cook/SM_Cook_SideBowl_Lime_01", "Cook/SM_Cook_Chopsticks_01",
                                                  "Cook/SM_Cook_CondimentCaddy_01", "Cook/SM_Cook_NapkinBox_01",
                                                  "Cook/SM_Cook_SauceBottle_Chili_01", "Cook/SM_Cook_HerbTray_Green_01",
                                                  "Clutter/SM_Clutter_Bottle_Amber_01"));
        Set(player, "route", track);
        Set(traffic, "route", track);
        Set(junctionTraffic, "route", track);
        var stop = player.gameObject.AddComponent<DeliveryStop>();
        Set(stop, "route", track);
        Set(stop, "vehicle", player);
        var deliveryCamera = cam.gameObject.AddComponent<DeliveryCamera>();  // frames shipper and customer at the door
        Set(deliveryCamera, "chase", chase);
        Set(deliveryCamera, "route", track);
        Set(deliveryCamera, "vehicle", player);

        // HUD, popups and the run driver (order, countdown, clock, summary or cancel) until the Delivery module.
        var hudAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/UI/Hud.prefab");
        var hud = hudAsset != null ? ((GameObject)PrefabUtility.InstantiatePrefab(hudAsset)).GetComponent<Hud>() : null;
        var popupsAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/UI/Popups.prefab");
        if (popupsAsset == null)
        {
            Debug.LogError("[RunSceneSetup] Popups.prefab missing; run Chạy Đơn/Build Popups Prefab first. Run.unity not saved.");
            return;
        }
        var popups = popupsAsset != null ? ((GameObject)PrefabUtility.InstantiatePrefab(popupsAsset)).GetComponent<Popups>() : null;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var timer = new GameObject("OrderTimer").AddComponent<OrderTimer>();
        var session = timer.gameObject.AddComponent<RunSession>();
        Set(session, "hud", hud);
        Set(session, "timer", timer);
        Set(session, "cargo", cargo);
        Set(session, "vehicle", player);
        Set(session, "horn", horn);
        Set(session, "popups", popups);
        Set(session, "route", track);
        Set(session, "catalog", catalog);
        Set(session, "areas", areas);
        Set(session, "basePalette", AssetDatabase.LoadAssetAtPath<Material>(PalettePath));
        Set(session, "traffic", traffic);
        Set(session, "junctions", junctionTraffic);
        var intro = timer.gameObject.AddComponent<RunIntro>();
        Set(intro, "route", track);
        Set(intro, "popups", popups);
        Set(intro, "hud", hud);
        Set(session, "intro", intro);
        // First-order hints on their own canvas, above the HUD and the popups
        var coachCanvas = new GameObject("Coach", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        coachCanvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        coachCanvas.GetComponent<Canvas>().sortingOrder = 20;
        var coachScaler = coachCanvas.GetComponent<CanvasScaler>();
        coachScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        coachScaler.referenceResolution = new Vector2(360f, 780f);
        coachScaler.matchWidthOrHeight = 0f;
        coachCanvas.AddComponent<CanvasScaleByAspect>();
        var runCoach = timer.gameObject.AddComponent<RunCoach>();
        Set(runCoach, "coach", CoachBuilder.Build((RectTransform)coachCanvas.transform, HudBuilder.CreateFontAsset()));
        Set(runCoach, "vehicle", player);
        Set(runCoach, "route", track);
        Set(runCoach, "horn", horn);
        Set(runCoach, "hud", hud);
        Set(runCoach, "popups", popups);
        Set(runCoach, "traffic", traffic);
        Set(timer.gameObject.AddComponent<RunAudio>(), "player", player.transform);  // hits, horn, ambience, horn layer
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
        // Order texts and levels (GDD 3.2–3.3, 5.x); filled once, so edits made in the Inspector stay.
        FillOrder("CaPheSuaDa", "Quán nước Ngon", "Đá tan theo thời gian",
                  "Cô Ba: “Ly này khách đợi lâu rồi, chạy lẹ kẻo tan đá nghen!”", 1, 2000f);
        FillOrder("BoHoa", "Tiệm hoa Bốn Mùa", "Hoa dập khi va chạm",
                  "Cô Ba: “Bó hoa này người ta tặng nhau đó, Út chạy êm kẻo dập hoa nghen!”", 2, 3000f);
        FillOrder("DoGom", "Tiệm gốm Cô Tư", "Gốm nứt khi xóc, vỡ khi va mạnh",
                  "Cô Ba: “Gốm cô Tư dễ nứt lắm, né ổ gà, cầm nhẹ tay nghen!”", 3, 4000f);
        // Shorter runs (70% of the GDD 3.2 lengths and limits); always applied so older assets follow
        SetRun("CaPheSuaDa", 1400f, 155f);
        SetRun("BoHoa", 2100f, 230f);
        SetRun("DoGom", 2800f, 305f);
        // How each cargo sounds when damaged (GDD SFX-11 to 13); always applied
        SetDamageSound("CaPheSuaDa", Sfx.Ice);
        SetDamageSound("BoHoa", Sfx.Paper);
        SetDamageSound("DoGom", Sfx.Ceramic);
        // Pickup scene (GDD 5.x: the owner hands the cargo over and says how to keep it); lines are samples ("mẫu")
        FillPickup("CaPheSuaDa", "DiaDiem/QuanNuocNgon", "Chị Ngọc", "Ly của Út nè! Đá đầy ly rồi, chạy lẹ lẹ kẻo tan nha!");
        FillPickup("BoHoa", "DiaDiem/TiemHoaBonMua", "Cô Hồng", "Hoa cô gói kỹ rồi, con chạy êm êm, đừng để va quẹt nghen.");
        FillPickup("DoGom", "DiaDiem/TiemGomCoTu", "Cô Tư", "Cầm nhẹ tay nghe con! Gặp ổ gà thì né, xóc là nứt liền đó.");
        AssetDatabase.SaveAssets();
    }

    static void FillOrder(string file, string shop, string hint, string line, int unlockLevel, float routeLength)
    {
        var c = AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/{file}.asset");
        if (c == null || !string.IsNullOrEmpty(c.shopName))
            return;
        c.shopName = shop;
        c.damageHint = hint;
        c.orderLine = line;
        c.unlockLevel = unlockLevel;
        c.routeLength = routeLength;
        c.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Sprites/ui_cup.png");
        EditorUtility.SetDirty(c);
    }

    static void SetRun(string file, float length, float seconds)
    {
        var c = AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/{file}.asset");
        if (c == null)
            return;
        c.routeLength = length;
        c.timeLimit = seconds;
        EditorUtility.SetDirty(c);
    }

    // Front picture of a street's Memory Card, Art/UI/Cards/the_<file>.png, imported as a sprite; null if not rendered.
    static Sprite CardPicture(string file)
    {
        string path = $"Assets/_Project/Art/UI/Cards/the_{file}.png";
        if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void SetDamageSound(string file, Sfx sound)
    {
        var c = AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/{file}.asset");
        if (c == null)
            return;
        c.damageSound = sound;
        EditorUtility.SetDirty(c);
    }

    // Always refreshed, so the pickup scene follows this table.
    static void FillPickup(string file, string shop, string owner, string line)
    {
        var c = AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/{file}.asset");
        if (c == null)
            return;
        c.shop = Load(shop);
        c.shopkeeper = owner;
        c.pickupLine = line;
        EditorUtility.SetDirty(c);
    }

    static void FillQuestions(StreetData street)
    {
        street.customer = "";
        foreach (var c in StreetLines.Customers)
            if (c.street == street.streetName)
                street.customer = c.customer;
        var list = new System.Collections.Generic.List<QuizQuestion>();
        foreach (var q in StreetContent.Questions)
            if (q.street == street.streetName)
            {
                var item = new QuizQuestion { code = q.code, prompt = q.prompt, answers = q.answers, correct = q.correct, page = q.page };
                foreach (var l in StreetLines.Leads)
                    if (l.code == q.code)
                    {
                        item.lead = l.lead;
                        item.praise = l.praise;
                    }
                list.Add(item);
            }
        if (list.Count == 0)
            Debug.LogWarning($"[RunSceneSetup] No questions for {street.streetName} in StreetContent.");
        street.questions = list.ToArray();
        EditorUtility.SetDirty(street);
    }

    // The 12 street assets and the order catalog (the three cargos, the streets); existing assets are kept.
    // Quận 1 (open) and Quận 3 (k = 1) with its streets and catalog; existing assets are kept.
    static AreaList CreateAreas()
    {
        System.IO.Directory.CreateDirectory(Q3Folder);
        var streets = new StreetData[Q3Streets.Length];
        for (int i = 0; i < Q3Streets.Length; i++)
        {
            string path = $"{Q3Folder}/{Q3Streets[i].file}.asset";
            streets[i] = AssetDatabase.LoadAssetAtPath<StreetData>(path);
            if (streets[i] != null)
                continue;
            streets[i] = ScriptableObject.CreateInstance<StreetData>();
            streets[i].area = "Quận 3";
            streets[i].streetName = Q3Streets[i].name;
            AssetDatabase.CreateAsset(streets[i], path);
        }
        var q1 = AssetDatabase.LoadAssetAtPath<OrderCatalog>(CatalogPath);
        var q3 = AssetDatabase.LoadAssetAtPath<OrderCatalog>(Q3CatalogPath);
        if (q3 == null)
        {
            q3 = ScriptableObject.CreateInstance<OrderCatalog>();
            q3.cargos = q1 != null ? q1.cargos : new CargoData[0];
            q3.streets = streets;
            AssetDatabase.CreateAsset(q3, Q3CatalogPath);
        }
        var list = AssetDatabase.LoadAssetAtPath<AreaList>(AreasPath);
        if (list == null)
        {
            list = ScriptableObject.CreateInstance<AreaList>();
            list.areas = new[] { MakeArea("Q1", "Quận 1", 0, q1), MakeArea("Q3", "Quận 3", 1, q3) };
            AssetDatabase.CreateAsset(list, AreasPath);
            foreach (AreaData a in list.areas)
                AssetDatabase.AddObjectToAsset(a, list);
        }
        foreach (AreaData a in list.areas)
            if (a != null && a.id == "Q3")
            {
                if (a.palette == null)
                    a.palette = AssetDatabase.LoadAssetAtPath<Material>(Q3PalettePath);
                if (a.layout == null)
                    a.layout = Q3Layout();
                EditorUtility.SetDirty(a);
            }
        AssetDatabase.SaveAssets();
        return list;
    }

    // Quận 3's main-road look; an existing asset is kept (tune it in the Inspector).
    static AreaLayout Q3Layout()
    {
        var layout = AssetDatabase.LoadAssetAtPath<AreaLayout>(Q3LayoutPath);
        if (layout != null)
            return layout;
        layout = ScriptableObject.CreateInstance<AreaLayout>();
        layout.houses = System.Array.ConvertAll(Q3Houses, Load);
        layout.tallProps = System.Array.ConvertAll(Q3TallProps, Load);
        layout.landmarksLarge = System.Array.ConvertAll(Q3Large, Load);
        layout.landmarksSmall = System.Array.ConvertAll(Q3Small, Load);
        layout.landmarkShare = 0.5f;  // every other straight has a villa, a park or a big building on one side
        layout.large = 1;
        layout.small = 4;
        layout.tower = 0;
        layout.park = 2;
        layout.fencedVillas = true;
        layout.eateryShare = 0.12f;
        AssetDatabase.CreateAsset(layout, Q3LayoutPath);
        return layout;
    }

    static AreaData MakeArea(string id, string name, int order, OrderCatalog catalog)
    {
        var a = ScriptableObject.CreateInstance<AreaData>();
        a.name = name;
        a.id = id;
        a.displayName = name;
        a.order = order;
        a.catalog = catalog;
        return a;
    }

    static void CreateCatalog()
    {
        System.IO.Directory.CreateDirectory(StreetFolder);
        var streets = new StreetData[Streets.Length];
        for (int i = 0; i < Streets.Length; i++)
        {
            string path = $"{StreetFolder}/{Streets[i].file}.asset";
            streets[i] = AssetDatabase.LoadAssetAtPath<StreetData>(path);
            if (streets[i] != null)
                continue;
            streets[i] = ScriptableObject.CreateInstance<StreetData>();
            streets[i].area = Area;
            streets[i].streetName = Streets[i].name;
            AssetDatabase.CreateAsset(streets[i], path);
        }
        for (int i = 0; i < streets.Length; i++)  // questions, pages and card fronts always follow the GDD
        {
            FillQuestions(streets[i]);
            streets[i].picture = CardPicture(Streets[i].file);
            EditorUtility.SetDirty(streets[i]);
        }
        if (AssetDatabase.LoadAssetAtPath<OrderCatalog>(CatalogPath) == null)
        {
            var catalog = ScriptableObject.CreateInstance<OrderCatalog>();
            catalog.cargos = new[]
            {
                AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/CaPheSuaDa.asset"),
                AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/BoHoa.asset"),
                AssetDatabase.LoadAssetAtPath<CargoData>($"{CargoFolder}/DoGom.asset"),
            };
            catalog.streets = streets;
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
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

    // Scooters, then cars and buses if the car pack is imported (missing ones are left out with a warning).
    static void SetTraffic(TrafficSpawner target)
    {
        var entries = new System.Collections.Generic.List<(GameObject prefab, float speed, TrafficKind kind, float yaw, float w)>();
        foreach (var t in Traffic)
            entries.Add((Load(t.prefab), t.speed, TrafficKind.Scooter, 0f, t.weight));
        foreach (var t in BigTraffic)
            foreach (string colour in CarColours)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CarPack}/{t.model}_{colour}.prefab");
                if (prefab != null)
                    entries.Add((prefab, t.speed, t.kind, t.yaw, 1f));
            }
        if (entries.Count == Traffic.Length)
            Debug.LogWarning("[RunSceneSetup] Low Poly Cars pack not found: import it for cars, trucks and buses.");
        var totals = new System.Collections.Generic.Dictionary<TrafficKind, float>();  // sum of weights per kind
        foreach (var e in entries)
            totals[e.kind] = (totals.TryGetValue(e.kind, out float n) ? n : 0f) + e.w;
        var so = new SerializedObject(target);
        SerializedProperty list = so.FindProperty("types");
        list.arraySize = entries.Count;
        for (int i = 0; i < entries.Count; i++)
        {
            SerializedProperty item = list.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("prefab").objectReferenceValue = entries[i].prefab;
            item.FindPropertyRelative("speed").floatValue = entries[i].speed;
            item.FindPropertyRelative("kind").enumValueIndex = (int)entries[i].kind;
            item.FindPropertyRelative("yawOffset").floatValue = entries[i].yaw;
            float share = entries[i].kind == TrafficKind.Bus ? BusShare : entries[i].kind == TrafficKind.Car ? CarShare : ScooterShare;
            item.FindPropertyRelative("weight").floatValue = share * entries[i].w / totals[entries[i].kind];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // A material showing one palette cell (every UV maps to one texel) with an optional glow, made from the palette
    // material. Made once and then left alone: rewriting it on every build made Unity save it differently each time (a
    // changed file to restore before each commit, and once the glow keyword lost). Delete the file to make it again.
    static Material CellMaterial(string path, Vector2 cell, Color? glow)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
        if (palette == null)
        {
            Debug.LogWarning("[RunSceneSetup] Palette material missing; run Chạy Đơn/Build Prefabs From Models first.");
            return null;
        }
        m = new Material(palette);
        foreach (string map in new[] { "_BaseMap", "_MainTex" })  // URP keeps _MainTex in step with _BaseMap
        {
            m.SetTextureScale(map, Vector2.zero);
            m.SetTextureOffset(map, cell);
        }
        if (glow.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", glow.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        PrefabBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
        AssetDatabase.CreateAsset(m, path);
        AssetDatabase.SaveAssets();
        return m;
    }

    // Commit-line material: the "vang" cell (palette colour standard).
    static Material CommitLineMaterial() => CellMaterial(CommitLinePath, YellowCell, null);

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

    // Prefabs of the Asian Street Food pack that are imported (missing ones are skipped).
    static Object[] Pack(params string[] names)
    {
        var found = new System.Collections.Generic.List<Object>();
        foreach (string n in names)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/AsianStreetFoodPack/Prefabs/{n}.prefab");
            if (go != null)
                found.Add(go);
        }
        if (found.Count == 0)
            Debug.Log("[RunSceneSetup] Asian Street Food pack not imported: no sidewalk eateries.");
        return found.ToArray();
    }

    static void SetObjects(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty list = so.FindProperty(field);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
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
