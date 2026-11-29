using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class CandleColorPickerCheck
{
    public static async Task RunAsync()
    {
        Require(EditorApplication.isPlaying, "Run in Play mode after solving the puzzle and picking up the wand.");
        var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
        Require(player.HoldingWand, "Player must hold the wand.");
        var picker = player.GetComponent<CandleColorPicker>();
        var candles = UnityEngine.Object.FindObjectsByType<CandleToggle>(FindObjectsSortMode.None).Where(c => c.CanInteract(true)).ToArray();
        var candle = candles[0];
        candle.SetLit(false);
        float originalTimeScale = Time.timeScale;
        var originalLock = Cursor.lockState;
        bool originalVisible = Cursor.visible;
        try
        {
            foreach (CandleFlameColor color in Enum.GetValues(typeof(CandleFlameColor)))
            {
                bool[] neighbors = candles.Skip(1).Select(c => c.IsLit).ToArray();
                Time.timeScale = 0.75f;
                Vector3 position = player.transform.position;
                Quaternion rotation = player.transform.rotation;
                picker.BeginSelection(candle);
                Require(picker.IsOpen && Time.timeScale == 0f && Cursor.visible && Cursor.lockState == CursorLockMode.None,
                    "Picker must pause the game and release the cursor.");
                Require(!candle.IsLit, "Opening the picker must keep the candle off.");
                await Task.Delay(200);
                Require(player.transform.position == position && player.transform.rotation == rotation, "Player must stay frozen during selection.");
                picker.Choose(color);
                Require(!picker.IsOpen && Time.timeScale == 0.75f, "Selection must resume the previous game speed.");
                Require(candle.IsLit && candle.FlameColor == color, "Selected color must light the candle.");
                var settings = new SerializedObject(candle);
                var light = (Light)settings.FindProperty("candleLight").objectReferenceValue;
                var flame = (GameObject)settings.FindProperty("flame").objectReferenceValue;
                Color expected = CandleToggle.GetFlameColor(color);
                Require(light.color == expected && light.enabled, "Point light must use the selected color.");
                foreach (var particle in flame.GetComponentsInChildren<ParticleSystem>()) {
                    Require(particle.main.startColor.color == Color.white && particle.colorOverLifetime.enabled, "Flame must use a bright core and lifetime gradient.");
                    var middle=particle.colorOverLifetime.color.gradient.Evaluate(.35f);
                    Require(Vector3.Distance(new Vector3(middle.r,middle.g,middle.b),new Vector3(expected.r,expected.g,expected.b))<.025f,"Flame gradient must retain the chosen color.");
                }
                Require(candles.Skip(1).Select(c => c.IsLit).SequenceEqual(neighbors), "Selection must only change the targeted candle.");
                candle.Interact(player.HoldingWand);
                Require(!candle.IsLit, "Lit candles must still extinguish immediately.");
            }
            picker.BeginSelection(candle);
            picker.enabled = false;
            Require(!picker.IsOpen && Time.timeScale == 0.75f && !candle.IsLit, "Disabling the picker must release the pause without lighting the candle.");
            picker.enabled = true;
        }
        finally
        {
            picker.Cancel();
            Time.timeScale = originalTimeScale;
            Cursor.lockState = originalLock;
            Cursor.visible = originalVisible;
        }
        Debug.Log("Color picker checks passed: four colors, flame/light synchronization, pause/resume, frozen movement, independent candles and pause cleanup.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
