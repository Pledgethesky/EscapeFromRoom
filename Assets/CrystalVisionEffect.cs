using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CrystalVisionEffect : MonoBehaviour
{
    [SerializeField] private Shader effectShader;
    [SerializeField] private CrystalWorldTravel travel;
    private Material material;
    public bool IsEffectActive => travel != null && travel.IsInside;
    public bool IsSupported => effectShader != null && effectShader.isSupported;
    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!IsEffectActive || !IsSupported) { Graphics.Blit(source, destination); return; }
        if (material == null) material = new Material(effectShader) { hideFlags = HideFlags.HideAndDontSave };
        Graphics.Blit(source, destination, material);
    }
    private void OnDestroy() { if (material != null) Destroy(material); }
}
