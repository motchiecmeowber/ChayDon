using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Rebuilds the Home scene (MVP main screen): level and EXP bar, coins, the Chạy đơn button and the Sổ Thẻ. The area
// map with fog, leaderboard and settings (GDD 6.2) come later.
public static class HomeSceneSetup
{
    const string ScenePath = "Assets/Scenes/Home.unity";
    const string CatalogPath = "Assets/_Project/Data/OrderCatalog.asset";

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

        // Sổ Thẻ button above it, and the book itself (hidden until opened)
        RectTransform bookButton = HudBuilder.Rect("Book", safe);
        HudBuilder.Place(bookButton, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 162), new Vector2(240, 50));
        home.book = PillButton(bookButton, font, "Sổ Thẻ", false, 20);
        home.cardBook = BuildBook(safe, font);

        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[HomeSceneSetup] Built Home.unity. Play from Boot to go through the whole flow.");
    }

    static Button PillButton(RectTransform rt, TMP_FontAsset font, string text, bool primary, float size)
    {
        Image bg = HudBuilder.Img(rt, HudBuilder.S("pill"), primary ? HudBuilder.Blue : HudBuilder.Cream, true);
        HudBuilder.Sliced(bg, 63f / 24f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        RectTransform label = HudBuilder.Rect("Label", rt);
        HudBuilder.Stretch(label);
        HudBuilder.Text(label, font, null, size, primary ? Color.white : Ink, TextAlignmentOptions.Center, text);
        return button;
    }

    // Full-screen card book: header, close button, 3-column grid of card tiles, and the open-card view on top.
    static CardBook BuildBook(RectTransform parent, TMP_FontAsset font)
    {
        RectTransform panel = HudBuilder.Rect("CardBook", parent);
        HudBuilder.Stretch(panel);
        HudBuilder.Img(panel, null, Paper, true);
        var book = panel.gameObject.AddComponent<CardBook>();
        book.catalog = AssetDatabase.LoadAssetAtPath<OrderCatalog>(CatalogPath);
        if (book.catalog == null)
            Debug.LogWarning("[HomeSceneSetup] OrderCatalog missing: run Chạy Đơn/Build Run Scene first, then rebuild Home.");

        RectTransform header = HudBuilder.Rect("Header", panel);
        HudBuilder.Place(header, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16), new Vector2(240, 30));
        book.header = HudBuilder.Text(header, font, null, 17, Ink, TextAlignmentOptions.MidlineLeft, "Sổ Thẻ Ký Ức · Quận 1  0/12");
        RectTransform close = HudBuilder.Rect("Close", panel);
        HudBuilder.Place(close, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -14), new Vector2(76, 34));
        book.close = PillButton(close, font, "Đóng", false, 15);

        RectTransform grid = HudBuilder.Rect("Grid", panel);
        grid.anchorMin = new Vector2(0, 0);
        grid.anchorMax = new Vector2(1, 1);
        grid.offsetMin = new Vector2(12, 12);
        grid.offsetMax = new Vector2(-12, -64);
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(100, 128);
        layout.spacing = new Vector2(10, 10);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 3;
        layout.childAlignment = TextAnchor.UpperCenter;
        book.grid = grid;

        RectTransform tile = HudBuilder.Rect("TileTemplate", grid);
        Image tileBg = HudBuilder.Img(tile, HudBuilder.S("panel"), Color.white, true);
        HudBuilder.Sliced(tileBg, 46f / 16f);
        book.tileTemplate = tile.gameObject.AddComponent<Button>();
        book.tileTemplate.targetGraphic = tileBg;
        RectTransform name = HudBuilder.Rect("Name", tile);
        HudBuilder.Place(name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(90, 60));
        TMP_Text nameText = HudBuilder.Text(name, font, null, 15, Color.white, TextAlignmentOptions.Center, "Lê Duẩn");
        nameText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform pages = HudBuilder.Rect("Pages", tile);
        HudBuilder.Place(pages, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 8), new Vector2(90, 20));
        HudBuilder.Text(pages, font, null, 12, Color.white, TextAlignmentOptions.Center, "1/2 trang").fontStyle = FontStyles.Normal;
        tile.gameObject.SetActive(false);

        // Open card: a dim backdrop that closes it, the card, page buttons under it
        RectTransform view = HudBuilder.Rect("View", panel);
        HudBuilder.Stretch(view);
        book.view = view.gameObject;
        RectTransform backdrop = HudBuilder.Rect("Backdrop", view);
        HudBuilder.Stretch(backdrop);
        Image dim = HudBuilder.Img(backdrop, null, new Color(0.08f, 0.08f, 0.1f, 0.55f), true);
        book.backdrop = backdrop.gameObject.AddComponent<Button>();
        book.backdrop.targetGraphic = dim;
        book.backdrop.transition = Selectable.Transition.None;

        RectTransform card = HudBuilder.Rect("Card", view);
        HudBuilder.Place(card, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290, 420));
        HudBuilder.Sliced(HudBuilder.Img(card, HudBuilder.S("panel"), new Color32(0x6E, 0xA8, 0x7C, 0xFF), true), 46f / 20f);
        RectTransform title = HudBuilder.Rect("Title", card);
        HudBuilder.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(260, 36));
        book.viewTitle = HudBuilder.Text(title, font, null, 26, Color.white, TextAlignmentOptions.Center, "Lê Duẩn");
        RectTransform area = HudBuilder.Rect("Area", card);
        HudBuilder.Place(area, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -54), new Vector2(260, 22));
        book.viewArea = HudBuilder.Text(area, font, null, 14, Color.white, TextAlignmentOptions.Center, "Quận 1");
        book.viewArea.fontStyle = FontStyles.Normal;
        RectTransform sheet = HudBuilder.Rect("Sheet", card);
        sheet.anchorMin = Vector2.zero;
        sheet.anchorMax = Vector2.one;
        sheet.offsetMin = new Vector2(14, 44);
        sheet.offsetMax = new Vector2(-14, -86);
        HudBuilder.Sliced(HudBuilder.Img(sheet, HudBuilder.S("panel"), new Color32(0xFB, 0xF4, 0xE6, 0xFF), false), 46f / 14f);
        RectTransform body = HudBuilder.Rect("Body", sheet);
        HudBuilder.Stretch(body);
        body.offsetMin = new Vector2(12, 10);
        body.offsetMax = new Vector2(-12, -10);
        book.viewBody = HudBuilder.Text(body, font, null, 15, Ink, TextAlignmentOptions.TopLeft, "Trang thông tin");
        book.viewBody.fontStyle = FontStyles.Normal;
        book.viewBody.textWrappingMode = TextWrappingModes.Normal;
        book.viewBody.enableAutoSizing = true;  // long pages shrink to fit the card
        book.viewBody.fontSizeMin = 11;
        book.viewBody.fontSizeMax = 15;
        RectTransform counter = HudBuilder.Rect("Counter", card);
        HudBuilder.Place(counter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 12), new Vector2(200, 22));
        book.viewCounter = HudBuilder.Text(counter, font, null, 14, Color.white, TextAlignmentOptions.Center, "Mặt trước");

        RectTransform prev = HudBuilder.Rect("Prev", view);
        HudBuilder.Place(prev, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(-95, -250), new Vector2(80, 44));
        book.prev = PillButton(prev, font, "<", false, 24);
        RectTransform next = HudBuilder.Rect("Next", view);
        HudBuilder.Place(next, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(95, -250), new Vector2(80, 44));
        book.next = PillButton(next, font, ">", true, 24);
        view.gameObject.SetActive(false);

        panel.gameObject.SetActive(false);
        return book;
    }
}
