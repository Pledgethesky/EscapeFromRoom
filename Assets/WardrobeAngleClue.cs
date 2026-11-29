using UnityEngine;

public sealed class WardrobeAngleClue : MonoBehaviour
{
    [SerializeField] private CandleWardrobePuzzle gate;
    [SerializeField] private Transform left,right;
    [SerializeField] private Quaternion leftClosed=Quaternion.identity,rightClosed=Quaternion.identity;
    [SerializeField] private GameObject fullClueReader;
    [SerializeField] private Renderer[] fragments;
    [SerializeField,HideInInspector,Range(10,160)] private float maximumOpening=110;
    [SerializeField,HideInInspector,Range(.05f,1)] private float dragSensitivity=.25f;
    [SerializeField,HideInInspector,Range(0,110)] private float revealAngle=35;
    [SerializeField,HideInInspector,Range(.5f,12)] private float revealTolerance=5;
    private WorldRules rules;
    private Camera dragCamera;
    private Vector3 localGrabPoint;
    private bool draggingLeft;
    public bool IsDragging {get;private set;}
    public bool CanAdjust=>gate!=null&&gate.IsSolved&&!gate.IsMoving;
    public string Prompt=>gate.IsOpen?"옷장 닫기":"옷장 열기";
    public void ToggleDoors(){if(CanAdjust)gate.ToggleDoors();}
    public bool IsAligned=>CanAdjust&&!gate.IsOpen;
    public Vector3 GrabPosition=>(draggingLeft?left:right).TransformPoint(localGrabPoint);
    private void Awake(){rules=Object.FindFirstObjectByType<WorldRules>();}
    private void LateUpdate(){bool aligned=IsAligned;if(fullClueReader!=null&&fullClueReader.activeSelf!=aligned)fullClueReader.SetActive(aligned);if(fragments!=null)foreach(var r in fragments)r.enabled=true;}
    public float GetOpening(bool isLeft){var pivot=isLeft?left:right;var closed=isLeft?leftClosed:rightClosed;return Mathf.Clamp(Mathf.DeltaAngle(0,(Quaternion.Inverse(closed)*pivot.localRotation).eulerAngles.y)*(isLeft?1:-1),0,maximumOpening);}
    public void SetOpening(bool isLeft,float angle)
    {
        if(!CanAdjust)return;var pivot=isLeft?left:right;var closed=isLeft?leftClosed:rightClosed;
        pivot.localRotation=closed*Quaternion.Euler(0,Mathf.Clamp(angle,0,maximumOpening)*(isLeft?1:-1),0);if(rules!=null)rules.Synchronize();
    }
    public bool BeginGrab(bool isLeft,Camera camera,Vector3 point)
    {
        if(!CanAdjust||camera==null)return false;draggingLeft=isLeft;dragCamera=camera;localGrabPoint=(isLeft?left:right).InverseTransformPoint(point);IsDragging=true;return true;
    }
    public void Drag(Vector2 mouseDelta)
    {
        if(!IsDragging)return;
        var pivot=draggingLeft?left:right;var saved=pivot.localRotation;float angle=GetOpening(draggingLeft);
        Vector3 before=dragCamera.WorldToScreenPoint(GrabPosition);var closed=draggingLeft?leftClosed:rightClosed;
        float sample=angle<maximumOpening-.5f?.5f:-.5f;pivot.localRotation=closed*Quaternion.Euler(0,(angle+sample)*(draggingLeft?1:-1),0);
        Vector3 after=dragCamera.WorldToScreenPoint(GrabPosition);pivot.localRotation=saved;
        Vector2 direction=new Vector2(after.x-before.x,after.y-before.y)/sample;
        if(direction.sqrMagnitude<.001f)direction=draggingLeft?Vector2.left:Vector2.right;
        SetOpening(draggingLeft,angle+Vector2.Dot(mouseDelta,direction.normalized)*dragSensitivity);
    }
    public void EndGrab(){IsDragging=false;dragCamera=null;}
    private void OnDisable(){EndGrab();}
}
