using UnityEngine;

public enum CandleFlameColor { Yellow, Purple, Red, Green }

[RequireComponent(typeof(BoxCollider))]
public sealed class CandleToggle : MonoBehaviour
{
    [SerializeField] private GameObject flame;
    [SerializeField] private Light candleLight;
    [SerializeField] private CandleDrawerPuzzle puzzle;
    [SerializeField] private CandleFlameColor flameColor = CandleFlameColor.Yellow;

    public bool IsLit => flame.activeSelf;
    public CandleFlameColor FlameColor => flameColor;
    public bool CanExtinguish => IsLit && (puzzle == null || puzzle.CanInteract);

    private void Awake()
    {
        ApplyColor();
    }

    public static Color GetFlameColor(CandleFlameColor color)
    {
        switch (color)
        {
            case CandleFlameColor.Purple: return new Color(0.65f, 0.15f, 1f);
            case CandleFlameColor.Red: return new Color(1f, 0.08f, 0.06f);
            case CandleFlameColor.Green: return new Color(0.12f, 1f, 0.22f);
            default: return new Color(1f, 0.78f, 0.12f);
        }
    }

    public void LightWithColor(CandleFlameColor color)
    {
        if (IsLit || !CanInteract(true))
            return;

        flameColor = color;
        ApplyColor();
        Interact(true);
    }

    private void ApplyColor()
    {
        Color color = GetFlameColor(flameColor);
        candleLight.color = color;
        foreach (var particles in flame.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particles.main;
            main.startColor = color;
            var lifetime = particles.colorOverLifetime;
            if (lifetime.enabled)
            {
                var gradient = lifetime.color.gradient;
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, gradient.alphaKeys);
                lifetime.color = gradient;
            }
        }
    }

    public bool CanInteract(bool holdingWand)
    {
        return holdingWand ? puzzle == null || !puzzle.IsResetting : CanExtinguish;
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

    public void SetLit(bool lit)
    {
        flame.SetActive(lit);
        candleLight.enabled = lit;
    }
}
