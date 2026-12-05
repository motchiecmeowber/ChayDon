using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Builds the main screen's map (GDD 6.2) into the open Home scene: a vertical ScrollRect behind the top bar and the
// buttons, holding the tall road picture (Tools/Blender/lam_mem_ban_do.py) and one button per area showing its low-poly scene
// (Tools/Blender/ve_canh_quan.py), in colour and grey, with a light cloud and padlock for locked areas, a yellow ring
// under the area being played, a ribbon with its name, and the unlock popup.
public static class AreaMapBuilder
{
    const string MapFolder = "Assets/_Project/Art/UI/Map";
    const string AreasPath = "Assets/_Project/Data/Areas.asset";
    static readonly Color Grass = new Color32(0x83, 0xAB, 0x43, 0xFF);  // the map picture's grass (most common colour)
    const float PictureW = 1080f, PictureH = 2340f;   // the road picture (px)
    const float Scene = 540f, SceneLift = 60f;        // scene picture size, and how far above its spot it is centred

    // Area code, name, and where its scene stands on the road picture (px from the top left), in unlock order: the GDD's
    // three areas, then a mystery stop under clouds (areas to come)
    static readonly (string code, string name, float x, float y)[] Places =
    {
        ("Q1", "Quận 1", 770f, 1990f), ("Q3", "Quận 3", 290f, 1560f), ("Q5", "Quận 5", 780f, 1060f),
        ("BI_AN", "???", 290f, 560f),
    };

    public static AreaMap Build(RectTransform safe, TMP_FontAsset font, HomeScreen home, Color ink)
    {
        var list = AssetDatabase.LoadAssetAtPath<AreaList>(AreasPath);
        if (list == null || list.areas == null || list.areas.Length == 0)
        {
            Debug.LogWarning("[AreaMapBuilder] Areas.asset missing: run Chạy Đơn/Build Run Scene first, then rebuild Home.");
            return null;
        }
        ConfigureSprites();

        // Scroll view filling the screen, behind everything else on the main screen
        RectTransform view = HudBuilder.Rect("MapScroll", safe.parent);
        HudBuilder.Stretch(view);
        view.SetAsFirstSibling();
        HudBuilder.Img(view, null, Grass, true);
        view.gameObject.AddComponent<RectMask2D>();
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.viewport = view;
        RectTransform content = HudBuilder.Rect("Content", view);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        scroll.content = content;
        RectTransform picture = HudBuilder.Rect("Picture", content);  // the areas sit on the picture, room stays under it
        picture.anchorMin = new Vector2(0f, 1f);
        picture.anchorMax = new Vector2(1f, 1f);
        picture.pivot = new Vector2(0.5f, 1f);
        HudBuilder.Img(picture, Sprite("nen_ban_do"), Color.white, false);
        // The room under the picture: grass, bushes and trees cut from the picture itself and the road's rounded end
        // (Tools/Map/lam_co_duoi.py), a 1080x320 strip at the picture's own scale
        RectTransform grass = HudBuilder.Rect("Grass", picture);
        grass.anchorMin = new Vector2(0f, -320f / PictureH);
        grass.anchorMax = new Vector2(1f, 0f);
        grass.offsetMin = grass.offsetMax = Vector2.zero;
        HudBuilder.Img(grass, Sprite("co_duoi"), Color.white, false);
        var fit = content.gameObject.AddComponent<MapContentFit>();
        fit.picture = picture;
        fit.aspect = PictureW / PictureH;

        var map = view.gameObject.AddComponent<AreaMap>();
        map.list = list;
        map.home = home;
        map.scroll = scroll;
        map.tiles = new AreaMap.Tile[Places.Length];
        for (int i = 0; i < Places.Length; i++)
        {
            var place = Places[i];
            AreaData area = System.Array.Find(list.areas, a => a != null && a.displayName == place.name);
            map.tiles[i] = Tile(picture, place.code, place.name, place.x, place.y, area, font, ink);
        }
        BuildRun(picture, font, map, home);
        map.unlock = BuildUnlock(safe, font, ink);
        return map;
    }

