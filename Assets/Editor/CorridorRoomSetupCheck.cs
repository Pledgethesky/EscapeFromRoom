using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CorridorRoomSetupCheck
{
    private const string Art="Assets/RunemarkStudio/DarkFantasyKit [Free]/Prefabs/";
    private const string Result="Backups/Corridor-layout-check.txt";
    private static bool checking;
    static CorridorRoomSetupCheck(){EditorApplication.playModeStateChanged+=OnPlay;EditorApplication.update+=()=>{if(checking&&EditorApplication.isPlaying&&EditorApplication.isPaused)EditorApplication.isPaused=false;};}
    private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    private static void Assign(UnityEngine.Object o,string field,UnityEngine.Object value){var so=new SerializedObject(o);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    private static Transform Group(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
    private static GameObject Prefab(string path,Transform parent){var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent);PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);return go;}
    private static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>();Require(rs.Length>0,"Missing mesh: "+go.name);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    private static GameObject Box(string name,Transform parent,Vector3 center,Vector3 size,Material mat){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=center;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;return go;}
    private static void Tile(Transform parent,Vector3 center,float yaw,Material backing)
    {
        var go=Prefab(Art+"Walls/dfk_wall_01a.prefab",parent);go.name="Stone wall";go.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var offset=parent.TransformPoint(center)-BoundsOf(go).center;go.transform.position+=offset;
        bool alongX=Mathf.Abs(Mathf.Sin(yaw*Mathf.Deg2Rad))<0.5f;
        Box("Solid wall backing",parent,center,alongX?new Vector3(2.5f,3,0.12f):new Vector3(0.12f,3,2.5f),backing);
    }
    private static void LightAt(Transform parent,Vector3 point,bool dream){var t=Group("Room light",parent);t.localPosition=point;var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.range=9;l.intensity=dream?1.5f:1.8f;l.color=dream?new Color(.55f,.45f,1):new Color(1,.79f,.54f);l.shadows=LightShadows.Soft;}
    private static void Bookshelf(Transform parent)
    {
        var shelf=Prefab(Art+"Furnitures/dfk_wardrobe_01.prefab",parent);shelf.name="Colored book shelf";
        foreach(var t in shelf.GetComponentsInChildren<Transform>(true).Where(t=>t!=shelf.transform&&(t.name.ToLowerInvariant().Contains("door")||t.name.ToLowerInvariant().Contains("drawer"))).ToArray())if(t!=null)UnityEngine.Object.DestroyImmediate(t.gameObject);
        shelf.transform.localPosition=new Vector3(-10.5f,0,2.13f);shelf.transform.localRotation=Quaternion.Euler(0,180,0);shelf.transform.localScale=Vector3.one*1.15f;
        BookShelfAssetFix.Configure(parent);
    }
    private static void Room(Transform world,bool dream,Material wall,Material floor,Material wood)
    {
        var room=Group("Second Room",world);
        Box("Floor",room,new Vector3(-10.5f,-.08f,0),new Vector3(5,.16f,5),floor);
        var ceiling=Box("Ceiling",room,new Vector3(-10.5f,3.08f,0),new Vector3(5.16f,.16f,5.16f),wood);
        for(int i=0;i<2;i++)
        {
            Tile(room,new Vector3(-11.75f+i*2.5f,1.5f,-2.5f),0,wall);
            Tile(room,new Vector3(-11.75f+i*2.5f,1.5f,2.5f),180,wall);
            Tile(room,new Vector3(-13,1.5f,-1.25f+i*2.5f),90,wall);
        }
        Tile(room,new Vector3(-8,1.5f,1.25f),270,wall);
        if(dream)Tile(room,new Vector3(-8,1.5f,-1.25f),270,wall);
        else
        {
            Box("Entrance lintel",room,new Vector3(-8,2.75f,-1.25f),new Vector3(.2f,.5f,2.5f),wall);
            Box("Entrance post",room,new Vector3(-8,1.25f,-2.37f),new Vector3(.2f,2.5f,.26f),wall);
            Box("Entrance post",room,new Vector3(-8,1.25f,-.13f),new Vector3(.2f,2.5f,.26f),wall);
        }
        Bookshelf(room);LightAt(room,new Vector3(-10.5f,2.5f,0),dream);
        Box("Puzzle display table",room,new Vector3(-11.9f,.72f,-1.5f),new Vector3(1.1f,.12f,.7f),wood);
        for(int i=0;i<4;i++)Box("Table leg",room,new Vector3(-12.3f+(i%2)*.8f,.33f,-1.75f+(i/2)*.5f),new Vector3(.08f,.66f,.08f),wood);
    }
    public static void RunFromCommandLine()
    {
        Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var reality=GameObject.Find("RealityWorld").transform;
        var travel=UnityEngine.Object.FindFirstObjectByType<CrystalWorldTravel>();
        var ts=new SerializedObject(travel);var dream=((Transform)ts.FindProperty("crystalWorld").objectReferenceValue);
        Require(reality.Find("Reality Corridor")==null,"Layout already configured; refusing duplicate construction.");
        var sample=reality.Find("WALLS").GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="dfk_wall_01a");
        var wall=sample.sharedMaterial;var wood=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Furnitures/dfk_wardrobe_01.prefab").GetComponentInChildren<Renderer>().sharedMaterial;
        var floor=GameObject.Find("Ground").GetComponent<Renderer>().sharedMaterial;
        foreach(var world in new[]{reality,dream})
        {
            var walls=world.Find("WALLS");var archive=Group("Unused outer walls (preserved)",walls);archive.gameObject.SetActive(false);
            foreach(var t in walls.Cast<Transform>().Where(t=>t!=archive).ToArray())
            {
                var renderers=t.GetComponentsInChildren<Renderer>(true);if(renderers.Length==0)continue;
                var p=world.InverseTransformPoint(BoundsOf(t.gameObject).center);
                if(p.x< -5.2f||p.x>.2f||p.z< -2.7f||p.z>2.7f)t.SetParent(archive,true);
            }
        }
        var corridor=Group("Reality Corridor",reality);
        Box("Floor",corridor,new Vector3(-6.5f,-.08f,-1.25f),new Vector3(3,.16f,2.5f),floor);
        Box("Ceiling",corridor,new Vector3(-6.5f,3.08f,-1.25f),new Vector3(3.1f,.16f,2.7f),wood);
        Box("North wall",corridor,new Vector3(-6.5f,1.5f,0),new Vector3(3.1f,3,.18f),wall);
        Box("South wall",corridor,new Vector3(-6.5f,1.5f,-2.5f),new Vector3(3.1f,3,.18f),wall);
        LightAt(corridor,new Vector3(-6.5f,2.4f,-1.25f),false);
        Room(reality,false,wall,floor,wood);Room(dream,true,wall,floor,wood);
        var stop=Box("Dream room boundary",dream,new Vector3(-5.16f,1.5f,-1.25f),new Vector3(.12f,3,2.5f),wall);
        // The first seal now unlocks the corridor. A second-room escape puzzle has not been authored yet.
        var exit=travel.GetComponent<WorldExitPuzzle>();Assign(exit,"exitTrigger",null);
        var old=reality.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Reality Escape Boundary");if(old!=null){old.gameObject.SetActive(false);old.name="Old escape goal (disabled)";}
        var rooms=ts.FindProperty("orbRooms");rooms.arraySize=2;rooms.GetArrayElementAtIndex(0).boundsValue=new Bounds(new Vector3(-2.5f,1.5f,0),new Vector3(4.8f,4,4.8f));rooms.GetArrayElementAtIndex(1).boundsValue=new Bounds(new Vector3(-10.5f,1.5f,0),new Vector3(4.8f,4,4.8f));ts.ApplyModifiedPropertiesWithoutUndo();
        var rules=new SerializedObject(travel.GetComponent<WorldRules>());var pairs=rules.FindProperty("objects");
        var a=reality.Find("Second Room").GetComponentsInChildren<Transform>(true);var b=dream.Find("Second Room").GetComponentsInChildren<Transform>(true);
        foreach(var t in a.Where(t=>t.name=="Colored book shelf"||t.name.StartsWith("Shelf book "))){var match=b.First(x=>x.name==t.name);int n=pairs.arraySize++;var pair=pairs.GetArrayElementAtIndex(n);pair.FindPropertyRelative("reality").objectReferenceValue=t;pair.FindPropertyRelative("crystal").objectReferenceValue=match;}
        rules.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(reality.gameObject.scene);EditorSceneManager.SaveScene(reality.gameObject.scene);AssetDatabase.SaveAssets();
        checking=true;SessionState.SetBool("CorridorCheck",true);EditorApplication.isPlaying=true;
    }
    private static async void OnPlay(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("CorridorCheck",false))return;
        SessionState.SetBool("CorridorCheck",false);checking=true;bool ok=false;
        try
        {
            Application.runInBackground=true;await Task.Delay(1000);
            var p=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var travel=p.GetComponent<CrystalWorldTravel>();var inventory=p.GetComponent<PlayerInventory>();inventory.AcquireOrb();
            var reality=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
            Require(reality.Find("Reality Corridor")!=null&&dream.Find("Reality Corridor")==null,"Only reality may contain a corridor.");
            foreach(float x in new[]{-5.05f,-6.5f,-7.95f}){p.Teleport(new Vector3(x,0,-1.25f),Quaternion.identity,Quaternion.identity);Require(!travel.CanUseOrbHere&&!inventory.UseOrb()&&!travel.IsInside,"Orb must be disabled throughout corridor.");}
            foreach(float x in new[]{-2f,-10.5f})
            {
                var point=new Vector3(x,0,-.5f);var body=Quaternion.Euler(0,37,0);var view=Quaternion.Euler(12,0,0);p.Teleport(point,body,view);
                Require(travel.CanUseOrbHere&&inventory.UseOrb()&&travel.IsInside,"Both rooms must allow entry.");Require(Vector3.Distance(p.transform.position,point+Vector3.right*300)<.01f,"Room entry position mismatch.");
                p.Teleport(p.transform.position+Vector3.forward,Quaternion.identity,Quaternion.identity);Require(inventory.UseOrb()&&!travel.IsInside,"Return must always work inside.");
                Require(Vector3.Distance(p.transform.position,point)<.01f&&Quaternion.Angle(p.transform.rotation,body)<.1f&&Quaternion.Angle(p.ViewRotation,view)<.1f,"Returning must restore entry position and view.");
            }
            var shelf=reality.Find("Second Room/Colored book shelf");Require(shelf!=null&&!shelf.GetComponentsInChildren<Transform>().Any(t=>t.name.ToLowerInvariant().Contains("door")||t.name.ToLowerInvariant().Contains("drawer")),"Bookshelf still has doors/drawers.");
            Require(reality.Find("Second Room").GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Shelf book "))==12,"Expected twelve colored books.");
            var book=reality.Find("Second Room").GetComponentsInChildren<Transform>().First(t=>t.name=="Shelf book 1-1");var paired=dream.Find("Second Room").GetComponentsInChildren<Transform>(true).First(t=>t.name==book.name);var before=book.localPosition;book.localPosition+=Vector3.right*.1f;p.GetComponent<WorldRules>().Synchronize();Require(Vector3.Distance(book.localPosition,paired.localPosition)<.001f,"Books must stay linked.");book.localPosition=before;p.GetComponent<WorldRules>().Synchronize();
            Physics.SyncTransforms();
            Require(!Physics.Raycast(new Vector3(-5.35f,1,-1.25f),Vector3.left,2.3f),"Corridor is obstructed.");
            Require(!Physics.Raycast(new Vector3(-7.7f,1,-1.25f),Vector3.left,1f),"Second-room entrance is obstructed.");
            Require(Physics.Raycast(new Vector3(-6.5f,1,-1.25f),Vector3.forward,2f)&&Physics.Raycast(new Vector3(-6.5f,1,-1.25f),Vector3.back,2f),"Corridor must have solid walls on both sides.");
            var exit=p.GetComponent<WorldExitPuzzle>();Require(new SerializedObject(exit).FindProperty("exitTrigger").objectReferenceValue==null,"First doorway must not end the game.");
            p.Teleport(new Vector3(-10.5f,0,-1.2f),Quaternion.identity,Quaternion.identity);await Task.Delay(100);
            var cam=p.GetComponentInChildren<Camera>();cam.transform.LookAt(new Vector3(-10.5f,1.1f,2.1f));Capture(cam,"Backups/Second-room-preview.png");
            Require(inventory.UseOrb(),"Second dream room must be accessible.");Physics.SyncTransforms();Require(Physics.Raycast(new Vector3(291,1,-1.25f),Vector3.right,2f),"Dream second room must have a closed east wall.");inventory.UseOrb();
            File.AppendAllText(Result,"CORRIDOR_LAYOUT_PASSED\nReality corridor only; room-only orb use; exact return pose; 12 colored books; linked book movement; clear entrances; solid corridor walls; no premature escape.\n");ok=true;
        }
        catch(Exception e){File.AppendAllText(Result,"FAILED\n"+e);Debug.LogException(e);}
        finally{checking=false;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(ok?0:1);}
    }
    private static void Capture(Camera cam,string path){var rt=new RenderTexture(1280,720,24);var previous=cam.targetTexture;var active=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());cam.targetTexture=previous;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
}
