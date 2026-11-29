using UnityEngine;

public sealed class ExitDoorInteraction : MonoBehaviour
{
    [SerializeField] private WorldExitPuzzle puzzle;
    public bool CanInteract => puzzle!=null&&puzzle.CanSubmit;
    public void Interact(){if(CanInteract)puzzle.Submit();}
}
