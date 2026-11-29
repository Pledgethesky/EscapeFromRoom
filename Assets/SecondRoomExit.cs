using UnityEngine;
public sealed class SecondRoomExit : MonoBehaviour
{
    [SerializeField] private SecondRoomPuzzle puzzle;
    private void OnTriggerEnter(Collider other){var player=other.GetComponentInParent<FirstPersonController>();if(player!=null)puzzle.Escape(player);}
}
