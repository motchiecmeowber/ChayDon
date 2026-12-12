using UnityEditor;
using UnityEditor.SceneManagement;

// Play always starts from Boot, whatever scene is open: the loading cover and the audio are built there, so a Play
// started in Run (left open by Setup Run Scene) has neither. Turned off and on under Chạy Đơn/Play From Boot.
[InitializeOnLoad]
public static class PlayFromBoot
{
    const string BootPath = "Assets/Scenes/Boot.unity";
    const string MenuPath = "Chạy Đơn/Play From Boot";
    const string PrefKey = "ChayDon.PlayFromBoot";

    static PlayFromBoot() => EditorApplication.delayCall += Apply;

    static bool On => EditorPrefs.GetBool(PrefKey, true);

    static void Apply()
    {
        EditorSceneManager.playModeStartScene = On ? AssetDatabase.LoadAssetAtPath<SceneAsset>(BootPath) : null;
        Menu.SetChecked(MenuPath, On);
    }

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        EditorPrefs.SetBool(PrefKey, !On);
        Apply();
    }
}
