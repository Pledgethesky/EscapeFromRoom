using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class RoomRevisionCheck
{
    private const string Result="Backups/Room-revision-check.txt";
    private static bool checking;
    static RoomRevisionCheck(){EditorApplication.playModeStateChanged+=OnPlay;EditorApplication.update+=()=>{if(checking&&EditorApplication.isPlaying&&EditorApplication.isPaused)EditorApplication.isPaused=false;};}
    private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    private static void Assign(UnityEngine.Object obj,string field,UnityEngine.Object value){var s=new SerializedObject(obj);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void References(UnityEngine.Object obj,string field,IEnumerable<UnityEngine.Object> values){var s=new SerializedObject(obj);var a=s.FindProperty(field);var list=values.ToArray();a.arraySize=list.Length;for(int i=0;i<list.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=list[i];s.ApplyModifiedPropertiesWithoutUndo();}
    private static Bounds Bounds(GameObject g){var rs=g.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    private static void Interaction(GameObject g,SecondRoomPuzzle puzzle,RoomPuzzleAction action,int index=0){var c=g.GetComponent<RoomPuzzleInteraction>();if(c==null)c=g.AddComponent<RoomPuzzleInteraction>();Assign(c,"puzzle",puzzle);Assign(c,"wardrobe",null);var s=new SerializedObject(c);s.FindProperty("action").enumValueIndex=(int)action;s.FindProperty("index").intValue=index;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void Widen(Transform room)
    {
        Require(room.Find("Ceiling").localScale.x<6,"Room was already widened; refusing repeated expansion.");
        foreach(string name in new[]{"Floor","Ceiling"}){var t=room.Find(name);if(t==null)continue;t.localPosition+=Vector3.left*1.25f;var size=t.localScale;size.x+=2.5f;t.localScale=size;}
        if(room.Find("Floor")==null){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="West floor extension";g.transform.SetParent(room,false);g.transform.localPosition=new Vector3(-15.25f,-.08f,0);g.transform.localScale=new Vector3(.5f,.16f,5);g.GetComponent<Renderer>().sharedMaterial=GameObject.Find("Ground").GetComponent<Renderer>().sharedMaterial;}
        var south=new List<Transform>();
        foreach(var t in room.Cast<Transform>().ToArray())
        {
            if((t.name=="Stone wall"||t.name=="Solid wall backing")&&t.gameObject.activeSelf)
            {
                Vector3 center=room.InverseTransformPoint(Bounds(t.gameObject).center);
                if(Mathf.Abs(center.x+13)<.2f)t.localPosition+=Vector3.left*2.5f;
                else if(Mathf.Abs(center.z+2.5f)<.2f&&Mathf.Abs(center.x+11.75f)<.2f)south.Add(t);
            }
            if(t.name.StartsWith("Reality lighting crystal ")||t.name.StartsWith("Dream lighting candle "))t.localPosition+=Vector3.left*2.5f;
        }
        foreach(var t in south){var extra=UnityEngine.Object.Instantiate(t.gameObject,room);extra.name=t.name;extra.transform.localPosition=t.localPosition+Vector3.left*2.5f;}
        Require(south.Count==2,"Expected one south wall tile and its backing.");
        var northwest=room.Find("North west wall");northwest.localPosition+=Vector3.left*1.25f;var width=northwest.localScale;width.x+=2.5f;northwest.localScale=width;
    }
    public static void Run()
    {
        Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var puzzle=player.GetComponent<SecondRoomPuzzle>();var rules=player.GetComponent<WorldRules>();var travel=player.GetComponent<CrystalWorldTravel>();
        var all=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();var template=all.Single(t=>t.name=="flag");
        var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;var rr=real.Find("Second Room");var dr=dream.Find("Second Room");
        Widen(rr);Widen(dr);
        var originals=new SerializedObject(puzzle);var oldReal=new Transform[2];var oldDream=new Transform[2];for(int i=0;i<2;i++){oldReal[i]=(Transform)originals.FindProperty("shutters").GetArrayElementAtIndex(i).objectReferenceValue;oldDream[i]=(Transform)originals.FindProperty("dreamShutters").GetArrayElementAtIndex(i).objectReferenceValue;}
        var replacements=new Dictionary<Transform,Transform>();var flags=new List<Transform>();var dreamFlags=new List<Transform>();var blockers=new List<Collider>();var rotation=template.rotation;var scale=template.lossyScale;float floorY=template.position.y;
        for(int realm=0;realm<2;realm++)for(int i=0;i<2;i++)
        {
            var room=realm==0?rr:dr;var flag=realm==0&&i==0?template:UnityEngine.Object.Instantiate(template.gameObject).transform;
            if(PrefabUtility.IsPartOfPrefabInstance(flag.gameObject)&&PrefabUtility.GetOutermostPrefabInstanceRoot(flag.gameObject)==flag.gameObject)PrefabUtility.UnpackPrefabInstance(flag.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            flag.name=i==0?"flag":"flag (1)";flag.SetParent(room,false);flag.localPosition=new Vector3(i==0?-13.8f:-13.3f,floorY,i==0?-1.46f:1.14f);flag.localRotation=rotation;flag.localScale=scale;Interaction(flag.gameObject,puzzle,RoomPuzzleAction.Shutter,i);
            foreach(var node in flag.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(node.gameObject,0);
            var cloth=flag.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Flag_02");var box=cloth.GetComponent<BoxCollider>();if(box==null)box=cloth.gameObject.AddComponent<BoxCollider>();var b=cloth.GetComponent<MeshFilter>().sharedMesh.bounds;box.center=b.center;box.size=Vector3.Max(b.size,Vector3.one*.025f);
            if(realm==0){flags.Add(flag);blockers.Add(box);replacements[oldReal[i]]=flag;}else{dreamFlags.Add(flag);replacements[oldDream[i]]=flag;}
        }
        var rs=new SerializedObject(rules);var pairs=rs.FindProperty("objects");for(int i=0;i<pairs.arraySize;i++)foreach(string field in new[]{"reality","crystal"}){var item=pairs.GetArrayElementAtIndex(i).FindPropertyRelative(field);if(item.objectReferenceValue is Transform previous&&replacements.TryGetValue(previous,out var replacement))item.objectReferenceValue=replacement;}rs.ApplyModifiedPropertiesWithoutUndo();
        References(puzzle,"shutters",flags);References(puzzle,"dreamShutters",dreamFlags);References(puzzle,"beamBlockers",blockers);foreach(var t in oldReal.Concat(oldDream))UnityEngine.Object.DestroyImmediate(t.gameObject);
        foreach(var room in new[]{rr,dr})
        {
            foreach(var t in room.Cast<Transform>().ToArray())
            {
                if(t.name.StartsWith("Source bracket ")||t.name.StartsWith("Two-light receiver ")||t.name=="Moon receiver emblem"||t.name=="Sun receiver emblem")UnityEngine.Object.DestroyImmediate(t.gameObject);
                else if(t.name.StartsWith("Receiver port ")){foreach(var c in t.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(c);UnityEngine.Object.DestroyImmediate(t.GetComponent<MeshRenderer>());UnityEngine.Object.DestroyImmediate(t.GetComponent<MeshFilter>());t.name=t.name.Replace("Receiver port","Light destination");t.localScale=Vector3.one;}
            }
            var assembly=room.Find("Bookcase assembly");
            foreach(var node in assembly.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(node.gameObject,0);
            foreach(var slot in assembly.Cast<Transform>().Where(t=>t.name.StartsWith("Book placement slot ")).ToArray())
            {
                foreach(var c in slot.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(c);var interaction=slot.GetComponent<RoomPuzzleInteraction>();if(interaction!=null)UnityEngine.Object.DestroyImmediate(interaction);foreach(Transform child in slot.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
            var face=new GameObject("Bookshelf interaction");face.transform.SetParent(assembly.transform,false);face.transform.localPosition=new Vector3(-10.5f,1.1f,1.82f);var collider=face.AddComponent<BoxCollider>();collider.size=new Vector3(1.27f,2.2f,.16f);Interaction(face,puzzle,RoomPuzzleAction.Bookcase);
        }
        var ps=new SerializedObject(puzzle);ps.FindProperty("roomArea").boundsValue=new UnityEngine.Bounds(new Vector3(-11.75f,1.5f,.9f),new Vector3(7.9f,5,7.2f));ps.ApplyModifiedPropertiesWithoutUndo();var ts=new SerializedObject(travel);ts.FindProperty("orbRooms").GetArrayElementAtIndex(1).boundsValue=new UnityEngine.Bounds(new Vector3(-11.75f,1.5f,0),new Vector3(7.3f,4,4.8f));ts.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(real.gameObject.scene);Require(EditorSceneManager.SaveScene(real.gameObject.scene),"Save failed");AssetDatabase.SaveAssets();
        var window=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));window.Show();window.Focus();SessionState.SetBool("RoomRevisionCheck",true);checking=true;EditorApplication.isPlaying=true;
    }
    private static async Task Capture(string path){await Task.Delay(400);var t=ScreenCapture.CaptureScreenshotAsTexture();Require(t!=null,"UI capture failed");File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);}
    private static async void OnPlay(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("RoomRevisionCheck",false))return;SessionState.SetBool("RoomRevisionCheck",false);checking=true;bool ok=false;
        try
        {
            Application.runInBackground=true;await Task.Delay(1000);var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var puzzle=player.GetComponent<SecondRoomPuzzle>();var inventory=player.GetComponent<PlayerInventory>();var travel=player.GetComponent<CrystalWorldTravel>();inventory.AcquireWand();inventory.AcquireOrb();
            var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
            foreach(var world in new[]{real,dream})
            {
                var room=world.Find("Second Room");Require(Mathf.Abs(room.Find("Ceiling").localScale.x-7.66f)<.01f&&Mathf.Abs(room.Find("Ceiling").localScale.z-5.16f)<.01f,"Only room width may grow.");
                Require(room.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Flag_02")==2,"Both blockers must use the user's flag mesh.");
                Require(room.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Flag_02").All(r=>!r.gameObject.isStatic),"Moving flag meshes must remain dynamic.");
                Require(!room.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Source bracket ")||t.name.StartsWith("Two-light receiver ")||t.name.EndsWith("receiver emblem")||t.name.StartsWith("Receiver port ")||t.name=="Slot plate"),"Generated puzzle boxes, pictures, spheres and slot plates must be removed.");
            }
            Physics.SyncTransforms();Require(!Physics.BoxCast(new Vector3(-7.75f,1,-1.25f),new Vector3(.28f,.85f,.28f),Vector3.left,out _,Quaternion.identity,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Corridor entrance must have character-sized clearance.");Require(Physics.Raycast(new Vector3(-15.2f,1,0),Vector3.down,2f),"Expanded strip must have a floor.");
            var settings=new SerializedObject(puzzle);var books=settings.FindProperty("books");var first=((Transform)books.GetArrayElementAtIndex(0).objectReferenceValue).GetComponent<BookHintViewer>();float speed=Time.timeScale;puzzle.OpenBooks();first.Open();Require(!puzzle.IsBookPanelOpen&&!first.IsOpen&&Time.timeScale==speed,"Before lighting, books must only show the darkness notice.");
            player.Teleport(new Vector3(-8.9f,0,-1.25f),Quaternion.identity,Quaternion.identity);inventory.UseOrb();var source=settings.FindProperty("dreamCandles");var colors=new[]{CandleFlameColor.Green,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Yellow};for(int i=0;i<4;i++)((CandleToggle)source.GetArrayElementAtIndex(i).objectReferenceValue).LightWithColor(colors[i]);await Task.Delay(100);Require(puzzle.LitReceivers==0,"Flags must initially block both light paths.");puzzle.MoveShutter(0);await Task.Delay(100);Require(puzzle.LitReceivers==1,"First flag must clear one path.");puzzle.MoveShutter(1);await Task.Delay(100);Require(puzzle.LightingSolved,"Both flags and colors must restore the light.");
            Physics.SyncTransforms();Require(Physics.Raycast(new Vector3(289.5f,1.2f,1.0f),Vector3.forward,out var hit,1f)&&hit.collider.GetComponent<RoomPuzzleInteraction>()!=null,"The entire visible bookshelf must provide interaction.");hit.collider.GetComponent<RoomPuzzleInteraction>().Interact();Require(puzzle.IsBookPanelOpen&&Time.timeScale==0&&!player.CanUseItems,"Bookshelf interaction must open a modal placement UI inside either world.");await Capture("Backups/Room-book-placement-ui.png");puzzle.CloseBooks();Require(Time.timeScale==speed&&puzzle.BlocksBookInput,"Closing must restore time and guard the closing frame.");await Task.Delay(100);
            puzzle.OpenBooks();for(int i=0;i<4;i++){puzzle.SelectBook(i);puzzle.UseBookSlot(i==0?1:i==1?0:i);}Require(!puzzle.IsBookPanelOpen&&Time.timeScale==speed,"Completing a layout must close the UI so its animation can run.");await Task.Delay(1000);Require(!puzzle.ExitSolved,"Wrong arrangement must still reset.");
            puzzle.OpenBooks();for(int i=0;i<4;i++){puzzle.SelectBook(i);puzzle.UseBookSlot(i);}await Task.Delay(1400);Require(puzzle.ExitSolved,"Book selection and placement must solve the puzzle.");inventory.UseOrb();player.Teleport(new Vector3(-10.5f,0,4.2f),Quaternion.identity,Quaternion.identity);await Task.Delay(250);Require(puzzle.HasEscaped,"Physical final exit must still work.");
            File.AppendAllText(Result,"ROOM_REVISION_PASSED\n7.5x5 rooms; original flag meshes in both worlds; entrance and expanded-floor collision; generated apparatus removal; dark-book guard; bookshelf-wide interaction; visible modal UI; pause cleanup; book placement in either world; wrong reset; final physical exit.\n");ok=true;
        }
        catch(Exception e){File.AppendAllText(Result,"FAILED\n"+e);Debug.LogException(e);}
        finally{checking=false;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(ok?0:1);}
    }
}
