using System;
using UnityEngine;

public enum CandleFlameColor { Yellow, Purple, Red, Green }

[RequireComponent(typeof(BoxCollider))]
public sealed class CandleToggle : MonoBehaviour
{
    [SerializeField] private GameObject flame;
    [SerializeField] private Light candleLight;
    [SerializeField] private CandleDrawerPuzzle puzzle;
    [SerializeField] private bool interactable = true;
    [SerializeField] private Renderer[] glowRenderers;
    private MaterialPropertyBlock glow;
    [SerializeField] private bool neutralWhenUnlit;
    [SerializeField,Min(0)] private float glowStrength=1.8f;
    [SerializeField] private Color unlitGlowColor=new Color(.055f,.06f,.07f);
    [SerializeField] private CandleFlameColor flameColor = CandleFlameColor.Yellow;

    public event Action<CandleToggle> StateChanged;
    public bool IsLit => flame.activeSelf;
    public CandleFlameColor FlameColor => flameColor;
    public bool CanExtinguish => interactable && IsLit && (puzzle == null || puzzle.CanInteract);

    private void Awake()
    {
        SetLit(IsLit);
    }

    public static Color GetFlameColor(CandleFlameColor color)
    {
        switch (color)
        {
            case CandleFlameColor.Purple: return new Color(0.57f, 0.32f, 0.82f);
            case CandleFlameColor.Red: return new Color(0.86f, 0.26f, 0.23f);
            case CandleFlameColor.Green: return new Color(0.28f, 0.73f, 0.48f);
            default: return new Color(0.96f, 0.70f, 0.28f);
        }
    }

    public void LightWithColor(CandleFlameColor color)
    {
        if (IsLit || !CanInteract(true))
            return;

        flameColor = color;
        Interact(true);
    }

    private void ApplyColor()
    {
        Color color = GetFlameColor(flameColor);
        candleLight.color = color;
        foreach (var particles in flame.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particles.main;
            main.startColor = Color.white;
            var lifetime = particles.colorOverLifetime;
            var alpha = lifetime.enabled ? lifetime.color.gradient.alphaKeys : new[] { new GradientAlphaKey(1,0), new GradientAlphaKey(.8f,.6f), new GradientAlphaKey(0,1) };
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.Lerp(color,Color.white,.72f),0), new GradientColorKey(color,.35f), new GradientColorKey(color*.55f,1) },alpha);
            lifetime.enabled = true;
            lifetime.color = gradient;
        }
    }

    public bool CanInteract(bool holdingWand)
    {
        return interactable && (holdingWand ? puzzle == null || !puzzle.IsResetting : CanExtinguish);
    }

    public void Extinguish()
    {
        Interact(false);
    }

    public void Interact(bool holdingWand)
    {
        if (!CanInteract(holdingWand))
            return;

        SetLit(!IsLit);
        if (puzzle != null)
        {
            if (IsLit)
                puzzle.OnCandleLit(this);
            else
                puzzle.OnCandleExtinguished(this);
        }
    }

    public void SetLinkedState(bool lit, CandleFlameColor color)
    {
        flameColor = color;
        SetLit(lit);
    }

    public void SetLit(bool lit)
    {
        flame.SetActive(lit);
        candleLight.enabled = lit;
        ApplyColor();
        if (glowRenderers == null) { StateChanged?.Invoke(this); return; }
        if (glow == null) glow = new MaterialPropertyBlock();
        Color color = GetFlameColor(flameColor);
        foreach (var renderer in glowRenderers)
        {
            if (renderer == null) continue;
            renderer.GetPropertyBlock(glow);
            glow.SetColor("_Color", lit ? color : neutralWhenUnlit ? unlitGlowColor : color * 0.18f);
            glow.SetColor("_EmissionColor", lit ? color * glowStrength : Color.black);
            renderer.SetPropertyBlock(glow);
        }
        StateChanged?.Invoke(this);
    }
}
