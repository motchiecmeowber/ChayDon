using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Rebuilds the Home scene (GDD 6.2): the area map with Chạy đơn under the chosen area, level and EXP, coins and
// Cài đặt floating on top, Sổ Ký Ức and Xếp hạng as round icons in a column under the gear.
public static class HomeSceneSetup
{
    const string ScenePath = "Assets/Scenes/Home.unity";
    const string CatalogPath = "Assets/_Project/Data/OrderCatalog.asset";

    static readonly Color Paper = new Color32(0xFF, 0xF3, 0xD6, 0xFF);
    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);
    static readonly Color Yellow = new Color32(0xFF, 0xC6, 0x10, 0xFF);  // palette "vang"
    static readonly Color Orange = new Color32(0xFF, 0x65, 0x00, 0xFF);  // palette "cam"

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

        // Top: floating white pills with a soft shadow (no bar, no rims): level and EXP on the left, coins and the gear
        // on the right; the map shows between them
        RectTransform levelPill = Pill(safe, "Level", new Vector2(0, 1), new Vector2(12, -12), new Vector2(160, 46));
        RectTransform badge = HudBuilder.Rect("Badge", levelPill);
        HudBuilder.Place(badge, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(5, 0), new Vector2(36, 36));
        HudBuilder.Img(badge, HudBuilder.S("circle"), Yellow, false);
        RectTransform levelText = HudBuilder.Rect("Value", badge);
        HudBuilder.Stretch(levelText);
        home.level = HudBuilder.Text(levelText, font, null, 20, Ink, TextAlignmentOptions.Center, "1");
        RectTransform caption = HudBuilder.Rect("Caption", levelPill);
        HudBuilder.Place(caption, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -3), new Vector2(110, 20));
        HudBuilder.Text(caption, font, null, 14, Ink, TextAlignmentOptions.MidlineLeft, "Cấp độ");
        RectTransform track = HudBuilder.Rect("ExpTrack", levelPill);
        HudBuilder.Place(track, new Vector2(0, 0), new Vector2(0, 0), new Vector2(50, 9), new Vector2(98, 10));
        HudBuilder.Sliced(HudBuilder.Img(track, HudBuilder.S("pill"), new Color32(0xE4, 0xE0, 0xD8, 0xFF), false), 63f / 5f);
        home.expFill = HudBuilder.Rect("Fill", track);
        home.expFill.anchorMin = Vector2.zero;
        home.expFill.anchorMax = new Vector2(0.3f, 1f);
        home.expFill.offsetMin = home.expFill.offsetMax = Vector2.zero;
        HudBuilder.Sliced(HudBuilder.Img(home.expFill, HudBuilder.S("pill"), HudBuilder.Blue, false), 63f / 5f);

        RectTransform gear = HudBuilder.Rect("Settings", safe);
        HudBuilder.Place(gear, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-35, -35), Vector2.zero);
        home.settingsButton = HudBuilder.IconButton(gear, "gear", 46, Ink, 0f);
        home.settingsButton.targetGraphic.color = Color.white;
        RectTransform coins = Pill(safe, "Coins", new Vector2(1, 1), new Vector2(-66, -12), new Vector2(110, 46));
        RectTransform coinIcon = HudBuilder.Rect("Coin", coins);
        HudBuilder.Place(coinIcon, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22, 0), new Vector2(28, 28));
        HudBuilder.Img(coinIcon, HudBuilder.S("coin"), Color.white, false);
        RectTransform coinValue = HudBuilder.Rect("Value", coins);
        HudBuilder.Stretch(coinValue);
        coinValue.offsetMin = new Vector2(40, 0);
        coinValue.offsetMax = new Vector2(-14, 0);
        home.coins = HudBuilder.Text(coinValue, font, null, 20, Ink, TextAlignmentOptions.MidlineRight, "0");

        // Sổ Ký Ức and Xếp hạng: round white icons in a column under the gear
        home.book = Side(safe, "Book", "book", -96f);
        home.rankButton = Side(safe, "Rank", "trophy", -158f);

        // A short message near the bottom (Xếp hạng)
        RectTransform toast = HudBuilder.Rect("Toast", safe);
        HudBuilder.Place(toast, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(260, 42));
        HudBuilder.Sliced(HudBuilder.Img(toast, HudBuilder.S("pill"), new Color(0.17f, 0.16f, 0.2f, 0.9f), false), 63f / 21f);
        home.toast = toast.gameObject.AddComponent<CanvasGroup>();
        home.toast.blocksRaycasts = false;
        RectTransform toastText = HudBuilder.Rect("Text", toast);
        HudBuilder.Stretch(toastText);
        home.toastText = HudBuilder.Text(toastText, font, null, 16, Color.white, TextAlignmentOptions.Center, "Bảng xếp hạng sắp có");
        toast.gameObject.SetActive(false);

        // The map fills the screen; Chạy đơn sits under the chosen area, and a round ▶ in the corner takes its place
        // while it is scrolled out of view
        AreaMap map = AreaMapBuilder.Build(safe, font, home, Ink);
        if (map == null)
        {
            Debug.LogWarning("[HomeSceneSetup] Built without the area map.");
        }
        else
        {
            RectTransform quick = HudBuilder.Rect("QuickRun", safe);
            HudBuilder.Place(quick, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-50, 60), Vector2.zero);
            home.quickRun = HudBuilder.IconButton(quick, "play", 64, Color.white, 0f);
            home.quickRun.targetGraphic.color = Orange;
            map.quickRun = quick.gameObject;
        }
        home.cardBook = BuildBook(safe, font);

        home.settings = SettingsBuilder.Build((RectTransform)root.transform, font, false);
        home.leaderboard = LeaderboardBuilder.Build((RectTransform)root.transform, font);

        // First-time help over everything (the shipper's welcome, then Chạy đơn and the Sổ Ký Ức pointed out)
        var coach = root.AddComponent<HomeCoach>();
        coach.coach = CoachBuilder.Build((RectTransform)root.transform, font);
        coach.home = home;
        var intro = new System.Collections.Generic.List<Sprite>();  // opening pictures, if rendered (Art/UI/Intro)
        for (int i = 1; i <= 3; i++)
        {
            string path = $"Assets/_Project/Art/UI/Intro/intro_{i}.png";
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;  // rendered by Tools/Blender/tao_tranh_mo_dau.py
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
                intro.Add(sprite);
        }
        coach.intro = intro.ToArray();

        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[HomeSceneSetup] Built Home.unity. Play from Boot to go through the whole flow.");
    }

    // White pill floating over the map with a soft shadow, anchored at a corner of the safe area.
    static RectTransform Pill(RectTransform safe, string name, Vector2 corner, Vector2 pos, Vector2 size)
    {
        RectTransform rt = HudBuilder.Rect(name, safe);
        HudBuilder.Place(rt, corner, corner, pos, size);
        HudBuilder.Sliced(HudBuilder.Img(rt, HudBuilder.S("pill"), Color.white, true), 63f / 23f);
        var shade = rt.gameObject.AddComponent<Shadow>();
        shade.effectColor = new Color(0f, 0f, 0f, 0.18f);
        shade.effectDistance = new Vector2(0, -3);
        return rt;
    }

    // A round white icon button in the column under the gear, 'y' from the top of the safe area.
    static Button Side(RectTransform safe, string name, string icon, float y)
    {
        RectTransform rt = HudBuilder.Rect(name, safe);
        HudBuilder.Place(rt, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-35, y), Vector2.zero);
        Button button = HudBuilder.IconButton(rt, icon, 50, Ink, 0f);
        button.targetGraphic.color = Color.white;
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
        HudBuilder.Place(header, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -18), new Vector2(260, 40));
        book.header = HudBuilder.Text(header, font, null, 22, Ink, TextAlignmentOptions.MidlineLeft, "Sổ Ký Ức · Quận 1  0/12");
        RectTransform close = HudBuilder.Rect("Close", panel);
        HudBuilder.Place(close, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -14), Vector2.zero);
        book.close = HudBuilder.IconButton(close, "close", 44, Ink, 0f);
        panel.gameObject.AddComponent<BackButton>().press = book.close;

        RectTransform grid = HudBuilder.Rect("Grid", panel);
        grid.anchorMin = new Vector2(0, 0);
        grid.anchorMax = new Vector2(1, 1);
        grid.offsetMin = new Vector2(12, 12);
        grid.offsetMax = new Vector2(-12, -70);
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
        HudBuilder.SoftShadow(tile);
        RectTransform tileLock = HudBuilder.Rect("Lock", tile);  // where the page count goes, on cards not owned yet
        HudBuilder.Place(tileLock, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 10), new Vector2(24, 24));
        HudBuilder.Img(tileLock, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Map/khoa.png"), Color.white, false)
                  .preserveAspect = true;
        book.tileTemplate = tile.gameObject.AddComponent<Button>();
        book.tileTemplate.targetGraphic = tileBg;
        HudBuilder.Touch(book.tileTemplate);
        RectTransform tilePicture = HudBuilder.Rect("Picture", tile);  // the card's scene, on cards owned
        HudBuilder.Place(tilePicture, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(88, 50));
        tilePicture.gameObject.AddComponent<RawImage>().raycastTarget = false;  // a band cut from the scene (CardBook)
        tilePicture.gameObject.SetActive(false);
        RectTransform name = HudBuilder.Rect("Name", tile);
        HudBuilder.Place(name, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 29), new Vector2(92, 37));
        TMP_Text nameText = HudBuilder.Text(name, font, null, 16, Color.white, TextAlignmentOptions.Center, "Lê Duẩn");
        // Between the picture and the pages: short names on one line, long ones (Nguyễn Thị Minh Khai) on two, smaller
        nameText.textWrappingMode = TextWrappingModes.Normal;
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 10;
        nameText.fontSizeMax = 16;
        RectTransform pages = HudBuilder.Rect("Pages", tile);
        HudBuilder.Place(pages, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 8), new Vector2(90, 20));
        HudBuilder.Text(pages, font, null, 14, Color.white, TextAlignmentOptions.Center, "1/2 trang").fontStyle = FontStyles.Normal;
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
        view.gameObject.AddComponent<BackButton>().press = book.backdrop;

        RectTransform card = HudBuilder.Rect("Card", view);
        // 480 tall so the sheet (262 x 349) has the picture's 3:4 shape: the front fills it with an even margin
        HudBuilder.Place(card, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290, 480));
        HudBuilder.Sliced(HudBuilder.Img(card, HudBuilder.S("panel"), new Color32(0x19, 0xA6, 0x3E, 0xFF), true), 46f / 20f);
        book.pager = card.gameObject.AddComponent<SwipePager>();  // swipe across the card to turn pages
        RectTransform title = HudBuilder.Rect("Title", card);
        HudBuilder.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(260, 36));
        book.viewTitle = HudBuilder.Text(title, font, null, 30, Color.white, TextAlignmentOptions.Center, "Lê Duẩn");
        book.viewTitle.enableAutoSizing = true;  // a long name stays on one line inside the card
        book.viewTitle.fontSizeMin = 18;
        book.viewTitle.fontSizeMax = 30;
        RectTransform area = HudBuilder.Rect("Area", card);
        HudBuilder.Place(area, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -54), new Vector2(260, 22));
        book.viewArea = HudBuilder.Text(area, font, null, 17, Color.white, TextAlignmentOptions.Center, "Quận 1");
        book.viewArea.fontStyle = FontStyles.Normal;
        RectTransform sheet = HudBuilder.Rect("Sheet", card);
        sheet.anchorMin = Vector2.zero;
        sheet.anchorMax = Vector2.one;
        sheet.offsetMin = new Vector2(14, 44);
        sheet.offsetMax = new Vector2(-14, -87);
        HudBuilder.Sliced(HudBuilder.Img(sheet, HudBuilder.S("panel"), new Color32(0xFB, 0xF4, 0xE6, 0xFF), false), 46f / 14f);
        RectTransform viewPicture = HudBuilder.Rect("Picture", sheet);  // the front of the card: the street's scene
        viewPicture.anchorMin = new Vector2(0, 1);
        viewPicture.anchorMax = new Vector2(1, 1);
        viewPicture.pivot = new Vector2(0.5f, 1f);
        viewPicture.anchorMin = Vector2.zero;  // the whole sheet: the front is just the picture
        viewPicture.offsetMin = new Vector2(8, 8);
        viewPicture.offsetMax = new Vector2(-8, -8);
        book.viewPicture = HudBuilder.Img(viewPicture, null, Color.white, false);
        book.viewPicture.preserveAspect = true;
        viewPicture.gameObject.SetActive(false);
        RectTransform body = HudBuilder.Rect("Body", sheet);
        HudBuilder.Stretch(body);
        body.offsetMin = new Vector2(12, 10);
        body.offsetMax = new Vector2(-12, -10);
        book.viewBody = HudBuilder.Text(body, font, null, 18, Ink, TextAlignmentOptions.TopLeft, "Trang thông tin");
        book.viewBody.fontStyle = FontStyles.Normal;
        book.viewBody.textWrappingMode = TextWrappingModes.Normal;
        book.viewBody.enableAutoSizing = true;  // long pages shrink to fit the card
        book.viewBody.fontSizeMin = 14;
        book.viewBody.fontSizeMax = 18;
        RectTransform counter = HudBuilder.Rect("Counter", card);
        HudBuilder.Place(counter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 12), new Vector2(200, 22));
        book.viewCounter = HudBuilder.Text(counter, font, null, 16, Color.white, TextAlignmentOptions.Center, "Mặt trước");

        RectTransform prev = HudBuilder.Rect("Prev", view);
        HudBuilder.Place(prev, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(-70, -278), Vector2.zero);
        book.prev = HudBuilder.IconButton(prev, "chevron", 52, Ink, 0f);
        RectTransform next = HudBuilder.Rect("Next", view);
        HudBuilder.Place(next, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(70, -278), Vector2.zero);
        book.next = HudBuilder.IconButton(next, "chevron", 52, Ink, 180f);
        view.gameObject.SetActive(false);

        panel.gameObject.SetActive(false);
        return book;
    }
}
