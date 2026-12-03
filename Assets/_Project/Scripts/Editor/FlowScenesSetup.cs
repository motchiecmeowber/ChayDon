using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Creates the Boot, Home and Run scenes (never overwrites existing ones), puts them first in the build list and makes
// sure Boot has the GameFlow.
public static class FlowScenesSetup
{
    const string Folder = "Assets/Scenes";
    static readonly string[] Scenes = { "Boot", "Home", "Run" };

    [MenuItem("Chạy Đơn/Build Flow Scenes")]
    static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play mode before building scenes.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        CreateIfMissing("Boot", NewSceneSetup.EmptyScene, () =>
        {
            new GameObject("SceneLoader").AddComponent<SceneLoader>();
            // Test component added by name so this tool still compiles once the test script is deleted.
            var test = System.Type.GetType("SceneLoaderTest, Assembly-CSharp");
            if (test != null)
                new GameObject("SceneLoaderTest").AddComponent(test);
        });
        CreateIfMissing("Home", NewSceneSetup.DefaultGameObjects, () => Marker("HomeMarker", PrimitiveType.Cube));
        CreateIfMissing("Run", NewSceneSetup.DefaultGameObjects, () => Marker("RunMarker", PrimitiveType.Sphere));

        // Boot first (scene 0 starts the game), then Home and Run; other scenes stay listed but disabled.
        var flow = Scenes.Select(s => new EditorBuildSettingsScene($"{Folder}/{s}.unity", true));
        var others = EditorBuildSettings.scenes
            .Where(s => !Scenes.Any(n => s.path == $"{Folder}/{n}.unity"))
            .Select(s => new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = flow.Concat(others).ToArray();

        // Boot owns the game flow: it starts the session and moves to Home.
        var boot = EditorSceneManager.OpenScene($"{Folder}/Boot.unity");
        if (Object.FindFirstObjectByType<GameFlow>() == null)
        {
            new GameObject("GameFlow").AddComponent<GameFlow>();
            EditorSceneManager.SaveScene(boot);
        }
        Debug.Log("[FlowScenesSetup] Boot, Home and Run are in the build list. Press Play in Boot.");
    }

    static void CreateIfMissing(string name, NewSceneSetup setup, System.Action fill)
    {
        string path = $"{Folder}/{name}.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
        {
            Debug.Log($"[FlowScenesSetup] {path} exists, left unchanged.");
            return;
        }
        var scene = EditorSceneManager.NewScene(setup, NewSceneMode.Single);
        fill();
        EditorSceneManager.SaveScene(scene, path);
    }

    // Placeholder object so each scene is easy to recognise in the Game view.
    static void Marker(string name, PrimitiveType shape) => GameObject.CreatePrimitive(shape).name = name;
}
