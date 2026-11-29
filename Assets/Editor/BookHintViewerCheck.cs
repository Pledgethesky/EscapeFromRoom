using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class BookHintViewerCheck
{
    static BookHintViewerCheck() { EditorApplication.playModeStateChanged += OnPlay; }
    [MenuItem("Tools/Escape Room/Configure hint book")]
    public static void Configure()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        var book = GameObject.Find("book_0001c");
        Require(book != null, "book_0001c must exist in the open scene.");
        var first = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hints/Hint1.png");
        var second = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hints/Hint2.png");
        Require(first != null && second != null, "Both hint images must be imported.");
        foreach (string path in new[] { "Assets/Hints/Hint1.png", "Assets/Hints/Hint2.png" }) {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        var viewer = book.GetComponent<BookHintViewer>() ?? Undo.AddComponent<BookHintViewer>(book);
        var so = new SerializedObject(viewer);
        so.FindProperty("firstHint").objectReferenceValue = first;
        so.FindProperty("secondHint").objectReferenceValue = second;
        so.ApplyModifiedProperties();
        if (book.GetComponentInChildren<Collider>() == null) Undo.AddComponent<BoxCollider>(book);
        EditorSceneManager.MarkSceneDirty(book.scene);
        EditorSceneManager.SaveScene(book.scene);
        Debug.Log("BOOK_HINT_CONFIGURED");
    }
    [MenuItem("Tools/Escape Room/Check hint book %&h")]
    public static void Run() { SessionState.SetBool("BookHintCheck", true); EditorApplication.isPlaying = true; }
    private static async void OnPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("BookHintCheck", false)) return;
        SessionState.SetBool("BookHintCheck", false);
        try {
            await Task.Delay(1000);
            var viewer = GameObject.Find("book_0001c").GetComponent<BookHintViewer>();
            var collider = viewer.GetComponentInChildren<Collider>();
            Require(collider != null && collider.GetComponentInParent<BookHintViewer>() == viewer, "Book raycast must resolve to viewer.");
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
            var position = player.transform.position; var rotation = player.transform.rotation;
            float originalTime = Time.timeScale;
            Time.timeScale = 0.75f;
            player.ReadBook(viewer);
            Require(viewer.IsOpen && viewer.Page == 0 && Time.timeScale == 0 && Cursor.visible && Cursor.lockState == CursorLockMode.None, "Open must show page one, pause and release cursor.");
            await Task.Delay(200);
            Require(Vector3.Distance(player.transform.position, position) < 0.001f && player.transform.rotation == rotation, "Player must remain still.");
            viewer.NextPage(); Require(viewer.Page == 1, "Next must show second hint.");
            viewer.PreviousPage(); Require(viewer.Page == 0, "Previous must return to first hint.");
            viewer.NextPage(); viewer.Close();
            Require(!viewer.IsOpen && Time.timeScale == 0.75f, "Close must restore previous game speed.");
            player.ReadBook(viewer); Require(viewer.Page == 0, "Reopening must start at hint one.");
            viewer.enabled = false;
            Require(!viewer.IsOpen && Time.timeScale == 0.75f, "Disable must release pause.");
            viewer.enabled = true;
            Time.timeScale = originalTime;
            player.ReadBook(viewer);
            Debug.Log("BOOK_HINT_CHECK_PASSED: collider, initial page, pause, navigation, resume, reopen and disable cleanup. Viewer left open for UI checks.");
        } catch (Exception e) { Debug.LogException(e); EditorApplication.isPlaying = false; }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
