using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class GlyphShadowRevisionCheck
{
    private const string Result="Backups/Glyph-shadow-check.txt";
    private static bool checking;
    static GlyphShadowRevisionCheck(){EditorApplication.playModeStateChanged+=Check;EditorApplication.update+=()=>{if(checking&&EditorApplication.isPlaying&&EditorApplication.isPaused)EditorApplication.isPaused=false;};}
    private static void Need(bool b,string why){if(!b)throw new InvalidOperationException(why);}
    private static void Ref(UnityEngine.Object o,string key,UnityEngine.Object value){var s=new SerializedObject(o);s.FindProperty(key).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void Refs(UnityEngine.Object o,string key,IEnumerable<UnityEngine.Object> values){var s=new SerializedObject(o);var p=s.FindProperty(key);var a=values.ToArray();p.arraySize=a.Length;for(int i=0;i<a.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=a[i];s.ApplyModifiedPropertiesWithoutUndo();}
    private static T[] Read<T>(UnityEngine.Object o,string field) where T:UnityEngine.Object {var p=new SerializedObject(o).FindProperty(field);return Enumerable.Range(0,p.arraySize).Select(i=>(T)p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();}
    private static Material GlyphMaterial(int index)
    {
        string path="Assets/Materials/Wall glyph "+index+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("EscapeRoom/Inscription"));AssetDatabase.CreateAsset(m,path);}
        m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hints/PuzzleSetV1/r1-03.png");
        float[] x={.035f,.262f,.545f,.78f},width={.17f,.21f,.175f,.18f};m.mainTextureScale=new Vector2(width[index],.34f);m.mainTextureOffset=new Vector2(x[index],.33f);m.SetFloat("_Monochrome",1);m.SetColor("_Color",new Color(1,.75f,.4f));EditorUtility.SetDirty(m);return m;
    }
    private static void Rebuild(CandleToggle state,int i,bool glyph,bool source)
    {
        var t=state.transform;foreach(Transform child in t.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
        var flame=new GameObject("Linked illumination state");flame.transform.SetParent(t,false);flame.SetActive(false);
        var light=new GameObject("Wall glow");light.transform.SetParent(t,false);var l=light.AddComponent<Light>();l.range=.75f;l.intensity=.3f;l.enabled=false;
        var model=GameObject.CreatePrimitive(glyph?PrimitiveType.Quad:PrimitiveType.Sphere);model.name=glyph?(i<2?"Moon wall inscription ":"Sun wall inscription ")+i:"Receiving orb";model.transform.SetParent(t,false);UnityEngine.Object.DestroyImmediate(model.GetComponent<Collider>());
        if(glyph)
        {
            model.transform.rotation=Quaternion.Euler(0,source?-90:90,0);model.transform.localScale=new Vector3(.36f,.36f,1);
            var p=model.transform.position;p.x=t.parent.TransformPoint(new Vector3(source?-12.895f:-8.105f,0,0)).x;model.transform.position=p;
            model.GetComponent<Renderer>().sharedMaterial=GlyphMaterial(i/2);
        }
        else
        {
            model.transform.localScale=Vector3.one*.22f;model.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Room2 wall crystals.mat");
        }
        Ref(state,"flame",flame);Ref(state,"candleLight",l);Refs(state,"glowRenderers",new[]{model.GetComponent<Renderer>()});
        var s=new SerializedObject(state);s.FindProperty("interactable").boolValue=source;s.FindProperty("neutralWhenUnlit").boolValue=true;s.FindProperty("unlitGlowColor").colorValue=glyph?new Color(.38f,.30f,.22f):new Color(.055f,.06f,.07f);s.ApplyModifiedPropertiesWithoutUndo();
        var box=state.GetComponent<BoxCollider>();box.center=Vector3.zero;box.size=new Vector3(.34f,.34f,.34f);
    }
    public static void Run()
    {
        Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var puzzle=player.GetComponent<SecondRoomPuzzle>();var travel=player.GetComponent<CrystalWorldTravel>();var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
        var angle=dream.GetComponentsInChildren<WardrobeAngleClue>(true).Single();var reader=(GameObject)new SerializedObject(angle).FindProperty("fullClueReader").objectReferenceValue;
        // Keep the reader collider for close inspection, never replace the physical halves with a flat image.
        foreach(var renderer in reader.GetComponentsInChildren<Renderer>(true))UnityEngine.Object.DestroyImmediate(renderer);
        var settings=new SerializedObject(angle);var left=(Transform)settings.FindProperty("left").objectReferenceValue;var right=(Transform)settings.FindProperty("right").objectReferenceValue;var lrot=left.localRotation;var rrot=right.localRotation;
        left.localRotation=Quaternion.Euler(0,35,0);right.localRotation=Quaternion.Euler(0,-35,0);
        var halves=Read<Renderer>(angle,"fragments");
        float plane=.4f;
        foreach(var r in left.GetComponentsInChildren<MeshRenderer>(true).Concat(right.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>!halves.Contains(r)))
        {
            var b=r.bounds;for(int n=0;n<8;n++){var corner=b.center+Vector3.Scale(b.extents,new Vector3((n&1)==0?-1:1,(n&2)==0?-1:1,(n&4)==0?-1:1));plane=Mathf.Max(plane,angle.transform.InverseTransformPoint(corner).z+.08f);}
        }
        File.AppendAllText(Result,"Physical glyph plane="+plane+"\n");
        for(int i=0;i<2;i++)
        {
            var half=halves[i].transform;half.position=angle.transform.TransformPoint(new Vector3(i==0?.26f:-.26f,1.3f,plane));half.rotation=angle.transform.rotation*Quaternion.Euler(0,180,0);halves[i].enabled=true;
        }
        var readerPosition=reader.transform.localPosition;readerPosition.z=plane+.003f;reader.transform.localPosition=readerPosition;
        left.localRotation=lrot;right.localRotation=rrot;
        var receiving=Read<CandleToggle>(puzzle,"receivingCrystals");var dreamReceiving=Read<CandleToggle>(puzzle,"receivingCandles");var sources=Read<CandleToggle>(puzzle,"dreamCandles");
        for(int i=0;i<4;i++){Rebuild(receiving[i],i,false,false);Rebuild(dreamReceiving[i],i,true,false);Rebuild(sources[i],i,true,true);}
        var realFlags=Read<Transform>(puzzle,"shutters");var dreamFlags=Read<Transform>(puzzle,"dreamShutters");var blockers=new List<Collider>();
        for(int i=0;i<2;i++)
        {
            foreach(var r in realFlags[i].GetComponentsInChildren<Renderer>(true))r.enabled=false;
            foreach(var c in realFlags[i].GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var interaction in realFlags[i].GetComponentsInChildren<RoomPuzzleInteraction>(true))interaction.enabled=false;
            var cloth=dreamFlags[i].GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Flag_02");blockers.Add(cloth.GetComponent<BoxCollider>());
        }
        Refs(puzzle,"beamBlockers",blockers);var ps=new SerializedObject(puzzle);ps.FindProperty("requireShadowSeal").boolValue=true;ps.ApplyModifiedPropertiesWithoutUndo();
        var room=dream.Find("Second Room");var journal=room.Find("Light apparatus journal");var record=UnityEngine.Object.Instantiate(journal.gameObject,room);record.name="Shadow seal instructions";record.transform.localPosition+=Vector3.right*.5f;
        var viewer=record.GetComponent<BookHintViewer>();Refs(viewer,"pages",new Texture2D[0]);Ref(viewer,"firstHint",null);Ref(viewer,"secondHint",null);var vs=new SerializedObject(viewer);vs.FindProperty("textHint").stringValue="빛과 그림자의 봉인\n\n달의 두 빛은 초록과 보라.\n해의 두 빛은 빨강과 노랑.\n수정구 속 벽의 문양에 이 색을 입혀 네 구체를 깨워라.\n\n방에 빛이 돌아오면 초록 달과 노란 해만 남겨라.\n보라 달과 빨간 해의 길은 천으로 가려야 한다.\n\n깃발 앞에서 E를 누를 때마다 자리가 바뀐다.\n길 비우기 → 위로 → 아래로 → 원래 자리.\n\n이곳의 천은 바깥에서 보이지 않아도 빛을 가린다.";vs.ApplyModifiedPropertiesWithoutUndo();
        // Both pairs use the same four symbols so color is combined with identity, not position alone.
        for(int i=0;i<4;i++)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.name="Shadow seal glyph "+i;g.transform.SetParent(room.Find("Bookcase assembly"),false);g.transform.localPosition=new Vector3(-10.95f+i*.30f,2.40f,3.62f);g.transform.localRotation=Quaternion.Euler(0,180,0);g.transform.localScale=new Vector3(.25f,.25f,1);g.GetComponent<Renderer>().sharedMaterial=GlyphMaterial(i/2);UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            var hint=g.AddComponent<BookHintViewer>();var hs=new SerializedObject(hint);hs.FindProperty("textHint").stringValue="초록 달과 노란 해에는 빛을.\n보라 달과 빨간 해에는 그림자를.\n보이지 않는 천도 빛의 길을 막는다.";hs.ApplyModifiedPropertiesWithoutUndo();var c=g.AddComponent<BoxCollider>();c.size=new Vector3(1,1,.025f);
        }
        EditorSceneManager.MarkSceneDirty(real.gameObject.scene);Need(EditorSceneManager.SaveScene(real.gameObject.scene),"Save failed");AssetDatabase.SaveAssets();StartPlay();
    }
    public static void RunInstalled(){Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");StartPlay();}
    private static void StartPlay(){var w=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));w.Show();w.Focus();SessionState.SetBool("GlyphShadowCheck",true);checking=true;EditorApplication.isPlaying=true;}
    private static void Aim(FirstPersonController p,Vector3 feet,Vector3 target){var d=target-(feet+Vector3.up*1.6f);p.Teleport(feet,Quaternion.LookRotation(new Vector3(d.x,0,d.z)),Quaternion.Euler(-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,0,0));}
    private static void Shot(FirstPersonController p,string path){var cam=p.GetComponentInChildren<Camera>();var rt=new RenderTexture(1280,720,24);var prev=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=prev;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
    private static async void Check(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("GlyphShadowCheck",false))return;SessionState.SetBool("GlyphShadowCheck",false);checking=true;bool ok=false;
        try
        {
            Application.runInBackground=true;await Task.Delay(1000);var p=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var inv=p.GetComponent<PlayerInventory>();var puzzle=p.GetComponent<SecondRoomPuzzle>();var travel=p.GetComponent<CrystalWorldTravel>();inv.AcquireWand();inv.AcquireOrb();
            var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
            var wardrobe=real.GetComponentsInChildren<CandleWardrobePuzzle>(true).First();var cs=Read<CandleToggle>(wardrobe,"candles");var first=new[]{CandleFlameColor.Green,CandleFlameColor.Red,CandleFlameColor.Yellow,CandleFlameColor.Purple};for(int i=0;i<4;i++)cs[i].SetLinkedState(true,first[i]);await Task.Delay(1000);Need(inv.UseOrb(),"First room entry");
            var angle=dream.GetComponentsInChildren<WardrobeAngleClue>(true).Single();var halves=Read<Renderer>(angle,"fragments");var reader=(GameObject)new SerializedObject(angle).FindProperty("fullClueReader").objectReferenceValue;Need(reader.GetComponent<Renderer>()==null,"No flat-image swap allowed");
            angle.SetOpening(true,17.3f);angle.SetOpening(false,47.2f);await Task.Delay(60);Need(halves.All(x=>x.enabled)&&!reader.activeSelf,"Unaligned halves stay visible");
            angle.SetOpening(true,35);angle.SetOpening(false,35);await Task.Delay(80);Need(angle.IsAligned&&halves.All(x=>x.enabled),"Aligned geometry must stay visible");Need(Physics.Raycast(reader.transform.position+angle.transform.forward*.5f,-angle.transform.forward,out var clueHit,.7f)&&clueHit.collider.GetComponent<BookHintViewer>()!=null,"Aligned inscription must remain physically readable");var local=halves.Select(x=>x.transform.localPosition).ToArray();var rotations=halves.Select(x=>x.transform.localRotation).ToArray();Aim(p,angle.transform.position+angle.transform.forward*1.8f,angle.transform.TransformPoint(new Vector3(0,1.3f,.4f)));Shot(p,"Backups/Glyph-shadow-wardrobe-aligned.png");
            angle.SetOpening(true,34.5f);await Task.Delay(60);for(int i=0;i<2;i++)Need(halves[i].transform.localPosition==local[i]&&halves[i].transform.localRotation==rotations[i],"Glyph must not snap locally at the reveal threshold");Shot(p,"Backups/Glyph-shadow-wardrobe-near.png");inv.UseOrb();
            p.Teleport(new Vector3(-8.9f,0,-1.25f),Quaternion.identity,Quaternion.identity);puzzle.OpenBooks();Need(!puzzle.IsBookPanelOpen,"Dark book gate");Need(!puzzle.CanMoveShutter,"No physical flags outside");inv.UseOrb();var sources=Read<CandleToggle>(puzzle,"dreamCandles");var receivers=Read<CandleToggle>(puzzle,"receivingCrystals");var glyphs=Read<CandleToggle>(puzzle,"receivingCandles");var wanted=new[]{CandleFlameColor.Green,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Yellow};
            for(int i=0;i<4;i++){Need(sources[i].GetComponentsInChildren<ParticleSystem>(true).Length==0,"No candle flames in room two dream");sources[i].LightWithColor(wanted[i]);}await Task.Delay(150);Need(receivers.All(x=>!x.IsLit),"Cloth initially blocks paths");
            puzzle.MoveShutter(0);puzzle.MoveShutter(1);await Task.Delay(150);Need(puzzle.LightingSolved&&receivers.All(x=>x.IsLit),"Existing color/symbol lighting puzzle");puzzle.OpenBooks();Need(!puzzle.IsBookPanelOpen&&!puzzle.ShadowSolved,"Additional seal cannot be bypassed by the old light puzzle");
            await Task.Delay(1300);Need(!puzzle.ShadowSolved,"Leaving all beams open must not solve the shadow seal");
            // Group 0 lower cloth blocks the purple Moon; group 1 upper cloth blocks the red Sun.
            puzzle.MoveShutter(0);puzzle.MoveShutter(0);puzzle.MoveShutter(1);await Task.Delay(180);
            var mask=new[]{true,false,false,true};for(int i=0;i<4;i++)Need(receivers[i].IsLit==mask[i]&&glyphs[i].IsLit==mask[i],"Shadow mask mismatch "+i);
            Aim(p,new Vector3(289.8f,0,0),new Vector3(291.85f,1.2f,0));p.GetComponentInChildren<Camera>().fieldOfView=65;Shot(p,"Backups/Glyph-shadow-dream-wall.png");inv.UseOrb();await Task.Delay(180);
            var flag=Read<Transform>(puzzle,"dreamShutters")[0];var flagPose=flag.localPosition;puzzle.MoveShutter(0);Need(flag.localPosition==flagPose,"Reality interaction must not move an invisible flag");
            Need(Read<Transform>(puzzle,"shutters").All(t=>t.GetComponentsInChildren<Renderer>(true).All(r=>!r.enabled)),"Reality has no visible flag");for(int i=0;i<4;i++)Need(receivers[i].IsLit==mask[i],"Invisible cloth must block while dream is inactive");Aim(p,new Vector3(-10.2f,0,0),new Vector3(-8.15f,1.2f,0));Shot(p,"Backups/Glyph-shadow-reality-wall.png");await Task.Delay(1400);Need(puzzle.ShadowSolved&&puzzle.CanSelectBook,"Stable shadow arrangement unlocks book seal");
            puzzle.OpenBooks();Need(puzzle.IsBookPanelOpen,"Book UI accessible after seal");for(int i=0;i<4;i++){puzzle.SelectBook(i);puzzle.UseBookSlot(i);}await Task.Delay(1400);Need(puzzle.ExitSolved,"Existing book exit remains");var exit=(GameObject)new SerializedObject(puzzle).FindProperty("exitTrigger").objectReferenceValue;p.Teleport(new Vector3(exit.transform.position.x,0,exit.transform.position.z),Quaternion.identity,Quaternion.identity);await Task.Delay(250);Need(puzzle.HasEscaped,"Final exit");
            File.AppendAllText(Result,"GLYPH_SHADOW_PASSED\nPhysical wardrobe halves without image swap or transform correction; wall glyph color links; sphere-only receivers; independent color lighting stage; invisible cloth occlusion while dream inactive; selective green Moon/yellow Sun light mask; shadow seal; books and final exit.\n");ok=true;
        }
        catch(Exception e){File.AppendAllText(Result,"FAILED\n"+e);Debug.LogException(e);}
        finally{checking=false;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(ok?0:1);}
    }
}
