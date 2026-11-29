using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerInventory : MonoBehaviour
{
    [SerializeField] private GameObject heldWand;
    [SerializeField] private GameObject heldOrb;
    [SerializeField] private CrystalWorldTravel travel;
    private FirstPersonController player;
    private float nameUntil,noticeUntil;
    public bool HasWand { get; private set; }
    public bool HasOrb { get; private set; }
    public int SelectedSlot { get; private set; } = 1;
    public bool HoldingOrb => HasOrb && SelectedSlot == 2;
    private void Awake(){player=GetComponent<FirstPersonController>();UpdateModels();}
    public void AcquireWand(){HasWand=true;SelectSlot(1);}
    public void AcquireOrb(){HasOrb=true;SelectSlot(2);}
    public bool SelectSlot(int slot)
    {
        if(slot!=1&&slot!=2)return false;
        if(slot==1&&!HasWand||slot==2&&!HasOrb)return false;
        SelectedSlot=slot;nameUntil=Time.unscaledTime+1.8f;UpdateModels();return true;
    }
    private void UpdateModels(){if(heldWand!=null)heldWand.SetActive(HasWand&&SelectedSlot==1);if(heldOrb!=null)heldOrb.SetActive(HoldingOrb);}
    private void Update()
    {
        if(player==null||!player.CanUseItems||Keyboard.current==null)return;
        if(Keyboard.current.digit1Key.wasPressedThisFrame)SelectSlot(1);
        if(Keyboard.current.digit2Key.wasPressedThisFrame)SelectSlot(2);
    }
    public bool UseOrb()
    {
        if(!HoldingOrb||travel==null)return false;
        if(!travel.CanUseOrbHere){noticeUntil=Time.unscaledTime+2.5f;return false;}
        return travel.TryTravel();
    }
    private void OnGUI()
    {
        if(player==null||!player.CanUseItems)return;
        DrawHUD();
    }
    private void DrawHUD()
    {
        using(EscapeUI.Begin())
        {
            float center=EscapeUI.Width/2,y=EscapeUI.Height-105;
            DrawSlot(new Rect(center-84,y,76,82),1,HasWand,false);
            DrawSlot(new Rect(center+8,y,76,82),2,HasOrb,true);
            if(Time.unscaledTime<noticeUntil)EscapeUI.Label(new Rect(center-240,y-53,480,32),"이곳에서는 수정구가 반응하지 않는다",15,EscapeUI.Muted);
            else if(Time.unscaledTime<nameUntil){var c=EscapeUI.Text;c.a=Mathf.Clamp01((nameUntil-Time.unscaledTime)/.4f);EscapeUI.Label(new Rect(center-140,y-35,280,28),SelectedSlot==1?"마법봉":"수정구",15,c);}
            if(HoldingOrb&&!player.FocusedExitDoor&&!player.FocusedRoomPuzzle&&travel!=null&&travel.CanUseOrbHere)EscapeUI.Prompt(travel.IsInside?"돌아오기":"들여다보기");
            if(travel!=null&&travel.IsInside){EscapeUI.Round(new Rect(center-72,22,144,30),new Color(.06f,.055f,.10f,.65f));EscapeUI.Label(new Rect(center-72,22,144,30),"수정구 너머",13,new Color(.76f,.72f,.86f));}
        }
    }
    private void DrawSlot(Rect r,int number,bool acquired,bool crystal)
    {
        bool selected=acquired&&SelectedSlot==number,blocked=crystal&&travel!=null&&!travel.CanUseOrbHere;
        EscapeUI.Panel(r,selected&&!blocked);
        if(selected&&!blocked){EscapeUI.Halo(new Rect(r.x-10,r.y-10,r.width+20,r.height+20),new Color(.55f,.48f,.31f,.4f));EscapeUI.Round(new Rect(r.x+23,r.yMax-5,30,2),new Color(.83f,.75f,.53f,.9f));}
        EscapeUI.Label(new Rect(r.x+5,r.y+3,20,20),number.ToString(),11,EscapeUI.Muted);
        if(acquired)EscapeUI.DrawTexture(new Rect(r.x+9,r.y+13,r.width-18,r.height-21),EscapeUI.ItemIcon(crystal),new Color(1,1,1,blocked?.3f:1));
        else EscapeUI.Round(new Rect(r.center.x-2,r.center.y-2,4,4),new Color(.42f,.44f,.46f,.4f));
    }
}
