using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class WorldRulesSetupCheck
{
    private const string Result="Backups/WorldRules-check-result.txt";
    private const string Art="Assets/RunemarkStudio/DarkFantasyKit [Free]/Prefabs/";
    private static bool checking;
    static WorldRulesSetupCheck()
    {
        EditorApplication.playModeStateChanged+=OnPlay;
        EditorApplication.update+=()=>{if(checking && EditorApplication.isPlaying && EditorApplication.isPaused) EditorApplication.isPaused=false;};
    }
    private static void Require(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); }
    private static void Assign(UnityEngine.Object o,string key,UnityEngine.Object value)
    { var so=new SerializedObject(o); so.FindProperty(key).objectReferenceValue=value; so.ApplyModifiedProperties(); }
    private static List<Transform> All(Transform root) {return root.GetComponentsInChildren<Transform>(true).ToList();}
    private static void Match(Transform a,Transform b,Dictionary<Transform,Transform> result)
    {
        result.Add(a,b);
        var occurrence=new Dictionary<string,int>();
        foreach(Transform child in a)
        {
            int n=occurrence.TryGetValue(child.name,out int count)?count:0; occurrence[child.name]=n+1;
            var matches=b.Cast<Transform>().Where(t=>t.name==child.name).ToArray();
            if(n<matches.Length) Match(child,matches[n],result);
        }
    }
    private static Material Material(string name,Color color,bool glow=false)
    {
        string path="Assets/Materials/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material!=null)return material;
        material=new Material(Shader.Find("Standard")){name=name,color=color};
        material.SetFloat("_Glossiness",0.65f);
        if(glow){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.white);}
        AssetDatabase.CreateAsset(material,path);return material;
    }
    private static void ConfigureState(CandleToggle state,GameObject flame,Light light,bool interactive,Renderer[] glow,CandleFlameColor color,bool lit)
    {
        var so=new SerializedObject(state);
        so.FindProperty("flame").objectReferenceValue=flame;
        so.FindProperty("candleLight").objectReferenceValue=light;
        so.FindProperty("puzzle").objectReferenceValue=null;
        so.FindProperty("interactable").boolValue=interactive;
        so.FindProperty("flameColor").enumValueIndex=(int)color;
        var list=so.FindProperty("glowRenderers");list.arraySize=glow.Length;
        for(int i=0;i<glow.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=glow[i];
        so.ApplyModifiedProperties();
        flame.SetActive(lit);light.enabled=lit;
    }
    private static void PlaceOnSurface(Transform model,Transform root)
    {
        float minimum=float.PositiveInfinity;
        foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if(filter.sharedMesh==null)continue;
            var bounds=filter.sharedMesh.bounds;
            for(int i=0;i<8;i++)
            {
                var corner=bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                minimum=Mathf.Min(minimum,root.InverseTransformPoint(filter.transform.TransformPoint(corner)).y);
            }
        }
        if(!float.IsInfinity(minimum))model.localPosition-=Vector3.up*minimum;
    }
    private static CandleToggle Crystal(Transform root,Material material,bool replace)
    {
        foreach(var light in root.GetComponentsInChildren<Light>(true))light.enabled=false;
        var state=root.GetComponent<CandleToggle>()??Undo.AddComponent<CandleToggle>(root.gameObject);
        bool lit=true;var color=CandleFlameColor.Yellow;
        if(replace)
        {
            var old=new SerializedObject(state);var oldFlame=(GameObject)old.FindProperty("flame").objectReferenceValue;
            lit=oldFlame.activeSelf;color=(CandleFlameColor)old.FindProperty("flameColor").enumValueIndex;
            oldFlame.SetActive(false);
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))r.enabled=false;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Lightsources/dfk_crystal_01_blue.prefab"),root);
            model.name="Linked Crystal Model";model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one*0.45f;
            foreach(var c in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
            foreach(var l in model.GetComponentsInChildren<Light>(true))UnityEngine.Object.DestroyImmediate(l);
            PlaceOnSurface(model.transform,root);
        }
        var renderers=root.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled).Cast<Renderer>().ToArray();
        foreach(var r in renderers)r.sharedMaterial=material;
        var flame=new GameObject("Linked Crystal Glow State");flame.transform.SetParent(root,false);
        var lamp=new GameObject("Linked Crystal Light");lamp.transform.SetParent(root,false);lamp.transform.localPosition=Vector3.up*0.15f;
        var lightNew=lamp.AddComponent<Light>();lightNew.type=LightType.Point;lightNew.range=2f;lightNew.intensity=0.8f;
        ConfigureState(state,flame,lightNew,false,renderers,color,lit);return state;
    }
    private static CandleToggle Candle(Transform root)
    {
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        foreach(var l in root.GetComponentsInChildren<Light>(true))l.enabled=false;
        var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Lightsources/dfk_candle_01.prefab"),root);
        model.name="Linked Candle Model";model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one;PlaceOnSurface(model.transform,root);
        foreach(var c in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
        var flame=model.GetComponentInChildren<ParticleSystem>(true).gameObject;
        var lamp=new GameObject("Linked Candle Light");lamp.transform.SetParent(root,false);lamp.transform.localPosition=Vector3.up*0.23f;
        var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.range=2f;light.intensity=0.8f;
        var state=Undo.AddComponent<CandleToggle>(root.gameObject);
        ConfigureState(state,flame,light,true,Array.Empty<Renderer>(),CandleFlameColor.Yellow,true);return state;
    }
    private static void AddInteraction(Transform t,bool rotate,Vector3 movement,CandleWardrobePuzzle wardrobe,CandleDrawerPuzzle drawer)
    {
        var action=Undo.AddComponent<LinkedObjectInteraction>(t.gameObject);var so=new SerializedObject(action);
        so.FindProperty("rotate").boolValue=rotate;so.FindProperty("movement").vector3Value=movement;
        so.FindProperty("closedPosition").vector3Value=t.localPosition;so.FindProperty("closedRotation").quaternionValue=t.localRotation;
        so.FindProperty("wardrobeGate").objectReferenceValue=wardrobe;so.FindProperty("drawerGate").objectReferenceValue=drawer;
        so.ApplyModifiedProperties();
    }
    [MenuItem("Tools/Escape Room/Configure linked worlds and exit")]
    public static void Configure()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode,"Stop Play mode first.");
        var scene=SceneManager.GetActiveScene();Require(scene.path=="Assets/Scenes/SampleScene.unity"&&!scene.isDirty,"Save SampleScene first.");
        Require(UnityEngine.Object.FindFirstObjectByType<WorldRules>()==null,"World rules are already configured.");
        Directory.CreateDirectory("Backups");File.Copy(scene.path,"Backups/SampleScene-before-world-rules-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",false);
        var real=GameObject.Find("RealityWorld").transform;
        var travel=UnityEngine.Object.FindFirstObjectByType<CrystalWorldTravel>();
        var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
        var player=travel.GetComponent<FirstPersonController>();
        var map=new Dictionary<Transform,Transform>();Match(real,dream,map);
        var realDoor=All(real).FirstOrDefault(t=>t.name=="dfk_door_01");Require(realDoor!=null,"Reality exit door is missing.");
        var realFrame=realDoor;
        while(realFrame.parent!=null&&!realFrame.name.StartsWith("dfk_wall_01a_door"))realFrame=realFrame.parent;
        Require(realFrame.name.StartsWith("dfk_wall_01a_door")&&map.ContainsKey(realFrame)&&map.ContainsKey(realDoor),"Exit frame must correspond between worlds.");
        var dreamDoor=map[realDoor];var dreamFrame=map[realFrame];
        if(PrefabUtility.IsPartOfPrefabInstance(dreamFrame))PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(dreamFrame.gameObject),PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        var sourceCandles=real.GetComponentsInChildren<CandleToggle>(true);
        var sourceCrystals=All(real).Where(t=>t.name.StartsWith("dfk_crystal_")&&t.GetComponent<MeshRenderer>()!=null&&t.GetComponentInParent<WandPickup>()==null&&t.GetComponentInParent<CrystalOrbPickup>()==null&&map.ContainsKey(t)).ToArray();
        var wardrobe=real.GetComponentInChildren<CandleWardrobePuzzle>(true);
        var drawer=real.GetComponentInChildren<CandleDrawerPuzzle>(true);
        var wardrobeSettings=new SerializedObject(wardrobe);
        var finalCandles=Enumerable.Range(0,4).Select(i=>(CandleToggle)wardrobeSettings.FindProperty("candles").GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        int undo=Undo.GetCurrentGroup();Undo.IncrementCurrentGroup();undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Link crystal worlds and exit");
        try
        {
            var material=Material("WorldLinkedCrystal",Color.white,true);
            var pairs=new List<WorldColorPair>();
            foreach(var original in sourceCandles)
            {
                Require(map.ContainsKey(original.transform),"Missing candle counterpart: "+original.name);
                var counterpart=Crystal(map[original.transform],material,true);
                pairs.Add(new WorldColorPair{reality=original,crystal=counterpart});
            }
            foreach(var original in sourceCrystals)
                pairs.Add(new WorldColorPair{reality=Crystal(original,material,false),crystal=Candle(map[original])});
            foreach(string field in new[]{"leftPivot","rightPivot"})
            {
                var t=(Transform)wardrobeSettings.FindProperty(field).objectReferenceValue;
                float angle=wardrobeSettings.FindProperty(field=="leftPivot"?"leftOpenAngle":"rightOpenAngle").floatValue;
                AddInteraction(t,true,new Vector3(0,angle,0),wardrobe,null);AddInteraction(map[t],true,new Vector3(0,angle,0),wardrobe,null);
            }
            var drawerSettings=new SerializedObject(drawer);var movingDrawer=(Transform)drawerSettings.FindProperty("drawer").objectReferenceValue;
            float distance=drawerSettings.FindProperty("openDistance").floatValue;
            AddInteraction(movingDrawer,false,Vector3.forward*distance,null,drawer);AddInteraction(map[movingDrawer],false,Vector3.forward*distance,null,drawer);
            var doorRenderer=realDoor.GetComponentInChildren<MeshRenderer>();Require(doorRenderer!=null,"Exit door needs a visible mesh.");
            var exitCenter=doorRenderer.bounds.center;
            var leftExitPivot=dreamDoor.Find("left");var rightExitPivot=dreamDoor.Find("right");
            Require(leftExitPivot!=null&&rightExitPivot!=null,"Exit door needs authored left and right pivots.");
            var mesh=dreamDoor.GetComponentInChildren<MeshFilter>();Require(mesh!=null,"Crystal door mesh is missing.");
            var bounds=mesh.sharedMesh.bounds;
            var wall=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Walls/dfk_wall_01a.prefab"),realFrame.parent);
            wall.name="Reality Sealed Exit Wall";wall.transform.localPosition=realFrame.localPosition;wall.transform.localRotation=realFrame.localRotation;wall.transform.localScale=realFrame.localScale;
            realDoor.gameObject.SetActive(false);realFrame.gameObject.SetActive(false);
            var exitPuzzle=Undo.AddComponent<WorldExitPuzzle>(player.gameObject);
            Assign(exitPuzzle,"leftDoorPivot",leftExitPivot);Assign(exitPuzzle,"rightDoorPivot",rightExitPivot);Assign(exitPuzzle,"closedWall",wall);Assign(exitPuzzle,"openPassage",realFrame.gameObject);
            var seals=new SerializedObject(exitPuzzle);
            var crystalArray=seals.FindProperty("crystals");crystalArray.arraySize=4;
            for(int i=0;i<4;i++){crystalArray.GetArrayElementAtIndex(i).objectReferenceValue=pairs.Single(p=>p.reality==finalCandles[i]).crystal;}
            seals.ApplyModifiedProperties();
            var goal=new GameObject("Reality Escape Boundary");goal.transform.SetParent(real,false);
            goal.transform.position=exitCenter-realFrame.forward*1.2f;goal.transform.rotation=realFrame.rotation;
            var box=goal.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(1.3f,2.4f,0.8f);
            var rigidbody=goal.AddComponent<Rigidbody>();rigidbody.isKinematic=true;rigidbody.useGravity=false;
            var boundary=goal.AddComponent<EscapeBoundary>();Assign(boundary,"puzzle",exitPuzzle);goal.SetActive(false);Assign(exitPuzzle,"exitTrigger",goal);
            var bookPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Books/Prefabs/book_0001c.prefab");Require(bookPrefab!=null,"Hint book prefab is missing.");
            var dreamWardrobe=map[wardrobeSettings.FindProperty("leftPivot").objectReferenceValue as Transform].parent;
            var book=(GameObject)PrefabUtility.InstantiatePrefab(bookPrefab,dreamWardrobe);book.name="Crystal Wardrobe Hint Book";
            book.transform.localPosition=new Vector3(0,0.58f,0.04f);book.transform.localRotation=Quaternion.Euler(0,0,-90);
            if(book.GetComponentInChildren<Collider>()==null)book.AddComponent<BoxCollider>();
            var hint=book.AddComponent<BookHintViewer>();var hintSettings=new SerializedObject(hint);
            hintSettings.FindProperty("textHint").stringValue="두 세계의 약속\n\n안의 수정은 밖의 촛불을 기억한다.\n밖의 수정은 안의 촛불을 따른다.\n\n현실의 선반, 1번부터 4번까지\n보라 · 빨강 · 초록 · 초록\n\n빛은 두 세계에서 동시에 변한다.\n수정구 속 출입문을 조사해 네 수정의 색을 입력하라.\n봉인이 풀리면 현실의 막힌 벽이 길을 드러낸다.";
            hintSettings.ApplyModifiedProperties();
            var rules=Undo.AddComponent<WorldRules>(player.gameObject);
            var settings=new SerializedObject(rules);
            var transforms=map.Where(p=>p.Key!=real && p.Key!=realFrame && !p.Key.IsChildOf(realFrame)).ToArray();
            var objectArray=settings.FindProperty("objects");objectArray.arraySize=transforms.Length;
            for(int i=0;i<transforms.Length;i++){var item=objectArray.GetArrayElementAtIndex(i);item.FindPropertyRelative("reality").objectReferenceValue=transforms[i].Key;item.FindPropertyRelative("crystal").objectReferenceValue=transforms[i].Value;}
            var colors=settings.FindProperty("colors");colors.arraySize=pairs.Count;
            for(int i=0;i<pairs.Count;i++){var item=colors.GetArrayElementAtIndex(i);item.FindPropertyRelative("reality").objectReferenceValue=pairs[i].reality;item.FindPropertyRelative("crystal").objectReferenceValue=pairs[i].crystal;}
            settings.ApplyModifiedProperties();
            dream.gameObject.SetActive(false);
            Undo.CollapseUndoOperations(undo);EditorSceneManager.MarkSceneDirty(scene);Require(EditorSceneManager.SaveScene(scene),"Scene save failed.");AssetDatabase.SaveAssets();
            File.WriteAllText(Result,$"WORLD_RULES_CONFIGURED\nColor pairs: {pairs.Count}; original candles: {sourceCandles.Length}; original crystals: {sourceCrystals.Length}; transform pairs: {transforms.Length}\n");
            Debug.Log("WORLD_RULES_CONFIGURED");
            ExitDoorPivotFixCheck.Repair();
        }
        catch{Undo.RevertAllDownToGroup(undo);throw;}
    }
    public static void RunFromCommandLine()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        if(UnityEngine.Object.FindFirstObjectByType<WorldRules>()==null)Configure();
        SessionState.SetBool("WorldRulesExit",true);Run();
    }
    [MenuItem("Tools/Escape Room/Check linked worlds and exit")]
    public static void Run(){Directory.CreateDirectory("Backups");File.WriteAllText(Result,"WORLD_RULES_CHECK_RUNNING\n");SessionState.SetBool("WorldRulesCheck",true);EditorApplication.isPlaying=true;}
    private static async Task WaitUntil(Func<bool> condition,string message,float seconds=10)
    {
        var end=DateTime.UtcNow.AddSeconds(seconds);
        while(!condition()){if(DateTime.UtcNow>end)throw new InvalidOperationException(message);await Task.Delay(50);}
    }
    private static void Capture(Camera camera,string path)
    {
        var target=RenderTexture.GetTemporary(1280,720,24);var previous=camera.targetTexture;var active=RenderTexture.active;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
        finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);}
    }
    private static async void OnPlay(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("WorldRulesCheck",false))return;
        SessionState.SetBool("WorldRulesCheck",false);checking=true;
        try
        {
            Application.runInBackground=true;await Task.Delay(1200);
            var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var inventory=player.GetComponent<PlayerInventory>();var travel=player.GetComponent<CrystalWorldTravel>();var rules=player.GetComponent<WorldRules>();var exit=player.GetComponent<WorldExitPuzzle>();
            var real=GameObject.Find("RealityWorld");var settings=new SerializedObject(rules);var pairs=settings.FindProperty("colors");
            await CandleInteractionCheck.RunAsync();WandPickupCheck.Run();await CandleColorPickerCheck.RunAsync();
            var wardrobe=real.GetComponentInChildren<CandleWardrobePuzzle>();var wardrobeSettings=new SerializedObject(wardrobe);
            var candles=Enumerable.Range(0,4).Select(i=>(CandleToggle)wardrobeSettings.FindProperty("candles").GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            var initial=new[]{CandleFlameColor.Green,CandleFlameColor.Red,CandleFlameColor.Yellow,CandleFlameColor.Purple};
            for(int i=0;i<4;i++)candles[i].SetLinkedState(true,initial[i]);
            await WaitUntil(()=>wardrobe.IsSolved,"Wardrobe must still solve.");await Task.Delay(900);
            var orb=real.GetComponentInChildren<CrystalOrbPickup>();Require(orb.PickUp(inventory),"Orb pickup must work.");
            var travelSettings=new SerializedObject(travel);var dream=(Transform)travelSettings.FindProperty("crystalWorld").objectReferenceValue;var realRoot=(Transform)travelSettings.FindProperty("realityWorld").objectReferenceValue;
            for(int i=0;i<4;i++)Require(exit.Crystals[i].IsLit&&exit.Crystals[i].FlameColor==initial[i],"Outside candle changes must immediately update inactive inside crystals.");
            Vector3 entry=player.transform.position;Quaternion entryRotation=player.transform.rotation,entryView=player.ViewRotation;
            Require(inventory.UseOrb(),"Orb entry must work.");
            Require(Quaternion.Angle(player.transform.rotation,entryRotation)<0.01f&&Quaternion.Angle(player.ViewRotation,entryView)<0.01f,"Entry must not force camera movement.");
            Require(!exit.IsUnlocked&&!exit.IsChecking,"Entry must not submit or unlock the door.");
            var interaction=dream.GetComponentsInChildren<ExitDoorInteraction>(true).Single();
            Require(interaction.CanInteract,"Door collider interaction must be enabled inside.");interaction.Interact();
            Require(exit.IsChecking&&!exit.IsUnlocked,"Wrong door submission must not unlock.");
            Require(exit.SubmittedColor(0)==initial[0],"Door UI must capture current crystal colors.");
            candles[0].SetLinkedState(true,CandleFlameColor.Red);Require(exit.SubmittedColor(0)==initial[0],"Submission UI must keep the submitted snapshot.");
            await WaitUntil(()=>!exit.IsChecking,"Wrong submission must finish.");
            Require(Quaternion.Angle(player.transform.rotation,entryRotation)<0.01f&&Quaternion.Angle(player.ViewRotation,entryView)<0.01f,"Door submission must not control camera.");
            inventory.SelectSlot(1);var picker=player.GetComponent<CandleColorPicker>();int wallCandles=0;
            var roomCenter=dream.TransformPoint(new Vector3(-2.5f,1.4f,0));
            for(int i=0;i<pairs.arraySize;i++)
            {
                var pair=pairs.GetArrayElementAtIndex(i);var outside=(CandleToggle)pair.FindPropertyRelative("reality").objectReferenceValue;var inside=(CandleToggle)pair.FindPropertyRelative("crystal").objectReferenceValue;
                bool wallPair=!new SerializedObject(outside).FindProperty("interactable").boolValue&&new SerializedObject(inside).FindProperty("interactable").boolValue;
                if(!wallPair || realRoot.InverseTransformPoint(outside.transform.position).x < -5.2f)continue;
                wallCandles++;
                var body=inside.transform.Find("Linked Candle Model").GetComponentInChildren<MeshRenderer>();var center=body.bounds.center;var direction=(roomCenter-center).normalized;
                Physics.SyncTransforms();Require(Physics.Raycast(center+direction*0.6f,-direction,out var hit,0.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<CandleToggle>()==inside,"Visible wall candle must be selectable by raycast.");
                if(inside.IsLit)inside.Interact(player.HoldingWand);
                Require(!outside.IsLit,"Extinguishing inside wall candle must immediately switch outside crystal off.");
                var color=wallCandles==1?CandleFlameColor.Purple:CandleFlameColor.Green;
                picker.BeginSelection(inside);Require(picker.IsOpen,"Wall candle must open real color selection.");picker.Choose(color);
                Require(outside.IsLit&&outside.FlameColor==color,"Real picker choice must immediately color outside crystal.");
                var glow=new SerializedObject(outside).FindProperty("glowRenderers");Require(glow.arraySize>0,"Outside crystal must have visible glow renderers.");
                for(int n=0;n<glow.arraySize;n++)
                {
                    var renderer=(Renderer)glow.GetArrayElementAtIndex(n).objectReferenceValue;var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
                    Require(block.GetColor("_Color")==CandleToggle.GetFlameColor(color)&&block.GetColor("_EmissionColor")==CandleToggle.GetFlameColor(color)*1.8f,"Outside crystal material and emission must update immediately.");
                }
                outside.SetLinkedState(false,CandleFlameColor.Red);Require(!inside.IsLit&&inside.FlameColor==CandleFlameColor.Red,"Reverse color synchronization must also be immediate.");
                inside.LightWithColor(color);
            }
            Require(wallCandles==2,"Both wall candle/crystal pairs must be verified.");
            Require(!dream.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Exit Seal ")),"Physical door cubes must be removed.");
            var objects=settings.FindProperty("objects");var first=objects.GetArrayElementAtIndex(0);var a=(Transform)first.FindPropertyRelative("reality").objectReferenceValue;var b=(Transform)first.FindPropertyRelative("crystal").objectReferenceValue;
            var saved=a.localPosition;b.localPosition+=new Vector3(0.1f,0,0.2f);rules.Synchronize();Require(a.localPosition==b.localPosition,"Inside movement must sync outward.");a.localPosition=saved;rules.Synchronize();Require(b.localPosition==saved,"Outside movement must sync inward.");
            var answer=new[]{CandleFlameColor.Yellow,CandleFlameColor.Purple,CandleFlameColor.Red,CandleFlameColor.Green};
            for(int i=0;i<4;i++){candles[i].SetLinkedState(true,answer[i]);Require(exit.Crystals[i].FlameColor==answer[i],"Each target crystal must change in the same call as its candle.");}
            await Task.Delay(150);Require(!exit.IsUnlocked,"Correct colors alone must not open the door.");
            var doorSettings=new SerializedObject(exit);var left=(Transform)doorSettings.FindProperty("leftDoorPivot").objectReferenceValue;var right=(Transform)doorSettings.FindProperty("rightDoorPivot").objectReferenceValue;
            var leftClosed=left.localRotation;var rightClosed=right.localRotation;var parentRotation=left.parent.localRotation;
            interaction.Interact();Require(exit.IsUnlocked&&exit.IsChecking,"Correct door interaction must unlock.");
            for(int i=0;i<4;i++)Require(exit.SubmittedColor(i)==answer[i],"Door UI must show all four crystal colors.");
            var freeRotation=player.transform.rotation*Quaternion.Euler(0,12,0);var freeView=Quaternion.Euler(8,0,0);player.Teleport(player.transform.position+new Vector3(0.2f,0,0.2f),freeRotation,freeView);
            await WaitUntil(()=>!exit.IsChecking,"Door opening must finish.");
            Require(Quaternion.Angle(player.transform.rotation,freeRotation)<0.01f&&Quaternion.Angle(player.ViewRotation,freeView)<0.01f,"Player camera must remain free during door opening.");
            Require(Quaternion.Angle(left.localRotation,leftClosed*Quaternion.Euler(0,100,0))<0.1f&&Quaternion.Angle(right.localRotation,rightClosed*Quaternion.Euler(0,-100,0))<0.1f&&Quaternion.Angle(left.parent.localRotation,parentRotation)<0.01f,"Only authored door pivots must rotate.");
            var wall=(GameObject)doorSettings.FindProperty("closedWall").objectReferenceValue;var passage=(GameObject)doorSettings.FindProperty("openPassage").objectReferenceValue;var goal=(GameObject)doorSettings.FindProperty("exitTrigger").objectReferenceValue;
            Require(!wall.activeSelf&&passage.activeSelf&&(goal==null||goal.activeSelf),"Outside wall must become an open passage.");
            var goalTransform=goal!=null?goal.transform:realRoot.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Old escape goal (disabled)");
            Physics.SyncTransforms();Vector3 passageCenter=goalTransform.position+goalTransform.forward*1.2f;
            Require(!Physics.Raycast(passageCenter+goalTransform.forward*0.6f,-goalTransform.forward,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Reality passage must be clear.");
            Vector3 insideCenter=passageCenter+dream.position-realRoot.position;
            bool insideBlocked=Physics.Raycast(insideCenter+goalTransform.forward*0.6f,-goalTransform.forward,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Require(dream.Find("Dream room boundary")!=null?insideBlocked:!insideBlocked,"Inside exit boundary must match the room layout.");
            inventory.SelectSlot(2);Require(inventory.UseOrb(),"Return must work.");Require(Vector3.Distance(player.transform.position,entry)<0.02f&&Quaternion.Angle(player.transform.rotation,entryRotation)<0.1f&&Quaternion.Angle(player.ViewRotation,entryView)<0.1f,"Return after moving inside must restore entry pose.");
            var camera=player.GetComponentInChildren<Camera>();
            var crystalPair=Enumerable.Range(0,pairs.arraySize).Select(i=>pairs.GetArrayElementAtIndex(i)).Last(p=>{var c=(CandleToggle)p.FindPropertyRelative("reality").objectReferenceValue;return realRoot.InverseTransformPoint(c.transform.position).x> -5.2f&&!new SerializedObject(c).FindProperty("interactable").boolValue;});var display=(CandleToggle)crystalPair.FindPropertyRelative("reality").objectReferenceValue;
            var delta=display.transform.position+Vector3.up*0.1f-camera.transform.position;var flat=new Vector3(delta.x,0,delta.z);player.Teleport(player.transform.position,Quaternion.LookRotation(flat),Quaternion.Euler(-Mathf.Atan2(delta.y,flat.magnitude)*Mathf.Rad2Deg,0,0));Capture(camera,"Backups/WorldRules-immediate-crystal-preview.png");
            exit.Escape(player);Require(goal!=null?exit.HasEscaped:!exit.HasEscaped,"Escape must require a configured final goal.");
            File.AppendAllText(Result,"WORLD_RULES_CHECK_PASSED\nExisting puzzle regressions; two wall-candle raycasts and actual picker flows; immediate color/emission updates both ways; free entry/door camera; no physical seal cubes; explicit door submission snapshot; authored pivots; reality passage; dream room boundary; return pose; final-goal guard.\n");Debug.Log("WORLD_RULES_CHECK_PASSED");
        }
        catch(Exception e){File.AppendAllText(Result,"WORLD_RULES_CHECK_FAILED\n"+e);Debug.LogException(e);}
        finally{checking=false;EditorApplication.isPlaying=false;if(SessionState.GetBool("WorldRulesExit",false)){SessionState.SetBool("WorldRulesExit",false);bool ok=File.ReadAllText(Result).Contains("WORLD_RULES_CHECK_PASSED");EditorApplication.delayCall+=()=>EditorApplication.Exit(ok?0:1);}}
    }
}