    // Chạy đơn: an orange pill (▶, the action, the area and its cards) that AreaMap puts under the chosen area.
    static void BuildRun(RectTransform content, TMP_FontAsset font, AreaMap map, HomeScreen home)
    {
        RectTransform run = HudBuilder.Rect("Run", content);
        run.anchorMin = run.anchorMax = new Vector2(0.5f, 0.5f);
        run.pivot = new Vector2(0.5f, 1f);
        run.sizeDelta = new Vector2(196, 64);
        Image bg = HudBuilder.Img(run, HudBuilder.S("pill"), new Color32(0xFF, 0x65, 0x00, 0xFF), true);
        HudBuilder.Sliced(bg, 63f / 32f);
        var shade = run.gameObject.AddComponent<Shadow>();
        shade.effectColor = new Color(0f, 0f, 0f, 0.25f);
        shade.effectDistance = new Vector2(0, -4);
        home.run = run.gameObject.AddComponent<Button>();
        home.run.targetGraphic = bg;
        HudBuilder.Touch(home.run);
        RectTransform play = HudBuilder.Rect("Play", run);
        HudBuilder.Place(play, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(34, 0), new Vector2(26, 26));
        HudBuilder.Img(play, HudBuilder.S("play"), Color.white, false);
        RectTransform title = HudBuilder.Rect("Title", run);
        HudBuilder.Place(title, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -6), new Vector2(130, 30));
        HudBuilder.Text(title, font, null, 22, Color.white, TextAlignmentOptions.MidlineLeft, "Chạy đơn");
        RectTransform info = HudBuilder.Rect("Info", run);
        HudBuilder.Place(info, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 8), new Vector2(130, 20));
        map.runInfo = HudBuilder.Text(info, font, null, 14, Color.white, TextAlignmentOptions.MidlineLeft, "Quận 1 · 0/9 thẻ");
        map.runButton = run;
    }

    // One area: its scene (a button), the ring under it, the cloud and padlock, the name ribbon.
    static AreaMap.Tile Tile(RectTransform content, string code, string name, float x, float y, AreaData area,
                             TMP_FontAsset font, Color ink)
    {
        var tile = new AreaMap.Tile { area = area, comingName = name };
        RectTransform rt = HudBuilder.Rect($"Area {name}", content);
        float cx = x / PictureW, cy = 1f - (y - SceneLift) / PictureH;
        float hw = Scene * 0.5f / PictureW, hh = Scene * 0.5f / PictureH;
        rt.anchorMin = new Vector2(cx - hw, cy - hh);
        rt.anchorMax = new Vector2(cx + hw, cy + hh);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        tile.rect = rt;

        RectTransform ring = HudBuilder.Rect("Ring", rt);
        ring.anchorMin = new Vector2(0.12f, 0.08f);
        ring.anchorMax = new Vector2(0.88f, 0.34f);
        ring.offsetMin = ring.offsetMax = Vector2.zero;
        HudBuilder.Img(ring, HudBuilder.S("ring"), new Color32(0xFF, 0xC6, 0x10, 0xFF), false);
        tile.ring = ring.gameObject;

        RectTransform pic = HudBuilder.Rect("Scene", rt);
        HudBuilder.Stretch(pic);
        tile.picture = HudBuilder.Img(pic, Sprite($"canh_{code}"), Color.white, true);
        tile.picture.preserveAspect = true;
        tile.colour = Sprite($"canh_{code}");
        tile.grey = Sprite($"canh_{code}_xam");
        tile.button = pic.gameObject.AddComponent<Button>();
        tile.button.targetGraphic = tile.picture;
        tile.button.transition = Selectable.Transition.None;

        RectTransform cloud = HudBuilder.Rect("Cloud", rt);
        cloud.anchorMin = new Vector2(0.05f, 0.25f);
        cloud.anchorMax = new Vector2(0.95f, 0.9f);
        cloud.offsetMin = cloud.offsetMax = Vector2.zero;
        HudBuilder.Img(cloud, Sprite("may"), new Color(1f, 1f, 1f, 0.75f), false);
        tile.cloud = cloud.gameObject.AddComponent<CanvasGroup>();
        tile.cloud.blocksRaycasts = false;

        // One-line name plate under the scene: ink-rimmed pill, padlock before the name when locked
        RectTransform plate = HudBuilder.Rect("Plate", rt);
        HudBuilder.Place(plate, new Vector2(0.5f, 0.04f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132, 40));
        HudBuilder.Sliced(HudBuilder.Img(plate, HudBuilder.S("pill"), ink, false), 63f / 20f);
        RectTransform inside = HudBuilder.Rect("Fill", plate);
        HudBuilder.Stretch(inside);
        inside.offsetMin = new Vector2(3f, 3f);
        inside.offsetMax = new Vector2(-3f, -3f);
        tile.plate = HudBuilder.Img(inside, HudBuilder.S("pill"), Color.white, false);
        HudBuilder.Sliced(tile.plate, 63f / 17f);
        RectTransform row = HudBuilder.Rect("Row", inside);
        HudBuilder.Stretch(row);
        HudBuilder.Row(row, 4, TextAnchor.MiddleCenter, new RectOffset(10, 10, 0, 0));
        RectTransform padlock = HudBuilder.Rect("Padlock", row);
        HudBuilder.Fixed(padlock, 20, 20);
        HudBuilder.Img(padlock, Sprite("khoa"), Color.white, false).preserveAspect = true;
        tile.padlock = padlock.gameObject;
        tile.label = HudBuilder.Text(HudBuilder.Rect("Name", row), font, null, 19, ink, TextAlignmentOptions.Center, name);
        return tile;
    }

    static Sprite Sprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>($"{MapFolder}/{file}.png");

    // Map pictures: UI sprites, no mipmaps, full size (the road picture is 2340 px tall); scenes readable so taps on
    // their transparent corners can pass through.
    static void ConfigureSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MapFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            bool scene = System.IO.Path.GetFileName(path).StartsWith("canh_");
            if (ti.textureType == TextureImporterType.Sprite && !ti.mipmapEnabled && ti.maxTextureSize == 4096 &&
                ti.isReadable == scene)
                continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 4096;
            ti.isReadable = scene;
            ti.SaveAndReimport();
        }
    }

    // ---------- unlock popup ----------

    static UnlockPopup BuildUnlock(RectTransform safe, TMP_FontAsset font, Color ink)
    {
        RectTransform root = HudBuilder.Rect("Unlock", safe);
        HudBuilder.Stretch(root);
        RectTransform shade = HudBuilder.Rect("Backdrop", root);
        HudBuilder.Stretch(shade);
        shade.offsetMin = new Vector2(-200f, -200f);  // past the safe area too
        shade.offsetMax = new Vector2(200f, 200f);
        var backdrop = shade.gameObject.AddComponent<Button>();
        backdrop.targetGraphic = HudBuilder.Img(shade, null, new Color(0.08f, 0.08f, 0.1f, 0.5f), true);
        backdrop.transition = Selectable.Transition.None;
        RectTransform card = HudBuilder.Rect("Card", root);
        HudBuilder.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 0f));
        HudBuilder.Sliced(HudBuilder.Img(card, HudBuilder.S("panel"), Color.white, true), 46f / 20f);
        var col = card.gameObject.AddComponent<VerticalLayoutGroup>();
        col.padding = new RectOffset(16, 16, 16, 16);
        col.spacing = 8;
        col.childControlWidth = col.childControlHeight = true;
        col.childForceExpandHeight = false;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var p = root.gameObject.AddComponent<UnlockPopup>();
        p.backdrop = backdrop;
        RectTransform band = HudBuilder.Rect("Band", card);  // coloured title band, as on the run's popups
        band.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
        HudBuilder.Sliced(HudBuilder.Img(band, HudBuilder.S("pill"), new Color32(0xFF, 0xC6, 0x10, 0xFF), false), 63f / 24f);
        RectTransform bandText = HudBuilder.Rect("Text", band);
        HudBuilder.Stretch(bandText);
        p.title = HudBuilder.Text(bandText, font, null, 22, ink, TextAlignmentOptions.Center, "Mở Quận 3");
        p.level = Pair(card, font, "Cấp yêu cầu", ink);
        p.cards = Pair(card, font, "Thẻ Quận 1", ink);
        p.basePrice = Pair(card, font, "Giá khi đủ thẻ", ink);
        p.price = Pair(card, font, "Giá hiện tại", ink);
        p.status = Line(card, font, "Cần đạt cấp 5.", 13, new Color32(0x6E, 0x6A, 0x73, 0xFF), false);
        p.open = Button(card, font, "Mở khu vực", true, ink);
        RectTransform close = HudBuilder.Rect("Close", card);
        close.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        HudBuilder.Place(close, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-10f, -10f), Vector2.zero);
        p.close = HudBuilder.IconButton(close, "close", 44, ink, 0f);
        root.gameObject.AddComponent<BackButton>().press = p.close;
        root.gameObject.SetActive(false);
        return p;
    }

    static TMP_Text Line(RectTransform parent, TMP_FontAsset font, string text, float size, Color color, bool bold)
    {
        TMP_Text t = HudBuilder.Text(HudBuilder.Rect("Text", parent), font, null, size, color, TextAlignmentOptions.Center, text);
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    static TMP_Text Pair(RectTransform parent, TMP_FontAsset font, string label, Color ink)
    {
        RectTransform row = HudBuilder.Rect(label, parent);
        HudBuilder.Row(row, 8, TextAnchor.MiddleLeft, new RectOffset(0, 0, 2, 2));
        HudBuilder.Text(HudBuilder.Rect("Label", row), font, null, 15, ink, TextAlignmentOptions.MidlineLeft, label).fontStyle =
            FontStyles.Normal;
        TMP_Text v = HudBuilder.Text(HudBuilder.Rect("Value", row), font, null, 15, ink, TextAlignmentOptions.MidlineRight, "0");
        v.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return v;
    }

    static Button Button(RectTransform parent, TMP_FontAsset font, string label, bool primary, Color ink)
    {
        RectTransform rt = HudBuilder.Rect(label, parent);
        HudBuilder.Fixed(rt, 0, 46);
        Image bg = HudBuilder.Img(rt, HudBuilder.S("pill"), primary ? HudBuilder.Blue : HudBuilder.Cream, true);
        HudBuilder.Sliced(bg, 63f / 23f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        RectTransform text = HudBuilder.Rect("Label", rt);
        HudBuilder.Stretch(text);
        HudBuilder.Text(text, font, null, 18, primary ? Color.white : ink, TextAlignmentOptions.Center, label);
        return HudBuilder.Touch(button);
    }
}
