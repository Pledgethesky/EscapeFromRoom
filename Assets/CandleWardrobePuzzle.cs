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
        StartCoroutine(OpenDoors());
    }

    private IEnumerator OpenDoors()
    {
        Quaternion leftClosed = leftPivot.localRotation;
        Quaternion rightClosed = rightPivot.localRotation;
        Quaternion leftOpen = leftClosed * Quaternion.Euler(0f, leftOpenAngle, 0f);
        Quaternion rightOpen = rightClosed * Quaternion.Euler(0f, rightOpenAngle, 0f);
        float elapsed = 0f;
        do
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / openDuration);
            leftPivot.localRotation = Quaternion.Slerp(leftClosed, leftOpen, t);
            rightPivot.localRotation = Quaternion.Slerp(rightClosed, rightOpen, t);
            yield return null;
        } while (elapsed < openDuration);
        leftPivot.localRotation = leftOpen;
        rightPivot.localRotation = rightOpen;
    }
}

