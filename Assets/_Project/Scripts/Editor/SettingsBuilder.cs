using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds the Cài đặt panel: dim backdrop, cream card with a round close button, three icon switches (vibration,
// music, sound) and, in a run, two round icon buttons with a small label (Về nhà, Chơi lại).
public static class SettingsBuilder
{
    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);
    static readonly Color Sheet = new Color32(0xF3, 0xE9, 0xD6, 0xFF);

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
                         new Vector2(300, inRun ? 330 : 220));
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
