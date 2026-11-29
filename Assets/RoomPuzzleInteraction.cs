using UnityEngine;

public enum RoomPuzzleAction { Shutter, BookSlot, WardrobeLeft, WardrobeRight, Bookcase }
public sealed class RoomPuzzleInteraction : MonoBehaviour
{
    [SerializeField] private SecondRoomPuzzle puzzle;
    [SerializeField] private WardrobeAngleClue wardrobe;
    [SerializeField] private RoomPuzzleAction action;
    [SerializeField] private int index;
    public bool CanInteract => wardrobe!=null ? wardrobe.CanAdjust : puzzle!=null && (action==RoomPuzzleAction.Shutter ? puzzle.CanMoveShutter : action==RoomPuzzleAction.Bookcase ? !puzzle.HasEscaped&&!puzzle.ExitSolved : puzzle.CanUseBookSlot(index));
    public string Prompt => wardrobe!=null ? wardrobe.Prompt : action==RoomPuzzleAction.Shutter ? puzzle.ShutterPrompt(index) : action==RoomPuzzleAction.Bookcase ? (!puzzle.LightingSolved?"어두워서 책을 읽을 수 없다":puzzle.BooksUnlocked?"책장 살펴보기":"그림자 봉인 살펴보기") : puzzle.HasSelectedBook ? "책 놓기" : "책 읽기";
    public void Interact(){if(!CanInteract)return;if(wardrobe!=null)wardrobe.ToggleDoors();else if(action==RoomPuzzleAction.Shutter)puzzle.MoveShutter(index);else if(action==RoomPuzzleAction.Bookcase)puzzle.OpenBooks();else puzzle.UseBookSlot(index);}
}
