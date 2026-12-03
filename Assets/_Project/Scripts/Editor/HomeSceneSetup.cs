using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Rebuilds the Home scene (MVP main screen): level and EXP bar, coins, the Chạy đơn button. The area map with fog,
// card book, leaderboard and settings (GDD 6.2) come later.
public static class HomeSceneSetup
{
    const string ScenePath = "Assets/Scenes/Home.unity";

    static readonly Color Paper = new Color32(0xFF, 0xF3, 0xD6, 0xFF);
    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);

    [MenuItem("Chạy Đơn/Build Home Scene")]
    static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play mode before building a scene.");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !EditorUtility.DisplayDialog("Build Home Scene", "Replace the content of Home.unity?", "Replace", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        HudBuilder.ConfigureSprites();
        TMP_FontAsset font = HudBuilder.CreateFontAsset();

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Paper;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var root = new GameObject("HomeUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(360f, 780f);
        scaler.matchWidthOrHeight = 0f;
        root.AddComponent<CanvasScaleByAspect>();
        RectTransform safe = HudBuilder.Rect("SafeArea", root.transform);
        HudBuilder.Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();
        var home = root.AddComponent<HomeScreen>();

        // Top bar: level and EXP on the left, coins on the right
        RectTransform level = HudBuilder.Rect("Level", safe);
        HudBuilder.Place(level, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -14), new Vector2(150, 26));
        home.level = HudBuilder.Text(level, font, null, 18, Ink, TextAlignmentOptions.MidlineLeft, "Cấp 1");
        RectTransform track = HudBuilder.Rect("ExpTrack", safe);
        HudBuilder.Place(track, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -44), new Vector2(150, 10));
        HudBuilder.Sliced(HudBuilder.Img(track, HudBuilder.S("pill"), new Color32(0xE4, 0xE0, 0xD8, 0xFF), false), 63f / 5f);
        home.expFill = HudBuilder.Rect("Fill", track);
        home.expFill.anchorMin = Vector2.zero;
        home.expFill.anchorMax = new Vector2(0.3f, 1f);
        home.expFill.offsetMin = home.expFill.offsetMax = Vector2.zero;
        HudBuilder.Sliced(HudBuilder.Img(home.expFill, HudBuilder.S("pill"), HudBuilder.Blue, false), 63f / 5f);

        RectTransform coins = HudBuilder.Rect("Coins", safe);
        HudBuilder.Place(coins, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -14), new Vector2(120, 30));
        HudBuilder.Row(coins, 6, TextAnchor.MiddleRight, new RectOffset(0, 0, 0, 0));
        HudBuilder.Fixed(HudBuilder.Child(coins, "Coin", HudBuilder.S("coin"), Color.white, new Vector2(24, 24)), 24, 24);
        home.coins = HudBuilder.Text(HudBuilder.Rect("Value", coins), font, null, 20, Ink, TextAlignmentOptions.MidlineRight, "0");

        // Title in the middle
        RectTransform title = HudBuilder.Rect("Title", safe);
        HudBuilder.Place(title, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 80));
        HudBuilder.Text(title, font, null, 56, Ink, TextAlignmentOptions.Center, "Chạy Đơn");
        RectTransform tagline = HudBuilder.Rect("Tagline", safe);
        HudBuilder.Place(tagline, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 30));
        TMP_Text tag = HudBuilder.Text(tagline, font, null, 16, new Color32(0x6E, 0x6A, 0x73, 0xFF), TextAlignmentOptions.Center,
                                       "Trạm giao hàng Ký Ức");
        tag.fontStyle = FontStyles.Normal;

        // Chạy đơn button near the bottom
        RectTransform run = HudBuilder.Rect("Run", safe);
        HudBuilder.Place(run, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(240, 60));
        Image bg = HudBuilder.Img(run, HudBuilder.S("pill"), HudBuilder.Blue, true);
        HudBuilder.Sliced(bg, 63f / 30f);
        home.run = run.gameObject.AddComponent<Button>();
        home.run.targetGraphic = bg;
        RectTransform label = HudBuilder.Rect("Label", run);
        HudBuilder.Stretch(label);
        HudBuilder.Text(label, font, null, 24, Color.white, TextAlignmentOptions.Center, "Chạy đơn");

        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[HomeSceneSetup] Built Home.unity. Play from Boot to go through the whole flow.");
    }
}
