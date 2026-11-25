using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CandleWardrobePuzzleCheck
{
    static CandleWardrobePuzzleCheck() { EditorApplication.playModeStateChanged += OnPlay; }

    [MenuItem("Tools/Escape Room/Configure wardrobe puzzle %&w")]
    public static void Configure()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        var shelf = GameObject.Find("dfk_shelf_01");
        var wardrobe = GameObject.Find("dfk_wardrobe_01");
        Require(shelf != null && wardrobe != null, "Shelf and wardrobe must exist.");
        var roots = Enumerable.Range(1, 4).Select(i => shelf.transform.Find($"dfk_candle_{i:00}")).ToArray();
        Require(roots.All(t => t != null), "Shelf needs dfk_candle_01 through 04.");
        var pivots = new[] { wardrobe.transform.Find("left"), wardrobe.transform.Find("right") };
        Require(pivots.All(t => t != null && t.childCount > 0), "Both door pivots need door children.");
        Undo.IncrementCurrentGroup();
        var candles = roots.Select(root => {
            var candle = root.GetComponent<CandleToggle>() ?? Undo.AddComponent<CandleToggle>(root.gameObject);
            var flame = root.GetComponentInChildren<ParticleSystem>(true);
            Require(flame != null, "Candle needs flame particles.");
            var light = root.GetComponentInChildren<Light>(true);
            if (light == null) {
                var go = new GameObject("Point Light"); Undo.RegisterCreatedObjectUndo(go, "Candle light");
                go.transform.SetParent(root, false); go.transform.localPosition = flame.transform.localPosition;
                light = Undo.AddComponent<Light>(go); light.type = LightType.Point; light.range = 2f; light.intensity = 1f;
            }
            Undo.RecordObject(light, "Realtime candle light"); light.lightmapBakeType = LightmapBakeType.Realtime;
            var so = new SerializedObject(candle);
            so.FindProperty("flame").objectReferenceValue = flame.gameObject;
            so.FindProperty("candleLight").objectReferenceValue = light;
            so.FindProperty("puzzle").objectReferenceValue = null;
            so.ApplyModifiedProperties();
            Undo.RecordObject(flame.gameObject, "Start candle off"); Undo.RecordObject(light, "Start light off");
            candle.SetLit(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(flame.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            return candle;
        }).ToArray();
        foreach (var pivot in pivots)
            foreach (var t in pivot.GetComponentsInChildren<Transform>(true)) {
                Undo.RecordObject(t.gameObject, "Moving wardrobe door"); t.gameObject.isStatic = false;
            }
        var puzzle = shelf.GetComponent<CandleWardrobePuzzle>() ?? Undo.AddComponent<CandleWardrobePuzzle>(shelf);
        var settings = new SerializedObject(puzzle);
        settings.FindProperty("candles").arraySize = 4;
        for (int i = 0; i < 4; i++) settings.FindProperty("candles").GetArrayElementAtIndex(i).objectReferenceValue = candles[i];
        settings.FindProperty("leftOpenAngle").floatValue = 100f;
        settings.FindProperty("rightOpenAngle").floatValue = -100f;
        settings.FindProperty("leftPivot").objectReferenceValue = pivots[0];
        settings.FindProperty("rightPivot").objectReferenceValue = pivots[1];
        settings.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(shelf.scene);
        EditorSceneManager.SaveScene(shelf.scene);
        Debug.Log("WARDROBE_CONFIGURED: 01 green, 02 red, 03 yellow, 04 purple.");
    }

    [MenuItem("Tools/Escape Room/Check wardrobe puzzle %&t")]
    public static void Run() { SessionState.SetBool("WardrobeCheck", true); EditorApplication.isPlaying = true; }
    private static async void OnPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("WardrobeCheck", false)) return;
        SessionState.SetBool("WardrobeCheck", false);
        try {
            await Task.Delay(1000);
            var puzzle = UnityEngine.Object.FindFirstObjectByType<CandleWardrobePuzzle>();
            Require(puzzle != null && puzzle.enabled, "Puzzle must be configured.");
            var so = new SerializedObject(puzzle);
            var candles = Enumerable.Range(0, 4).Select(i => (CandleToggle)so.FindProperty("candles").GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            var left = (Transform)so.FindProperty("leftPivot").objectReferenceValue;
            var right = (Transform)so.FindProperty("rightPivot").objectReferenceValue;
            var lc = left.localRotation; var rc = right.localRotation;
            Require(candles.All(c => !c.IsLit), "All four candles must start off.");
            var answer = new[] { CandleFlameColor.Green, CandleFlameColor.Red, CandleFlameColor.Yellow, CandleFlameColor.Purple };
            for (int wrong = 0; wrong < 4; wrong++) {
                for (int i = 0; i < 4; i++) {
                    candles[i].LightWithColor(i == wrong ? (CandleFlameColor)(((int)answer[i] + 1) % 4) : answer[i]);
                    if (i < 3) { await Task.Delay(100); Require(candles[i].IsLit && !puzzle.IsSolved, "Partial input must not reset or solve."); }
                }
                await Task.Delay(100);
                Require(candles.All(c => !c.IsLit) && !puzzle.IsSolved, "Wrong color must extinguish every candle.");
                Require(Quaternion.Angle(left.localRotation, lc) < 0.01f && Quaternion.Angle(right.localRotation, rc) < 0.01f, "Wrong colors must keep doors closed.");
            }
            for (int i = 0; i < 4; i++) candles[i].LightWithColor(answer[i]);
            await Task.Delay(1200);
            Require(puzzle.IsSolved && candles.All(c => c.IsLit), "Correct colors must solve the puzzle.");
            Require(Quaternion.Angle(left.localRotation, lc * Quaternion.Euler(0, so.FindProperty("leftOpenAngle").floatValue, 0)) < 0.1f, "Left door must open.");
            Require(Quaternion.Angle(right.localRotation, rc * Quaternion.Euler(0, so.FindProperty("rightOpenAngle").floatValue, 0)) < 0.1f, "Right door must open.");
            Debug.Log("WARDROBE_CHECK_PASSED: initial off, partial input, four wrong-color positions, retry, correct colors, both door rotations.");
        } catch (Exception e) { Debug.LogException(e); }
        finally { EditorApplication.isPlaying = false; }
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}

