using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

public sealed class SecondRoomPuzzle : MonoBehaviour
{
    [SerializeField] private Transform realityWorld,crystalWorld;
    [Header("보내는 수정 / 수정구 속 촛불")]
    [SerializeField] private CandleToggle[] crystals,dreamCandles;
    [Header("받는 구체 / 수정구 속 문양")]
    [SerializeField] private CandleToggle[] receivingCrystals,receivingCandles;
    [SerializeField] private Transform[] receiverPorts,dreamReceiverPorts;
    [SerializeField] private Transform[] shutters,dreamShutters;
    [SerializeField] private Vector3[] shutterOpenOffsets;
    [SerializeField] private Collider[] beamBlockers;
    [SerializeField] private LineRenderer[] realBeams,dreamBeams;
    [SerializeField] private Light[] roomLights;
    [SerializeField] private Light[] exitLights;
    [SerializeField] private Transform[] books,bookTargets;
    [SerializeField] private Transform bookcase;
    [SerializeField] private GameObject sealedWall,exitTrigger;
    private CrystalWorldTravel travel;
    private WorldRules rules;
    [SerializeField] private Bounds roomArea=new Bounds(new Vector3(-10.5f,1.5f,.9f),new Vector3(5.4f,5,7.2f));
    private float panelPreviousTime;
    private CursorLockMode panelPreviousLock;
    private bool panelPreviousCursor;
    private int panelClosedFrame=-1,previewBook;
    public bool IsBookPanelOpen {get;private set;}
    public bool BlocksBookInput=>IsBookPanelOpen||Time.frameCount==panelClosedFrame;
    private FirstPersonController player;
    private readonly bool[] latched=new bool[2];
    [Header("깃발 그림자 봉인 — 받는 문양 순서")]
    [SerializeField] private bool requireShadowSeal;
    [SerializeField] private bool[] shadowPattern={true,false,false,true};
    [SerializeField] private float shadowHoldSeconds=1.2f;
    [SerializeField] private Vector3[] firstBeamOffsets={new Vector3(0,0,.7f),new Vector3(0,0,.7f)};
    [SerializeField] private Vector3[] secondBeamOffsets={new Vector3(0,0,-.7f),new Vector3(0,0,-.7f)};
    private readonly int[] shutterPositions=new int[2];
    private float shadowTime;
    public bool ShadowSolved {get;private set;}
    public bool BooksUnlocked=>LightingSolved&&(!requireShadowSeal||ShadowSolved);
    public bool CanMoveShutter=>travel!=null&&travel.IsInside&&!HasEscaped;
    public string ShutterPrompt(int index)
    {
        int state=shutterPositions[index];
        return state==0?"깃발 옮기기 · 첫 번째 빛 가리기":state==1?"깃발 옮기기 · 두 번째 빛 가리기":"깃발 옮기기 · 빛의 길 비우기";
    }
    [Header("빛 퍼즐 정답 — 해 / 달 / 별 / 눈") ]
    [SerializeField] private CandleFlameColor[] requiredColors=SymbolColorRules.InDoorOrder;
    private static readonly CandleFlameColor[] BookColors={CandleFlameColor.Purple,CandleFlameColor.Green,CandleFlameColor.Yellow,CandleFlameColor.Red};
    private readonly int[] placed={-1,-1,-1,-1};
    private Vector3[] shutterHomes,bookHomes;
    private float[] lightIntensities;
    private int selected=-1;
    private bool busy,dark;
    private string status;
    private float statusUntil;
    private AmbientMode oldAmbientMode;
    private Color oldAmbient;
    private float oldIntensity;
    private readonly Dictionary<Light,bool> suppressed=new Dictionary<Light,bool>();
    public bool LightingSolved=>latched[0]&&latched[1];
    public int LitReceivers=>latched.Count(x=>x);
    public bool ExitSolved {get;private set;}
    public bool HasEscaped {get;private set;}
    public bool HasSelectedBook=>selected>=0;
    public bool CanSelectBook=>BooksUnlocked&&!ExitSolved&&!busy;
    private Vector3 LocalPosition=>(travel.IsInside?crystalWorld:realityWorld).InverseTransformPoint(transform.position);
    private bool InSecondRoom=>roomArea.Contains(LocalPosition);
    private void Awake()
    {
        travel=GetComponent<CrystalWorldTravel>();rules=GetComponent<WorldRules>();player=GetComponent<FirstPersonController>();
        shutterHomes=shutters.Select(t=>t.localPosition).ToArray();bookHomes=books.Select(t=>t.localPosition).ToArray();lightIntensities=roomLights.Select(l=>l.intensity).ToArray();
        exitTrigger.SetActive(false);foreach(var light in roomLights)light.enabled=false;
        if(exitLights!=null)foreach(var light in exitLights)light.enabled=false;
    }
    public void CopyRealityLayoutToCrystal()
    {
        for(int i=0;i<crystals.Length;i++)CopyPose(crystals[i].transform,dreamCandles[i].transform);
        if(receivingCrystals!=null)for(int i=0;i<receivingCrystals.Length;i++)if(receivingCrystals[i]!=null&&receivingCandles[i]!=null)CopyPose(receivingCrystals[i].transform,receivingCandles[i].transform);
        for(int i=0;i<shutters.Length;i++)CopyPose(shutters[i],dreamShutters[i]);
    }
    private static void CopyPose(Transform source,Transform target){target.localPosition=source.localPosition;target.localRotation=source.localRotation;target.localScale=source.localScale;}
    public void MoveShutter(int index)
    {
        if(index<0||index>=dreamShutters.Length||!CanMoveShutter)return;
        var target=dreamShutters[index];
        int state=shutterPositions[index]=(shutterPositions[index]+1)%3;
        Vector3 offset=state==1?firstBeamOffsets[index]:state==2?secondBeamOffsets[index]:Vector3.zero;
        target.localPosition=shutterHomes[index]+offset;rules.Synchronize();
    }
    private void LateUpdate()
    {
        rules.Synchronize();Physics.SyncTransforms();
        for(int i=0;i<4;i++)
        {
            Vector3 start=crystals[i].transform.TransformPoint(Vector3.up*.14f),end=receiverPorts[i].position,shownEnd=end;bool clear=true;
            var direction=(end-start).normalized;float total=Vector3.Distance(start,end),nearest=total;
            foreach(var blocker in beamBlockers){if(BlockDistance(blocker,start,direction,out float distance)&&distance<nearest){nearest=distance;clear=false;}}
            if(!clear)shownEnd=start+direction*nearest;
            bool lit=crystals[i].IsLit;var color=CandleToggle.GetFlameColor(crystals[i].FlameColor);
            bool received=lit&&clear;
            if(receivingCrystals!=null&&i<receivingCrystals.Length&&receivingCrystals[i]!=null){var target=receivingCrystals[i];if(target.IsLit!=received||target.FlameColor!=crystals[i].FlameColor)target.SetLinkedState(received,crystals[i].FlameColor);}
            DrawBeam(realBeams[i],start,shownEnd,lit,color);Vector3 offset=crystalWorld.position-realityWorld.position;DrawBeam(dreamBeams[i],start+offset,clear?dreamReceiverPorts[i].position:shownEnd+offset,lit,color);
            int receiver=i/2,other=i%2==0?i+1:i-1;
            if(!latched[receiver]&&clear&&lit&&crystals[i].FlameColor==requiredColors[i]&&crystals[other].IsLit&&crystals[other].FlameColor==requiredColors[other]&&ClearPath(other))
            {latched[receiver]=true;Notice(LightingSolved?"방에 온기가 돌아왔다":"등불 하나가 켜졌다");}
        }
        if(requireShadowSeal&&LightingSolved&&!ShadowSolved)
        {
            bool matches=true;
            for(int i=0;i<4;i++)matches&=crystals[i].IsLit&&crystals[i].FlameColor==requiredColors[i]&&ClearPath(i)==shadowPattern[i];
            shadowTime=matches?shadowTime+Time.deltaTime:0;
            if(shadowTime>=shadowHoldSeconds){ShadowSolved=true;Notice("그림자 봉인이 풀렸다 · 책장을 살펴보자");}
        }
        for(int i=0;i<roomLights.Length;i++){roomLights[i].enabled=LitReceivers>0;roomLights[i].intensity=lightIntensities[i]*(LightingSolved?1:.36f);}
        SetDark(!HasEscaped&&!LightingSolved&&!travel.IsInside&&InSecondRoom);
    }
    private bool ClearPath(int i)
    {
        var start=crystals[i].transform.TransformPoint(Vector3.up*.14f);var delta=receiverPorts[i].position-start;
        return !beamBlockers.Any(c=>BlockDistance(c,start,delta.normalized,out float distance)&&distance<delta.magnitude);
    }
    // Use the authored cloth geometry even while its world is inactive.
    private bool BlockDistance(Collider collider,Vector3 origin,Vector3 direction,out float distance)
    {
        distance=0;if(!(collider is BoxCollider box))return false;
        Matrix4x4 matrix=box.transform.localToWorldMatrix;
        if(box.transform.IsChildOf(crystalWorld))matrix=realityWorld.localToWorldMatrix*crystalWorld.worldToLocalMatrix*matrix;
        Matrix4x4 inverse=matrix.inverse;Vector3 localStart=inverse.MultiplyPoint3x4(origin),localDirection=inverse.MultiplyVector(direction).normalized;
        if(!new Bounds(box.center,box.size).IntersectRay(new Ray(localStart,localDirection),out float localDistance))return false;
        distance=Vector3.Distance(origin,matrix.MultiplyPoint3x4(localStart+localDirection*localDistance));return true;
    }
    private static void DrawBeam(LineRenderer line,Vector3 a,Vector3 b,bool enabled,Color color)
    {
        line.enabled=enabled;if(!enabled)return;line.SetPosition(0,a);line.SetPosition(1,b);color.a=.24f;line.startColor=color;line.endColor=color;
    }
    private void SetDark(bool value)
    {
        if(dark==value)return;dark=value;
        if(value)
        {
            oldAmbientMode=RenderSettings.ambientMode;oldAmbient=RenderSettings.ambientLight;oldIntensity=RenderSettings.ambientIntensity;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.006f,.008f,.014f);RenderSettings.ambientIntensity=.05f;
            foreach(var light in realityWorld.GetComponentsInChildren<Light>(true).Where(l=>!l.transform.IsChildOf(realityWorld.Find("Second Room")))){suppressed[light]=light.enabled;light.enabled=false;}
        }
        else
        {
            RenderSettings.ambientMode=oldAmbientMode;RenderSettings.ambientLight=oldAmbient;RenderSettings.ambientIntensity=oldIntensity;
            foreach(var entry in suppressed)if(entry.Key!=null)entry.Key.enabled=entry.Value;suppressed.Clear();
        }
    }
    public void OpenBooks(int focus=-1)
    {
        if(!LightingSolved){Notice("어두워서 책을 읽을 수 없다");return;}
        if(!BooksUnlocked){Notice("책장에 그림자 봉인이 남아 있다");return;}
        if(ExitSolved||busy)return;
        if(focus>=0&&focus<4){previewBook=focus;selected=focus;}
        if(IsBookPanelOpen)return;
        panelPreviousTime=Time.timeScale;panelPreviousLock=Cursor.lockState;panelPreviousCursor=Cursor.visible;
        IsBookPanelOpen=true;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    public void CloseBooks()
    {
        if(!IsBookPanelOpen)return;IsBookPanelOpen=false;selected=-1;panelClosedFrame=Time.frameCount;
        Time.timeScale=panelPreviousTime;Cursor.lockState=panelPreviousLock;Cursor.visible=panelPreviousCursor;
    }
    private void Update(){if(IsBookPanelOpen&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)CloseBooks();}
    public void SelectBook(int index){if(CanSelectBook&&index>=0&&index<4){selected=index;previewBook=index;}}

    public bool CanUseBookSlot(int slot)=>CanSelectBook&&slot>=0&&slot<4&&(selected>=0||placed[slot]>=0);
    public void UseBookSlot(int slot)
    {
        if(!CanUseBookSlot(slot))return;
        if(selected<0){SelectBook(placed[slot]);return;}
        int oldSlot=System.Array.IndexOf(placed,selected),displaced=placed[slot];
        if(oldSlot>=0)placed[oldSlot]=displaced;
        if(displaced>=0&&displaced!=selected)books[displaced].localPosition=oldSlot>=0?books[displaced].parent.InverseTransformPoint(bookTargets[oldSlot].position):bookHomes[displaced];
        placed[slot]=selected;books[selected].position=bookTargets[slot].position;selected=-1;rules.Synchronize();
        if(placed.All(x=>x>=0)){CloseBooks();StartCoroutine(CheckBooks());}
    }
    private IEnumerator CheckBooks()
    {
        busy=true;
        if(!BookOrderLogic.IsValidOrder(placed))
        {
            Notice("책장이 잠잠하다");yield return new WaitForSeconds(.8f);
            for(int i=0;i<4;i++){books[i].localPosition=bookHomes[i];placed[i]=-1;}rules.Synchronize();busy=false;yield break;
        }
        ExitSolved=true;Notice("책장 뒤에서 바람이 느껴진다");Vector3 from=bookcase.localPosition,to=from+Vector3.right*1.75f;
        float time=0;while(time<1.2f){time+=Time.deltaTime;bookcase.localPosition=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,time/1.2f));rules.Synchronize();yield return null;}
        bookcase.localPosition=to;sealedWall.SetActive(false);exitTrigger.SetActive(true);if(exitLights!=null)foreach(var light in exitLights)light.enabled=true;busy=false;
    }
    public void Escape(FirstPersonController exitingPlayer)
    {
        if(!ExitSolved||HasEscaped||travel.IsInside||exitingPlayer!=player)return;
        HasEscaped=true;SetDark(false);player.enabled=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    private void Notice(string message){status=message;statusUntil=Time.unscaledTime+2.5f;}
    private void OnDisable(){CloseBooks();if(dark)SetDark(false);}
    private void DrawBookIcon(Rect rect,int index)
    {
        var image=books[index].GetComponent<BookHintViewer>().CurrentImage;
        GUI.DrawTextureWithTexCoords(rect,image,new Rect(.29f,.43f,.42f,.42f));
    }
    private void DrawBookPanel()
    {
        using(EscapeUI.Begin(-30))
        {
            float cx=EscapeUI.Width/2,cy=EscapeUI.Height/2;
            EscapeUI.Fill(new Rect(0,0,EscapeUI.Width,EscapeUI.Height),new Color(.015f,.02f,.03f,.90f));
            EscapeUI.Panel(new Rect(cx-580,cy-312,1160,624));EscapeUI.Label(new Rect(cx-550,cy-292,300,40),"책장",23,EscapeUI.Text,TextAnchor.MiddleLeft);
            if(EscapeUI.Button(new Rect(cx+526,cy-292,34,34),"×",25)){CloseBooks();return;}
            var image=books[previewBook].GetComponent<BookHintViewer>().CurrentImage;
            string title=new[]{"보랏빛 기록 · A","초록빛 기록 · B","금빛 기록 · C","붉은 기록 · D"}[previewBook];
            EscapeUI.Label(new Rect(cx-535,cy-238,570,36),title,22,EscapeUI.Text,TextAnchor.MiddleLeft);
            GUI.DrawTextureWithTexCoords(new Rect(cx-415,cy-185,330,220),image,new Rect(.29f,.43f,.42f,.42f));
            EscapeUI.Fill(new Rect(cx-535,cy+50,570,1),new Color(.36f,.32f,.23f,.5f));
            string record=BookOrderLogic.Records[previewBook];
            EscapeUI.Label(new Rect(cx-535,cy+70,570,140),record,20,EscapeUI.Text,TextAnchor.UpperLeft);
            float x=cx+92;EscapeUI.Label(new Rect(x,cy-235,440,30),"배치할 자리",16,EscapeUI.Muted,TextAnchor.MiddleLeft);
            for(int i=0;i<4;i++)
            {
                var r=new Rect(x+i*111,cy-192,100,129);EscapeUI.Panel(r,selected>=0);
                EscapeUI.Label(new Rect(r.x,r.y+6,100,24),(i+1).ToString(),14,EscapeUI.Muted);
                if(placed[i]>=0){DrawBookIcon(new Rect(r.x+9,r.y+34,82,69),placed[i]);EscapeUI.Label(new Rect(r.x,r.y+105,100,20),EscapeUI.ColorName(BookColors[placed[i]]),12);}
                else EscapeUI.Label(new Rect(r.x,r.y+45,100,45),"빈 자리",13,EscapeUI.Muted);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)&&(selected>=0||placed[i]>=0)){UseBookSlot(i);if(!IsBookPanelOpen)return;}
            }
            EscapeUI.Label(new Rect(x,cy-20,440,30),"옮길 책",16,EscapeUI.Muted,TextAnchor.MiddleLeft);
            for(int i=0;i<4;i++)
            {
                var r=new Rect(x+i*111,cy+24,100,134);EscapeUI.Panel(r,selected==i);DrawBookIcon(new Rect(r.x+8,r.y+10,84,78),i);
                EscapeUI.Label(new Rect(r.x,r.y+91,100,30),EscapeUI.ColorName(BookColors[i]),14);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))SelectBook(i);
            }
            EscapeUI.Label(new Rect(cx-550,cy+240,1060,38),"책을 선택하고 배치할 자리를 지정하세요",15,EscapeUI.Muted);
            EscapeUI.Label(new Rect(cx+410,cy+278,140,22),"Esc  닫기",12,EscapeUI.Muted);
        }
    }
    private void OnGUI()
    {
        if(IsBookPanelOpen){DrawBookPanel();return;}
        if(!HasEscaped&&(!InSecondRoom||!player.CanUseItems))return;
        using(EscapeUI.Begin(-6))
        {
            float cx=EscapeUI.Width/2,h=EscapeUI.Height;
            if(HasEscaped){EscapeUI.Fill(new Rect(0,0,EscapeUI.Width,h),new Color(.025f,.03f,.045f,.95f));EscapeUI.Label(new Rect(cx-200,h/2-40,400,80),"탈출 성공",34);return;}
            string message=selected>=0?"선택한 책 · "+EscapeUI.ColorName(BookColors[selected]):Time.unscaledTime<statusUntil?status:null;
            if(message!=null){EscapeUI.Round(new Rect(24,h-125,310,46),new Color(.035f,.04f,.055f,.88f));EscapeUI.Label(new Rect(36,h-125,286,46),message,15,EscapeUI.Text,TextAnchor.MiddleLeft);}
        }
    }
}
