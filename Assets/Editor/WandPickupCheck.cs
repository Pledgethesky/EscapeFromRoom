using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class WandPickupCheck
{
    public static void Run()
    {
        Require(EditorApplication.isPlaying, "Run in a fresh Play session.");
        var pickup = UnityEngine.Object.FindFirstObjectByType<WandPickup>();
        Require(pickup != null, "Drawer wand needs a pickup component.");
        var settings = new SerializedObject(pickup);
        var held = (GameObject)settings.FindProperty("heldWand").objectReferenceValue;
        Require(held != null && held.GetComponentInParent<Camera>() != null, "Held wand must be under the camera.");
        Require(!held.activeSelf && pickup.gameObject.activeSelf, "Start with only the drawer wand active.");
        var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
        Require(player != null && !player.HoldingWand, "Player must detect that the wand has not been picked up.");
        var colliders = pickup.GetComponentsInChildren<Collider>();
        Require(colliders.Length > 0, "Drawer wand must be selectable.");
        foreach (var collider in colliders)
            Require(collider.GetComponentInParent<WandPickup>() == pickup, "Both staff and crystal must resolve to the same pickup.");
        foreach (var collider in held.GetComponentsInChildren<Collider>(true))
            Require(!collider.enabled, "Held wand must not block the player or interaction rays.");
        Vector3 position = held.transform.localPosition;
        Quaternion rotation = held.transform.localRotation;
        Vector3 scale = held.transform.localScale;
        pickup.PickUp();
        Require(held.activeInHierarchy && !pickup.gameObject.activeSelf, "Pickup must show the held wand and hide the drawer wand.");
        Require(player.HoldingWand, "Player must detect the equipped wand.");
        Require(held.transform.localPosition == position && held.transform.localRotation == rotation && held.transform.localScale == scale,
            "Pickup must preserve the hand placement.");
        pickup.PickUp();
        Require(held.activeInHierarchy && !pickup.gameObject.activeSelf, "Repeated pickup must keep the held state.");
        foreach (var candle in UnityEngine.Object.FindObjectsByType<CandleToggle>(FindObjectsSortMode.None).Where(c => c.CanInteract(true)))
        {
            bool original = candle.IsLit;
            candle.Interact(player.HoldingWand);
            Require(candle.IsLit != original, "Equipped wand must toggle the candle after solving the drawer puzzle.");
            var light = (Light)new SerializedObject(candle).FindProperty("candleLight").objectReferenceValue;
            Require(light.enabled == candle.IsLit, "Candle light must follow the flame.");
            candle.Interact(player.HoldingWand);
            Require(candle.IsLit == original && light.enabled == original, "Equipped wand must toggle back.");
        }
        Debug.Log("Wand pickup checks passed: child collider targeting, visibility swap, preserved camera placement, disabled held colliders and repeated pickup.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
