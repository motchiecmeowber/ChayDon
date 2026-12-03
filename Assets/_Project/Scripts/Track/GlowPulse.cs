using UnityEngine;

// Soft breathing glow: scales the material's emission between 'low' and 1 (per renderer, the material is shared).
public class GlowPulse : MonoBehaviour
{
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] float low = 0.35f;
    [SerializeField] float rate = 0.8f;

    Renderer target;
    MaterialPropertyBlock block;
    Color emission;

    void Start()
    {
        target = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        emission = target.sharedMaterial != null && target.sharedMaterial.HasProperty(EmissionId)
            ? target.sharedMaterial.GetColor(EmissionId)
            : Color.white;
    }

    void Update()
    {
        float k = Mathf.Lerp(low, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * rate * 2f * Mathf.PI));
        block.SetColor(EmissionId, emission * k);
        target.SetPropertyBlock(block);
    }
}
