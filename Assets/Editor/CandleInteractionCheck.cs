using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class CandleInteractionCheck
{
    public static async Task RunAsync()
    {
        Require(EditorApplication.isPlaying, "Run in a fresh Play session.");
        var puzzle = UnityEngine.Object.FindFirstObjectByType<CandleDrawerPuzzle>();
        Require(puzzle != null && !puzzle.IsSolved && !puzzle.IsResetting, "Puzzle must be ready.");
        var settings = new SerializedObject(puzzle);
        var candlesProperty = settings.FindProperty("candles");
        var candles = Enumerable.Range(0, 3).Select(i => (CandleToggle)candlesProperty.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        var drawer = (Transform)settings.FindProperty("drawer").objectReferenceValue;
        Vector3 closed = drawer.localPosition;
        Require(candles.All(c => c.IsLit && c.GetComponent<BoxCollider>() != null), "All three candles must start lit and selectable.");
        int[][] wrongOrders = { new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
        foreach (var order in wrongOrders)
        {
            for (int step = 0; step < order.Length; step++)
            {
                candles[order[step]].Extinguish();
                if (step < order.Length - 1)
                {
                    Require(puzzle.CanInteract && !puzzle.IsResetting, "Keep accepting input until every candle is extinguished.");
                    await Task.Delay(1100);
                    Require(candles.Count(c => !c.IsLit) == step + 1, "Partially extinguished candles must stay off even after one second.");
                    Require(!puzzle.IsResetting && !puzzle.IsSolved, "Do not judge an unfinished sequence.");
                    Require(candles.Where(c => c.IsLit).All(c => c.CanExtinguish), "Remaining candles must be interactable.");
                }
            }
            Require(candles.All(c => !c.IsLit), "All candles must be off before the reset starts.");
            Require(puzzle.IsResetting && !puzzle.IsSolved, "Wrong order must lock input.");
            Require(drawer.localPosition == closed, "Wrong order must keep drawer closed.");
            bool[] before = candles.Select(c => c.IsLit).ToArray();
            foreach (var candle in candles)
            {
                candle.Extinguish();
                candle.Interact(true);
            }
            Require(candles.Select(c => c.IsLit).SequenceEqual(before), "Input must be blocked during reset.");
            await Task.Delay(500);
            Require(puzzle.IsResetting, "Reset must wait one second.");
            await Task.Delay(700);
            Require(!puzzle.IsResetting && candles.All(c => c.IsLit), "Wrong order must relight every candle.");
        }

        candles[1].Extinguish();
        candles[1].Interact(false);
        Require(!candles[1].IsLit, "A player without a wand cannot relight a candle.");
        candles[1].Interact(true);
        Require(candles.All(c => c.IsLit) && !puzzle.IsResetting, "Relighting must remove the candle from the current sequence.");
        candles[0].Extinguish();
        candles[0].Extinguish();
        Require(!candles[0].IsLit && !puzzle.IsResetting, "An extinguished candle must ignore repeated input.");
        candles[1].Extinguish();
        Require(!puzzle.IsSolved && drawer.localPosition == closed, "Drawer must wait for all three candles.");
        var item = new GameObject("Drawer movement check item");
        item.transform.SetParent(drawer, false);
        Vector3 itemLocal = new Vector3(0.02f, 0.01f, 0.03f);
        item.transform.localPosition = itemLocal;
        Vector3 itemStart = item.transform.position;
        try
        {
            candles[2].Extinguish();
            await Task.Delay(1000);
            Require(puzzle.IsSolved && candles.All(c => !c.IsLit), "Correct order must solve the puzzle.");
            Require(Vector3.Distance(drawer.localPosition, closed + Vector3.forward * 0.3f) < 0.0001f, "Drawer must open by local Z +0.3.");
            Require(item.transform.localPosition == itemLocal && Vector3.Distance(itemStart, item.transform.position) > 0.01f, "Drawer contents must move with the drawer.");
            foreach (var candle in candles)
                candle.Extinguish();
            Require(candles.All(c => !c.IsLit) && !puzzle.IsResetting, "Solved candles must remain extinguished.");
        }
        finally
        {
            UnityEngine.Object.Destroy(item);
        }
        Debug.Log("Candle puzzle checks passed: all six orders, continued interaction and no reset during incomplete sequences, reset one second after the last candle, drawer and child movement.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
