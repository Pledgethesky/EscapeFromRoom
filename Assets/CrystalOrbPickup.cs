using UnityEngine;

public sealed class CrystalOrbPickup : MonoBehaviour
{
    [SerializeField] private CandleWardrobePuzzle wardrobePuzzle;
    public bool CanPickUp => wardrobePuzzle != null && wardrobePuzzle.IsSolved;
    public bool PickUp(PlayerInventory inventory)
    {
        if (!gameObject.activeInHierarchy || !CanPickUp || inventory == null) return false;
        inventory.AcquireOrb();
        gameObject.SetActive(false);
        return true;
    }
}
