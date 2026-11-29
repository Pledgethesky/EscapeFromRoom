using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class PolishSceneAudit
{
    public static void Shot(Camera c,Vector3 position,Vector3 look,string path)
    {
        c.transform.position=position;c.transform.LookAt(look);c.fieldOfView=65;
        var rt=new RenderTexture(1440,900,24);var prev=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1440,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1440,900),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=prev;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
    }
    public static void Run()
    {
        Directory.CreateDirectory("Backups/Polish-audit");EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var travel=player.GetComponent<CrystalWorldTravel>();var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;var cam=player.GetComponentInChildren<Camera>();
        Shot(cam,new Vector3(-8.8f,1.6f,-1.25f),new Vector3(-11.2f,1.35f,0),"Backups/Polish-audit/reality-entry.png");
        Shot(cam,new Vector3(-10.5f,1.6f,0),new Vector3(-11.8f,1.0f,-3.1f),"Backups/Polish-audit/reality-table.png");
        Shot(cam,new Vector3(-10.5f,1.6f,0),new Vector3(-10.5f,2.8f,1),"Backups/Polish-audit/reality-ceiling.png");
        dream.gameObject.SetActive(true);
        Shot(cam,new Vector3(291.1f,1.6f,-1.25f),new Vector3(289.0f,1.3f,0),"Backups/Polish-audit/dream-entry.png");
        var angle=dream.GetComponentsInChildren<WardrobeAngleClue>(true).Single();Shot(cam,angle.transform.position+angle.transform.forward*1.8f+Vector3.up*1.6f,angle.transform.TransformPoint(new Vector3(0,1.2f,.3f)),"Backups/Polish-audit/wardrobe-closed.png");
        var b=new StringBuilder();var ps=new SerializedObject(angle);foreach(string key in new[]{"left","right"})
        {
            var pivot=(Transform)ps.FindProperty(key).objectReferenceValue;b.AppendLine(key+" pivot pos="+pivot.localPosition+" rot="+pivot.localEulerAngles);
            foreach(var r in pivot.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf=r.GetComponent<MeshFilter>();b.AppendLine("  "+r.name+" localPos="+r.transform.localPosition+" localRot="+r.transform.localEulerAngles+" localScale="+r.transform.localScale+" meshBounds="+(mf!=null?mf.sharedMesh.bounds.ToString():"none"));
            }
        }
        foreach(var root in new[]{real,dream})foreach(var t in root.Find("Second Room").GetComponentsInChildren<Transform>(true))
            if(t.parent==root.Find("Second Room")||t.name.Contains("flag")||t.name.Contains("Flag")||t.name.Contains("Exit"))b.AppendLine(root.name+"/"+t.name+" pos="+t.localPosition+" scale="+t.localScale+" prefab="+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t));
        var prefabPaths=new[]{"Assets/RunemarkStudio/DarkFantasyKit [Free]/Prefabs/Furnitures/dfk_desk_02.prefab","Assets/RunemarkStudio/DarkFantasyKit [Free]/Prefabs/Ceiling/dfk_ceiling_wood.prefab"};
        foreach(var path in prefabPaths){var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));b.AppendLine(path);foreach(var r in g.GetComponentsInChildren<MeshRenderer>())b.AppendLine("  "+r.name+" bounds="+r.bounds+" materials="+string.Join(",",r.sharedMaterials.Select(m=>m.name)));UnityEngine.Object.DestroyImmediate(g);}
        File.WriteAllText("Backups/Polish-audit/scene.txt",b.ToString());EditorApplication.Exit(0);
    }
}
