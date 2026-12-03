using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Builds the scooter's hit effects for RunVfx (Run scene): dust (soft puffs left on the road) and sparks (yellow stars
// thrown out of a crash). The textures are the white Art/VFX pictures, tinted here; the materials are URP
// Particles/Unlit, saved next to them.
public static class VfxBuilder
{
    const string Folder = "Assets/_Project/Art/VFX";

    internal static RunVfx Build(Transform player)
    {
        Configure();
        var vfx = player.gameObject.AddComponent<RunVfx>();
        vfx.dust = Dust(player);
        vfx.sparks = Sparks(player);
        return vfx;
    }

    static ParticleSystem Dust(Transform player)
    {
        ParticleSystem ps = New("Dust", player, Material("M_Vfx_Dust", "vfx_dot"), ParticleSystemSimulationSpace.World);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.93f, 0.9f, 0.84f, 0.8f), new Color(0.8f, 0.76f, 0.7f, 0.7f));
        main.gravityModifier = -0.05f;  // drifts up a little
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.3f;
        Grow(ps, 0.6f, 1.6f);
        Fade(ps);
        return ps;
    }

    static ParticleSystem Sparks(Transform player)
    {
        ParticleSystem ps = New("Sparks", player, Material("M_Vfx_Spark", "vfx_star"), ParticleSystemSimulationSpace.World);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color32(0xFF, 0xD5, 0x4F, 0xFF), Color.white);
        main.gravityModifier = 1.2f;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;
        Grow(ps, 1f, 0.2f);
        Fade(ps);
        return ps;
    }

    // A particle system that only bursts when RunVfx calls Emit.
    static ParticleSystem New(string name, Transform parent, Material material, ParticleSystemSimulationSpace space)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1f;
        main.maxParticles = 64;
        main.simulationSpace = space;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }

    static void Grow(ParticleSystem ps, float from, float to)
    {
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
    }

    static void Fade(ParticleSystem ps)
    {
        var colour = ps.colorOverLifetime;
        colour.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
        colour.color = g;
    }

    // Transparent URP particle material with the given white texture; created once, then reused.
    static Material Material(string name, string texture)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{texture}.png"));
        m.SetFloat("_Surface", 1f);  // transparent, alpha blended, no depth write
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // VFX pictures: sprites (also used by the UI effects), no mipmaps, transparent edges.
    internal static void Configure()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            if (ti.textureType == TextureImporterType.Sprite && !ti.mipmapEnabled)
                continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }
    }

    internal static Sprite Sprite(string file)
    {
        Configure();
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{file}.png");
    }
}
