using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BookShelfAssetFix
{
    private const string PurpleTexture="Assets/Materials/Book0 Dark Purple.png";
    private const string PurpleMaterial="Assets/Materials/Book0 Dark Purple.mat";
    private static Material Purple()
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>(PurpleMaterial);

        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes("Assets/Books/Textures/books.png"));
        // Book a uses the upper-left cover region; leave the source atlas and page strip unchanged.
        for(int y=texture.height/2;y<texture.height;y++)for(int x=0;x<texture.width*0.43f;x++)
        {
            var c=texture.GetPixel(x,y);Color.RGBToHSV(c,out float h,out float s,out float v);

            if(s>.08f)texture.SetPixel(x,y,Color.HSVToRGB(.77f,Mathf.Max(.52f,s),v*.72f));
        }
        texture.Apply();File.WriteAllBytes(PurpleTexture,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(PurpleTexture);
        if(material==null){material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Books/3dobjects/Materials/books.mat"));AssetDatabase.CreateAsset(material,PurpleMaterial);}material.name="Book a Dark Purple";material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(PurpleTexture);EditorUtility.SetDirty(material);return material;
    }
    public static void Configure(Transform room)
    {
        var purple=Purple();
        foreach(var t in room.Cast<Transform>().Where(t=>t.name=="Book shelf board").ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
        char[] types={'a','b','c','d'};float[] levels={.588f,.933f,1.278f};float[] xs={-10.85f,-10.67f,-10.33f,-10.15f};
        for(int row=0;row<3;row++)for(int i=0;i<4;i++)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Books/Prefabs/book_0001"+types[i]+".prefab");
            string name="Shelf book "+(row+1)+"-"+(i+1);var t=room.Find(name);
            if(t==null){var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,room);PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);t=go.transform;t.name=name;}
            t.GetComponent<MeshFilter>().sharedMesh=prefab.GetComponent<MeshFilter>().sharedMesh;
            t.GetComponent<MeshRenderer>().sharedMaterials=i==0?new[]{purple}:prefab.GetComponent<MeshRenderer>().sharedMaterials;
            t.localScale=Vector3.one;t.localRotation=Quaternion.Euler(0,180,0);t.localPosition=Vector3.zero;
            var mesh=t.GetComponent<MeshFilter>().sharedMesh;
            var target=room.TransformPoint(new Vector3(xs[i],levels[row]+.003f+mesh.bounds.extents.y,2.03f));
            t.position+=target-t.TransformPoint(mesh.bounds.center);
            GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
            foreach(var box in t.GetComponents<BoxCollider>()){box.center=mesh.bounds.center;box.size=mesh.bounds.size;}
            if(t.GetComponent<MeshFilter>().sharedMesh.name!="buch_0001"+types[i] || (i>0 && t.GetComponent<Renderer>().sharedMaterial!=prefab.GetComponent<Renderer>().sharedMaterial))throw new InvalidOperationException("Book a-d mapping mismatch: "+name);
            var b=t.GetComponent<Renderer>().bounds;var local=room.InverseTransformPoint(b.center);
            if(b.size.y>.29f||b.min.y<levels[row]+.001f||b.max.y>levels[row]+.31f||local.z-b.extents.z<1.84f||local.z+b.extents.z>2.38f)throw new InvalidOperationException("Book exceeds shelf bounds: "+name);
        }
    }
    public static void Run()
    {
        Directory.CreateDirectory("Backups");File.WriteAllText("Backups/Book-asset-check.txt","RUNNING\n");
        try{
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");var travel=UnityEngine.Object.FindFirstObjectByType<CrystalWorldTravel>();
            var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
            var real=GameObject.Find("RealityWorld").transform;Configure(real.Find("Second Room"));Configure(dream.Find("Second Room"));
            foreach(var world in new[]{real,dream}){var room=world.Find("Second Room");if(room.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Shelf book "))!=12)throw new Exception("Book count mismatch");}
            EditorSceneManager.MarkSceneDirty(real.gameObject.scene);EditorSceneManager.SaveScene(real.gameObject.scene);AssetDatabase.SaveAssets();
            var camera=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>().GetComponentInChildren<Camera>();
            camera.transform.position=new Vector3(-10.5f,1.4f,-.4f);camera.transform.LookAt(new Vector3(-10.5f,1.1f,2.1f));Capture(camera,"Backups/Books-original-assets-preview.png");
            File.AppendAllText("Backups/Book-asset-check.txt","BOOK_ASSET_CHECK_PASSED\n24 original book meshes; uniform scale; original green/yellow/red materials; a dark purple; b original green; c original yellow; d original red; shelf height and depth bounds validated.\n");EditorApplication.Exit(0);
        }catch(Exception e){File.AppendAllText("Backups/Book-asset-check.txt","FAILED\n"+e);Debug.LogException(e);EditorApplication.Exit(1);}
    }
    private static void Capture(Camera cam,string path){var rt=new RenderTexture(1280,720,24);var previous=cam.targetTexture;var active=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());cam.targetTexture=previous;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
}
