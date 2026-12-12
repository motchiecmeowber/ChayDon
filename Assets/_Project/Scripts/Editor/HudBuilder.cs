using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Builds the in-run HUD prefab (Prefabs/UI/Hud.prefab) from the generated UI sprites and the Baloo 2 font.
// Layout units are dp: the canvas reference size is 360 x 780 and scales by screen width.
public static class HudBuilder
{
    const string SpritesFolder = "Assets/_Project/Art/UI/Sprites";
    const string FontPath = "Assets/_Project/Art/Fonts/Baloo2-Variable.ttf";
    const string FontAssetPath = "Assets/_Project/Art/Fonts/Baloo2 SDF.asset";
    const string ShadowMaterialPath = "Assets/_Project/Art/Fonts/Baloo2 SDF Shadow.mat";
    const string PrefabPath = "Assets/_Project/Prefabs/UI/Hud.prefab";
    internal const string VietnameseChars = "0123456789:%.,- aàáảãạăằắẳẵặâầấẩẫậbcdđeèéẻẽẹêềếểễệghiìíỉĩịklmnoòóỏõọôồốổỗộơờớởỡợpqrstuùúủũụưừứửữựvxyỳýỷỹỵ" +
                                   "AÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬBCDĐEÈÉẺẼẸÊỀẾỂỄỆGHIÌÍỈĨỊKLMNOÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢPQRSTUÙÚỦŨỤƯỪỨỬỮỰVXYỲÝỶỸỴ";

    internal static readonly Color DarkGlass = new Color32(0x2B, 0x2A, 0x33, 0x8C);
    internal static readonly Color Cream = new Color32(0xFB, 0xF4, 0xE6, 0xFF);
    internal static readonly Color Blue = new Color32(0x3F, 0xA7, 0xD6, 0xFF);
    internal static readonly Color Green = new Color32(0x63, 0xBF, 0x5E, 0xFF);

    [MenuItem("Chạy Đơn/Build HUD Prefab")]
    static void Build()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
        {
            ImportTmpEssentials();
            Debug.LogWarning("[HudBuilder] Importing TextMeshPro Essential Resources. Run Chạy Đơn → Build HUD Prefab again when the import finishes.");
            return;
        }
        ConfigureSprites();
        TMP_FontAsset font = CreateFontAsset();
        Material shadow = CreateShadowMaterial(font);

