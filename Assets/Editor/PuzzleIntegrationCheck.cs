using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PuzzleIntegrationCheck
{
    private const string Art="Assets/RunemarkStudio/DarkFantasyKit [Free]/Prefabs/";
    private const string Result="Backups/Puzzle-integration-check.txt";
    private static bool checking;
    static PuzzleIntegrationCheck(){EditorApplication.playModeStateChanged+=OnPlay;EditorApplication.update+=()=>{if(checking&&EditorApplication.isPlaying&&EditorApplication.isPaused)EditorApplication.isPaused=false;};}
    private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    private static void Assign(UnityEngine.Object o,string name,UnityEngine.Object value){var s=new SerializedObject(o);s.FindProperty(name).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void Number(UnityEngine.Object o,string name,int value){var s=new SerializedObject(o);s.FindProperty(name).intValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void References(UnityEngine.Object o,string name,IEnumerable<UnityEngine.Object> values){var s=new SerializedObject(o);var p=s.FindProperty(name);var a=values.ToArray();p.arraySize=a.Length;for(int i=0;i<a.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=a[i];s.ApplyModifiedPropertiesWithoutUndo();}
    private static Transform Group(string name,Transform parent,Vector3 pos=default){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=pos;return g.transform;}
    private static Material Mat(string name,Color color,bool glow=false){string p="Assets/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m!=null)return m;m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Glossiness",.35f);if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}AssetDatabase.CreateAsset(m,p);return m;}
    private static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 size,Material material){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;return g;}
    private static Texture2D Image(string id){var t=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hints/PuzzleSetV1/"+id+".png");Require(t!=null,"Missing approved artwork: "+id);return t;}
    private static Material PictureMaterial(string name,string id,Vector2? scale=null,Vector2? offset=null)
    {
        string path="Assets/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Unlit/Texture"));AssetDatabase.CreateAsset(m,path);}m.mainTexture=Image(id);m.mainTextureScale=scale??Vector2.one;m.mainTextureOffset=offset??Vector2.zero;EditorUtility.SetDirty(m);return m;
    }
    private static BookHintViewer Pages(GameObject g,params Texture2D[] images){var v=g.GetComponent<BookHintViewer>();if(v==null)v=g.AddComponent<BookHintViewer>();References(v,"pages",images);var s=new SerializedObject(v);s.FindProperty("textHint").stringValue="";s.ApplyModifiedPropertiesWithoutUndo();return v;}
    private static GameObject Picture(string name,Transform parent,Vector3 position,Vector2 size,string id,float yaw=0)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localRotation=Quaternion.Euler(0,yaw,0);g.transform.localScale=new Vector3(size.x,size.y,1);g.GetComponent<Renderer>().sharedMaterial=PictureMaterial("Hint "+name,id);UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());var box=g.AddComponent<BoxCollider>();box.size=new Vector3(1,1,.025f);Pages(g,Image(id));return g;
    }
    private static Bounds MeshBounds(GameObject g){var rs=g.GetComponentsInChildren<MeshRenderer>(true);Require(rs.Length>0,"Missing mesh "+g.name);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    private static GameObject Prefab(string path,Transform parent){var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent);PrefabUtility.UnpackPrefabInstance(g,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);return g;}
    private static void AddInteraction(Transform t,SecondRoomPuzzle puzzle,RoomPuzzleAction action,int index=0,WardrobeAngleClue wardrobe=null){var h=t.gameObject.AddComponent<RoomPuzzleInteraction>();Assign(h,"puzzle",puzzle);Assign(h,"wardrobe",wardrobe);Number(h,"action",(int)action);Number(h,"index",index);}
    private static Transform Paired(WorldRules rules,Transform t){var a=new SerializedObject(rules).FindProperty("objects");for(int i=0;i<a.arraySize;i++){var p=a.GetArrayElementAtIndex(i);if(p.FindPropertyRelative("reality").objectReferenceValue==t)return (Transform)p.FindPropertyRelative("crystal").objectReferenceValue;}throw new Exception("Missing transform pair "+t.name);}
    private static void TransformPair(WorldRules rules,Transform r,Transform c){var s=new SerializedObject(rules);var a=s.FindProperty("objects");int n=a.arraySize++;var p=a.GetArrayElementAtIndex(n);p.FindPropertyRelative("reality").objectReferenceValue=r;p.FindPropertyRelative("crystal").objectReferenceValue=c;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void ColorPair(WorldRules rules,CandleToggle r,CandleToggle c){var s=new SerializedObject(rules);var a=s.FindProperty("colors");int n=a.arraySize++;var p=a.GetArrayElementAtIndex(n);p.FindPropertyRelative("reality").objectReferenceValue=r;p.FindPropertyRelative("crystal").objectReferenceValue=c;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void ConfigureWardrobe(Transform real,Transform dream,WorldRules rules)
    {
        var gate=real.GetComponentsInChildren<CandleWardrobePuzzle>(true).First();var gs=new SerializedObject(gate);var left=Paired(rules,(Transform)gs.FindProperty("leftPivot").objectReferenceValue);var right=Paired(rules,(Transform)gs.FindProperty("rightPivot").objectReferenceValue);var body=left.parent;
        var clue=body.gameObject.AddComponent<WardrobeAngleClue>();Assign(clue,"gate",gate);Assign(clue,"left",left);Assign(clue,"right",right);
        var ls=left.localRotation;var rs=right.localRotation;left.localRotation=Quaternion.Euler(0,35,0);right.localRotation=Quaternion.Euler(0,-35,0);
        var fragments=new List<Renderer>();
        for(int i=0;i<2;i++)
        {
            var pivot=i==0?left:right;var half=GameObject.CreatePrimitive(PrimitiveType.Quad);half.name="Wardrobe glyph half "+i;
            half.transform.position=body.TransformPoint(new Vector3(i==0?.26f:-.26f,1.30f,.36f));half.transform.rotation=body.rotation*Quaternion.Euler(0,180,0);half.transform.localScale=Vector3.one;
            half.transform.SetParent(body,false);half.transform.localPosition=new Vector3(i==0?.26f:-.26f,1.30f,.36f);half.transform.localRotation=Quaternion.Euler(0,180,0);half.transform.localScale=new Vector3(.52f,.69f,1);
            half.transform.SetParent(pivot,true);UnityEngine.Object.DestroyImmediate(half.GetComponent<Collider>());var material=PictureMaterial("Wardrobe glyph half "+i,"r1-03",new Vector2(.5f,1),new Vector2(i*.5f,0));material.shader=Shader.Find("EscapeRoom/Inscription");EditorUtility.SetDirty(material);half.GetComponent<Renderer>().sharedMaterial=material;fragments.Add(half.GetComponent<Renderer>());
        }
        float front=.38f;foreach(var r in left.GetComponentsInChildren<MeshRenderer>().Concat(right.GetComponentsInChildren<MeshRenderer>())){var b=r.bounds;for(int i=0;i<8;i++){var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));front=Mathf.Max(front,body.InverseTransformPoint(corner).z+.025f);}}
        left.localRotation=ls;right.localRotation=rs;
        var reader=Picture("Aligned wardrobe inscription",body,new Vector3(0,1.30f,front),new Vector2(1.04f,.69f),"r1-03",180);var full=reader.GetComponent<Renderer>().sharedMaterial;full.shader=Shader.Find("EscapeRoom/Inscription");EditorUtility.SetDirty(full);reader.SetActive(false);Assign(clue,"fullClueReader",reader);References(clue,"fragments",fragments);
        AddInteraction(left,null,RoomPuzzleAction.WardrobeLeft,0,clue);AddInteraction(right,null,RoomPuzzleAction.WardrobeRight,0,clue);
        var book=dream.GetComponentsInChildren<BookHintViewer>(true).First(v=>v.name=="Crystal Wardrobe Hint Book");Pages(book.gameObject,Image("r1-02"));
        var original=real.GetComponentsInChildren<BookHintViewer>(true).First(v=>v.name=="book_0001c");var settings=new SerializedObject(original);var old1=(Texture2D)settings.FindProperty("firstHint").objectReferenceValue;var old2=(Texture2D)settings.FindProperty("secondHint").objectReferenceValue;Pages(original.gameObject,old1,old2,Image("r1-01"));
    }
    private static CandleToggle Source(Transform room,int index,bool dream,Vector3 position,GameObject flameTemplate,Material crystalMaterial)
    {
        var root=Group((dream?"Dream lighting candle ":"Reality lighting crystal ")+index,room,position);var model=Prefab(Art+"Lightsources/"+(dream?"dfk_candle_01.prefab":"dfk_crystal_01_blue.prefab"),root);model.name=dream?"Linked Candle Model":"Linked Crystal Model";
        foreach(var c in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);foreach(var l in model.GetComponentsInChildren<Light>(true))UnityEngine.Object.DestroyImmediate(l);foreach(var ps in model.GetComponentsInChildren<ParticleSystem>(true))ps.gameObject.SetActive(false);
        var b=MeshBounds(model);model.transform.localScale*=.25f/b.size.y;b=MeshBounds(model);model.transform.position+=root.position-b.center;
        if(!dream)foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterial=crystalMaterial;
        GameObject flame;if(dream){flame=UnityEngine.Object.Instantiate(flameTemplate,root);flame.name="Flame";flame.transform.localPosition=Vector3.up*.15f;flame.transform.localRotation=Quaternion.identity;flame.transform.localScale=Vector3.one;foreach(var l in flame.GetComponentsInChildren<Light>(true))l.enabled=false;}else flame=Group("Glow State",root).gameObject;flame.SetActive(false);
        var light=Group("Source glow",root).gameObject.AddComponent<Light>();light.type=LightType.Point;light.range=1.3f;light.intensity=.35f;light.enabled=false;
        var state=root.gameObject.AddComponent<CandleToggle>();Assign(state,"flame",flame);Assign(state,"candleLight",light);var s=new SerializedObject(state);s.FindProperty("interactable").boolValue=dream;s.FindProperty("puzzle").objectReferenceValue=null;s.ApplyModifiedPropertiesWithoutUndo();References(state,"glowRenderers",dream?new Renderer[0]:model.GetComponentsInChildren<MeshRenderer>(true));
        root.gameObject.GetComponent<BoxCollider>().size=new Vector3(.32f,.38f,.32f);return state;
    }
    private static void BuildBackArea(Transform room,bool dream,Material wall,Material floor,Material wood,out GameObject sealedWall,out GameObject trigger)
    {
        foreach(Transform t in room.Cast<Transform>().ToArray())if(t.name=="Stone wall"||t.name=="Solid wall backing")
        {var p=room.InverseTransformPoint(MeshBounds(t.gameObject).center);if(p.z>2.35f&&p.z<2.7f)t.gameObject.SetActive(false);}
        Box("North west wall",room,new Vector3(dream?-12.75f:-12.2f,1.5f,2.5f),new Vector3(dream?.5f:1.6f,3,.16f),wall);
        if(dream)Box("North short pier",room,new Vector3(-11.5f,1.5f,2.5f),new Vector3(.2f,3,.16f),wall);
        Box("North east wall",room,new Vector3(-8.8f,1.5f,2.5f),new Vector3(1.6f,3,.16f),wall);Box("North lintel",room,new Vector3(-10.5f,2.75f,2.5f),new Vector3(1.9f,.55f,.18f),wall);
        sealedWall=null;trigger=null;
        if(dream)
        {
            var alcove=Group("Bookcase side alcove",room);Box("Alcove floor",alcove,new Vector3(-11.05f,-.08f,3.12f),new Vector3(3.1f,.16f,1.4f),floor);Box("Alcove roof",alcove,new Vector3(-11.05f,3.08f,3.12f),new Vector3(3.1f,.16f,1.4f),wood);
            Box("Alcove back",alcove,new Vector3(-11.05f,1.5f,3.8f),new Vector3(3.1f,3,.16f),wall);Box("Alcove west",alcove,new Vector3(-12.6f,1.5f,3.12f),new Vector3(.16f,3,1.4f),wall);Box("Alcove east",alcove,new Vector3(-9.5f,1.5f,3.12f),new Vector3(.16f,3,1.4f),wall);
            var l=Group("Alcove glimmer",alcove,new Vector3(-11.5f,2.2f,3)).gameObject.AddComponent<Light>();l.range=3;l.intensity=.35f;l.color=new Color(.5f,.45f,.8f);
        }
        else
        {
            sealedWall=Box("Bookcase sealed back wall",room,new Vector3(-10.5f,1.25f,2.5f),new Vector3(1.8f,2.5f,.16f),wall);
            var passage=Group("Final exit passage",room);Box("Exit floor",passage,new Vector3(-10.5f,-.08f,3.6f),new Vector3(1.8f,.16f,2.3f),floor);Box("Exit west",passage,new Vector3(-11.45f,1.5f,3.6f),new Vector3(.16f,3,2.3f),wall);Box("Exit east",passage,new Vector3(-9.55f,1.5f,3.6f),new Vector3(.16f,3,2.3f),wall);Box("Exit roof",passage,new Vector3(-10.5f,3.08f,3.6f),new Vector3(2.1f,.16f,2.3f),wood);Box("Exit end",passage,new Vector3(-10.5f,1.5f,4.8f),new Vector3(2.1f,3,.16f),wall);
            trigger=Group("Final escape trigger",passage,new Vector3(-10.5f,1.1f,4.2f)).gameObject;var box=trigger.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(1.7f,2.2f,.35f);var rb=trigger.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            var l=Group("Exit light",passage,new Vector3(-10.5f,2.3f,4.5f)).gameObject.AddComponent<Light>();l.range=3;l.intensity=.25f;l.color=new Color(.85f,.87f,.8f);
        }
    }
    public static void Run()
    {
        Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        Require(UnityEngine.Object.FindFirstObjectByType<SecondRoomPuzzle>()==null,"Puzzle already installed; refusing duplicate authoring.");
        foreach(string path in Directory.GetFiles("Assets/Hints/PuzzleSetV1","*.png")){var importer=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));importer.textureType=TextureImporterType.Default;importer.maxTextureSize=2048;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();}
        var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var travel=player.GetComponent<CrystalWorldTravel>();var rules=player.GetComponent<WorldRules>();var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;var rr=real.Find("Second Room");var dr=dream.Find("Second Room");
        ConfigureWardrobe(real,dream,rules);var puzzle=player.gameObject.AddComponent<SecondRoomPuzzle>();Assign(puzzle,"realityWorld",real);Assign(puzzle,"crystalWorld",dream);
        var wall=rr.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="Stone wall").sharedMaterial;var floor=rr.Find("Floor").GetComponent<Renderer>().sharedMaterial;var wood=rr.Find("Colored book shelf").GetComponent<Renderer>().sharedMaterial;
        var darkWood=Mat("Puzzle cabinet wood",new Color(.16f,.105f,.065f));var metal=Mat("Puzzle brass",new Color(.35f,.29f,.16f));var crystalMat=Mat("Second room linked crystal",Color.white,true);var lens=Mat("Receiver lens",new Color(.045f,.05f,.055f),true);
        var oldCandle=real.GetComponentsInChildren<CandleToggle>(true).First(c=>new SerializedObject(c).FindProperty("interactable").boolValue);var flame=(GameObject)new SerializedObject(oldCandle).FindProperty("flame").objectReferenceValue;
        var realSources=new List<CandleToggle>();var dreamSources=new List<CandleToggle>();var ports=new List<Transform>();var dreamPorts=new List<Transform>();var realLines=new List<LineRenderer>();var dreamLines=new List<LineRenderer>();var realShutters=new List<Transform>();var dreamShutters=new List<Transform>();
        var beamMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Puzzle beam.mat");if(beamMat==null){beamMat=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(beamMat,"Assets/Materials/Puzzle beam.mat");}
        for(int i=0;i<4;i++)
        {
            float z=i<2?-1.45f:1.15f,y=i%2==0?1.25f:.85f;var pos=new Vector3(-12.55f,y,z);
            var a=Source(rr,i,false,pos,flame,crystalMat);var b=Source(dr,i,true,pos,flame,crystalMat);realSources.Add(a);dreamSources.Add(b);ColorPair(rules,a,b);
            foreach(var room in new[]{rr,dr})Box("Source bracket "+i,room,pos+Vector3.down*.16f,new Vector3(.4f,.06f,.4f),metal);
            foreach(var room in new[]{rr,dr})
            {
                var port=GameObject.CreatePrimitive(PrimitiveType.Sphere);port.name="Receiver port "+i;port.transform.SetParent(room,false);port.transform.localPosition=new Vector3(-8.52f,y,z);port.transform.localScale=Vector3.one*.13f;port.GetComponent<Renderer>().sharedMaterial=lens;if(room==rr)ports.Add(port.transform);else dreamPorts.Add(port.transform);
                var line=Group("Light path "+i,room).gameObject.AddComponent<LineRenderer>();line.sharedMaterial=beamMat;line.positionCount=2;line.useWorldSpace=true;line.startWidth=line.endWidth=.018f;line.numCapVertices=4;line.enabled=false;if(room==rr)realLines.Add(line);else dreamLines.Add(line);
            }
        }
        for(int i=0;i<2;i++)
        {
            float z=i==0?-1.45f:1.15f;
            foreach(var room in new[]{rr,dr})
            {
                Box("Two-light receiver "+i,room,new Vector3(-8.28f,1.05f,z+.15f),new Vector3(.35f,.72f,.65f),metal);
                var face=GameObject.CreatePrimitive(PrimitiveType.Quad);face.name=i==0?"Moon receiver emblem":"Sun receiver emblem";face.transform.SetParent(room,false);face.transform.localPosition=new Vector3(-8.465f,1.05f,z+.30f);face.transform.localRotation=Quaternion.Euler(0,90,0);face.transform.localScale=new Vector3(.29f,.36f,1);UnityEngine.Object.DestroyImmediate(face.GetComponent<Collider>());face.GetComponent<Renderer>().sharedMaterial=PictureMaterial("Receiver emblem "+i,"r2-01",new Vector2(.14f,.23f),new Vector2(.65f,i==0?.52f:.137f));
                var shutter=Group("Sliding light cabinet "+i,room,new Vector3(-10.65f,0,z));var cabinet=Prefab(Art+"Furnitures/dfk_wardrobe_01.prefab",shutter);cabinet.transform.localRotation=Quaternion.Euler(0,90,0);cabinet.transform.localScale=Vector3.one*.7f;
                foreach(var c in cabinet.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);var collision=shutter.gameObject.AddComponent<BoxCollider>();collision.center=Vector3.up*.71f;collision.size=new Vector3(.5f,1.42f,.79f);
                AddInteraction(shutter,puzzle,RoomPuzzleAction.Shutter,i);if(room==rr)realShutters.Add(shutter);else dreamShutters.Add(shutter);
            }
            TransformPair(rules,realShutters[i],dreamShutters[i]);
        }
        References(puzzle,"crystals",realSources);References(puzzle,"dreamCandles",dreamSources);References(puzzle,"receiverPorts",ports);References(puzzle,"dreamReceiverPorts",dreamPorts);References(puzzle,"shutters",realShutters);References(puzzle,"dreamShutters",dreamShutters);References(puzzle,"beamBlockers",realShutters.Select(t=>t.GetComponent<Collider>()));References(puzzle,"realBeams",realLines);References(puzzle,"dreamBeams",dreamLines);
        var ps=new SerializedObject(puzzle);var offsets=ps.FindProperty("shutterOpenOffsets");offsets.arraySize=2;offsets.GetArrayElementAtIndex(0).vector3Value=new Vector3(0,0,-.55f);offsets.GetArrayElementAtIndex(1).vector3Value=new Vector3(0,0,-.95f);ps.ApplyModifiedPropertiesWithoutUndo();
        var lights=rr.GetComponentsInChildren<Light>(true).Where(l=>l.name=="Room light").ToList();for(int i=0;i<2;i++){var l=Group("Restored ceiling light "+i,rr,new Vector3(-10.5f,2.6f,i==0?-1.4f:1.3f)).gameObject.AddComponent<Light>();l.range=5;l.intensity=1.2f;l.color=new Color(1,.78f,.52f);lights.Add(l);}References(puzzle,"roomLights",lights);
        foreach(var l in dr.GetComponentsInChildren<Light>(true).Where(l=>l.name=="Room light"))l.intensity=.9f;
        var entry=Group("Entry glimmer",rr,new Vector3(-8.3f,2,-1.25f)).gameObject.AddComponent<Light>();entry.range=2;entry.intensity=.11f;entry.color=new Color(.4f,.5f,.65f);
        var assemblies=new List<Transform>();var movableBooks=new List<Transform>();var targets=new List<Transform>();
        foreach(var room in new[]{rr,dr})
        {
            var assembly=Group("Bookcase assembly",room);assemblies.Add(assembly);room.Find("Colored book shelf").SetParent(assembly,true);Box("Solid bookcase back",assembly,new Vector3(-10.5f,1.12f,2.43f),new Vector3(1.15f,2.24f,.06f),wood);
            int[][] permutation={new[]{2,0,3,1},new[]{1,3,0,2},new[]{3,1,2,0}};float[] xs={-10.85f,-10.67f,-10.33f,-10.15f};
            for(int row=1;row<=3;row++)for(int i=0;i<4;i++)
            {
                var book=room.Find("Shelf book "+row+"-"+(i+1));book.SetParent(assembly,true);var bp=book.localPosition;bp.x=xs[Array.IndexOf(permutation[row-1],i)];book.localPosition=bp;
                if(row!=2)continue;var viewer=Pages(book.gameObject,Image("r2-03"+(char)('a'+i)));Assign(viewer,"placementPuzzle",puzzle);Number(viewer,"bookIndex",i);
                if(book.GetComponent<Collider>()==null){var box=book.gameObject.AddComponent<BoxCollider>();var b=book.GetComponent<MeshFilter>().sharedMesh.bounds;box.center=b.center;box.size=b.size+Vector3.one*.025f;}if(room==rr)movableBooks.Add(book);
            }
            for(int i=0;i<4;i++)
            {
                var slot=Group("Book placement slot "+i,assembly,new Vector3(xs[i],1.626f,2.03f));var box=slot.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*.14f;box.size=new Vector3(.15f,.3f,.24f);AddInteraction(slot,puzzle,RoomPuzzleAction.BookSlot,i);Box("Slot plate",slot,new Vector3(0,-.008f,-.08f),new Vector3(.14f,.018f,.20f),metal);if(room==rr)targets.Add(slot);
            }
        }
        TransformPair(rules,assemblies[0],assemblies[1]);References(puzzle,"books",movableBooks);References(puzzle,"bookTargets",targets);Assign(puzzle,"bookcase",assemblies[0]);
        BuildBackArea(rr,false,wall,floor,wood,out var seal,out var trigger);BuildBackArea(dr,true,wall,floor,wood,out _,out _);Assign(puzzle,"sealedWall",seal);Assign(puzzle,"exitTrigger",trigger);var escape=trigger.AddComponent<SecondRoomExit>();Assign(escape,"puzzle",puzzle);trigger.SetActive(false);
        var behind=Picture("Hidden broken-seal record",assemblies[1],new Vector3(-10.5f,1.28f,2.48f),new Vector2(1.13f,.75f),"r2-04",180);
        var manual=Prefab("Assets/Books/Prefabs/book_0001c.prefab",dr);manual.name="Light apparatus journal";manual.transform.localRotation=Quaternion.Euler(0,0,90);manual.transform.localPosition=new Vector3(-11.85f,.83f,-1.9f);Pages(manual,Image("r2-01"),Image("r2-02"));var mc=manual.AddComponent<BoxCollider>();var mb=manual.GetComponent<MeshFilter>().sharedMesh.bounds;mc.center=mb.center;mc.size=mb.size+Vector3.one*.03f;
        EditorSceneManager.MarkSceneDirty(real.gameObject.scene);Require(EditorSceneManager.SaveScene(real.gameObject.scene),"Scene save failed");AssetDatabase.SaveAssets();
        var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();
        SessionState.SetBool("PuzzleIntegrationCheck",true);checking=true;EditorApplication.isPlaying=true;
    }
    private static void Aim(FirstPersonController p,Vector3 feet,Vector3 target){Vector3 delta=target-(feet+Vector3.up*1.6f);var flat=new Vector3(delta.x,0,delta.z);p.Teleport(feet,Quaternion.LookRotation(flat),Quaternion.Euler(-Mathf.Atan2(delta.y,flat.magnitude)*Mathf.Rad2Deg,0,0));}
    private static void CameraShot(FirstPersonController p,string path){var camera=p.GetComponentInChildren<Camera>();var target=new RenderTexture(1280,720,24);var old=camera.targetTexture;var previous=RenderTexture.active;camera.targetTexture=target;camera.Render();RenderTexture.active=target;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());camera.targetTexture=old;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);}
    private static async Task Screenshot(string path){await Task.Delay(350);var image=ScreenCapture.CaptureScreenshotAsTexture();Require(image!=null,"Game view capture failed");File.WriteAllBytes(path,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
    private static async void OnPlay(PlayModeStateChange mode)
    {
        if(mode!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("PuzzleIntegrationCheck",false))return;
        SessionState.SetBool("PuzzleIntegrationCheck",false);checking=true;bool ok=false;
        try
        {
            Application.runInBackground=true;await Task.Delay(1200);var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var inventory=player.GetComponent<PlayerInventory>();var puzzle=player.GetComponent<SecondRoomPuzzle>();var travel=player.GetComponent<CrystalWorldTravel>();inventory.AcquireWand();inventory.AcquireOrb();inventory.SelectSlot(1);
            var real=GameObject.Find("RealityWorld").transform;var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
            var old=real.GetComponentsInChildren<BookHintViewer>(true).First(v=>v.name=="book_0001c");Require(old.PageCount==3,"Both old hints and new exit clue must remain available.");old.Open();old.NextPage();old.NextPage();Require(old.CurrentImage.name=="r1-01","Third page must contain approved reality clue.");await Screenshot("Backups/Puzzle-hint-book-preview.png");old.Close();
            var angle=dream.GetComponentsInChildren<WardrobeAngleClue>(true).Single();Require(!angle.CanAdjust,"Wardrobe clue must remain gated before the old puzzle.");
            var wardrobe=real.GetComponentsInChildren<CandleWardrobePuzzle>(true).First();var candles=new SerializedObject(wardrobe).FindProperty("candles");var answer=new[]{CandleFlameColor.Green,CandleFlameColor.Red,CandleFlameColor.Yellow,CandleFlameColor.Purple};for(int i=0;i<4;i++)((CandleToggle)candles.GetArrayElementAtIndex(i).objectReferenceValue).SetLinkedState(true,answer[i]);await Task.Delay(1100);Require(wardrobe.IsSolved,"Original wardrobe puzzle must remain functional.");
            inventory.SelectSlot(2);Require(inventory.UseOrb(),"First room orb entry failed.");angle.SetOpening(true,35);angle.SetOpening(false,35);await Task.Delay(100);Require(angle.IsAligned,"Both wardrobe leaves must align at 35 degrees.");Require(((GameObject)new SerializedObject(angle).FindProperty("fullClueReader").objectReferenceValue).activeSelf,"Aligned clue reader must appear.");
            var reader=(GameObject)new SerializedObject(angle).FindProperty("fullClueReader").objectReferenceValue;var body=angle.transform;
            Require(Physics.Raycast(reader.transform.position+body.forward*.8f,-body.forward,out var artHit,1f)&&artHit.collider.GetComponent<BookHintViewer>()!=null,"Aligned wardrobe art must be selectable from the front.");
            Aim(player,body.position+body.forward*1.7f,body.TransformPoint(new Vector3(0,1.3f,.36f)));await Task.Delay(100);CameraShot(player,"Backups/Puzzle-wardrobe-aligned.png");inventory.UseOrb();
            player.Teleport(new Vector3(-8.9f,0,-1.25f),Quaternion.identity,Quaternion.identity);await Task.Delay(100);Require(!puzzle.LightingSolved&&!puzzle.CanSelectBook,"Second room must start dark with book placement gated.");Aim(player,player.transform.position,new Vector3(-10.6f,1.15f,.4f));await Task.Delay(100);CameraShot(player,"Backups/Puzzle-second-room-dark.png");
            var entry=player.transform.position;inventory.UseOrb();var settings=new SerializedObject(puzzle);var source=settings.FindProperty("dreamCandles");var wanted=new[]{CandleFlameColor.Green,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Yellow};
            for(int i=0;i<4;i++){var c=(CandleToggle)source.GetArrayElementAtIndex(i).objectReferenceValue;Require(!c.IsLit,"New candles must start extinguished.");c.LightWithColor(wanted[i]);}
            await Task.Delay(100);Require(puzzle.LitReceivers==0,"Closed cabinets must block correct colors.");CameraShot(player,"Backups/Puzzle-dream-light-paths.png");puzzle.MoveShutter(0);await Task.Delay(100);Require(puzzle.LitReceivers==1&&!puzzle.LightingSolved,"First light receiver should latch independently.");puzzle.MoveShutter(1);await Task.Delay(100);Require(puzzle.LightingSolved,"Both correct paths must restore room lighting.");
            Aim(player,new Vector3(289.5f,0,3.28f),new Vector3(289.5f,1.28f,2.48f));await Task.Delay(100);CameraShot(player,"Backups/Puzzle-hidden-bookcase-record.png");
            Require(Physics.Raycast(player.GetComponentInChildren<Camera>().transform.position,player.GetComponentInChildren<Camera>().transform.forward,out var backHit,2f)&&backHit.collider.GetComponent<BookHintViewer>()!=null,"Bookcase rear clue must be readable in the side alcove.");Require(inventory.UseOrb()&&Vector3.Distance(player.transform.position,entry)<.02f,"Return from the hidden alcove must restore the entry position.");Require(puzzle.CanSelectBook,"Restored lighting must enable book selection.");Aim(player,player.transform.position,new Vector3(-10.5f,1.3f,2.13f));await Task.Delay(100);CameraShot(player,"Backups/Puzzle-second-room-lit.png");
            var bookArray=settings.FindProperty("books");for(int i=0;i<4;i++){var b=(Transform)bookArray.GetArrayElementAtIndex(i).objectReferenceValue;var center=b.GetComponent<Renderer>().bounds.center;Require(Physics.Raycast(center-Vector3.forward*.7f,Vector3.forward,out var bookHit,1f)&&bookHit.collider.GetComponent<BookHintViewer>()!=null,"Each movable colored book must be reachable by interaction ray.");}
            puzzle.SelectBook(0);puzzle.UseBookSlot(1);puzzle.SelectBook(1);puzzle.UseBookSlot(0);puzzle.SelectBook(2);puzzle.UseBookSlot(2);puzzle.SelectBook(3);puzzle.UseBookSlot(3);await Task.Delay(1000);Require(!puzzle.ExitSolved,"Wrong complete book arrangement must reset without opening the exit.");
            for(int i=0;i<4;i++){puzzle.SelectBook(i);puzzle.UseBookSlot(i);}await Task.Delay(1400);Require(puzzle.ExitSolved,"Correct book order must open the exit.");Require(!((GameObject)settings.FindProperty("sealedWall").objectReferenceValue).activeSelf,"Final sealed wall must open.");
            var assembly=(Transform)settings.FindProperty("bookcase").objectReferenceValue;Require(Mathf.Abs(assembly.localPosition.x-1.75f)<.01f,"Bookcase must slide away.");
            Physics.SyncTransforms();Require(!Physics.Raycast(real.TransformPoint(new Vector3(-10.5f,1.15f,2.15f)),Vector3.forward,.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Final doorway must be physically clear.");
            player.Teleport(new Vector3(-10.5f,0,4.2f),Quaternion.identity,Quaternion.identity);await Task.Delay(250);Require(puzzle.HasEscaped&&!player.enabled,"Final trigger must finish the game only after the book puzzle.");
            File.AppendAllText(Result,"PUZZLE_INTEGRATION_PASSED\nApproved art imported; three-page original book preserved; wardrobe gate and angle reveal; four linked colors; blocked and open light paths; independent light latches; hidden-alcove return pose; wrong-book reset; correct-book exit; clear final doorway; escape.\n");ok=true;
        }
        catch(Exception e){File.AppendAllText(Result,"FAILED\n"+e);Debug.LogException(e);}
        finally{checking=false;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(ok?0:1);}
    }
}
