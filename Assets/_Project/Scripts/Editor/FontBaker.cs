using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Bakes the game font (Baloo2 SDF) into a fixed atlas: every character the game can show (ASCII, the Vietnamese
// alphabet, and whatever appears in the scripts, scenes, prefabs and data), then makes it Static. A dynamic font adds
// each new glyph it meets to its atlas and saves the asset, so it changed on every Play; a static one never does. A
// small dynamic fallback catches any character left out (it changes only when one shows up: then run this again).
public static class FontBaker
{
    const string FontAssetPath = "Assets/_Project/Art/Fonts/Baloo2 SDF.asset";
    const string FallbackPath = "Assets/_Project/Art/Fonts/Baloo2 SDF Fallback.asset";
    const string FontPath = "Assets/_Project/Art/Fonts/Baloo2-Variable.ttf";
    const string Punctuation = "“”‘’–—•…×₫°";
    static readonly string[] TextFolders = { "Assets/_Project", "Assets/Scenes" };
    static readonly Regex Escaped = new Regex(@"\\u([0-9A-Fa-f]{4})|\\x([0-9A-Fa-f]{2})");  // YAML string escapes

    [MenuItem("Chạy Đơn/Bake Font Atlas")]
    static void Bake()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            Debug.LogWarning("[FontBaker] No font asset yet; run Chạy Đơn/Build HUD first.");
            return;
        }
        string chars = Characters();
        font.atlasPopulationMode = AtlasPopulationMode.Dynamic;  // glyphs can only be added to a dynamic font
        font.ClearFontAssetData(true);
        font.TryAddCharacters(chars, out string missing);
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        ClearOnBuild(font, false);
        font.fallbackFontAssetTable = new List<TMP_FontAsset> { Fallback() };
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        Debug.Log($"[FontBaker] {chars.Length - (missing?.Length ?? 0)} characters baked in {font.atlasTextures.Length} atlas " +
                  $"texture(s); the font is now static." +
                  (string.IsNullOrEmpty(missing) ? "" : $" Not in the font file (skipped): {missing}"));
    }

    // Every character worth having: printable ASCII, the Vietnamese alphabet, common punctuation, and every character
    // of the project's text (scripts as they are, scenes, prefabs and data with their escapes decoded).
    static string Characters()
    {
        var set = new SortedSet<char>();
        for (char c = ' '; c <= '~'; c++)
            set.Add(c);
        Add(set, HudBuilder.VietnameseChars);
        Add(set, Punctuation);
        foreach (string folder in TextFolders)
            foreach (string file in Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(file);
                if (ext == ".cs")
                {
                    Add(set, File.ReadAllText(file));
                    continue;
                }
                if (ext != ".unity" && ext != ".prefab" && ext != ".asset" || file.Replace('\\', '/').Contains("/Fonts/"))
                    continue;
                string text = File.ReadAllText(file);
                if (!text.StartsWith("%YAML"))
                    continue;  // a binary asset
                Add(set, text);
                foreach (Match m in Escaped.Matches(text))
                    set.Add((char)System.Convert.ToInt32(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, 16));
            }
        set.RemoveWhere(c => c < ' ' || c > '⯿' || char.IsSurrogate(c) || char.IsControl(c));
        return new string(new List<char>(set).ToArray());
    }

    static void Add(SortedSet<char> set, string text)
    {
        foreach (char c in text)
            if (c >= ' ')
                set.Add(c);
    }

    // "Clear Dynamic Data On Build" (not exposed in the API, so set through its serialized field).
    static void ClearOnBuild(TMP_FontAsset font, bool on)
    {
        var so = new SerializedObject(font);
        so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = on;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Small dynamic copy of the font for characters not baked in.
    static TMP_FontAsset Fallback()
    {
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackPath);
        if (fallback != null)
            return fallback;
        var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        fallback = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, true);
        fallback.name = "Baloo2 SDF Fallback";
        AssetDatabase.CreateAsset(fallback, FallbackPath);
        fallback.atlasTextures[0].name = "Baloo2 SDF Fallback Atlas";
        AssetDatabase.AddObjectToAsset(fallback.atlasTextures[0], fallback);
        fallback.material.name = "Baloo2 SDF Fallback Material";
        AssetDatabase.AddObjectToAsset(fallback.material, fallback);
        ClearOnBuild(fallback, true);
        return fallback;
    }
}
