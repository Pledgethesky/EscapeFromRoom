using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExitDoorPivotFixCheck
{
    [MenuItem("Tools/Escape Room/Bind authored exit door pivots")]
    public static void Repair()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Save the scene before binding door pivots.");
        var exit=UnityEngine.Object.FindFirstObjectByType<WorldExitPuzzle>();
        var travel=exit.GetComponent<CrystalWorldTravel>();
        var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
        var root=dream.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="dfk_door_01");
        var left=root.Find("left");var right=root.Find("right");
        if(left==null||right==null)throw new InvalidOperationException("Authored left/right exit door pivots are missing.");
        Directory.CreateDirectory("Backups");File.Copy(scene.path,"Backups/SampleScene-before-exit-pivot-fix-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",false);
        foreach(var collider in root.GetComponentsInChildren<Collider>(true))
            if(!collider.transform.IsChildOf(left)&&!collider.transform.IsChildOf(right)) { Undo.RecordObject(collider,"Disable shared door collider");collider.enabled=false; }
        foreach(var pivot in new[]{left,right})
        {
            var mesh=pivot.GetComponentInChildren<MeshFilter>(true);
            if(mesh==null)throw new InvalidOperationException("Door leaf mesh is missing under "+pivot.name);
            var collider=mesh.GetComponent<BoxCollider>();
            if(collider==null)collider=Undo.AddComponent<BoxCollider>(mesh.gameObject);
            Undo.RecordObject(collider,"Fit moving door leaf collider");
            collider.center=mesh.sharedMesh.bounds.center;var size=mesh.sharedMesh.bounds.size;
            collider.size=new Vector3(Mathf.Max(size.x,0.05f),Mathf.Max(size.y,0.05f),Mathf.Max(size.z,0.05f));
            collider.enabled=true;
        }
        var settings=new SerializedObject(exit);settings.FindProperty("leftDoorPivot").objectReferenceValue=left;settings.FindProperty("rightDoorPivot").objectReferenceValue=right;
        var padlock=root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Padlock");
        settings.FindProperty("padlock").objectReferenceValue=padlock!=null?padlock.gameObject:null;
        foreach(var cube in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Exit Seal ")).ToArray())Undo.DestroyObjectImmediate(cube.gameObject);
        var interaction=root.GetComponent<ExitDoorInteraction>();if(interaction==null)interaction=Undo.AddComponent<ExitDoorInteraction>(root.gameObject);
        var interactionSettings=new SerializedObject(interaction);interactionSettings.FindProperty("puzzle").objectReferenceValue=exit;interactionSettings.ApplyModifiedProperties();
        settings.ApplyModifiedProperties();EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Scene save failed.");
        Debug.Log("EXIT_PIVOTS_BOUND: authored left/right axes; per-leaf collision; shared collider disabled.");
    }
    public static void RunFromCommandLine()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");Repair();WorldRulesSetupCheck.RunFromCommandLine();
    }
}
