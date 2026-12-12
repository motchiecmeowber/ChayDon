using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Puts the AudioManager in the Boot scene and fills it from Art/Audio by file name: sfx_<effect>, music_<track>,
// amb_<ambience> and amb_crowd, the names being the enum values in snake case (Sfx.HitVehicle: sfx_hit_vehicle).
// Run again after adding or replacing files; the Console lists every name still missing.
public static class AudioSetup
{
    const string Folder = "Assets/_Project/Art/Audio";
    const string BootPath = "Assets/Scenes/Boot.unity";

    [MenuItem("Chạy Đơn/Build Audio")]
    static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play mode before building.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Project/Art", "Audio");
        var scene = EditorSceneManager.OpenScene(BootPath);
        AudioManager manager = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
        if (manager == null)
            manager = new GameObject("Audio").AddComponent<AudioManager>();
        var missing = new List<string>();
        manager.effects = Fill<Sfx>("sfx_", missing, false);
        manager.music = Fill<Music>("music_", missing, true);
        manager.ambience = Fill<Ambience>("amb_", missing, true);
        manager.crowd = Clip("amb_crowd", missing);
        EditorUtility.SetDirty(manager);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(missing.Count == 0
            ? "[AudioSetup] Every sound has a file."
            : $"[AudioSetup] Built. Still missing in {Folder} (silent until added): {string.Join(", ", missing)}");
    }

    // One clip per enum value (the first, None, skipped when 'skipFirst').
    static AudioClip[] Fill<T>(string prefix, List<string> missing, bool skipFirst) where T : Enum
    {
        string[] names = Enum.GetNames(typeof(T));
        var clips = new AudioClip[names.Length];
        for (int i = skipFirst ? 1 : 0; i < names.Length; i++)
            clips[i] = Clip(prefix + Snake(names[i]), missing);
        return clips;
    }

    // The clip named so in the folder, any audio format; music and ambience stream, effects load in memory.
    static AudioClip Clip(string name, List<string> missing)
    {
        foreach (string guid in AssetDatabase.FindAssets($"{name} t:AudioClip", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) != name)
                continue;
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.loadType = name.StartsWith("sfx_") ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            // Small download: background sounds lose nothing at lower quality, effects stay a little crisper
            s.quality = name.StartsWith("sfx_") ? 0.7f : name.StartsWith("amb_") ? 0.45f : 0.6f;
            importer.defaultSampleSettings = s;
            importer.forceToMono = name.StartsWith("sfx_") || name.StartsWith("amb_");  // street noise needs no stereo
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        missing.Add(name);
        return null;
    }

    static string Snake(string name) => Regex.Replace(name, "(?<=[a-z0-9])([A-Z])", "_$1").ToLowerInvariant();
}
