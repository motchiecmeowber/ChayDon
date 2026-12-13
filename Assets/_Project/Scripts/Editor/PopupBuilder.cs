using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Builds Prefabs/UI/Popups.prefab (GDD 6.2.4, figure "popup đơn, đơn bị hủy, tổng kết"): white rounded cards over a dim
// layer on their own canvas above the HUD, laid out with layout groups so texts of any length fit. Same font, sprites
// and dp units (360 x 780) as the HUD.
public static class PopupBuilder
{
    const string PrefabPath = "Assets/_Project/Prefabs/UI/Popups.prefab";
    const float CardWidth = 300f;

    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);
    static readonly Color Muted = new Color32(0x6E, 0x6A, 0x73, 0xFF);
    static readonly Color Red = new Color32(0xE5, 0x39, 0x35, 0xFF);
    static readonly Color Gold = new Color32(0xC0, 0x8A, 0x10, 0xFF);
    static readonly Color Note = new Color32(0xFB, 0xF4, 0xE6, 0xFF);    // palette "trim"
    static readonly Color Track = new Color32(0xE4, 0xE0, 0xD8, 0xFF);
    static readonly Color Yellow = new Color32(0xFF, 0xC6, 0x10, 0xFF);  // palette "vang" (as in BangMau_LowPoly)
    static readonly Color Orange = new Color32(0xFF, 0x65, 0x00, 0xFF);  // palette "cam"
    static readonly Color CardGreen = new Color32(0x19, 0xA6, 0x3E, 0xFF);  // palette "la_dam"

    const float TextScale = 1.15f;  // all card text one step larger than the sizes written below

    static TMP_FontAsset font;

    [MenuItem("Chạy Đơn/Build Popups Prefab")]
    static void Build()
    {
        HudBuilder.ConfigureSprites();
        font = HudBuilder.CreateFontAsset();
        Material shadow = HudBuilder.CreateShadowMaterial(font);

        var root = new GameObject("Popups", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.SetActive(false);  // as in HudBuilder: nothing registers with the open scene while it is assembled
        try
        {
            BuildLayout(root, shadow);
            PrefabBuilder.EnsureFolder("Assets/_Project/Prefabs/UI");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        contents.SetActive(true);
        PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
        AssetDatabase.SaveAssets();
        Debug.Log($"[PopupBuilder] Built {PrefabPath}.");
    }

    static void BuildLayout(GameObject root, Material shadow)
    {
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;  // above the HUD
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(360f, 780f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;
        root.AddComponent<CanvasScaleByAspect>();
        var popups = root.AddComponent<Popups>();

        RectTransform dim = HudBuilder.Rect("Dim", root.transform);
        HudBuilder.Stretch(dim);
        popups.dim = HudBuilder.Img(dim, null, new Color(0.08f, 0.08f, 0.1f, 0.45f), true);  // also blocks touches

        RectTransform safe = HudBuilder.Rect("SafeArea", root.transform);
        HudBuilder.Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        popups.order = BuildOrder(safe);
        popups.cancel = BuildCancel(safe);
        popups.summary = BuildSummary(safe);
        popups.quiz = BuildQuiz(safe);
        popups.page = BuildPage(safe);
        popups.speech = BuildSpeech(safe);
        popups.settings = SettingsBuilder.Build(safe, font, true);

        RectTransform fade = HudBuilder.Rect("Fade", root.transform);  // over everything, safe area included
        HudBuilder.Stretch(fade);
        popups.fade = HudBuilder.Img(fade, null, new Color(0.08f, 0.08f, 0.1f, 0f), true);
        RectTransform caption = HudBuilder.Rect("Caption", fade);
        HudBuilder.Stretch(caption);
        popups.fadeCaption = HudBuilder.Text(caption, font, null, 24, Color.white, TextAlignmentOptions.Center, "Tới Quán nước Ngon");
        fade.gameObject.SetActive(false);

        RectTransform count = HudBuilder.Rect("Countdown", safe);
        HudBuilder.Place(count, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 160));
        popups.countdown = HudBuilder.Text(count, font, shadow, 120, Color.white, TextAlignmentOptions.Center, "3");
    }

    static OrderPopup BuildOrder(RectTransform parent)
    {
        RectTransform card = Card(parent, "Order");
        var p = card.gameObject.AddComponent<OrderPopup>();
        Band(card, "Đơn mới", Orange);

        RectTransform head = HudBuilder.Rect("Cargo", card);
        HudBuilder.Row(head, 12, TextAnchor.UpperLeft, new RectOffset(0, 0, 0, 0));
        RectTransform tile = HudBuilder.Rect("IconTile", head);
        HudBuilder.Fixed(tile, 56, 56);
        HudBuilder.Sliced(HudBuilder.Img(tile, HudBuilder.S("panel"), Yellow, false), 46f / 14f);
        p.icon = HudBuilder.Child(tile, "Icon", HudBuilder.S("cup"), Color.white, new Vector2(38, 38)).GetComponent<Image>();
        RectTransform names = Column(head, "Names", 2);
        names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        p.cargoName = Label(names, "Cà phê sữa đá", 17, Ink, false);
        p.damageHint = Label(names, "Đá tan theo thời gian", 14, Muted, true, FontStyles.Normal);

        p.pickup = Pair(card, "Lấy tại", "Quán nước Ngon");
        p.address = Pair(card, "Giao tới", "27 Lý Tự Trọng, Quận 1");
        p.time = Pair(card, "Thời gian", "03:40");
        p.pay = Pair(card, "Tiền công", "25 xu");
        p.slot = Pair(card, "Khung giờ", "Sáng vắng");

        RectTransform bubble = HudBuilder.Rect("Line", card);
        HudBuilder.Sliced(HudBuilder.Img(bubble, HudBuilder.S("panel"), Note, false), 46f / 14f);
        var pad = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
        pad.padding = new RectOffset(12, 12, 10, 10);
        pad.childControlWidth = pad.childControlHeight = true;
        pad.childForceExpandHeight = false;
        p.line = Label(bubble, "Cô Ba: “Ly này khách đợi lâu rồi, chạy lẹ kẻo tan đá nghen!”", 14, Muted, true, FontStyles.Italic);

        // Đổi đơn and Nhận đơn side by side, the same size; the close button in the card's corner goes home
        Spacer(card, 6f);
        RectTransform row = HudBuilder.Rect("Buttons", card);
        HudBuilder.Fixed(row, 0, 56);
        HudBuilder.Row(row, 10, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        p.change = WideButton(row, "replay", "Đổi đơn", false);
        p.accept = WideButton(row, null, "Nhận đơn", true);
        RectTransform close = HudBuilder.Rect("Close", card);
        close.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        HudBuilder.Place(close, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-12, -12), Vector2.zero);
        p.close = HudBuilder.IconButton(close, "close", 44, Ink, 0f);
        card.gameObject.AddComponent<BackButton>().press = p.close;
        return p;
    }

    static CancelPopup BuildCancel(RectTransform parent)
    {
        RectTransform card = Card(parent, "Cancel");
        var p = card.gameObject.AddComponent<CancelPopup>();
        Band(card, "Đơn bị hủy", Red);
        p.reason = Label(card, "Hết thời gian giao. Khách đã hủy đơn.", 15, Ink, true, FontStyles.Normal);
        p.reason.alignment = TextAlignmentOptions.Center;
        Pair(card, "Tiền công", "0 xu");
        p.penalty = Pair(card, "Phạt", "-10 xu");
        p.penalty.color = Red;
        Pair(card, "EXP", "0");
        (p.next, p.home) = IconPair(card, "replay", "Thử lại");
        card.gameObject.AddComponent<BackButton>().press = p.home;
        return p;
    }

    static SummaryPopup BuildSummary(RectTransform parent)
    {
        RectTransform card = Card(parent, "Summary");
        var p = card.gameObject.AddComponent<SummaryPopup>();
        Band(card, "Giao thành công", CardGreen);
        p.coins = Label(card, "+25 xu", 40, Gold, false);
        p.coins.alignment = TextAlignmentOptions.Center;
        RectTransform banner = HudBuilder.Rect("LevelUp", card);
        HudBuilder.Sliced(HudBuilder.Img(banner, HudBuilder.S("panel"), Orange, false), 46f / 14f);
        var pad = banner.gameObject.AddComponent<VerticalLayoutGroup>();
        pad.padding = new RectOffset(12, 12, 6, 6);
        pad.childControlWidth = pad.childControlHeight = true;
        pad.childForceExpandHeight = false;
        Label(banner, "Lên cấp!", 20, Color.white, false).alignment = TextAlignmentOptions.Center;
        banner.gameObject.AddComponent<UiConfetti>();  // a burst each time the banner shows
        p.levelUp = banner.gameObject;

        RectTransform levelRow = HudBuilder.Rect("Level", card);
        HudBuilder.Row(levelRow, 8, TextAnchor.MiddleLeft, new RectOffset(0, 0, 0, 0));
        levelRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        p.level = Label(levelRow, "Cấp 1", 16, Ink, false);
        p.exp = Label(levelRow, "+10 EXP", 15, Ink, false, FontStyles.Normal);
        p.exp.alignment = TextAlignmentOptions.MidlineRight;

        RectTransform track = HudBuilder.Rect("ExpTrack", card);
        HudBuilder.Fixed(track, 0, 10);
        HudBuilder.Sliced(HudBuilder.Img(track, HudBuilder.S("pill"), Track, false), 63f / 5f);
        p.expFill = HudBuilder.Rect("Fill", track);
        p.expFill.anchorMin = Vector2.zero;
        p.expFill.anchorMax = new Vector2(0.4f, 1f);
        p.expFill.offsetMin = p.expFill.offsetMax = Vector2.zero;
        HudBuilder.Sliced(HudBuilder.Img(p.expFill, HudBuilder.S("pill"), HudBuilder.Blue, false), 63f / 5f);

        // New Memory Card (filled in the next step; hidden when no card was earned)
        RectTransform cardBox = Column(card, "NewCard", 6);
        cardBox.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
        cardBox.GetComponent<VerticalLayoutGroup>().childControlWidth = false;  // the card keeps its own card shape
        Label(cardBox, "Thẻ mới", 15, Muted, false, FontStyles.Normal).alignment = TextAlignmentOptions.Center;
        RectTransform face = HudBuilder.Rect("Card", cardBox);
        HudBuilder.Fixed(face, 110, 150);
        face.sizeDelta = new Vector2(110, 150);  // the row does not set its children's width
        HudBuilder.Sliced(HudBuilder.Img(face, HudBuilder.S("panel"), CardGreen, false), 46f / 16f);
        face.gameObject.AddComponent<UiSparkle>().star = VfxBuilder.Sprite("vfx_star");
        CardFace(face, font, 34f, 14f, out p.cardPicture, out p.cardName);
        p.card = cardBox.gameObject;

        (p.next, p.home) = IconPair(card, "next", "Đơn kế");
        return p;
    }

    // A Memory Card face: the street's scene inside the card with an even margin (hidden until set), the name in a band
    // of 'band' px at the bottom, shrinking from 'size' so long names (Thái Văn Lung) stay inside. Both follow the
    // card's own size, whatever the layout gives it.
    static void CardFace(RectTransform face, TMP_FontAsset font, float band, float size, out Image picture, out TMP_Text name)
    {
        const float Margin = 6f;
        RectTransform pic = HudBuilder.Rect("Picture", face);
        HudBuilder.Stretch(pic);
        pic.offsetMin = new Vector2(Margin, band);
        pic.offsetMax = new Vector2(-Margin, -Margin);
        picture = HudBuilder.Img(pic, null, Color.white, false);
        picture.preserveAspect = true;  // the whole scene, not stretched
        pic.gameObject.SetActive(false);
        RectTransform rt = HudBuilder.Rect("Name", face);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(Margin, 3f);
        rt.offsetMax = new Vector2(-Margin, band - 3f);
        name = HudBuilder.Text(rt, font, null, size, Color.white, TextAlignmentOptions.Center, "Lê Duẩn");
        name.textWrappingMode = TextWrappingModes.Normal;
        name.enableAutoSizing = true;
        name.fontSizeMin = 9;
        name.fontSizeMax = size;
    }

    static QuizPopup BuildQuiz(RectTransform parent)
    {
        RectTransform card = Card(parent, "Quiz");
        var p = card.gameObject.AddComponent<QuizPopup>();
        RectTransform head = Band(card, null, HudBuilder.Blue);  // the street on the band; time shows only as the bar below
        p.street = Label(head, "Câu hỏi về đường Lê Duẩn", 16, Color.white, false);
        p.street.enableAutoSizing = true;
        p.street.fontSizeMin = 12;
        p.street.fontSizeMax = p.street.fontSize;
        p.street.alignment = TextAlignmentOptions.Center;
        p.street.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        p.clock = Label(head, "15", 22, Color.white, false);  // kept for QuizPopup, not shown
        p.clock.gameObject.SetActive(false);

        RectTransform track = HudBuilder.Rect("ClockTrack", card);
        HudBuilder.Fixed(track, 0, 8);
        HudBuilder.Sliced(HudBuilder.Img(track, HudBuilder.S("pill"), Track, false), 63f / 4f);
        p.clockFill = HudBuilder.Rect("Fill", track);
        p.clockFill.anchorMin = Vector2.zero;
        p.clockFill.anchorMax = Vector2.one;
        p.clockFill.offsetMin = p.clockFill.offsetMax = Vector2.zero;
        HudBuilder.Sliced(HudBuilder.Img(p.clockFill, HudBuilder.S("pill"), Orange, false), 63f / 4f);

        p.lead = Label(card, "Cô Lan: “Ông Lê Duẩn sinh ra ở tỉnh nào, con còn nhớ bài học không?”", 14, Muted, true, FontStyles.Italic);
        p.prompt = Label(card, "Ông sinh ra ở tỉnh nào?", 18, Ink, true);
        Spacer(card, 4f);
        p.answers = new Button[3];
        p.answerTexts = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            RectTransform rt = HudBuilder.Rect($"Answer{i + 1}", card);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 48f;
            Image bg = HudBuilder.Img(rt, HudBuilder.S("panel"), Yellow, true);
            HudBuilder.Sliced(bg, 46f / 14f);
            var pad = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            pad.padding = new RectOffset(14, 14, 10, 10);
            pad.childControlWidth = pad.childControlHeight = true;
            pad.childForceExpandHeight = false;
            pad.childAlignment = TextAnchor.MiddleLeft;
            p.answers[i] = rt.gameObject.AddComponent<Button>();
            p.answers[i].targetGraphic = bg;
            HudBuilder.Touch(p.answers[i]);
            p.answerTexts[i] = Label(rt, "Đáp án", 16, Ink, true, FontStyles.Normal);
        }
        Spacer(card, 4f);
        RectTransform skipRow = HudBuilder.Rect("Skip", card);
        HudBuilder.Fixed(skipRow, 0, 84);
        p.skip = RoundButton(skipRow, "skip", "Bỏ qua", 0f, false, 52);
        card.gameObject.AddComponent<BackButton>().press = p.skip;
        return p;
    }

    static PagePopup BuildPage(RectTransform parent)
    {
        RectTransform card = Card(parent, "Page");
        var p = card.gameObject.AddComponent<PagePopup>();
        p.title = Label(card, "Chính xác!", 24, Ink, false);
        p.title.alignment = TextAlignmentOptions.Center;
        p.result = Label(card, "Thẻ đã vào Sổ Ký Ức.", 15, Ink, true, FontStyles.Normal);
        p.result.alignment = TextAlignmentOptions.Center;

        RectTransform faceRow = Column(card, "CardFace", 0);
        faceRow.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
        faceRow.GetComponent<VerticalLayoutGroup>().childControlWidth = false;
        RectTransform face = HudBuilder.Rect("Card", faceRow);
        HudBuilder.Fixed(face, 200, 300);  // roomy in the white popup; the picture area (188 x 248) is 3:4 like the scene
        face.sizeDelta = new Vector2(200, 300);  // the row does not set its children's width
        HudBuilder.Sliced(HudBuilder.Img(face, HudBuilder.S("panel"), CardGreen, false), 46f / 16f);
        face.gameObject.AddComponent<UiSparkle>().star = VfxBuilder.Sprite("vfx_star");
        CardFace(face, font, 46f, 20f, out p.cardPicture, out p.cardName);
        p.cardFace = faceRow.gameObject;

        RectTransform box = HudBuilder.Rect("PageBox", card);
        HudBuilder.Sliced(HudBuilder.Img(box, HudBuilder.S("panel"), Note, false), 46f / 14f);
        var pad = box.gameObject.AddComponent<VerticalLayoutGroup>();
        pad.padding = new RectOffset(12, 12, 10, 10);
        pad.childControlWidth = pad.childControlHeight = true;
        pad.childForceExpandHeight = false;
        p.page = Label(box, "Trang thông tin của câu hỏi.", 15, Ink, true, FontStyles.Normal);
        p.pageBox = box.gameObject;
        p.note = Label(card, "Trang này chỉ xem được lần này.", 13, Muted, true, FontStyles.Italic);
        p.note.alignment = TextAlignmentOptions.Center;
        p.next = MakeButton(card, "Tiếp tục", true);
        p.nextLabel = p.next.GetComponentInChildren<TMP_Text>();
        return p;
    }

    // Speech bubble near the bottom, above the horn: speaker's name and line; it grows upward with the text.
    static SpeechPopup BuildSpeech(RectTransform parent)
    {
        RectTransform bubble = HudBuilder.Rect("Speech", parent);
        HudBuilder.Place(bubble, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(CardWidth, 0));
        HudBuilder.Sliced(HudBuilder.Img(bubble, HudBuilder.S("panel"), Color.white, false), 46f / 20f);
        bubble.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -4);
        var col = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
        col.padding = new RectOffset(16, 16, 12, 12);
        col.spacing = 4;
        col.childControlWidth = col.childControlHeight = true;
        col.childForceExpandWidth = true;
        col.childForceExpandHeight = false;
        bubble.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var p = bubble.gameObject.AddComponent<SpeechPopup>();
        p.speaker = Label(bubble, "Chị Ngọc", 15, Orange, false);
        p.line = Label(bubble, "“Ly của Út nè!”", 16, Ink, true, FontStyles.Normal);
        TMP_Text hint = Label(bubble, "Chạm để tiếp", 12, Muted, false, FontStyles.Italic);
        hint.alignment = TextAlignmentOptions.Right;
        return p;
    }

    // ---------- card pieces ----------

    // Coloured title band at the top of a card, white bold title (or, with no title, an empty row for its own content).
    static RectTransform Band(RectTransform card, string title, Color color)
    {
        RectTransform band = HudBuilder.Rect("Band", card);
        HudBuilder.Fixed(band, 0, 48);
        HudBuilder.Sliced(HudBuilder.Img(band, HudBuilder.S("pill"), color, false), 63f / 24f);
        HudBuilder.Row(band, 8, TextAnchor.MiddleCenter, new RectOffset(18, 18, 0, 0));
        band.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
        if (title != null)
            Label(band, title, 20, Color.white, false).alignment = TextAlignmentOptions.Center;
        return band;
    }

    // White rounded card in the middle of the screen; its height follows its content.
    static RectTransform Card(RectTransform parent, string name)
    {
        RectTransform card = HudBuilder.Rect(name, parent);
        HudBuilder.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardWidth, 0));
        HudBuilder.Sliced(HudBuilder.Img(card, HudBuilder.S("panel"), Color.white, true), 46f / 20f);
        var drop = card.gameObject.AddComponent<Shadow>();
        drop.effectColor = new Color(0f, 0f, 0f, 0.3f);
        drop.effectDistance = new Vector2(0, -6);
        var col = card.gameObject.AddComponent<VerticalLayoutGroup>();
        col.padding = new RectOffset(16, 16, 16, 16);
        col.spacing = 10;
        col.childControlWidth = col.childControlHeight = true;
        col.childForceExpandWidth = true;
        col.childForceExpandHeight = false;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return card;
    }

    static RectTransform Column(RectTransform parent, string name, float spacing)
    {
        RectTransform rt = HudBuilder.Rect(name, parent);
        var col = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        col.spacing = spacing;
        col.childControlWidth = col.childControlHeight = true;
        col.childForceExpandWidth = true;
        col.childForceExpandHeight = false;
        return rt;
    }

    static TMP_Text Label(RectTransform parent, string text, float size, Color color, bool wrap, FontStyles style = FontStyles.Bold)
    {
        size = Mathf.Round(size * TextScale);  // read comfortably on a phone held at arm's length
        TMP_Text t = HudBuilder.Text(HudBuilder.Rect("Text", parent), font, null, size, color, TextAlignmentOptions.TopLeft, text);
        t.fontStyle = style;
        if (wrap)
            t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    // "Label ........ value" row; returns the value text.
    static TMP_Text Pair(RectTransform parent, string label, string value)
    {
        RectTransform row = HudBuilder.Rect(label, parent);
        HudBuilder.Row(row, 8, TextAnchor.MiddleLeft, new RectOffset(0, 0, 2, 2));
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
        Label(row, label, 15, Ink, false, FontStyles.Normal);
        TMP_Text v = Label(row, value, 15, Ink, false);  // one line: long addresses shrink to fit
        v.enableAutoSizing = true;
        v.fontSizeMin = 12;
        v.fontSizeMax = v.fontSize;
        v.overflowMode = TextOverflowModes.Truncate;  // the font has no ellipsis; auto-size makes it fit anyway
        v.alignment = TextAlignmentOptions.MidlineRight;
        v.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return v;
    }

    static void Spacer(RectTransform parent, float height)
    {
        var le = HudBuilder.Rect("Space", parent).gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = height;
    }

    // Two round icon buttons of the same size side by side, a small label under each: the main action on the right
    // (blue), Về nhà on the left (cream). Returns (main, home).
    static (Button, Button) IconPair(RectTransform card, string icon, string label)
    {
        Spacer(card, 6f);
        RectTransform row = HudBuilder.Rect("Buttons", card);
        HudBuilder.Fixed(row, 0, 100);
        Button home = RoundButton(row, "house", "Về nhà", -64f, false, 64);
        Button main = RoundButton(row, icon, label, 64f, true, 64);
        return (main, home);
    }

    static Button RoundButton(RectTransform row, string icon, string label, float x, bool primary, float size)
    {
        RectTransform rt = HudBuilder.Rect(label, row);
        HudBuilder.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, 0), Vector2.zero);
        Button b = HudBuilder.IconButton(rt, icon, size, primary ? Color.white : Ink, 0f);
        b.targetGraphic.color = primary ? HudBuilder.Blue : HudBuilder.Cream;
        RectTransform text = HudBuilder.Rect("Label", row);
        HudBuilder.Place(text, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -size - 4), new Vector2(120, 26));
        HudBuilder.Text(text, font, null, 17, Ink, TextAlignmentOptions.Center, label);
        return b;
    }

    // Pill button that shares a row with another of the same size: optional icon before its label.
    static Button WideButton(RectTransform row, string icon, string label, bool primary)
    {
        RectTransform rt = HudBuilder.Rect(label, row);
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.flexibleWidth = 1f;
        le.minHeight = le.preferredHeight = 56f;
        Image bg = HudBuilder.Img(rt, HudBuilder.S("pill"), primary ? HudBuilder.Blue : Orange, true);
        HudBuilder.Sliced(bg, 63f / 28f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        RectTransform content = HudBuilder.Rect("Content", rt);
        HudBuilder.Stretch(content);
        HudBuilder.Row(content, 6, TextAnchor.MiddleCenter, new RectOffset(0, 0, 0, 0));
        if (icon != null)
            HudBuilder.Fixed(HudBuilder.Child(content, "Icon", HudBuilder.S(icon), Color.white, new Vector2(22, 22)), 22, 22);
        HudBuilder.Text(HudBuilder.Rect("Label", content), font, null, 21, Color.white, TextAlignmentOptions.Center, label);
        return HudBuilder.Touch(button);
    }

    // Pill button for the one main action of a card (Nhận đơn, Tiếp tục): blue, large white text.
    static Button MakeButton(RectTransform parent, string label, bool primary)
    {
        if (primary)
            Spacer(parent, 6f);  // a little more room above the first button
        RectTransform rt = HudBuilder.Rect(label, parent);
        HudBuilder.Fixed(rt, 0, 56);
        Image bg = HudBuilder.Img(rt, HudBuilder.S("pill"), primary ? HudBuilder.Blue : HudBuilder.Cream, true);
        HudBuilder.Sliced(bg, 63f / 24f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        RectTransform text = HudBuilder.Rect("Label", rt);
        HudBuilder.Stretch(text);
        HudBuilder.Text(text, font, null, 22, primary ? Color.white : Ink, TextAlignmentOptions.Center, label);
        return HudBuilder.Touch(button);
    }
}
