using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds the Cài đặt panel: dim backdrop, cream card with a round close button, three icon switches (vibration,
// music, sound) and, in a run, two round icon buttons with a small label (Về nhà, Chơi lại); on the main screen a
// pill for Đổi tên (the leaderboard name).
public static class SettingsBuilder
{
    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);
    static readonly Color Sheet = new Color32(0xF3, 0xE9, 0xD6, 0xFF);
    static readonly Color Red = new Color32(0xE7, 0x44, 0x1B, 0xFF);

    internal static SettingsPanel Build(RectTransform parent, TMP_FontAsset font, bool inRun)
    {
        RectTransform root = HudBuilder.Rect("Settings", parent);
        HudBuilder.Stretch(root);
        root.offsetMin = new Vector2(-200f, -200f);  // the dim reaches past the safe area
        root.offsetMax = new Vector2(200f, 200f);
        var panel = root.gameObject.AddComponent<SettingsPanel>();
        RectTransform shade = HudBuilder.Rect("Backdrop", root);  // a sibling under the card, so taps on the card stay there
        HudBuilder.Stretch(shade);
        panel.backdrop = shade.gameObject.AddComponent<Button>();
        panel.backdrop.targetGraphic = HudBuilder.Img(shade, null, new Color(0.08f, 0.08f, 0.1f, 0.55f), true);
        panel.backdrop.transition = Selectable.Transition.None;

        RectTransform card = HudBuilder.Rect("Card", root);
        HudBuilder.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                         new Vector2(300, inRun ? 330 : 350));
        HudBuilder.Sliced(HudBuilder.Img(card, HudBuilder.S("panel"), HudBuilder.Cream, true), 46f / 20f);
        card.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -5);
        RectTransform title = HudBuilder.Rect("Title", card);
        HudBuilder.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(220, 40));
        HudBuilder.Text(title, font, null, 28, Ink, TextAlignmentOptions.Center, "Cài đặt");
        RectTransform close = HudBuilder.Rect("Close", card);
        HudBuilder.Place(close, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-12, -12), Vector2.zero);
        panel.close = HudBuilder.IconButton(close, "close", 48, Ink, 0f);

        // Switches: track and knob above the icon, three in a row on a darker sheet
        RectTransform sheet = HudBuilder.Rect("Switches", card);
        HudBuilder.Place(sheet, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -66), new Vector2(264, 126));
        HudBuilder.Sliced(HudBuilder.Img(sheet, HudBuilder.S("panel"), Sheet, false), 46f / 14f);
        panel.vibrate = Switch(sheet, "Vibrate", "vibrate", -86f);
        panel.music = Switch(sheet, "Music", "music", 0f);
        panel.sound = Switch(sheet, "Sound", "sound", 86f);

        if (inRun)
        {
            panel.home = Round(card, font, "Home", "house", "Về nhà", -66f, new Color32(0xFF, 0x65, 0x00, 0xFF), Color.white);
            panel.replay = Round(card, font, "Replay", "replay", "Chơi lại", 66f, HudBuilder.Blue, Color.white);
            BuildConfirm(root, font, panel);
        }
        else
        {
            panel.rename = Pill(card, font, "Rename", "Đổi tên xếp hạng", 0f, HudBuilder.Blue, out _);
            ((RectTransform)panel.rename.transform).sizeDelta = new Vector2(220, 52);
            ((RectTransform)panel.rename.transform).anchoredPosition = new Vector2(0, 76);
            panel.replayTutorial = Pill(card, font, "ReplayTutorial", "Xem lại hướng dẫn", 0f,
                                        new Color32(0xFF, 0x65, 0x00, 0xFF), out _);
            ((RectTransform)panel.replayTutorial.transform).sizeDelta = new Vector2(220, 52);
        }
        root.gameObject.AddComponent<BackButton>().press = panel.close;
        root.gameObject.SetActive(false);
        return panel;
    }

    static SettingsPanel.Switch Switch(RectTransform sheet, string name, string icon, float x)
    {
        var s = new SettingsPanel.Switch();
        RectTransform track = HudBuilder.Rect(name, sheet);
        HudBuilder.Place(track, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -14), new Vector2(72, 38));
        s.track = HudBuilder.Img(track, HudBuilder.S("pill"), Color.white, true);
        HudBuilder.Sliced(s.track, 63f / 19f);
        s.button = track.gameObject.AddComponent<Button>();
        s.button.targetGraphic = s.track;
        s.button.transition = Selectable.Transition.None;
        HudBuilder.Touch(s.button);
        s.knob = HudBuilder.Rect("Knob", track);
        s.knob.sizeDelta = new Vector2(30, 30);
        HudBuilder.Img(s.knob, HudBuilder.S("circle"), Color.white, false);
        RectTransform glyph = HudBuilder.Rect("Icon", sheet);
        HudBuilder.Place(glyph, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -62), new Vector2(46, 46));
        HudBuilder.Img(glyph, HudBuilder.S(icon), Ink, false);
        return s;
    }

    // Confirm card over the panel (Về nhà, Chơi lại): its own dim, a red title band, what happens, Ở lại / the action
    // side by side and the same size; Back answers Ở lại.
    static void BuildConfirm(RectTransform root, TMP_FontAsset font, SettingsPanel panel)
    {
        RectTransform box = HudBuilder.Rect("Confirm", root);
        HudBuilder.Stretch(box);
        HudBuilder.Img(box, null, new Color(0.08f, 0.08f, 0.1f, 0.45f), true);  // blocks the panel under it
        RectTransform card = HudBuilder.Rect("Card", box);
        HudBuilder.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290, 230));
        HudBuilder.Sliced(HudBuilder.Img(card, HudBuilder.S("panel"), Color.white, true), 46f / 20f);
        var drop = card.gameObject.AddComponent<Shadow>();
        drop.effectColor = new Color(0f, 0f, 0f, 0.3f);
        drop.effectDistance = new Vector2(0, -6);

        RectTransform band = HudBuilder.Rect("Band", card);
        HudBuilder.Place(band, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(258, 48));
        HudBuilder.Sliced(HudBuilder.Img(band, HudBuilder.S("pill"), Red, false), 63f / 24f);
        RectTransform title = HudBuilder.Rect("Title", band);
        HudBuilder.Stretch(title);
        panel.confirmTitle = HudBuilder.Text(title, font, null, 22, Color.white, TextAlignmentOptions.Center, "Về nhà?");

        RectTransform text = HudBuilder.Rect("Text", card);
        HudBuilder.Stretch(text);
        text.offsetMin = new Vector2(20, 84);
        text.offsetMax = new Vector2(-20, -70);
        panel.confirmText = HudBuilder.Text(text, font, null, 17, Ink, TextAlignmentOptions.Center,
                                            "Đơn đang chạy sẽ bị bỏ.");
        panel.confirmText.fontStyle = FontStyles.Normal;
        panel.confirmText.textWrappingMode = TextWrappingModes.Normal;
        panel.confirmText.enableAutoSizing = true;
        panel.confirmText.fontSizeMin = 13;
        panel.confirmText.fontSizeMax = 17;

        panel.confirmNo = Pill(card, font, "Stay", "Ở lại", -66f, HudBuilder.Blue, out _);
        panel.confirmYes = Pill(card, font, "Yes", "Về nhà", 66f, Red, out panel.confirmYesLabel);
        box.gameObject.AddComponent<BackButton>().press = panel.confirmNo;
        panel.confirm = box.gameObject;
        box.gameObject.SetActive(false);
    }

    // Pill button at the bottom of the confirm card, 'x' from its centre.
    static Button Pill(RectTransform card, TMP_FontAsset font, string name, string label, float x, Color fill,
                       out TMP_Text text)
    {
        RectTransform rt = HudBuilder.Rect(name, card);
        HudBuilder.Place(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 16), new Vector2(122, 52));
        Image bg = HudBuilder.Img(rt, HudBuilder.S("pill"), fill, true);
        HudBuilder.Sliced(bg, 63f / 26f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        RectTransform t = HudBuilder.Rect("Label", rt);
        HudBuilder.Stretch(t);
        text = HudBuilder.Text(t, font, null, 20, Color.white, TextAlignmentOptions.Center, label);
        return HudBuilder.Touch(button);
    }

    // Round icon button (64 px) with its label under it.
    static Button Round(RectTransform card, TMP_FontAsset font, string name, string icon, string label, float x,
                        Color fill, Color ink)
    {
        RectTransform rt = HudBuilder.Rect(name, card);
        HudBuilder.Place(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 44), Vector2.zero);
        Button b = HudBuilder.IconButton(rt, icon, 64, ink, 0f);
        b.targetGraphic.color = fill;
        RectTransform text = HudBuilder.Rect("Label", card);
        HudBuilder.Place(text, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 14), new Vector2(110, 26));
        HudBuilder.Text(text, font, null, 17, Ink, TextAlignmentOptions.Center, label);
        return b;
    }
}
