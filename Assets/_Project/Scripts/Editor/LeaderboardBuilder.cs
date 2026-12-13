using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds the Bảng xếp hạng panel (same look as Cài đặt): dim backdrop, cream card with a round close button, two tabs
// (Tổng xu, Cấp), a scrolling list of rows (rank, name, value), the player's own row pinned under it and a status
// line; plus the name prompt (input field, Hủy / Lưu) as its own overlay.
public static class LeaderboardBuilder
{
    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);
    static readonly Color Sheet = new Color32(0xF3, 0xE9, 0xD6, 0xFF);
    static readonly Color Orange = new Color32(0xFF, 0x65, 0x00, 0xFF);
    static readonly Color Mine = new Color32(0xFF, 0xE3, 0xC7, 0xFF);
    const float CardW = 320f, CardH = 540f, RowH = 40f;

    internal static LeaderboardPanel Build(RectTransform parent, TMP_FontAsset font)
    {
        RectTransform root = HudBuilder.Rect("Leaderboard", parent);
        HudBuilder.Stretch(root);
        root.offsetMin = new Vector2(-200f, -200f);  // the dim reaches past the safe area
        root.offsetMax = new Vector2(200f, 200f);
        var panel = root.gameObject.AddComponent<LeaderboardPanel>();

        RectTransform view = HudBuilder.Rect("Board", root);
        HudBuilder.Stretch(view);
        panel.view = view.gameObject;
        RectTransform shade = HudBuilder.Rect("Backdrop", view);
        HudBuilder.Stretch(shade);
        panel.backdrop = shade.gameObject.AddComponent<Button>();
        panel.backdrop.targetGraphic = HudBuilder.Img(shade, null, new Color(0.08f, 0.08f, 0.1f, 0.55f), true);
        panel.backdrop.transition = Selectable.Transition.None;

        RectTransform card = HudBuilder.Rect("Card", view);
        HudBuilder.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardW, CardH));
        HudBuilder.Sliced(HudBuilder.Img(card, HudBuilder.S("panel"), HudBuilder.Cream, true), 46f / 20f);
        card.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -5);
        RectTransform title = HudBuilder.Rect("Title", card);
        HudBuilder.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(220, 40));
        HudBuilder.Text(title, font, null, 28, Ink, TextAlignmentOptions.Center, "Xếp hạng");
        RectTransform close = HudBuilder.Rect("Close", card);
        HudBuilder.Place(close, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-12, -12), Vector2.zero);
        panel.close = HudBuilder.IconButton(close, "close", 48, Ink, 0f);

        panel.coinsTab = Tab(card, font, "CoinsTab", "Tổng xu", -70f);
        panel.levelTab = Tab(card, font, "LevelTab", "Cấp", 70f);

        // List: a scroll view on a darker sheet, rows stacked from the top
        RectTransform sheet = HudBuilder.Rect("List", card);
        HudBuilder.Stretch(sheet);
        sheet.offsetMin = new Vector2(16, 72);
        sheet.offsetMax = new Vector2(-16, -116);
        HudBuilder.Sliced(HudBuilder.Img(sheet, HudBuilder.S("panel"), Sheet, true), 46f / 14f);
        RectTransform viewport = HudBuilder.Rect("Viewport", sheet);
        HudBuilder.Stretch(viewport);
        viewport.offsetMin = new Vector2(6, 6);
        viewport.offsetMax = new Vector2(-6, -6);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = HudBuilder.Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        var stack = content.gameObject.AddComponent<VerticalLayoutGroup>();
        stack.spacing = 4;
        stack.childControlWidth = stack.childControlHeight = true;
        stack.childForceExpandWidth = true;
        stack.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = sheet.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        panel.content = content;

        panel.rowTemplate = Row(content, font, "Row", Color.white).gameObject;
        panel.rowTemplate.AddComponent<LayoutElement>().preferredHeight = RowH;
        panel.rowTemplate.SetActive(false);

        RectTransform status = HudBuilder.Rect("Status", sheet);
        HudBuilder.Stretch(status);
        status.offsetMin = new Vector2(16, 16);
        status.offsetMax = new Vector2(-16, -16);
        panel.status = HudBuilder.Text(status, font, null, 17, Ink, TextAlignmentOptions.Center, "Đang tải...");
        panel.status.fontStyle = FontStyles.Normal;
        panel.status.textWrappingMode = TextWrappingModes.Normal;

        // The player's own row, pinned under the list
        RectTransform me = Row(card, font, "Me", Mine);
        HudBuilder.Place(me, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(CardW - 32, 44));
        panel.meRow = me.gameObject;
        me.gameObject.SetActive(false);

        view.gameObject.AddComponent<BackButton>().press = panel.close;
        view.gameObject.SetActive(false);
        BuildPrompt(root, font, panel);
        return panel;
    }

    // Tab pill under the title, 'x' from the card's centre.
    static Button Tab(RectTransform card, TMP_FontAsset font, string name, string label, float x)
    {
        RectTransform rt = HudBuilder.Rect(name, card);
        HudBuilder.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -64), new Vector2(128, 42));
        Image bg = HudBuilder.Img(rt, HudBuilder.S("pill"), Orange, true);
        HudBuilder.Sliced(bg, 63f / 21f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.transition = Selectable.Transition.None;
        RectTransform t = HudBuilder.Rect("Label", rt);
        HudBuilder.Stretch(t);
        HudBuilder.Text(t, font, null, 18, Color.white, TextAlignmentOptions.Center, label);
        return HudBuilder.Touch(button);
    }

    // A row: rank, name (cut short if long: the font has no ellipsis), value on the right.
    static RectTransform Row(RectTransform parent, TMP_FontAsset font, string name, Color fill)
    {
        RectTransform row = HudBuilder.Rect(name, parent);
        HudBuilder.Sliced(HudBuilder.Img(row, HudBuilder.S("pill"), fill, false), 63f / 20f);
        Cell(row, font, "Rank", 0f, 40f, TextAlignmentOptions.Center, "1");
        TMP_Text who = Cell(row, font, "Name", 44f, -120f, TextAlignmentOptions.MidlineLeft, "Út");
        who.overflowMode = TextOverflowModes.Truncate;
        Cell(row, font, "Value", -12f, 0f, TextAlignmentOptions.MidlineRight, "0");
        return row;
    }

    // Text spanning the row from 'left' (from its left edge) to 'right' (0: right edge, < 0: that far from it,
    // > 0: a fixed width from 'left').
    static TMP_Text Cell(RectTransform row, TMP_FontAsset font, string name, float left, float right,
                         TextAlignmentOptions align, string sample)
    {
        RectTransform rt = HudBuilder.Rect(name, row);
        HudBuilder.Stretch(rt);
        if (name == "Value")
        {
            rt.anchorMin = new Vector2(1, 0);
            rt.pivot = new Vector2(1, 0.5f);
            rt.offsetMin = new Vector2(-120, 0);
            rt.offsetMax = new Vector2(left, 0);
        }
        else if (right > 0f)
        {
            rt.anchorMax = new Vector2(0, 1);
            rt.offsetMin = new Vector2(left, 0);
            rt.offsetMax = new Vector2(left + right, 0);
        }
        else
        {
            rt.offsetMin = new Vector2(left, 0);
            rt.offsetMax = new Vector2(right, 0);
        }
        return HudBuilder.Text(rt, font, null, 17, Ink, align, sample);
    }

    // Name prompt: its own dim, an orange title band, a hint, the input field, Hủy / Lưu side by side.
    static void BuildPrompt(RectTransform root, TMP_FontAsset font, LeaderboardPanel panel)
    {
        RectTransform box = HudBuilder.Rect("NamePrompt", root);
        HudBuilder.Stretch(box);
        HudBuilder.Img(box, null, new Color(0.08f, 0.08f, 0.1f, 0.55f), true);
        RectTransform card = HudBuilder.Rect("Card", box);
        HudBuilder.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(300, 260));
        HudBuilder.Sliced(HudBuilder.Img(card, HudBuilder.S("panel"), Color.white, true), 46f / 20f);
        card.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -6);

        RectTransform band = HudBuilder.Rect("Band", card);
        HudBuilder.Place(band, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(268, 48));
        HudBuilder.Sliced(HudBuilder.Img(band, HudBuilder.S("pill"), Orange, false), 63f / 24f);
        RectTransform title = HudBuilder.Rect("Title", band);
        HudBuilder.Stretch(title);
        HudBuilder.Text(title, font, null, 22, Color.white, TextAlignmentOptions.Center, "Tên của bạn");

        RectTransform hint = HudBuilder.Rect("Hint", card);
        HudBuilder.Place(hint, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(264, 44));
        panel.promptHint = HudBuilder.Text(hint, font, null, 15, Ink, TextAlignmentOptions.Center,
                                           "Tên hiện trên bảng xếp hạng, 3–16 ký tự.");
        panel.promptHint.fontStyle = FontStyles.Normal;
        panel.promptHint.textWrappingMode = TextWrappingModes.Normal;

        panel.nameInput = Input(card, font);

        panel.cancel = Pill(card, font, "Cancel", "Hủy", -68f, HudBuilder.Blue);
        panel.save = Pill(card, font, "Save", "Lưu", 68f, Orange);
        box.gameObject.AddComponent<BackButton>().press = panel.cancel;
        panel.prompt = box.gameObject;
        box.gameObject.SetActive(false);
    }

    // TMP input field: a sheet with a masked text area holding the placeholder and the text.
    static TMP_InputField Input(RectTransform card, TMP_FontAsset font)
    {
        RectTransform rt = HudBuilder.Rect("Input", card);
        HudBuilder.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -122), new Vector2(264, 50));
        Image bg = HudBuilder.Img(rt, HudBuilder.S("pill"), Sheet, true);
        HudBuilder.Sliced(bg, 63f / 25f);
        RectTransform area = HudBuilder.Rect("Text Area", rt);
        HudBuilder.Stretch(area);
        area.offsetMin = new Vector2(18, 6);
        area.offsetMax = new Vector2(-18, -6);
        area.gameObject.AddComponent<RectMask2D>();
        RectTransform ph = HudBuilder.Rect("Placeholder", area);
        HudBuilder.Stretch(ph);
        TMP_Text placeholder = HudBuilder.Text(ph, font, null, 20, new Color(0.17f, 0.16f, 0.2f, 0.4f),
                                               TextAlignmentOptions.MidlineLeft, "Ví dụ: Út Nhanh");
        placeholder.fontStyle = FontStyles.Normal;
        RectTransform tx = HudBuilder.Rect("Text", area);
        HudBuilder.Stretch(tx);
        TMP_Text text = HudBuilder.Text(tx, font, null, 20, Ink, TextAlignmentOptions.MidlineLeft, "");
        var input = rt.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = bg;
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.fontAsset = font;
        input.pointSize = 20;
        input.characterLimit = Online.NameMax;
        input.lineType = TMP_InputField.LineType.SingleLine;
        return input;
    }

    static Button Pill(RectTransform card, TMP_FontAsset font, string name, string label, float x, Color fill)
    {
        RectTransform rt = HudBuilder.Rect(name, card);
        HudBuilder.Place(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 16), new Vector2(122, 52));
        Image bg = HudBuilder.Img(rt, HudBuilder.S("pill"), fill, true);
        HudBuilder.Sliced(bg, 63f / 26f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        RectTransform t = HudBuilder.Rect("Label", rt);
        HudBuilder.Stretch(t);
        HudBuilder.Text(t, font, null, 20, Color.white, TextAlignmentOptions.Center, label);
        return HudBuilder.Touch(button);
    }
}
