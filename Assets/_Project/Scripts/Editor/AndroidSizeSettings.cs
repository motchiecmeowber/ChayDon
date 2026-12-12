using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Settings that keep the Android download small (store page to first launch), applied in one go so everyone builds
// the same: IL2CPP for ARM64 only, managed code stripped (Medium: safe with the reflection Unity's own packages use),
// engine code stripped, unused mesh channels dropped, IL2CPP tuned for size, R8 minify on the release build, ASTC
// textures, and an App Bundle (.aab) so Google Play sends each phone only what it needs. Audio compression for
// Android is set per clip by Chạy Đơn/Build Audio.
public static class AndroidSizeSettings
{
    [MenuItem("Chạy Đơn/Apply Android Size Settings")]
    static void Apply()
    {
        NamedBuildTarget android = NamedBuildTarget.Android;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.stripUnusedMeshComponents = true;
        PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.Android.minifyRelease = true;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        EditorUserBuildSettings.buildAppBundle = true;
        AssetDatabase.SaveAssets();
        Debug.Log("[AndroidSizeSettings] Applied: IL2CPP ARM64, stripping Medium + engine code, mesh channels stripped, " +
                  "IL2CPP size, R8 minify, ASTC, App Bundle (.aab). Build an .apk to sideload: untick Build App Bundle.");
    }
}
