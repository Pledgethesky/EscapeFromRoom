using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class CandleDrawerPuzzle : MonoBehaviour
{
    [SerializeField] private CandleToggle[] candles;
    [SerializeField] private Transform drawer;
    [SerializeField, Min(0f)] private float openDistance = 0.3f;
    [SerializeField, Min(0f)] private float openDuration = 0.6f;

    private Vector3 closedPosition;
    private readonly List<CandleToggle> extinguishedOrder = new List<CandleToggle>();
    public bool IsSolved { get; private set; }
    public bool IsResetting { get; private set; }
    public bool CanInteract => !IsSolved && !IsResetting;

    private void Start()
    {
        closedPosition = drawer.localPosition;
        foreach (CandleToggle candle in candles)
            candle.SetLit(true);
    }

    public void OnCandleExtinguished(CandleToggle candle)
    {
        if (!CanInteract)
            return;

        extinguishedOrder.Add(candle);
        if (extinguishedOrder.Count < candles.Length)
            return;

        if (extinguishedOrder.SequenceEqual(candles))
        {
            IsSolved = true;
            StartCoroutine(OpenDrawer());
        }
        else
        {
            IsResetting = true;
            StartCoroutine(ResetCandles());
        }
    }

    public void OnCandleLit(CandleToggle candle)
    {
        if (CanInteract)
            extinguishedOrder.Remove(candle);
    }

    private IEnumerator ResetCandles()
    {
        yield return new WaitForSecondsRealtime(1f);
        foreach (CandleToggle candle in candles)
            candle.SetLit(true);
        extinguishedOrder.Clear();
        IsResetting = false;
    }

    private IEnumerator OpenDrawer()
    {
        Vector3 openPosition = closedPosition + Vector3.forward * openDistance;
        float elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            drawer.localPosition = Vector3.Lerp(closedPosition, openPosition, Mathf.SmoothStep(0f, 1f, elapsed / openDuration));
            yield return null;
        }
        drawer.localPosition = openPosition;
    }
}
