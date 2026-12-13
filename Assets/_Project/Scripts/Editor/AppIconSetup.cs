using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

// App icon from the boot splash (Tools/Map/ve_bieu_tuong.py): the default icon for every platform, plus Android's
// adaptive (background + foreground layers), round and legacy icons. Textures are imported uncompressed.
public static class AppIconSetup
{
    const string Folder = "Assets/_Project/Art/UI/Icon/";

    [MenuItem("Chạy Đơn/Apply App Icon")]
    static void Apply()
    {
        Texture2D full = Load("icon.png"), round = Load("icon_tron.png");
        Texture2D back = Load("icon_nen.png"), front = Load("icon_chu.png");
        if (full == null || round == null || back == null || front == null)
        {
            Debug.LogError("[AppIconSetup] Missing icons in " + Folder + ": run Tools/Map/ve_bieu_tuong.py first.");
            return;
        }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
        Set(AndroidPlatformIconKind.Adaptive, back, front);
        Set(AndroidPlatformIconKind.Round, round);
        Set(AndroidPlatformIconKind.Legacy, full);
        AssetDatabase.SaveAssets();
        Debug.Log("[AppIconSetup] App icon applied: default, Android adaptive, round and legacy.");
    }

    // Same picture for every size of this kind; layers in order (adaptive: background, foreground).
    static void Set(PlatformIconKind kind, params Texture2D[] layers)
    {
        PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
        foreach (PlatformIcon icon in icons)
            for (int i = 0; i < layers.Length && i < icon.maxLayerCount; i++)
                icon.SetTexture(layers[i], i);
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
    }

    static Texture2D Load(string file)
    {
        string path = Folder + file;
        if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
            (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled))
        {
            importer.textureType = TextureImporterType.Default;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
