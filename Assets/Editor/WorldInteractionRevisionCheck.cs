using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WorldInteractionRevisionCheck
{
    [MenuItem("Tools/Escape Room/Apply immediate world interaction")]
    public static void Repair()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Save SampleScene first.");
        Directory.CreateDirectory("Backups");File.Copy(scene.path,"Backups/SampleScene-before-immediate-worlds-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",false);
        ExitDoorPivotFixCheck.Repair();
        var rules=UnityEngine.Object.FindFirstObjectByType<WorldRules>();var settings=new SerializedObject(rules);var pairs=settings.FindProperty("colors");
        for(int i=0;i<pairs.arraySize;i++)
        {
            var pair=pairs.GetArrayElementAtIndex(i);
            foreach(string key in new[]{"reality","crystal"})
            {
                var state=(CandleToggle)pair.FindPropertyRelative(key).objectReferenceValue;
                var model=state.transform.Find("Linked Candle Model");if(model==null)model=state.transform.Find("Linked Crystal Model");
                if(model!=null)
                {
                    var min=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);var max=-min;
                    foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var bounds=filter.sharedMesh.bounds;
                        for(int corner=0;corner<8;corner++)
                        {
                            var local=bounds.center+Vector3.Scale(bounds.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1));
                            var p=state.transform.InverseTransformPoint(filter.transform.TransformPoint(local));min=Vector3.Min(min,p);max=Vector3.Max(max,p);
                        }
                    }
                    if(!float.IsInfinity(min.x))
                    {
                        var collider=state.GetComponent<BoxCollider>();Undo.RecordObject(collider,"Fit linked visual collider");collider.center=(min+max)*0.5f;var size=max-min;collider.size=new Vector3(Mathf.Max(size.x,0.05f),Mathf.Max(size.y,0.05f),Mathf.Max(size.z,0.05f));collider.enabled=true;collider.isTrigger=false;
                    }
                }
                var glow=new SerializedObject(state).FindProperty("glowRenderers");
                for(int r=0;r<glow.arraySize;r++)
                {
                    var renderer=(Renderer)glow.GetArrayElementAtIndex(r).objectReferenceValue;if(renderer==null)continue;
                    Undo.RecordObject(renderer.gameObject,"Allow changing crystal emission");
                    var flags=GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,flags&~StaticEditorFlags.BatchingStatic&~StaticEditorFlags.ContributeGI);
                }
            }
        }
        var hint=UnityEngine.Object.FindObjectsByType<BookHintViewer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(b=>b.name=="Crystal Wardrobe Hint Book");
        var book=new SerializedObject(hint);book.FindProperty("textHint").stringValue="두 세계의 약속\n\n안의 수정은 밖의 촛불을 기억한다.\n밖의 수정은 안의 촛불을 따른다.\n빛은 두 세계에서 동시에 변한다.\n\n현실의 선반, 1번부터 4번까지\n보라 · 빨강 · 초록 · 초록\n\n수정구 속 출입문을 조사해 네 수정의 색을 입력하라.\n봉인이 풀리면 현실의 막힌 벽이 길을 드러낸다.";book.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Scene save failed.");
        Debug.Log("IMMEDIATE_WORLD_INTERACTION_CONFIGURED");
    }
    public static void RunFromCommandLine()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");Repair();WorldRulesSetupCheck.RunFromCommandLine();
    }
}
