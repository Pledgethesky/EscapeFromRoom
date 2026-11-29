using System.Collections;
using System.Linq;
using UnityEngine;

public sealed class WorldExitPuzzle : MonoBehaviour
{
    [SerializeField] private CandleToggle[] crystals;
    [SerializeField] private Transform leftDoorPivot;
    [SerializeField] private Transform rightDoorPivot;
    [SerializeField] private GameObject closedWall;
    [SerializeField] private GameObject openPassage;
    [SerializeField] private GameObject padlock;
    [SerializeField] private GameObject exitTrigger;
    private string status;
    private CrystalWorldTravel travel;
    private readonly CandleFlameColor[] submittedColors=new CandleFlameColor[4];
    private readonly bool[] submittedLit=new bool[4];
    public CandleToggle[] Crystals => crystals;
    public bool IsUnlocked { get; private set; }
    public bool HasEscaped { get; private set; }
    public bool IsChecking { get; private set; }
    public bool CanSubmit => travel!=null&&travel.IsInside&&!IsUnlocked&&!HasEscaped&&!IsChecking;
    public CandleFlameColor SubmittedColor(int index) => submittedColors[index];
    private static readonly CandleFlameColor[] Answer=SymbolColorRules.InDoorOrder;
    private void Awake()
    {
        travel=GetComponent<CrystalWorldTravel>();
    }
    public void Submit()
    {
        if(!CanSubmit)return;
        for(int i=0;i<4;i++){submittedColors[i]=crystals[i].FlameColor;submittedLit[i]=crystals[i].IsLit;}
        IsChecking=true;
        StartCoroutine(CheckAndOpen());
    }
    private IEnumerator CheckAndOpen()
    {
        bool correct=submittedLit.All(lit=>lit)&&submittedColors.SequenceEqual(Answer);
        if(!correct)
        {
            status="빛이 맞지 않는다";
            yield return new WaitForSeconds(2f);status=null;IsChecking=false;yield break;
        }
        status="봉인이 풀렸다";
        IsUnlocked=true;
        if(padlock!=null)padlock.SetActive(false);
        var leftFrom=leftDoorPivot.localRotation;var leftTo=leftFrom*Quaternion.Euler(0,100,0);
        var rightFrom=rightDoorPivot.localRotation;var rightTo=rightFrom*Quaternion.Euler(0,-100,0);
        float elapsed=0;
        while(elapsed<1.1f)
        {
            elapsed+=Time.deltaTime;float t=Mathf.SmoothStep(0,1,elapsed/1.1f);
            leftDoorPivot.localRotation=Quaternion.Slerp(leftFrom,leftTo,t);
            rightDoorPivot.localRotation=Quaternion.Slerp(rightFrom,rightTo,t);
            yield return null;
        }
        leftDoorPivot.localRotation=leftTo;rightDoorPivot.localRotation=rightTo;
        closedWall.SetActive(false);openPassage.SetActive(true);if(exitTrigger!=null)exitTrigger.SetActive(true);
        yield return new WaitForSeconds(1f);status=null;IsChecking=false;
    }
    public void Escape(FirstPersonController player)
    {
        if(exitTrigger==null||!IsUnlocked||HasEscaped||player==null||player.GetComponent<CrystalWorldTravel>().IsInside)return;
        HasEscaped=true;player.enabled=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    private void OnGUI()
    {
        if(!HasEscaped&&string.IsNullOrEmpty(status))return;
        using(EscapeUI.Begin(-5))
        {
            float cx=EscapeUI.Width/2,h=EscapeUI.Height;
            if(HasEscaped){
                EscapeUI.Fill(new Rect(0,0,EscapeUI.Width,h),new Color(.025f,.03f,.045f,.94f));
                EscapeUI.Halo(new Rect(cx-250,h/2-170,500,340),new Color(.25f,.31f,.33f,.45f));
                EscapeUI.Label(new Rect(cx-200,h/2-35,400,70),"탈출 성공",34);
            }
            else{
                var panel=new Rect(cx-180,h-266,360,136);EscapeUI.Panel(panel);
                for(int i=0;i<4;i++)EscapeUI.Light(new Rect(cx-132+i*70,h-258,62,62),submittedColors[i],submittedLit[i]);
                EscapeUI.Label(new Rect(cx-160,h-184,320,28),status,16,IsUnlocked?EscapeUI.Text:EscapeUI.Muted);
            }
        }
    }
}
