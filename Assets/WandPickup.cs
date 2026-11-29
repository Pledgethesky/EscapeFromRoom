using UnityEngine;

public sealed class WandPickup : MonoBehaviour
{
    [SerializeField] private GameObject heldWand;

    public void PickUp()
    {
        if (!gameObject.activeInHierarchy)
            return;

        var inventory = heldWand.GetComponentInParent<PlayerInventory>();
        if (inventory != null) inventory.AcquireWand();
        else heldWand.SetActive(true);
        gameObject.SetActive(false);
    }
}
