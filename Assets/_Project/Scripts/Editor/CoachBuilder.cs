using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds the first-time hint overlay (Coach) under a full-screen parent: four dim pieces, a tap catcher, a pulsing
// yellow frame, a swipe arrow and a white bubble. Used by the Home and Run scene builders.
public static class CoachBuilder
{
    static readonly Color Ink = new Color32(0x2B, 0x2A, 0x33, 0xFF);
    static readonly Color Orange = new Color32(0xFF, 0x65, 0x00, 0xFF);  // palette "cam"
    static readonly Color Yellow = new Color32(0xFF, 0xC6, 0x10, 0xFF);  // palette "vang"
    static readonly Color Dim = new Color(0.08f, 0.08f, 0.1f, 0.6f);

    internal static Coach Build(RectTransform parent, TMP_FontAsset font)
    {
        RectTransform root = HudBuilder.Rect("Coach", parent);
        HudBuilder.Stretch(root);
        var coach = root.gameObject.AddComponent<Coach>();
        coach.top = Piece(root, "DimTop");
        coach.bottom = Piece(root, "DimBottom");
        coach.left = Piece(root, "DimLeft");
        coach.right = Piece(root, "DimRight");

        RectTransform catcher = HudBuilder.Rect("TapCatcher", root);
        HudBuilder.Stretch(catcher);
        coach.catcher = catcher.gameObject.AddComponent<Button>();
        coach.catcher.targetGraphic = HudBuilder.Img(catcher, null, Color.clear, true);
        coach.catcher.transition = Selectable.Transition.None;

        coach.ring = HudBuilder.Rect("Ring", root);
        HudBuilder.Place(coach.ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 60));
        HudBuilder.Sliced(HudBuilder.Img(coach.ring, HudBuilder.S("frame"), Yellow, false), 46f / 16f);

        RectTransform swipe = HudBuilder.Rect("Swipe", root);
        HudBuilder.Place(swipe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(56, 56));
        coach.swipe = HudBuilder.Img(swipe, HudBuilder.S("edge_arrow"), Color.white, false);

        RectTransform bubble = HudBuilder.Rect("Bubble", root);
        HudBuilder.Place(bubble, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 0));
        HudBuilder.Sliced(HudBuilder.Img(bubble, HudBuilder.S("panel"), Color.white, false), 46f / 20f);
        bubble.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -4);
        var col = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
        col.padding = new RectOffset(16, 16, 12, 12);
        col.spacing = 4;
        col.childControlWidth = col.childControlHeight = true;
        col.childForceExpandWidth = true;
        col.childForceExpandHeight = false;
        bubble.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        coach.bubble = bubble;
        coach.speaker = Label(bubble, "Shipper", 17, Orange, FontStyles.Bold);
        coach.line = Label(bubble, "Vuốt trái hoặc phải để đổi làn.", 19, Ink, FontStyles.Normal);
        coach.line.textWrappingMode = TextWrappingModes.Normal;
        TMP_Text tap = Label(bubble, "Chạm để tiếp", 14, new Color32(0x8A, 0x86, 0x80, 0xFF), FontStyles.Italic);
        tap.alignment = TextAlignmentOptions.Right;
        coach.tapHint = tap.gameObject;
        return coach;

        TMP_Text Label(RectTransform parentRt, string sample, float size, Color color, FontStyles style)
        {
            TMP_Text t = HudBuilder.Text(HudBuilder.Rect("Text", parentRt), font, null, size, color,
                                         TextAlignmentOptions.TopLeft, sample);
            t.fontStyle = style;
            return t;
        }
    }

    static RectTransform Piece(RectTransform root, string name)
    {
        RectTransform rt = HudBuilder.Rect(name, root);
        HudBuilder.Img(rt, null, Dim, true);  // blocks touches outside the hole
        rt.gameObject.SetActive(false);
        return rt;
    }
}
