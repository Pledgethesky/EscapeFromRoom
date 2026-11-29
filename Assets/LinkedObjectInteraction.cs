using UnityEngine;

public sealed class LinkedObjectInteraction : MonoBehaviour
{
    [SerializeField] private bool rotate;
    [SerializeField] private Vector3 movement;
    [SerializeField] private Vector3 closedPosition;
    [SerializeField] private Quaternion closedRotation = Quaternion.identity;
    [SerializeField] private CandleWardrobePuzzle wardrobeGate;
    [SerializeField] private CandleDrawerPuzzle drawerGate;
    public bool CanInteract => (wardrobeGate == null || wardrobeGate.IsSolved) && (drawerGate == null || drawerGate.IsSolved);
    public void Interact()
    {
        if (!CanInteract) return;
        if (rotate)
        {
            bool open = Quaternion.Angle(transform.localRotation, closedRotation) > 1f;
            transform.localRotation = open ? closedRotation : closedRotation * Quaternion.Euler(movement);
        }
        else
        {
            bool open = Vector3.Distance(transform.localPosition, closedPosition) > 0.01f;
            transform.localPosition = open ? closedPosition : closedPosition + movement;
        }
    }
}
