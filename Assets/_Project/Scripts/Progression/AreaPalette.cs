using UnityEngine;

// Colours of the run's area (GDD 6.1.2, 7.4: Quận 3 reuses Quận 1's models with its own palette). Every model shares
// the default palette material; an area with its own palette (same cell layout, other colours) swaps it in on what the
// run builds: the route when it is built, traffic when it is made. The player's scooter keeps its colours.
public static class AreaPalette
{
    static Material from, to;

    // Set by the run driver before anything is built; 'area' null or the default: no change.
    public static void Set(Material basePalette, Material area)
    {
        from = basePalette;
        to = area != basePalette ? area : null;
    }

    // Swaps the palette on every renderer under 'root', inactive ones too.
    public static void Apply(GameObject root)
    {
        if (from == null || to == null || root == null)
            return;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] == from)
                {
                    materials[i] = to;
                    changed = true;
                }
            if (changed)
                r.sharedMaterials = materials;
        }
    }
}
