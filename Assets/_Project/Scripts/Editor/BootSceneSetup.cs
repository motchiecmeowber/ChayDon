using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Adds the splash to the Boot scene (kept: SceneLoader and GameFlow), like a mobile game's loading screen: a warm
// background with faint delivery routes, the logo (Tools/Map/ve_logo.py) in the middle, the cargo
// (Tools/Blender/ve_mon_hang.py) tossed around it and a thick loading bar. Run again to replace it.
public static class BootSceneSetup
{
    const string ScenePath = "Assets/Scenes/Boot.unity";
    const string Folder = "Assets/_Project/Art/UI/Splash";

    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);
    static readonly Color Yellow = new Color32(0xFF, 0xC6, 0x10, 0xFF);  // palette "vang"
    static readonly Color Track = new Color32(0xFB, 0xF4, 0xE6, 0xFF);

    [MenuItem("Chạy Đơn/Build Boot Splash")]
    static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play mode before building a scene.");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            Debug.LogError("[BootSceneSetup] Boot.unity missing; run Chạy Đơn/Build Flow Scenes first.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (string old in new[] { "Splash", "SplashCamera" })
        {
            GameObject go = GameObject.Find(old);
            if (go != null)
                Object.DestroyImmediate(go);
        }
        HudBuilder.ConfigureSprites();
        ConfigureSprites();

        var cam = new GameObject("SplashCamera", typeof(Camera)).GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0xFF, 0xEC, 0xB4, 0xFF);

        var root = new GameObject("Splash", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(360f, 780f);
        scaler.matchWidthOrHeight = 0f;
        root.AddComponent<CanvasScaleByAspect>();
        var splash = root.AddComponent<Splash>();
        var canvas = (RectTransform)root.transform;

        // Background fills the screen (cropped, never stretched)
        Sprite bgSprite = Sprite("nen_man_cho");
        RectTransform bg = HudBuilder.Rect("Background", canvas);
        HudBuilder.Place(bg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 780));
        HudBuilder.Img(bg, bgSprite, Color.white, false);
        if (bgSprite != null)
        {
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bgSprite.rect.width / bgSprite.rect.height;
        }

        RectTransform safe = HudBuilder.Rect("SafeArea", canvas);
        HudBuilder.Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        // The logo in the middle, the cargo tossed around it (Splash throws them anew each launch)
        string[] cargo = { "mon_caphe", "mon_bohoa", "mon_banhkem", "mon_trasua", "mon_binhgom", "mon_non" };
        var items = new System.Collections.Generic.List<RectTransform>();
        foreach (string file in cargo)
        {
            RectTransform item = Picture(safe, file, file, new Vector2(0.5f, 0.5f), 72f);
            if (item != null)
                items.Add(item);
        }
        splash.items = items.ToArray();
        Picture(safe, "Logo", "logo", new Vector2(0.5f, 0.48f), 330f);

        // Thick rounded loading bar with an ink rim
        RectTransform rim = HudBuilder.Rect("Bar", safe);
        HudBuilder.Place(rim, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(280, 28));
        HudBuilder.Sliced(HudBuilder.Img(rim, HudBuilder.S("pill"), Ink, false), 63f / 14f);
        RectTransform track = HudBuilder.Rect("Track", rim);
        HudBuilder.Stretch(track);
        track.offsetMin = new Vector2(4, 4);
        track.offsetMax = new Vector2(-4, -4);
        HudBuilder.Sliced(HudBuilder.Img(track, HudBuilder.S("pill"), Track, false), 63f / 10f);
        splash.fill = HudBuilder.Rect("Fill", track);
        splash.fill.anchorMin = Vector2.zero;
        splash.fill.anchorMax = new Vector2(0f, 1f);
        splash.fill.offsetMin = splash.fill.offsetMax = Vector2.zero;
        HudBuilder.Sliced(HudBuilder.Img(splash.fill, HudBuilder.S("pill"), Yellow, false), 63f / 10f);

        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BootSceneSetup] Splash added to Boot.unity. Play from Boot.");
    }

    // A picture 'width' px wide centred at 'anchor', its height from the picture's own shape.
    static RectTransform Picture(RectTransform parent, string name, string file, Vector2 anchor, float width)
    {
        Sprite sprite = Sprite(file);
        if (sprite == null)
        {
            Debug.LogWarning($"[BootSceneSetup] {Folder}/{file}.png missing.");
            return null;
        }
        RectTransform rt = HudBuilder.Rect(name, parent);
        float height = width * sprite.rect.height / sprite.rect.width;
        HudBuilder.Place(rt, anchor, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
        HudBuilder.Img(rt, sprite, Color.white, false);
        return rt;
    }

    static Sprite Sprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{file}.png");

    // Splash pictures: UI sprites, no mipmaps, full size.
    static void ConfigureSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }
}