        // Built inactive so no UI component registers with the open scene's canvas or masks while it is assembled.
        var root = new GameObject("Hud", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.SetActive(false);
        try
        {
            BuildLayout(root, font, shadow);
            PrefabBuilder.EnsureFolder("Assets/_Project/Prefabs/UI");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
        // Activate the saved prefab in an isolated prefab scene.
        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        contents.SetActive(true);
        PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
        AssetDatabase.SaveAssets();
        Debug.Log($"[HudBuilder] Built {PrefabPath}.");
    }

    // TMP Essential Resources ship inside the uGUI package (Unity 6); import the bundled .unitypackage silently.
    static void ImportTmpEssentials()
    {
        const string package = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        if (System.IO.File.Exists(System.IO.Path.GetFullPath(package)))
            AssetDatabase.ImportPackage(package, false);
        else
            Debug.LogError("[HudBuilder] TMP Essential Resources not found; import them from Window → TextMeshPro.");
    }

    // Sprites: no mipmaps, transparent edges; pill, panel and frame are 9-sliced around their rounded corners.
    internal static void ConfigureSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            ti.spriteBorder = file == "ui_pill" ? new Vector4(63, 63, 63, 63) : file == "ui_panel" || file == "ui_frame" ? new Vector4(46, 46, 46, 46) : Vector4.zero;
            ti.SaveAndReimport();
        }
    }

    internal static Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/ui_{name}.png");

    // Dynamic SDF font asset with the Vietnamese alphabet pre-added; other glyphs are added on demand.
    internal static TMP_FontAsset CreateFontAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null)
            return existing;
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = "Baloo2 SDF";
        AssetDatabase.CreateAsset(fa, FontAssetPath);
        fa.atlasTextures[0].name = "Baloo2 SDF Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = "Baloo2 SDF Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.TryAddCharacters(VietnameseChars);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    // White text over the scene: hard dark drop shadow (underlay), as in mockup style A.
    internal static Material CreateShadowMaterial(TMP_FontAsset font)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(ShadowMaterialPath);
        if (m == null)
        {
            m = new Material(font.material);
            AssetDatabase.CreateAsset(m, ShadowMaterialPath);
        }
        m.shader = font.material.shader;
        m.SetTexture("_MainTex", font.atlasTextures[0]);
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0.17f, 0.16f, 0.2f, 0.85f));
        m.SetFloat("_UnderlayOffsetX", 0f);
        m.SetFloat("_UnderlayOffsetY", -0.9f);
        m.SetFloat("_UnderlayDilate", 0.3f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void BuildLayout(GameObject root, TMP_FontAsset font, Material shadow)
    {
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(360f, 780f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        root.AddComponent<CanvasScaleByAspect>();
        var hud = root.AddComponent<Hud>();

        RectTransform safe = Rect("SafeArea", root.transform);
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        // Pause: white round button (as on the main screen); it stops the order and opens Cài đặt
        RectTransform pause = Rect("Pause", safe);
        Place(pause, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(35, -33), Vector2.zero);
        hud.pauseButton = IconButton(pause, "pause", 46, Ink, 0f);
        hud.pauseButton.targetGraphic.color = Color.white;

        // Timer and coins: white pills with a soft shadow, ink text
        RectTransform timer = Pill(safe, "Timer", new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(112, 46));
        hud.timerText = Text(Inner(timer), font, null, 28, Ink, TextAlignmentOptions.Center, "01:25");

        RectTransform coins = Pill(safe, "Coins", new Vector2(1, 1), new Vector2(-12, -10), new Vector2(92, 46));  // clear of the timer
        RectTransform coinIcon = Rect("Coin", coins);
        Place(coinIcon, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20, 0), new Vector2(24, 24));
        Img(coinIcon, S("coin"), Color.white, false);
        RectTransform coinValue = Inner(coins);
        coinValue.offsetMin = new Vector2(34, 0);
        coinValue.offsetMax = new Vector2(-12, 0);
        hud.coinsText = Text(coinValue, font, null, 20, Ink, TextAlignmentOptions.MidlineRight, "1.250");

        // Delivery address: white pill under the timer, an orange house badge before the street
        RectTransform addr = Rect("Address", safe);
        Place(addr, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(180, 34));
        Sliced(Img(addr, S("pill"), Color.white, false), 63f / 17f);
        SoftShadow(addr);
        Row(addr, 6, TextAnchor.MiddleCenter, new RectOffset(4, 14, 3, 3));
        addr.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        RectTransform badge = Child(addr, "Badge", S("circle"), Orange, new Vector2(26, 26));
        Fixed(badge, 26, 26);
        Child(badge, "Home", S("house"), Color.white, new Vector2(16, 16));
        hud.addressText = Text(Rect("Text", addr), font, null, 15, Ink, TextAlignmentOptions.MidlineLeft, "27 Lý Tự Trọng");

        // Q% row on a white pill: cargo badge whose ring shows the state, bar, value
        RectTransform q = Rect("Integrity", safe);
        Place(q, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -102), new Vector2(244, 42));
        Sliced(Img(q, S("pill"), Color.white, false), 63f / 21f);
        SoftShadow(q);
        RectTransform cargo = Child(q, "Cargo", S("circle"), Cream, new Vector2(38, 38));
        cargo.anchorMin = cargo.anchorMax = cargo.pivot = new Vector2(0, 0.5f);
        cargo.anchoredPosition = new Vector2(2f, 0f);
        cargo.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -3);
        hud.cargoRing = Child(cargo, "Ring", S("ring"), Green, new Vector2(40, 40)).GetComponent<Image>();
        Child(cargo, "Icon", S("cup"), Color.white, new Vector2(24, 24));
        RectTransform track = Rect("Track", q);
        track.anchorMin = new Vector2(0, 0.5f);
        track.anchorMax = new Vector2(1, 0.5f);
        track.offsetMin = new Vector2(48, -6);
        track.offsetMax = new Vector2(-54, 6);
        Sliced(Img(track, S("pill"), new Color32(0xE4, 0xE0, 0xD8, 0xFF), false), 63f / 6f);
        hud.qFill = Rect("Fill", track);
        hud.qFill.anchorMin = Vector2.zero;
        hud.qFill.anchorMax = new Vector2(0.82f, 1);
        hud.qFill.offsetMin = hud.qFill.offsetMax = Vector2.zero;
        hud.qFillImage = Img(hud.qFill, S("pill"), Green, false);
        Sliced(hud.qFillImage, 63f / 6f);
        RectTransform qVal = Rect("Value", q);
        qVal.anchorMin = qVal.anchorMax = qVal.pivot = new Vector2(1, 0.5f);
        qVal.sizeDelta = new Vector2(44, 24);
        qVal.anchoredPosition = new Vector2(-10f, 0f);
        hud.qText = Text(qVal, font, null, 16, Ink, TextAlignmentOptions.MidlineRight, "82%");

        // Route map (style 2: translucent dark card): roads drawn by RouteMapGraphic, clipped to the card
        RectTransform map = Rect("Map", safe);
        Place(map, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -158), new Vector2(112, 150));
        Sliced(Img(map, S("panel"), new Color(0.17f, 0.16f, 0.2f, 0.62f), false), 46f / 18f);
        RectTransform viewport = Rect("Viewport", map);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>().padding = new Vector4(3, 3, 3, 3);
        RectTransform lines = Rect("Roads", viewport);
        Stretch(lines);
        lines.gameObject.AddComponent<CanvasRenderer>();  // the graphic draws through it; added explicitly before the graphic
        var graphic = lines.gameObject.AddComponent<RouteMapGraphic>();
        graphic.raycastTarget = false;
        var view = map.gameObject.AddComponent<RouteMapView>();
        view.viewport = viewport;
        view.graphic = graphic;
        view.puck = Child(viewport, "Player", S("puck"), Color.white, new Vector2(24, 24));
        view.pin = Child(viewport, "Destination", S("pin"), Color.white, new Vector2(22, 22));
        view.pin.pivot = new Vector2(0.5f, 0.03f);  // tip of the pin sits on the address
        view.edgeArrow = Child(viewport, "DestinationArrow", S("edge_arrow"), Color.white, new Vector2(20, 20));
        hud.map = view;

        // Horn: 64 dp face inside an 84 dp touch area, bottom right
        RectTransform hornArea = Rect("Horn", safe);
        Place(hornArea, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-58, 76), new Vector2(84, 84));
        Img(hornArea, S("circle"), new Color(1, 1, 1, 0), true);  // invisible touch target
        var horn = hornArea.gameObject.AddComponent<HornButton>();
        horn.glow = Child(hornArea, "Glow", S("circle"), new Color(1f, 0.84f, 0.31f, 0.6f), new Vector2(84, 84)).gameObject;
        RectTransform face = Child(hornArea, "Face", S("circle"), Cream, new Vector2(64, 64));
        var faceShadow = face.gameObject.AddComponent<Shadow>();
        faceShadow.effectColor = new Color32(0xB8, 0xAE, 0x9C, 0xFF);
        faceShadow.effectDistance = new Vector2(0, -5);
        horn.face = face.GetComponent<Image>();
        horn.icon = Child(hornArea, "Icon", S("horn"), Color.white, new Vector2(34, 34)).GetComponent<Image>();
        Image ring = Child(hornArea, "Cooldown", S("ring"), Blue, new Vector2(76, 76)).GetComponent<Image>();
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillClockwise = true;
        horn.cooldownRing = ring;
        hud.horn = horn;

        // Delivered: coins fly to the coin pill (over the whole HUD, on top of it)
        RectTransform fly = Rect("CoinFly", root.transform);
        Stretch(fly);
        hud.coinFly = fly.gameObject.AddComponent<CoinFly>();
        hud.coinFly.coin = S("coin");
        hud.coinFly.target = coins;
        hud.coinFly.hud = hud;
    }

    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);
    static readonly Color Orange = new Color32(0xFF, 0x65, 0x00, 0xFF);  // palette "cam"

    // White pill with a soft shadow at an anchor of the safe area (pivot on the same corner/edge).
    static RectTransform Pill(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        RectTransform rt = Rect(name, parent);
        Place(rt, anchor, anchor, pos, size);
        Sliced(Img(rt, S("pill"), Color.white, false), 63f / 23f);
        SoftShadow(rt);
        return rt;
    }

    static RectTransform Inner(RectTransform parent)
    {
        RectTransform rt = Rect("Value", parent);
        Stretch(rt);
        return rt;
    }

    internal static void SoftShadow(RectTransform rt)
    {
        var s = rt.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.2f);
        s.effectDistance = new Vector2(0, -3);
    }

    // ---------- small layout helpers (also used by PopupBuilder and HomeSceneSetup) ----------
    internal static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Mobile touch feedback: the button shrinks a little while pressed.
    internal static Button Touch(Button button)
    {
        button.gameObject.AddComponent<PressScale>();
        return button;
    }

    // Round cream button with an ink icon (close, page arrows); 44 px or more so a thumb hits it.
    internal static Button IconButton(RectTransform rt, string icon, float size, Color ink, float rotation)
    {
        rt.sizeDelta = new Vector2(size, size);
        Image bg = Img(rt, S("circle"), Cream, true);
        rt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -2);
        RectTransform glyph = Child(rt, "Icon", S(icon), ink, new Vector2(size * 0.5f, size * 0.5f));
        glyph.localEulerAngles = new Vector3(0f, 0f, rotation);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        return Touch(button);
    }

    internal static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    internal static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    internal static Image Img(RectTransform rt, Sprite sprite, Color color, bool raycast)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    // Centered child image of a fixed size.
    internal static RectTransform Child(RectTransform parent, string name, Sprite sprite, Color color, Vector2 size)
    {
        RectTransform rt = Rect(name, parent);
        Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        Img(rt, sprite, color, false);
        return rt;
    }

    internal static void Sliced(Image img, float pixelsPerUnit)
    {
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = pixelsPerUnit;
    }

    internal static void Row(RectTransform rt, float spacing, TextAnchor align, RectOffset padding)
    {
        var row = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = spacing;
        row.childAlignment = align;
        row.padding = padding;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
    }

    internal static void Fixed(RectTransform rt, float w, float h)
    {
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = w;
        le.minHeight = le.preferredHeight = h;
    }

    internal static TMP_Text Text(RectTransform rt, TMP_FontAsset font, Material material, float size, Color color, TextAlignmentOptions align, string sample)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        if (material != null)
            t.fontSharedMaterial = material;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.text = sample;
        return t;
    }
}
