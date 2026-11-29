using UnityEngine;

public sealed class CrystalWorldTravel : MonoBehaviour
{
    [SerializeField] private Transform realityWorld;
    [SerializeField] private Transform crystalWorld;
    [SerializeField] private Bounds[] orbRooms = { new Bounds(new Vector3(-2.5f, 1.5f, 0), new Vector3(5, 4, 5)) };
    public bool CanUseOrbHere => IsInside || System.Array.Exists(orbRooms, room => realityWorld != null && room.Contains(realityWorld.InverseTransformPoint(transform.position)));
    private FirstPersonController player;
    private WorldRules rules;
    private PlayerInventory inventory;
    private Vector3 returnPosition;
    private Quaternion returnRotation;
    private Quaternion returnView;
    private bool previousFog;
    private Color previousFogColor;
    private float previousFogDensity;
    private FogMode previousFogMode;
    public bool IsInside { get; private set; }
    private void Awake() { rules = GetComponent<WorldRules>(); player = GetComponent<FirstPersonController>(); inventory = GetComponent<PlayerInventory>(); if (crystalWorld != null) crystalWorld.gameObject.SetActive(false); }
    public bool TryTravel()
    {
        if (inventory == null || !inventory.HasOrb || player == null || realityWorld == null || crystalWorld == null || Time.timeScale == 0f) return false;
        if (!CanUseOrbHere) return false;
        if (IsInside) ReturnOutside();
        else
        {
            returnPosition = transform.position; returnRotation = transform.rotation; returnView = player.ViewRotation;
            previousFog = RenderSettings.fog; previousFogColor = RenderSettings.fogColor;
            previousFogDensity = RenderSettings.fogDensity; previousFogMode = RenderSettings.fogMode;
            crystalWorld.gameObject.SetActive(true);
            var target = crystalWorld.TransformPoint(realityWorld.InverseTransformPoint(returnPosition));
            player.Teleport(target, returnRotation, returnView);
            IsInside = true;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.16f, 0.12f, 0.28f); RenderSettings.fogDensity = 0.025f;
            if (rules != null) rules.Synchronize();
        }
        return true;
    }
    private void ReturnOutside()
    {
        if (rules != null) rules.Synchronize();
        player.Teleport(returnPosition, returnRotation, returnView);
        IsInside = false;
        crystalWorld.gameObject.SetActive(false);
        RenderSettings.fog = previousFog; RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogDensity = previousFogDensity; RenderSettings.fogMode = previousFogMode;
    }
    private void OnDisable() { if (IsInside && player != null) ReturnOutside(); }
}
