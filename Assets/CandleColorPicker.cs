using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CandleColorPicker : MonoBehaviour
{
    private CandleToggle target;
    private float previousTimeScale;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private int hovered=-1, closedFrame=-1;
    private static readonly CandleFlameColor[] Colors={CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Yellow,CandleFlameColor.Green};
    public bool IsOpen { get; private set; }
    public bool BlocksInput => IsOpen || Time.frameCount==closedFrame;
    public void BeginSelection(CandleToggle candle)
    {
        if(IsOpen||candle==null||candle.IsLit||!candle.CanInteract(true))return;
        target=candle;hovered=-1;previousTimeScale=Time.timeScale;previousCursorLock=Cursor.lockState;previousCursorVisible=Cursor.visible;
        IsOpen=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    public void Choose(CandleFlameColor color){if(!IsOpen)return;if(target!=null&&target.isActiveAndEnabled)target.LightWithColor(color);Cancel();}
    public void Cancel(){if(!IsOpen)return;IsOpen=false;closedFrame=Time.frameCount;target=null;Time.timeScale=previousTimeScale;Cursor.lockState=previousCursorLock;Cursor.visible=previousCursorVisible;}
    private void Update()
    {
        if(!IsOpen)return;
        if(target==null||!target.isActiveAndEnabled){Cancel();return;}
        var keys=Keyboard.current;if(keys==null)return;
        if(keys.escapeKey.wasPressedThisFrame){Cancel();return;}
        if(keys.digit1Key.wasPressedThisFrame)Choose(Colors[0]);else if(keys.digit2Key.wasPressedThisFrame)Choose(Colors[1]);else if(keys.digit3Key.wasPressedThisFrame)Choose(Colors[2]);else if(keys.digit4Key.wasPressedThisFrame)Choose(Colors[3]);
    }
    private void OnDisable(){Cancel();}
    private void OnGUI()
    {
        if(!IsOpen)return;
        using(EscapeUI.Begin(-20))
        {
            EscapeUI.Fill(new Rect(0,0,EscapeUI.Width,EscapeUI.Height),new Color(.015f,.02f,.035f,.65f));
            float cx=EscapeUI.Width/2,cy=EscapeUI.Height/2;
            EscapeUI.Halo(new Rect(cx-310,cy-200,620,400),new Color(.11f,.13f,.21f,.45f));
            EscapeUI.Label(new Rect(cx-200,cy-139,400,34),"불빛을 고르세요",23);
            EscapeUI.Label(new Rect(cx-200,cy-101,400,24),"마법봉에 담을 빛",13,EscapeUI.Muted);
            if(EscapeUI.Button(new Rect(cx+229,cy-133,32,32),"×",23)){Cancel();return;}
            hovered=-1;
            for(int i=0;i<4;i++)
            {
                Vector2 center=new Vector2(cx+(i-1.5f)*111,cy+(i==0||i==3?26:0));
                bool over=Vector2.Distance(Event.current.mousePosition,center)<40;
                if(over)hovered=i;
                if(over)EscapeUI.Halo(new Rect(center.x-76,center.y-76,152,152),new Color(EscapeUI.LightColor(Colors[i]).r,EscapeUI.LightColor(Colors[i]).g,EscapeUI.LightColor(Colors[i]).b,.6f));
                float size=over?112:96;
                EscapeUI.Light(new Rect(center.x-size/2,center.y-size/2,size,size),Colors[i]);
                EscapeUI.Label(new Rect(center.x-20,center.y+54,40,20),(i+1).ToString(),11,over?EscapeUI.Text:EscapeUI.Muted);
                if(over&&Event.current.type==EventType.MouseDown&&Event.current.button==0){Event.current.Use();Choose(Colors[i]);return;}
            }
            EscapeUI.Label(new Rect(cx-180,cy+113,360,28),hovered>=0?EscapeUI.ColorName(Colors[hovered]):"",17,hovered>=0?Color.Lerp(EscapeUI.LightColor(Colors[hovered]),EscapeUI.Text,.55f):EscapeUI.Muted);
            EscapeUI.Label(new Rect(cx-200,cy+166,400,24),"1–4  선택     ·     Esc  닫기",12,EscapeUI.Muted);
        }
    }
}
