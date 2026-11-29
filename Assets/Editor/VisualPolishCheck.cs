using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class VisualPolishCheck
{
    private const string Result="Backups/Visual-polish-check.txt";
    private const string Art="Assets/RunemarkStudio/DarkFantasyKit [Free]/Prefabs/";
    private static bool checking;
    static VisualPolishCheck(){EditorApplication.playModeStateChanged+=Check;EditorApplication.update+=()=>{if(checking&&EditorApplication.isPlaying&&EditorApplication.isPaused)EditorApplication.isPaused=false;};}
    private static void Need(bool b,string why){if(!b)throw new InvalidOperationException(why);}
    private static void Ref(UnityEngine.Object o,string key,UnityEngine.Object value){var s=new SerializedObject(o);s.FindProperty(key).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void Refs(UnityEngine.Object o,string key,IEnumerable<UnityEngine.Object> values){var s=new SerializedObject(o);var p=s.FindProperty(key);var a=values.ToArray();p.arraySize=a.Length;for(int i=0;i<a.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=a[i];s.ApplyModifiedPropertiesWithoutUndo();}
    private static T[] Read<T>(UnityEngine.Object o,string key) where T:UnityEngine.Object {var p=new SerializedObject(o).FindProperty(key);return Enumerable.Range(0,p.arraySize).Select(i=>(T)p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();}
    private static Bounds MeshBounds(Transform t){var rs=t.GetComponentsInChildren<MeshRenderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    private static Transform Prefab(string path,Transform parent,string name){var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent);g.name=name;return g.transform;}
    private static Material Material(string name,string shader){string path="Assets/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}return m;}
    private static Material Glyph(int i,bool door)
    {
        var m=Material((door?"Door inset glyph ":"Receiver wall glyph ")+i,"EscapeRoom/Inscription");m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hints/PuzzleSetV1/r1-03.png");float[] x={.035f,.262f,.545f,.78f},w={.17f,.21f,.175f,.18f};m.mainTextureScale=new Vector2(w[i],.34f);m.mainTextureOffset=new Vector2(x[i],.33f);m.SetFloat("_Monochrome",1);m.SetColor("_Color",door?new Color(.70f,.57f,.36f):new Color(.5f,.4f,.26f));EditorUtility.SetDirty(m);return m;
    }
    private static void Wardrobe(Transform real,Transform dream,FirstPersonController player)
    {
        var clue=dream.GetComponentsInChildren<WardrobeAngleClue>(true).Single();var cs=new SerializedObject(clue);var left=(Transform)cs.FindProperty("left").objectReferenceValue;var right=(Transform)cs.FindProperty("right").objectReferenceValue;
        var old=Read<Renderer>(clue,"fragments");foreach(var r in old)UnityEngine.Object.DestroyImmediate(r.gameObject);var reader=(GameObject)cs.FindProperty("fullClueReader").objectReferenceValue;if(reader!=null)UnityEngine.Object.DestroyImmediate(reader);Ref(clue,"fullClueReader",null);
        var glyphs=new List<Renderer>();
        foreach(var pivot in new[]{left,right})pivot.localRotation=Quaternion.identity;
        for(int i=0;i<4;i++)
        {
            var pivot=i<2?left:right;var mesh=pivot.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="LeftDoor"||r.name=="RightDoor");var b=mesh.GetComponent<MeshFilter>().sharedMesh.bounds;
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name="Door inset "+new[]{"Sun","Moon","Star","Eye"}[i];quad.transform.SetParent(mesh.transform,false);UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            float x=b.center.x+(i%2==0?.25f:-.25f)*b.size.x;
            float y=mesh.transform.InverseTransformPoint(clue.transform.TransformPoint(new Vector3(0,1.3f,0))).y;
            quad.transform.localPosition=new Vector3(x,y,b.max.z+.0025f);quad.transform.localRotation=Quaternion.Euler(0,180,0);
            var scale=mesh.transform.lossyScale;quad.transform.localScale=new Vector3(.19f/Mathf.Abs(scale.x),.25f/Mathf.Abs(scale.y),1);
            quad.GetComponent<Renderer>().sharedMaterial=Glyph(new[]{1,0,2,3}[i],true);glyphs.Add(quad.GetComponent<Renderer>());
        }
        Refs(clue,"fragments",glyphs);
        var gate=real.GetComponentsInChildren<CandleWardrobePuzzle>(true).First();var g=new SerializedObject(gate);
        foreach(string key in new[]{"leftPivot","rightPivot"})
        {
            var pivot=(Transform)g.FindProperty(key).objectReferenceValue;var h=pivot.GetComponent<RoomPuzzleInteraction>();if(h==null)h=pivot.gameObject.AddComponent<RoomPuzzleInteraction>();Ref(h,"wardrobe",clue);
        }
    }
    private static void RestoreCandle(CandleToggle state,GameObject flameTemplate)
    {
        var root=state.transform;foreach(Transform child in root.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);root.localRotation=Quaternion.identity;
        var model=Prefab(Art+"Lightsources/dfk_candle_01.prefab",root,"Wax candle");foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;foreach(var l in model.GetComponentsInChildren<Light>(true))l.enabled=false;foreach(var ps in model.GetComponentsInChildren<ParticleSystem>(true))ps.gameObject.SetActive(false);
        var b=MeshBounds(model);model.localScale*=.28f/b.size.y;b=MeshBounds(model);model.position+=root.position-b.center;
        var flame=UnityEngine.Object.Instantiate(flameTemplate,root);flame.name="Candle flame";flame.transform.localPosition=Vector3.up*.15f;flame.transform.localRotation=Quaternion.identity;flame.transform.localScale=Vector3.one;foreach(var light in flame.GetComponentsInChildren<Light>(true))light.enabled=false;flame.SetActive(false);
        var lamp=new GameObject("Flame glow");lamp.transform.SetParent(root,false);var lightSource=lamp.AddComponent<Light>();lightSource.range=.85f;lightSource.intensity=.28f;lightSource.enabled=false;
        Ref(state,"flame",flame);Ref(state,"candleLight",lightSource);Refs(state,"glowRenderers",new Renderer[0]);var so=new SerializedObject(state);so.FindProperty("interactable").boolValue=true;so.ApplyModifiedPropertiesWithoutUndo();root.localRotation=Quaternion.Euler(0,0,-90);
    }
    private static void Ceiling(Transform room,string name="Ceiling")
    {
        var old=room.Find(name);if(old==null)return;var bounds=old.GetComponent<Renderer>().bounds;UnityEngine.Object.DestroyImmediate(old.GetComponent<Renderer>());UnityEngine.Object.DestroyImmediate(old.GetComponent<MeshFilter>());
        var group=new GameObject("Timber ceiling");group.transform.SetParent(room,false);
        int nx=Mathf.CeilToInt(bounds.size.x/2.6f),nz=Mathf.CeilToInt(bounds.size.z/2.6f);float sx=bounds.size.x/nx,sz=bounds.size.z/nz;
        for(int ix=0;ix<nx;ix++)for(int iz=0;iz<nz;iz++)
        {
            var tile=Prefab(Art+"Ceiling/dfk_ceiling_wood.prefab",group.transform,"Timber panel "+ix+"-"+iz);tile.position=new Vector3(bounds.min.x+(ix+.5f)*sx,bounds.min.y-.002f,bounds.min.z+(iz+.5f)*sz);tile.localScale=new Vector3(sx/2.5f,1,sz/2.5f);
        }
    }
    private static Transform Desk(Transform room)
    {
        foreach(var t in room.Cast<Transform>().Where(t=>t.name=="Puzzle display table"||t.name=="Table leg").ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
        var desk=Prefab(Art+"Furnitures/dfk_desk_02.prefab",room,"Study desk");desk.localPosition=new Vector3(-12.4f,0,-.6f);desk.localRotation=Quaternion.Euler(0,90,0);return desk;
    }
    private static void CheckLogic()
    {
        int valid=0,total=0;string report="";
        for(int a=0;a<4;a++)for(int b=0;b<4;b++)for(int c=0;c<4;c++)for(int d=0;d<4;d++)
        {
            var order=new[]{a,b,c,d};if(order.Distinct().Count()!=4)continue;total++;var records=BookOrderLogic.Evaluate(order);Need(records.Length==4,"Four books must all contain claims");bool r0=records[0].All(x=>x),r1=records[1].All(x=>x),r2=records[2].All(x=>x);
            Need(!r2||(!r0&&!r1),"Following C must contradict BOTH A and B");bool okay=BookOrderLogic.IsValidOrder(order);if(okay){valid++;Need(order.SequenceEqual(new[]{0,1,2,3}),"Unexpected valid order");}
            report+=string.Join(",",order)+" A="+string.Join(",",records[0])+" B="+string.Join(",",records[1])+" C="+string.Join(",",records[2])+" D="+string.Join(",",records[3])+" valid="+okay+"\n";
        }
        Need(total==24&&valid==1,"Book logic must have exactly one solution among 24");File.WriteAllText("Backups/Visual-polish-book-logic.txt",report+"ONE_SOLUTION_OF_24\n");
    }
    public static void Run()
    {
        Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");CheckLogic();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var p=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var puzzle=p.GetComponent<SecondRoomPuzzle>();var travel=p.GetComponent<CrystalWorldTravel>();var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;dream.gameObject.SetActive(true);
        Wardrobe(real,dream,p);var rr=real.Find("Second Room");var dr=dream.Find("Second Room");Ceiling(rr);Ceiling(dr);foreach(var ceiling in real.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Ceiling"&&t.GetComponent<Renderer>()!=null).ToArray())Ceiling(ceiling.parent);
        var realDesk=Desk(rr);var dreamDesk=Desk(dr);var extra=dr.Find("Shadow seal instructions");if(extra!=null)UnityEngine.Object.DestroyImmediate(extra.gameObject);
        foreach(var node in dr.Find("Bookcase assembly").Cast<Transform>().Where(t=>t.name.StartsWith("Shadow seal glyph ")).ToArray())UnityEngine.Object.DestroyImmediate(node.gameObject);
        var journal=dr.Find("Light apparatus journal");journal.localPosition=new Vector3(-12.35f,.9f,-.6f);var jb=MeshBounds(journal);var db=MeshBounds(dreamDesk);journal.position+=Vector3.up*(db.max.y+.012f-jb.min.y);
        var viewer=journal.GetComponent<BookHintViewer>();Refs(viewer,"pages",new[]{AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hints/PuzzleSetV1/r1-01.png"),AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hints/PuzzleSetV1/r1-02.png")});var vs=new SerializedObject(viewer);vs.FindProperty("textHint").stringValue="빛과 그림자의 봉인\n\n해는 노랑, 달은 보라. 별은 빨강, 눈은 초록.\n수정구 속 촛불로 바깥의 수정을 깨워라.\n\n방에 빛이 돌아오면 해와 눈의 빛만 남겨라.\n달과 별의 길은 천으로 가려라.\n\n깃발 앞에서 E를 누르면 바닥을 따라 자리를 옮긴다.\n길 비우기 → 첫 번째 빛 가리기 → 두 번째 빛 가리기.\n\n이곳의 천은 바깥에서 보이지 않아도 빛을 가린다.";vs.ApplyModifiedPropertiesWithoutUndo();
        var source=Read<CandleToggle>(puzzle,"crystals");var candles=Read<CandleToggle>(puzzle,"dreamCandles");var spheres=Read<CandleToggle>(puzzle,"receivingCrystals");var glyphs=Read<CandleToggle>(puzzle,"receivingCandles");
        var template=real.GetComponentsInChildren<CandleToggle>(true).First(c=>real.InverseTransformPoint(c.transform.position).x> -5.2f);var flame=(GameObject)new SerializedObject(template).FindProperty("flame").objectReferenceValue;
        var orbMaterial=Material("Obsidian light receiver","Standard");orbMaterial.color=new Color(.035f,.04f,.045f);orbMaterial.SetFloat("_Metallic",.25f);orbMaterial.SetFloat("_Glossiness",.3f);orbMaterial.EnableKeyword("_EMISSION");orbMaterial.SetColor("_EmissionColor",Color.black);EditorUtility.SetDirty(orbMaterial);
        float[] zs={-3.2f,-2.55f,.7f,1.35f};var ends=new List<Transform>();
        for(int i=0;i<4;i++)
        {
            RestoreCandle(candles[i],flame);source[i].transform.localPosition=new Vector3(-12.8f,1.18f,zs[i]);candles[i].transform.localPosition=source[i].transform.localPosition;
            spheres[i].transform.localPosition=new Vector3(-8.2f,1.18f,zs[i]);glyphs[i].transform.localPosition=spheres[i].transform.localPosition;
            foreach(var r in spheres[i].GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=orbMaterial;
            var s=new SerializedObject(spheres[i]);s.FindProperty("glowStrength").floatValue=.35f;s.ApplyModifiedPropertiesWithoutUndo();
            s=new SerializedObject(source[i]);s.FindProperty("glowStrength").floatValue=.55f;s.ApplyModifiedPropertiesWithoutUndo();
            var symbol=glyphs[i].GetComponentsInChildren<MeshRenderer>(true).Single();symbol.gameObject.name=new[]{"Sun","Moon","Star","Eye"}[i]+" wall inscription";symbol.sharedMaterial=Glyph(new[]{1,0,2,3}[i],false);symbol.transform.localScale=new Vector3(.32f,.32f,1);ends.Add(symbol.transform);
        }
        Refs(puzzle,"dreamReceiverPorts",ends);var flags=Read<Transform>(puzzle,"shutters");var dreamFlags=Read<Transform>(puzzle,"dreamShutters");var ps=new SerializedObject(puzzle);
        foreach(string key in new[]{"firstBeamOffsets","secondBeamOffsets"})ps.FindProperty(key).arraySize=2;
        for(int i=0;i<2;i++)
        {
            var f=dreamFlags[i];var cloth=f.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Flag_02");float offset=dr.InverseTransformPoint(cloth.bounds.center).z-f.localPosition.z;float mid=(zs[i*2]+zs[i*2+1])*.5f;
            f.localPosition=new Vector3(-10.65f,f.localPosition.y,mid-offset);var bounds=MeshBounds(f);f.localPosition+=Vector3.up*(.005f-bounds.min.y);flags[i].localPosition=f.localPosition;
            ps.FindProperty("firstBeamOffsets").GetArrayElementAtIndex(i).vector3Value=new Vector3(0,0,zs[i*2]-mid);ps.FindProperty("secondBeamOffsets").GetArrayElementAtIndex(i).vector3Value=new Vector3(0,0,zs[i*2+1]-mid);
        }
        var answer=ps.FindProperty("requiredColors");answer.arraySize=4;for(int i=0;i<4;i++)answer.GetArrayElementAtIndex(i).enumValueIndex=(int)SymbolColorRules.InDoorOrder[i];
        ps.ApplyModifiedPropertiesWithoutUndo();var beamMaterial=Material("Ritual light rays","EscapeRoom/SoftLightBeam");
        foreach(var line in Read<LineRenderer>(puzzle,"realBeams").Concat(Read<LineRenderer>(puzzle,"dreamBeams"))){line.sharedMaterial=beamMaterial;line.startWidth=.018f;line.endWidth=.045f;line.textureMode=LineTextureMode.Stretch;line.numCapVertices=4;}
        var black=Material("Unlit passage darkness","Unlit/Color");black.color=new Color(.0015f,.002f,.003f);EditorUtility.SetDirty(black);
        var seal=(GameObject)ps.FindProperty("sealedWall").objectReferenceValue;seal.GetComponent<Renderer>().sharedMaterial=black;
        var passage=rr.Find("Final exit passage");Ceiling(passage,"Exit roof");
        foreach(var r in passage.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name!="Exit end"))
        {
            var original=r.sharedMaterial;var faded=Material("Passage faded "+original.name,"EscapeRoom/PassageFalloff");faded.mainTexture=original.mainTexture;faded.mainTextureScale=original.mainTextureScale;faded.color=original.HasProperty("_Color")?original.color:Color.white;faded.SetFloat("_FadeStart",3.65f);faded.SetFloat("_FadeEnd",6.0f);EditorUtility.SetDirty(faded);r.sharedMaterial=faded;
        }
        passage.Find("Exit end").GetComponent<Renderer>().sharedMaterial=black;foreach(var light in passage.GetComponentsInChildren<Light>(true)){light.intensity=.35f;light.color=new Color(1,.74f,.43f);light.enabled=false;}Refs(puzzle,"exitLights",passage.GetComponentsInChildren<Light>(true));
        dream.gameObject.SetActive(false);EditorSceneManager.MarkSceneDirty(real.gameObject.scene);Need(EditorSceneManager.SaveScene(real.gameObject.scene),"Save failed");AssetDatabase.SaveAssets();StartPlay();
    }
    public static void RunInstalled(){Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");CheckLogic();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");StartPlay();}
    private static void StartPlay(){var window=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));window.Show();window.Focus();SessionState.SetBool("VisualPolishCheck",true);checking=true;EditorApplication.isPlaying=true;}
    private static void Aim(FirstPersonController p,Vector3 feet,Vector3 target){var d=target-(feet+Vector3.up*1.6f);p.Teleport(feet,Quaternion.LookRotation(new Vector3(d.x,0,d.z)),Quaternion.Euler(-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,0,0));}
    private static void Shot(FirstPersonController p,string name){var c=p.GetComponentInChildren<Camera>();PolishSceneAudit.Shot(c,c.transform.position,c.transform.position+c.transform.forward,"Backups/Polished-"+name+".png");}
    private static async Task Capture(string name){await Task.Delay(300);var image=ScreenCapture.CaptureScreenshotAsTexture();Need(image!=null,"Game screenshot failed");File.WriteAllBytes("Backups/Polished-"+name+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
    private static async void Check(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("VisualPolishCheck",false))return;SessionState.SetBool("VisualPolishCheck",false);checking=true;bool ok=false;
        try
        {
            Application.runInBackground=true;await Task.Delay(1200);var p=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var inv=p.GetComponent<PlayerInventory>();var puzzle=p.GetComponent<SecondRoomPuzzle>();var travel=p.GetComponent<CrystalWorldTravel>();var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;inv.AcquireWand();inv.AcquireOrb();
            var gate=real.GetComponentsInChildren<CandleWardrobePuzzle>(true).First();var cs=Read<CandleToggle>(gate,"candles");var first=new[]{CandleFlameColor.Green,CandleFlameColor.Red,CandleFlameColor.Yellow,CandleFlameColor.Purple};for(int i=0;i<4;i++)cs[i].SetLinkedState(true,first[i]);await Task.Delay(1000);Need(gate.IsSolved&&gate.IsOpen&&!gate.IsMoving,"Original wardrobe gate and automatic unlock");
            Need(inv.UseOrb(),"First room entry");var clue=dream.GetComponentsInChildren<WardrobeAngleClue>(true).Single();var fragments=Read<Renderer>(clue,"fragments");Need(fragments.Length==4,"Four separate surface-mounted symbols");Need(new SerializedObject(clue).FindProperty("fullClueReader").objectReferenceValue==null,"No floating full inscription");var local=fragments.Select(r=>r.transform.localPosition).ToArray();
            clue.ToggleDoors();await Task.Delay(1000);Need(!gate.IsOpen&&!gate.IsMoving&&clue.IsAligned,"One E interaction closes both doors");
            for(int i=0;i<4;i++){var t=fragments[i].transform;Need(t.parent.name=="LeftDoor"||t.parent.name=="RightDoor","Symbol must use the actual door mesh coordinate frame");var mesh=t.parent.GetComponent<MeshFilter>().sharedMesh;Need(Mathf.Abs(t.localPosition.z-mesh.bounds.max.z)<.006f,"No floating glyph offset");}
            Aim(p,clue.transform.position+clue.transform.forward*1.8f,clue.transform.TransformPoint(new Vector3(0,1.3f,.2f)));Shot(p,"wardrobe-closed");clue.ToggleDoors();await Task.Delay(1000);Need(gate.IsOpen&&!gate.IsMoving,"One interaction opens both doors");for(int i=0;i<4;i++)Need(fragments[i].transform.localPosition==local[i],"Symbols must stay fixed to door surfaces during rotation");Shot(p,"wardrobe-open");inv.UseOrb();
            p.Teleport(new Vector3(-8.9f,0,-1.25f),Quaternion.identity,Quaternion.identity);puzzle.OpenBooks();Need(!puzzle.IsBookPanelOpen,"Books unreadable before light");inv.UseOrb();var sources=Read<CandleToggle>(puzzle,"dreamCandles");var receivers=Read<CandleToggle>(puzzle,"receivingCrystals");var receivingGlyphs=Read<CandleToggle>(puzzle,"receivingCandles");var flags=Read<Transform>(puzzle,"dreamShutters");var heights=flags.Select(t=>t.localPosition.y).ToArray();
            Need(dream.Find("Second Room/Shadow seal instructions")==null,"No redundant physical book");var journal=dream.Find("Second Room/Light apparatus journal").GetComponent<BookHintViewer>();Need(journal.PageCount==3,"Reused two first-room hints plus the existing appendix");var pages=Read<Texture2D>(journal,"pages");Need(pages[0].name=="r1-01"&&pages[1].name=="r1-02","Second room must reuse the actual first-room hint assets");
            var realHint=real.GetComponentsInChildren<BookHintViewer>(true).First(b=>b.name=="book_0001c");var dreamHint=dream.GetComponentsInChildren<BookHintViewer>(true).First(b=>b.name=="Crystal Wardrobe Hint Book");Need(Read<Texture2D>(realHint,"pages").Contains(pages[0])&&Read<Texture2D>(dreamHint,"pages").Contains(pages[1]),"Both rooms must reference the same hint textures");
            var expectedNames=new[]{"Sun","Moon","Star","Eye"};for(int i=0;i<4;i++){Need(fragments[i].name=="Door inset "+expectedNames[i],"Wardrobe symbol order");Need(receivingGlyphs[i].GetComponentsInChildren<MeshRenderer>(true).Single().name.Contains(expectedNames[i]),"Wall symbol order");}
            journal.Open();journal.NextPage();journal.NextPage();Need(journal.IsTextPage&&journal.CurrentImage==null,"Appended instructions are reachable");await Capture("hint-appendix");journal.PreviousPage();Need(!journal.IsTextPage&&journal.CurrentImage!=null,"Back from appendix returns to illustration");journal.Close();
            var hidden=dream.GetComponentsInChildren<BookHintViewer>(true).Single(v=>v.name=="Hidden broken-seal record");
            Vector3 ruleFeet=hidden.transform.position-hidden.transform.forward*.8f;ruleFeet.y=0;Aim(p,ruleFeet,hidden.transform.position);Physics.SyncTransforms();
            var ray=p.GetComponentInChildren<Camera>();Need(Physics.Raycast(ray.transform.position,ray.transform.forward,out var ruleHit,2f)&&ruleHit.collider.GetComponent<BookHintViewer>()==hidden,"External rule image must be reachable from the dream alcove");
            p.ReadBook(hidden);Need(hidden.IsOpen&&Time.timeScale==0&&travel.IsInside,"Rule picture must open without leaving the crystal world");await Capture("four-record-rule");hidden.Close();
            Need(BookOrderLogic.Records.Length==4&&BookOrderLogic.Records.All(x=>!x.Contains("기록 중")&&!x.Contains("거짓")),"No book may claim to be the authority on the puzzle rules");
            var wanted=new[]{CandleFlameColor.Yellow,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Green};
            var oldColors=new[]{CandleFlameColor.Green,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Yellow};for(int i=0;i<4;i++)sources[i].SetLinkedState(true,oldColors[i]);await Task.Delay(120);Need(!puzzle.LightingSolved&&puzzle.LitReceivers==0,"Previous ambiguous color assignment must no longer solve either pair");for(int i=0;i<4;i++)sources[i].SetLit(false);
            for(int i=0;i<4;i++){Need(sources[i].GetComponentsInChildren<ParticleSystem>(true).Length>0&&sources[i].GetComponentsInChildren<MeshRenderer>(true).Any(r=>r.name.Contains("candle")),"Sending side must remain real candles");Need(receivingGlyphs[i].GetComponentsInChildren<ParticleSystem>(true).Length==0,"Receiving side is wall glyphs");sources[i].LightWithColor(wanted[i]);}await Task.Delay(180);Need(puzzle.LightingSolved&&receivers.All(x=>x.IsLit),"Both original color groups restore lighting with clear paths");Need(!puzzle.ShadowSolved,"Lighting cannot bypass the shadow puzzle");
            Aim(p,new Vector3(291.2f,0,-1.25f),new Vector3(289.5f,1.1f,-.2f));Shot(p,"dream-room");await Capture("room-hud");Aim(p,new Vector3(289.5f,0,-.2f),new Vector3(287.4f,1.0f,-.6f));Shot(p,"dream-desk");
            puzzle.MoveShutter(0);await Task.Delay(100);Need(!receivers[0].IsLit&&receivers[1].IsLit,"First flag position blocks only first beam");puzzle.MoveShutter(0);puzzle.MoveShutter(1);await Task.Delay(180);var mask=new[]{true,false,false,true};for(int i=0;i<4;i++)Need(receivers[i].IsLit==mask[i]&&receivingGlyphs[i].IsLit==mask[i],"Selective shadow/color mask "+i);
            for(int i=0;i<2;i++){Need(Mathf.Abs(flags[i].localPosition.y-heights[i])<.0001f,"Flags must never move vertically");Need(Mathf.Abs(MeshBounds(flags[i]).min.y)<.025f,"Flag feet must touch the floor");}
            Aim(p,new Vector3(289.0f,0,-1.15f),new Vector3(289.35f,1.0f,-2.8f));Shot(p,"flag-position");inv.UseOrb();await Task.Delay(1300);Need(puzzle.ShadowSolved&&puzzle.CanSelectBook,"Invisible cloth keeps blocking after leaving crystal world and unlocks books");
            Aim(p,new Vector3(-8.9f,0,-1.25f),new Vector3(-10.8f,1.15f,0));Shot(p,"reality-room");Aim(p,new Vector3(-10.5f,0,-.2f),new Vector3(-8.15f,1.18f,-.6f));Shot(p,"receivers");Aim(p,new Vector3(-10.5f,0,0),new Vector3(-10.5f,2.9f,1));Shot(p,"ceiling");
            puzzle.OpenBooks();Need(puzzle.IsBookPanelOpen,"Book UI opens after both stages");puzzle.SelectBook(3);await Capture("red-record-ui");puzzle.CloseBooks();
            var wrong=new[]{1,0,2,3};for(int i=0;i<4;i++){puzzle.SelectBook(wrong[i]);puzzle.UseBookSlot(i);}await Task.Delay(1000);Need(!puzzle.ExitSolved,"Wrong arrangement must reset");for(int i=0;i<4;i++){puzzle.SelectBook(i);puzzle.UseBookSlot(i);}await Task.Delay(1400);Need(puzzle.ExitSolved,"Only unique verified book arrangement opens the passage");
            Aim(p,new Vector3(-10.5f,0,2.4f),new Vector3(-10.5f,1.2f,5.8f));Shot(p,"dark-exit");Physics.SyncTransforms();Need(!Physics.Raycast(new Vector3(-10.5f,1.1f,3.5f),Vector3.forward,1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Opened passage must be physically clear");
            var exit=(GameObject)new SerializedObject(puzzle).FindProperty("exitTrigger").objectReferenceValue;p.Teleport(new Vector3(exit.transform.position.x,0,exit.transform.position.z),Quaternion.identity,Quaternion.identity);await Task.Delay(250);Need(puzzle.HasEscaped,"Final physical escape");
            File.AppendAllText(Result,"VISUAL_POLISH_PASSED\nUnique book logic (24 permutations); wardrobe unlock and one-click open/close; four flush door symbols; native desk and ceiling assets; candle sources and wall glyph receivers; appended hint page; floor-only flag movement; inactive-world occlusion; wrong-book reset; unique solution, dark passage and final escape.\n");ok=true;
        }
        catch(Exception e){File.AppendAllText(Result,"FAILED\n"+e);Debug.LogException(e);}
        finally{checking=false;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(ok?0:1);}
    }
}
