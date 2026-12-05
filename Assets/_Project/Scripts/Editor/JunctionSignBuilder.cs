using UnityEditor;
using UnityEngine;

// Warning signs before a junction (Vietnamese style: yellow triangle, red rim, black symbol): side street merging in,
// splitting off, both. A grey pole with the sign on top facing back down the road (-Z, toward the coming player);
// the material draws both faces, so RouteBuilder can mirror a sign for a side street on the left.
public static class JunctionSignBuilder
{
    const string Folder = "Assets/_Project/Prefabs/Duong";
    const string Textures = "Assets/_Project/Art/Textures";
    const string Materials = "Assets/_Project/Art/Materials";
    static readonly string[] Names = { "nhap", "tach", "nga_tu" };

    // Prefabs in RouteBuilder's order: merge, split, both.
    internal static GameObject[] Build()
    {
        var signs = new GameObject[Names.Length];
        Material pole = PoleMaterial();
        for (int i = 0; i < Names.Length; i++)
        {
            string path = $"{Folder}/BienGiaoLo_{Names[i]}.prefab";
            var root = new GameObject($"BienGiaoLo_{Names[i]}");
            try
            {
                GameObject stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(stick.GetComponent<Collider>());
                stick.name = "Pole";
                stick.transform.SetParent(root.transform, false);
                stick.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                stick.transform.localScale = new Vector3(0.08f, 1.2f, 0.08f);
                stick.GetComponent<MeshRenderer>().sharedMaterial = pole;
                GameObject face = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(face.GetComponent<Collider>());
                face.name = "Sign";
                face.transform.SetParent(root.transform, false);
                face.transform.localPosition = new Vector3(0f, 2.55f, -0.05f);
                face.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
                face.GetComponent<MeshRenderer>().sharedMaterial = SignMaterial(Names[i]);
                signs[i] = PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
        return signs;
    }

    // Unlit, cut out along the triangle, both faces drawn.
    static Material SignMaterial(string name)
    {
        string path = $"{Materials}/M_BienGiaoLo_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        var ti = (TextureImporter)AssetImporter.GetAtPath($"{Textures}/bien_{name}.png");
        if (ti != null)
        {
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures}/bien_{name}.png"));
        m.SetFloat("_AlphaClip", 1f);
        m.SetFloat("_Cutoff", 0.5f);
        m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 0f);  // both faces
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material PoleMaterial()
    {
        string path = $"{Materials}/M_BienGiaoLo_Cot.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null)
            return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color32(0x8C, 0x8F, 0x96, 0xFF));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
