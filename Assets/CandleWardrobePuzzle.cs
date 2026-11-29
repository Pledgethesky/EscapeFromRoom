using System.Collections;
using System.Linq;
using UnityEngine;

public sealed class CandleWardrobePuzzle : MonoBehaviour
{
    [SerializeField] private CandleToggle[] candles;
    [SerializeField] private Transform leftPivot;
    [SerializeField] private Transform rightPivot;
    [SerializeField] private float leftOpenAngle = 100f;
    [SerializeField] private float rightOpenAngle = -100f;
    [SerializeField, Min(0.01f)] private float openDuration = 0.8f;
    public bool IsSolved { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsOpen { get; private set; }
    private Quaternion leftClosed,rightClosed;
    private WorldRules rules;
    public void ToggleDoors(){if(IsSolved&&!IsMoving)StartCoroutine(AnimateDoors(!IsOpen));}
    private static readonly CandleFlameColor[] Answer = {
        CandleFlameColor.Green, CandleFlameColor.Red, CandleFlameColor.Yellow, CandleFlameColor.Purple
    };

    private void Start()
    {
        if (candles == null || candles.Length != 4 || candles.Any(c => c == null) ||
            candles.Distinct().Count() != 4 || leftPivot == null || rightPivot == null)
        {
            Debug.LogError("Wardrobe puzzle needs four distinct candles and both door pivots.", this);
            enabled = false;
            return;
        }
        leftClosed=leftPivot.localRotation;rightClosed=rightPivot.localRotation;rules=Object.FindFirstObjectByType<WorldRules>();
        foreach (var candle in candles) candle.SetLit(false);
    }

    private void LateUpdate()
    {
        if (IsSolved || candles.Any(c => !c.IsLit)) return;
        if (!candles.Select(c => c.FlameColor).SequenceEqual(Answer))
        {
            foreach (var candle in candles) candle.SetLit(false);
            return;
        }
        IsSolved = true;
        StartCoroutine(AnimateDoors(true));
    }

    private IEnumerator AnimateDoors(bool open)
    {
        IsMoving=true;IsOpen=open;
        Quaternion fromLeft=leftPivot.localRotation,fromRight=rightPivot.localRotation;
        Quaternion toLeft=leftClosed*Quaternion.Euler(0,open?leftOpenAngle:0,0),toRight=rightClosed*Quaternion.Euler(0,open?rightOpenAngle:0,0);
        float elapsed=0;
        while(elapsed<openDuration)
        {
            elapsed+=Time.deltaTime;float t=Mathf.SmoothStep(0,1,elapsed/openDuration);
            leftPivot.localRotation=Quaternion.Slerp(fromLeft,toLeft,t);rightPivot.localRotation=Quaternion.Slerp(fromRight,toRight,t);
            if(rules!=null)rules.Synchronize();yield return null;
        }
        leftPivot.localRotation=toLeft;rightPivot.localRotation=toRight;if(rules!=null)rules.Synchronize();IsMoving=false;
    }
}
