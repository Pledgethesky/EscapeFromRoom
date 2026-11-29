using UnityEngine;
using UnityEngine.InputSystem;

public sealed class BookHintViewer : MonoBehaviour
{
    [SerializeField, TextArea(4, 12)] private string textHint;
    [SerializeField] private Texture2D firstHint;
    [SerializeField] private Texture2D secondHint;
    [SerializeField] private Texture2D[] pages;
    [SerializeField] private SecondRoomPuzzle placementPuzzle;
    [SerializeField] private int bookIndex;
    private bool HasImagePages => pages != null && pages.Length > 0;
    private int ImageCount=>HasImagePages?pages.Length:firstHint!=null?(secondHint!=null?2:1):0;
    private bool HasText=>!string.IsNullOrWhiteSpace(textHint);
    public bool IsTextPage=>HasText&&Page>=ImageCount;
    private bool TextOnly=>ImageCount==0&&HasText;
    public int PageCount=>Mathf.Max(1,ImageCount+(HasText?1:0));
    public Texture2D CurrentImage => IsTextPage?null:HasImagePages?pages[Page]:Page==0?firstHint:secondHint;
    private float previousTimeScale;
    private CursorLockMode previousLock;
    private bool previousVisible;
    public bool IsOpen { get; private set; }
    public int Page { get; private set; }

    public void Open()
    {
        if (IsOpen || !isActiveAndEnabled) return;
        if(placementPuzzle!=null){placementPuzzle.OpenBooks(bookIndex);return;}
        if (!TextOnly && (HasImagePages ? System.Array.Exists(pages, image => image == null) : firstHint == null))
        {
            Debug.LogError("Book needs valid hint images.", this);
            return;
        }
        Page = 0;
        previousTimeScale = Time.timeScale;
        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;
        IsOpen = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void NextPage() { if (IsOpen) Page = Mathf.Min(Page + 1, PageCount - 1); }
    public void PreviousPage() { if (IsOpen) Page = Mathf.Max(Page - 1, 0); }
    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisible;
    }
    private void Update()
    {
        if(!IsOpen||Keyboard.current==null)return;
        if(Keyboard.current.escapeKey.wasPressedThisFrame){Close();return;}
        if(PageCount>1){
            if(Keyboard.current.rightArrowKey.wasPressedThisFrame)NextPage();
            if(Keyboard.current.leftArrowKey.wasPressedThisFrame)PreviousPage();
        }
    }
    private void OnDisable() { Close(); }

    private void OnGUI()
    {
        if(!IsOpen)return;
        using(EscapeUI.Begin(-30))
        {
            EscapeUI.Fill(new Rect(0,0,EscapeUI.Width,EscapeUI.Height),new Color(.015f,.02f,.03f,.88f));
            float cx=EscapeUI.Width/2,cy=EscapeUI.Height/2;
            EscapeUI.Panel(new Rect(cx-540,cy-302,1080,604));
            EscapeUI.Label(new Rect(cx-480,cy-290,300,40),"기록",16,EscapeUI.Muted,TextAnchor.MiddleLeft);
            if(EscapeUI.Button(new Rect(cx+486,cy-290,36,36),"×",26)){Close();return;}
            bool textOnly=IsTextPage;
            if(textOnly){
                EscapeUI.Round(new Rect(cx-480,cy-233,960,450),new Color(.095f,.092f,.09f,.95f));
                EscapeUI.Label(new Rect(cx-427,cy-203,854,390),textHint,23,EscapeUI.Text,TextAnchor.MiddleLeft);
            }
            else{
                GUI.DrawTexture(new Rect(cx-454,cy-237,908,468),CurrentImage,ScaleMode.ScaleToFit);
            }
            if(Page>0&&EscapeUI.Button(new Rect(cx-520,cy-24,42,48),"‹",32))PreviousPage();
            if(Page<PageCount-1&&EscapeUI.Button(new Rect(cx+478,cy-24,42,48),"›",32))NextPage();
            EscapeUI.Label(new Rect(cx-60,cy+249,120,27),$"{Page+1} / {PageCount}",13,EscapeUI.Muted);
            if(placementPuzzle!=null&&placementPuzzle.CanSelectBook) {
                if(EscapeUI.Button(new Rect(cx-486,cy+244,180,36),"이 책을 선택",14)){placementPuzzle.SelectBook(bookIndex);Close();return;}
            }
            EscapeUI.Label(new Rect(cx+374,cy+249,140,27),"Esc  닫기",12,EscapeUI.Muted);
        }
    }
}
