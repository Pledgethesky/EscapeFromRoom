using UnityEngine;

public sealed class EscapeBoundary : MonoBehaviour
{
    [SerializeField] private WorldExitPuzzle puzzle;
    private void OnTriggerEnter(Collider other) { puzzle.Escape(other.GetComponentInParent<FirstPersonController>()); }
}
