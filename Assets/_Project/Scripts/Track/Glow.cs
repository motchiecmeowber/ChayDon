using System.Collections.Generic;
using UnityEngine;

// Glowing markers (parking spot, bus and truck blinkers): a copy of the material with emission switched on, made at
// run time. Unity's URP check drops the emission keyword from the saved material, so the asset is not relied on.
public static class Glow
{
    static readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();

    public static Material Of(Material source)
    {
        if (source == null)
            return null;
        if (!copies.TryGetValue(source, out Material glow) || glow == null)
        {
            glow = new Material(source) { name = source.name + " (glow)" };
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            copies[source] = glow;
        }
        return glow;
    }
}
