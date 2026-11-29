using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CompleteRoomCheck
{
    private const string Result="Backups/Complete-room-check.txt";
    private static bool checking;
    static CompleteRoomCheck(){EditorApplication.playModeStateChanged+=OnPlay;EditorApplication.update+=()=>{if(checking&&EditorApplication.isPlaying&&EditorApplication.isPaused)EditorApplication.isPaused=false;};}
    private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    private static void Ref(UnityEngine.Object o,string key,UnityEngine.Object value){var s=new SerializedObject(o);s.FindProperty(key).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void Refs(UnityEngine.Object o,string key,IEnumerable<UnityEngine.Object> list){var s=new SerializedObject(o);var p=s.FindProperty(key);var a=list.ToArray();p.arraySize=a.Length;for(int i=0;i<a.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=a[i];s.ApplyModifiedPropertiesWithoutUndo();}
    private static Bounds BoundsOf(Transform t){var rs=t.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    private static GameObject Box(string name,Transform parent,Vector3 position,Vector3 size,Material material){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;return g;}
    private static void ScaleRoomZ(Transform room,Transform t,float factor)
    {
        var axis=t.InverseTransformDirection(room.forward);var scale=t.localScale;
        if(Mathf.Abs(axis.x)>Mathf.Abs(axis.z))scale.x*=factor;else scale.z*=factor;
        t.localScale=scale;var pos=t.localPosition;pos.z*=factor;t.localPosition=pos;
    }
    private static void CorrectRoom(Transform room,bool dream)
    {
        var ceiling=room.Find("Ceiling");Require(Mathf.Abs(ceiling.localScale.x-7.66f)<.1f,"Expected the previous X expansion before correcting its axis.");ceiling.localPosition=new Vector3(-10.5f,ceiling.localPosition.y,0);ceiling.localScale=new Vector3(5.16f,ceiling.localScale.y,7.66f);
        var floor=room.Find("West floor extension");if(floor!=null)UnityEngine.Object.DestroyImmediate(floor.gameObject);
        var wallMaterial=room.Find("North west wall").GetComponent<Renderer>().sharedMaterial;
        foreach(var t in room.Cast<Transform>().ToArray())
        {
            if((t.name=="Stone wall"||t.name=="Solid wall backing")&&t.gameObject.activeSelf)
            {
                var center=room.InverseTransformPoint(BoundsOf(t).center);
                if(center.x< -13.2f&&center.z< -2.3f){UnityEngine.Object.DestroyImmediate(t.gameObject);continue;}
                if(center.x< -14.5f){t.localPosition+=Vector3.right*2.5f;ScaleRoomZ(room,t,1.5f);}
                else if(center.x> -8.2f)ScaleRoomZ(room,t,1.5f);
                else if(center.z< -2.3f)t.localPosition+=Vector3.back*1.25f;
            }
        }
        var northwest=room.Find("North west wall");var p=northwest.localPosition;p.x+=1.25f;northwest.localPosition=p;var size=northwest.localScale;size.x-=2.5f;northwest.localScale=size;
        foreach(var t in room.Cast<Transform>().ToArray())if(t.name.StartsWith("North ")||t.name=="Bookcase sealed back wall"||t.name=="Bookcase assembly"||t.name=="Final exit passage"||t.name=="Bookcase side alcove")t.localPosition+=Vector3.forward*1.25f;
        if(!dream)Box("Entrance south extension",room,new Vector3(-8,1.5f,-3.125f),new Vector3(.16f,3,1.25f),wallMaterial);
        foreach(var t in room.Cast<Transform>().ToArray())if(t.name=="Puzzle display table"||t.name=="Table leg")t.localPosition+=Vector3.back*1.7f;
        var manual=room.Find("Light apparatus journal");if(manual!=null){var pos=manual.localPosition;pos.z=-3.2f;manual.localPosition=pos;}
    }
    private static void Pair(WorldRules rules,string field,UnityEngine.Object a,UnityEngine.Object b)
    {
        var s=new SerializedObject(rules);var arr=s.FindProperty(field);if(Enumerable.Range(0,arr.arraySize).Any(i=>arr.GetArrayElementAtIndex(i).FindPropertyRelative("reality").objectReferenceValue==a))return;
        int n=arr.arraySize++;var p=arr.GetArrayElementAtIndex(n);p.FindPropertyRelative("reality").objectReferenceValue=a;p.FindPropertyRelative("crystal").objectReferenceValue=b;s.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Mount(CandleToggle candle,Vector3 position,float zRotation,Material material=null,bool receiver=false)
    {
        var t=candle.transform;t.localPosition=position;t.localRotation=Quaternion.Euler(0,0,zRotation);
        var s=new SerializedObject(candle);if(receiver)s.FindProperty("interactable").boolValue=false;if(material!=null)s.FindProperty("neutralWhenUnlit").boolValue=true;s.ApplyModifiedPropertiesWithoutUndo();
        foreach(var node in t.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(node.gameObject,0);
        if(material!=null)foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=material;
    }
    public static void Run()
    {
        Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var puzzle=player.GetComponent<SecondRoomPuzzle>();var rules=player.GetComponent<WorldRules>();var travel=player.GetComponent<CrystalWorldTravel>();var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;var rr=real.Find("Second Room");var dr=dream.Find("Second Room");CorrectRoom(rr,false);CorrectRoom(dr,true);
        var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Room2 wall crystals.mat");if(material==null){material=new Material(Shader.Find("Standard")){color=new Color(.055f,.06f,.07f)};material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.black);material.SetFloat("_Glossiness",.65f);AssetDatabase.CreateAsset(material,"Assets/Materials/Room2 wall crystals.mat");}
        var settings=new SerializedObject(puzzle);var srcReal=settings.FindProperty("crystals");var srcDream=settings.FindProperty("dreamCandles");var oldReal=settings.FindProperty("receiverPorts");var oldDream=settings.FindProperty("dreamReceiverPorts");var receivers=new List<CandleToggle>();var dreamReceivers=new List<CandleToggle>();
        for(int i=0;i<4;i++)
        {
            float z=i<2?-2.05f:1.75f,y=i%2==0?1.35f:.9f;var a=(CandleToggle)srcReal.GetArrayElementAtIndex(i).objectReferenceValue;var b=(CandleToggle)srcDream.GetArrayElementAtIndex(i).objectReferenceValue;
            Mount(a,new Vector3(-12.8f,y,z),-90,material);Mount(b,new Vector3(-12.8f,y,z),-90);
            var r=UnityEngine.Object.Instantiate(a.gameObject,rr).GetComponent<CandleToggle>();r.name="Reality receiving crystal "+i;var d=UnityEngine.Object.Instantiate(b.gameObject,dr).GetComponent<CandleToggle>();d.name="Dream receiving candle "+i;
            Mount(r,new Vector3(-8.2f,y,z),90,material,true);Mount(d,new Vector3(-8.2f,y,z),90,null,true);receivers.Add(r);dreamReceivers.Add(d);
            Pair(rules,"colors",r,d);Pair(rules,"objects",a.transform,b.transform);Pair(rules,"objects",r.transform,d.transform);
            var oldR=(Transform)oldReal.GetArrayElementAtIndex(i).objectReferenceValue;var oldD=(Transform)oldDream.GetArrayElementAtIndex(i).objectReferenceValue;if(oldR!=null)UnityEngine.Object.DestroyImmediate(oldR.gameObject);if(oldD!=null)UnityEngine.Object.DestroyImmediate(oldD.gameObject);
        }
        Refs(puzzle,"receivingCrystals",receivers);Refs(puzzle,"receivingCandles",dreamReceivers);Refs(puzzle,"receiverPorts",receivers.Select(c=>c.transform));Refs(puzzle,"dreamReceiverPorts",dreamReceivers.Select(c=>c.transform));
        settings.Update();for(int i=0;i<2;i++){foreach(string field in new[]{"shutters","dreamShutters"}){var t=(Transform)settings.FindProperty(field).GetArrayElementAtIndex(i).objectReferenceValue;var p=t.localPosition;p.x=-10.8f;p.z=i==0?-2.06f:1.74f;t.localPosition=p;}}
        settings.FindProperty("roomArea").boundsValue=new Bounds(new Vector3(-10.5f,1.5f,1.15f),new Vector3(5.5f,5,10.3f));var colors=settings.FindProperty("requiredColors");colors.arraySize=4;var answer=new[]{CandleFlameColor.Green,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Yellow};for(int i=0;i<4;i++)colors.GetArrayElementAtIndex(i).enumValueIndex=(int)answer[i];settings.ApplyModifiedPropertiesWithoutUndo();
        var ts=new SerializedObject(travel);ts.FindProperty("orbRooms").GetArrayElementAtIndex(1).boundsValue=new Bounds(new Vector3(-10.5f,1.5f,0),new Vector3(4.8f,4,7.3f));ts.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(real.gameObject.scene);Require(EditorSceneManager.SaveScene(real.gameObject.scene),"Scene save failed");AssetDatabase.SaveAssets();
        var window=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));window.Show();window.Focus();SessionState.SetBool("CompleteRoomCheck",true);checking=true;EditorApplication.isPlaying=true;
    }
    public static void RunInstalled(){Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");var window=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));window.Show();window.Focus();SessionState.SetBool("CompleteRoomCheck",true);checking=true;EditorApplication.isPlaying=true;}
    private static void Aim(FirstPersonController p,Vector3 feet,Vector3 target){var delta=target-(feet+Vector3.up*1.6f);p.Teleport(feet,Quaternion.LookRotation(new Vector3(delta.x,0,delta.z)),Quaternion.Euler(-Mathf.Atan2(delta.y,new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg,0,0));}
    private static void Shot(FirstPersonController p,string path){var cam=p.GetComponentInChildren<Camera>();var rt=new RenderTexture(1280,720,24);var old=cam.targetTexture;var active=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());cam.targetTexture=old;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);}
    private static async void OnPlay(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("CompleteRoomCheck",false))return;SessionState.SetBool("CompleteRoomCheck",false);checking=true;bool ok=false;
        try
        {
            Application.runInBackground=true;await Task.Delay(1200);var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var puzzle=player.GetComponent<SecondRoomPuzzle>();var inventory=player.GetComponent<PlayerInventory>();var travel=player.GetComponent<CrystalWorldTravel>();var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;inventory.AcquireWand();inventory.AcquireOrb();
            foreach(var root in new[]{real,dream}){var c=root.Find("Second Room/Ceiling");Require(Mathf.Abs(c.localScale.x-5.16f)<.01f&&Mathf.Abs(c.localScale.z-7.66f)<.01f,"Room must be wider left/right when looking in from the entrance.");}
            var wardrobe=real.GetComponentsInChildren<CandleWardrobePuzzle>(true).First();var candles=new SerializedObject(wardrobe).FindProperty("candles");var firstAnswer=new[]{CandleFlameColor.Green,CandleFlameColor.Red,CandleFlameColor.Yellow,CandleFlameColor.Purple};for(int i=0;i<4;i++)((CandleToggle)candles.GetArrayElementAtIndex(i).objectReferenceValue).SetLinkedState(true,firstAnswer[i]);await Task.Delay(1000);
            Require(inventory.UseOrb(),"First-room entry failed");var angle=dream.GetComponentsInChildren<WardrobeAngleClue>(true).Single();angle.SetOpening(true,17.3f);var body=angle.transform;Aim(player,body.position+body.forward*1.8f,body.TransformPoint(new Vector3(0,1.3f,.4f)));var left=(Transform)new SerializedObject(angle).FindProperty("left").objectReferenceValue;Vector3 grab=left.GetComponentsInChildren<MeshRenderer>().First(r=>!r.name.Contains("glyph")).bounds.center;
            Require(angle.BeginGrab(true,player.GetComponentInChildren<Camera>(),grab),"Door must accept a grab");float before=angle.GetOpening(true);angle.Drag(new Vector2(29,13));float after=angle.GetOpening(true);Require(Mathf.Abs(after-before)>.1f&&new[]{0f,35f,100f}.All(x=>Mathf.Abs(after-x)>.1f),"Mouse dragging must produce a continuous non-preset angle");angle.EndGrab();Require(Mathf.Abs(angle.GetOpening(true)-after)<.01f,"Releasing must leave the door in place");angle.SetOpening(true,35);angle.SetOpening(false,35);await Task.Delay(100);Require(angle.IsAligned,"The continuous angle search must still reveal the clue");Shot(player,"Backups/Complete-room-door-drag.png");inventory.UseOrb();
            player.Teleport(new Vector3(-8.9f,0,-1.25f),Quaternion.identity,Quaternion.identity);puzzle.OpenBooks();Require(!puzzle.IsBookPanelOpen,"Book darkness gate must remain");Require(inventory.UseOrb(),"Second-room entry failed");var ps=new SerializedObject(puzzle);var source=ps.FindProperty("dreamCandles");var receive=ps.FindProperty("receivingCrystals");var receiveDream=ps.FindProperty("receivingCandles");var colors=new[]{CandleFlameColor.Green,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Yellow};
            for(int i=0;i<4;i++){var c=(CandleToggle)source.GetArrayElementAtIndex(i).objectReferenceValue;Require(Vector3.Dot(c.transform.up,Vector3.right)>.99f,"Sending candles must lie horizontally away from the wall");c.LightWithColor(colors[i]);}await Task.Delay(100);Require(puzzle.LitReceivers==0,"Flags must block initial light");for(int i=0;i<4;i++)Require(!((CandleToggle)receive.GetArrayElementAtIndex(i).objectReferenceValue).IsLit,"Blocked receivers must stay dark");
            puzzle.MoveShutter(0);await Task.Delay(100);Require(puzzle.LitReceivers==1,"First flag must restore its light group");for(int i=0;i<2;i++){var a=(CandleToggle)receive.GetArrayElementAtIndex(i).objectReferenceValue;var b=(CandleToggle)receiveDream.GetArrayElementAtIndex(i).objectReferenceValue;Require(a.IsLit&&a.FlameColor==colors[i]&&b.IsLit&&b.FlameColor==colors[i],"A hit must color the receiving crystal and corresponding dream candle");}
            puzzle.MoveShutter(0);await Task.Delay(100);Require(!((CandleToggle)receive.GetArrayElementAtIndex(0).objectReferenceValue).IsLit,"Blocking again must remove the receiving light");puzzle.MoveShutter(0);puzzle.MoveShutter(1);await Task.Delay(100);Require(puzzle.LightingSolved,"Both light groups must work");inventory.UseOrb();Aim(player,new Vector3(-8.7f,0,-1.25f),new Vector3(-11.3f,1.3f,.1f));await Task.Delay(100);Shot(player,"Backups/Complete-room-wall-layout.png");
            Physics.SyncTransforms();var obstructions=Physics.BoxCastAll(new Vector3(-7.75f,1,-1.25f),new Vector3(.28f,.85f,.28f),Vector3.left,Quaternion.identity,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider.GetComponentInParent<FirstPersonController>()==null).ToArray();Require(obstructions.Length==0,"Entrance obstructed by "+string.Join(",",obstructions.Select(h=>h.collider.name)));
            var camera=player.GetComponentInChildren<Camera>();float fov=camera.fieldOfView;camera.fieldOfView=65;Aim(player,new Vector3(-10.2f,0,0),new Vector3(-8.15f,1.1f,0));await Task.Delay(100);Shot(player,"Backups/Complete-room-receiving-crystals.png");inventory.UseOrb();await Task.Delay(100);Shot(player,"Backups/Complete-room-receiving-candles.png");inventory.UseOrb();camera.fieldOfView=fov;
            var face=real.Find("Second Room/Bookcase assembly/Bookshelf interaction");Require(Physics.Raycast(face.position-Vector3.forward*.8f,Vector3.forward,out var faceHit,1f)&&faceHit.collider.GetComponent<RoomPuzzleInteraction>()!=null,"Relocated bookshelf must remain reachable by its visible front");faceHit.collider.GetComponent<RoomPuzzleInteraction>().Interact();Require(puzzle.IsBookPanelOpen&&Time.timeScale==0,"Book UI must remain operational");for(int i=0;i<4;i++){puzzle.SelectBook(i);puzzle.UseBookSlot(i);}await Task.Delay(1400);Require(puzzle.ExitSolved,"Final book puzzle must still solve");var trigger=(GameObject)ps.FindProperty("exitTrigger").objectReferenceValue;player.Teleport(new Vector3(trigger.transform.position.x,0,trigger.transform.position.z),Quaternion.identity,Quaternion.identity);await Task.Delay(250);Require(puzzle.HasEscaped,"Relocated final exit trigger must work");
            File.AppendAllText(Result,"COMPLETE_ROOM_PASSED\nCorrect entrance-relative width axis; horizontal wall mounts; dark receiving crystal models; received colors and linked dream candles; reversible occlusion; free entrance; continuous mouse-driven wardrobe rotation and release; clue reveal; book UI and relocated physical exit.\n");ok=true;
        }
        catch(Exception e){File.AppendAllText(Result,"FAILED\n"+e);Debug.LogException(e);}
        finally{checking=false;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(ok?0:1);}
    }
}
