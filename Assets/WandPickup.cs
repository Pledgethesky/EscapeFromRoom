using UnityEngine;

public sealed class WandPickup : MonoBehaviour
{
    [SerializeField] private GameObject heldWand;

    public void PickUp()
    {
        if (!gameObject.activeInHierarchy)
            return;

        heldWand.SetActive(true);
        gameObject.SetActive(false);
    }
}
