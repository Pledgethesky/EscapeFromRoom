using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;

public static class FirstPersonControllerCheck
{
    public static void Run()
    {
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            Require(!UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty, "Save open scenes before running the check.");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
        Require(player != null, "SampleScene needs a player controller.");
        var settings = new SerializedObject(player);
        var view = settings.FindProperty("view").objectReferenceValue as Transform;
        Require(view != null && view.parent == player.transform, "Camera must be a child of Player.");
        Require(view.GetComponent<Camera>() != null, "View needs a Camera.");
        Require(player.GetComponent<CharacterController>() != null, "Player needs collision.");
        Require(GameObject.Find("Ground").GetComponent<Collider>() != null, "Ground needs collision.");

        var asset = settings.FindProperty("inputActions").objectReferenceValue as InputActionAsset;
        Require(asset != null, "Input actions must be assigned.");
        var move = asset.FindAction("Player/Move", true);
        foreach (string key in new[] { "w", "a", "s", "d" })
            Require(move.bindings.Any(binding => binding.path == $"<Keyboard>/{key}" && binding.isPartOfComposite), $"Missing movement binding: {key}");

        Require(scene.isLoaded, "Scene must load successfully.");
        Debug.Log("First-person checks passed: scene wiring, collision, WASD bindings.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
