using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CrystalWorldSetupCheck
{
    private static bool checking;
    private const string Request = "Temp/CrystalWorldSetup.request";
    private const string Result = "Backups/CrystalWorld-check-result.txt";
    static CrystalWorldSetupCheck()
    {
        EditorApplication.delayCall += ProcessRequest;
        EditorApplication.playModeStateChanged += OnPlay;
        EditorApplication.update += () => { if (checking && EditorApplication.isPlaying && EditorApplication.isPaused) EditorApplication.isPaused = false; };
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void SetObject(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var settings = new SerializedObject(target);
        settings.FindProperty(field).objectReferenceValue = value;
        settings.ApplyModifiedProperties();
    }
    private static Material CreateMaterial(string name, bool glass)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var material = new Material(Shader.Find("Standard")) { name = name };
        material.SetFloat("_Metallic", 0); material.SetFloat("_Glossiness", 0.95f);
        material.color = glass ? new Color(0.35f, 0.7f, 1f, 0.28f) : new Color(0.2f, 0.8f, 1f);
        if (glass)
        {
            material.SetFloat("_Mode", 3); material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0); material.EnableKeyword("_ALPHAPREMULTIPLY_ON"); material.renderQueue = 3000;
        }
        else { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", new Color(0.15f, 0.8f, 1f) * 2f); }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
    private static GameObject CreateOrb(string name, Transform parent, Vector3 position, float diameter, bool held, Material glass, Material core)
    {
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere); orb.name = name;
        Undo.RegisterCreatedObjectUndo(orb, "Create crystal orb");
        orb.transform.SetParent(parent, false); orb.transform.localPosition = position; orb.transform.localScale = Vector3.one * diameter;
        orb.GetComponent<Renderer>().sharedMaterial = glass;
        if (held) Undo.DestroyObjectImmediate(orb.GetComponent<Collider>());
        var center = GameObject.CreatePrimitive(PrimitiveType.Sphere); center.name = "Glowing Core";
        center.transform.SetParent(orb.transform, false); center.transform.localScale = Vector3.one * 0.32f;
        center.GetComponent<Renderer>().sharedMaterial = core; UnityEngine.Object.DestroyImmediate(center.GetComponent<Collider>());
        var lightObject = new GameObject("Orb Glow"); lightObject.transform.SetParent(orb.transform, false);
        var light = lightObject.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(0.3f,0.7f,1f); light.range = 0.7f; light.intensity = 0.4f;
        return orb;
    }
    private static void ProcessRequest()
    {
        if (!File.Exists(Request)) return;
        File.Delete(Request);
        try { Configure(); Run(); }
        catch (Exception e) { File.WriteAllText(Result, "CRYSTAL_WORLD_SETUP_FAILED\n" + e); Debug.LogException(e); }
    }
    [MenuItem("Tools/Escape Room/Configure crystal world")]
    public static void Configure()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play mode first.");
        var scene = SceneManager.GetActiveScene();
        Require(scene.path == "Assets/Scenes/SampleScene.unity" && !scene.isDirty, "Save SampleScene first.");
        Require(GameObject.Find("RealityWorld") == null, "Crystal world is already configured.");
        // Reload the saved scene so an earlier external scene restore is included.
        scene = EditorSceneManager.OpenScene(scene.path);
        string backupDir = Path.GetFullPath("Backups"); Directory.CreateDirectory(backupDir);
        string backup = Path.Combine(backupDir, "SampleScene-before-crystal-items-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".unity");
        File.Copy(scene.path, backup, false);
        var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
        Require(player != null, "Player is missing.");
        var playerSettings = new SerializedObject(player);
        var heldWand = (GameObject)playerSettings.FindProperty("heldWand").objectReferenceValue;
        var view = (Transform)playerSettings.FindProperty("view").objectReferenceValue;
        var wardrobe = GameObject.Find("dfk_wardrobe_01");
        var wardrobePuzzle = UnityEngine.Object.FindFirstObjectByType<CandleWardrobePuzzle>();
        Require(heldWand != null && view != null && wardrobe != null && wardrobePuzzle != null, "Existing item and wardrobe wiring is required.");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        var glass = CreateMaterial("CrystalOrbGlass", true); var core = CreateMaterial("CrystalOrbCore", false);
        Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Add crystal orb item and world");
        try
        {
            var originalRoots = scene.GetRootGameObjects().Where(g => g != player.gameObject).ToArray();
            var reality = new GameObject("RealityWorld"); Undo.RegisterCreatedObjectUndo(reality, "Group reality room");
            foreach (var root in originalRoots) Undo.SetTransformParent(root.transform, reality.transform, "Preserve room layout");
            var orb = CreateOrb("CrystalOrbPickup", wardrobe.transform, new Vector3(0f,0.9f,0.04f), 0.22f, false, glass, core);
            var pickup = Undo.AddComponent<CrystalOrbPickup>(orb); SetObject(pickup, "wardrobePuzzle", wardrobePuzzle);
            var dream = UnityEngine.Object.Instantiate(reality); dream.name = "CrystalWorld"; dream.transform.position = new Vector3(300,0,0);
            Undo.RegisterCreatedObjectUndo(dream, "Create crystal room");
            foreach (var p in dream.GetComponentsInChildren<WandPickup>(true)) p.gameObject.SetActive(false);
            foreach (var p in dream.GetComponentsInChildren<CrystalOrbPickup>(true)) p.gameObject.SetActive(false);
            foreach (var p in dream.GetComponentsInChildren<CandleDrawerPuzzle>(true)) p.enabled = false;
            foreach (var p in dream.GetComponentsInChildren<CandleWardrobePuzzle>(true)) p.enabled = false;
            foreach (var candle in dream.GetComponentsInChildren<CandleToggle>(true)) SetObject(candle, "puzzle", null);
            foreach (var light in dream.GetComponentsInChildren<Light>(true))
                if (light.GetComponentInParent<CandleToggle>() == null) light.color = Color.Lerp(light.color, new Color(0.35f,0.55f,1f), 0.7f);
            var dreamFill = new GameObject("Dream Fill Light"); dreamFill.transform.SetParent(dream.transform, false); dreamFill.transform.localPosition = new Vector3(-2.5f,2.5f,0);
            var fill = dreamFill.AddComponent<Light>(); fill.type = LightType.Point; fill.color = new Color(0.38f,0.28f,1f); fill.range = 16; fill.intensity = 0.8f;
            dream.SetActive(false);
            var heldOrb = CreateOrb("HeldCrystalOrb", view, new Vector3(0.28f,-0.22f,0.52f), 0.19f, true, glass, core); heldOrb.SetActive(false);
            var inventory = player.GetComponent<PlayerInventory>() ?? Undo.AddComponent<PlayerInventory>(player.gameObject);
            var travel = player.GetComponent<CrystalWorldTravel>() ?? Undo.AddComponent<CrystalWorldTravel>(player.gameObject);
            SetObject(inventory, "heldWand", heldWand); SetObject(inventory, "heldOrb", heldOrb); SetObject(inventory, "travel", travel);
            SetObject(travel, "realityWorld", reality.transform); SetObject(travel, "crystalWorld", dream.transform);
            var effect = view.GetComponent<CrystalVisionEffect>() ?? Undo.AddComponent<CrystalVisionEffect>(view.gameObject);
            SetObject(effect, "travel", travel); SetObject(effect, "effectShader", AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/CrystalVision.shader"));
            Require(new SerializedObject(effect).FindProperty("effectShader").objectReferenceValue != null, "Crystal shader was not imported.");
            Undo.CollapseUndoOperations(undo); EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene), "Scene save failed.");
            AssetDatabase.SaveAssets();
            File.WriteAllText(Result, "CRYSTAL_WORLD_CONFIGURED\nBackup: " + backup + "\nWaiting for Play mode checks.\n");
            Debug.Log("CRYSTAL_WORLD_CONFIGURED: " + backup);
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }
    public static void RunFromCommandLine() { EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity"); if (GameObject.Find("RealityWorld") == null) Configure(); SessionState.SetBool("CrystalCheckExit", true); Run(); }
    [MenuItem("Tools/Escape Room/Check crystal items and travel")]
    public static void Run() { SessionState.SetBool("CrystalItemsCheck", true); EditorApplication.isPlaying = true; }
    private static void Capture(Camera camera, string path)
    {
        var target = RenderTexture.GetTemporary(1280,720,24); var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
        try { camera.targetTexture = target; camera.Render(); RenderTexture.active = target; image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply(); File.WriteAllBytes(path,image.EncodeToPNG()); }
        finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; RenderTexture.ReleaseTemporary(target); UnityEngine.Object.Destroy(image); }
    }
    private static async void OnPlay(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("CrystalItemsCheck", false)) return;
        SessionState.SetBool("CrystalItemsCheck", false);
        checking = true;
        try
        {
            Application.runInBackground = true; EditorApplication.isPaused = false;
            await Task.Delay(1200);
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
            var inventory = player.GetComponent<PlayerInventory>(); var travel = player.GetComponent<CrystalWorldTravel>();
            var pickup = GameObject.Find("RealityWorld").GetComponentInChildren<CrystalOrbPickup>();
            Require(!inventory.HasWand && !inventory.HasOrb && !inventory.SelectSlot(2), "Items must require acquisition.");
            Require(!pickup.PickUp(inventory), "Closed wardrobe must block orb pickup.");
            Debug.Log($"CRYSTAL_TEST_BEFORE: frame={Time.frameCount} scale={Time.timeScale} paused={EditorApplication.isPaused}");
            await CandleInteractionCheck.RunAsync();
            WandPickupCheck.Run();
            Require(inventory.HasWand && player.HoldingWand, "Wand pickup must equip slot one.");
            await CandleColorPickerCheck.RunAsync();
            var puzzle = GameObject.Find("RealityWorld").GetComponentInChildren<CandleWardrobePuzzle>();
            var settings = new SerializedObject(puzzle);
            var answer = new[] { CandleFlameColor.Green,CandleFlameColor.Red,CandleFlameColor.Yellow,CandleFlameColor.Purple };
            for (int i=0;i<4;i++) { var candle=(CandleToggle)settings.FindProperty("candles").GetArrayElementAtIndex(i).objectReferenceValue; candle.SetLit(false); candle.LightWithColor(answer[i]); }
            await Task.Delay(1100);
            Require(puzzle.IsSolved && pickup.PickUp(inventory) && inventory.HoldingOrb && !player.HoldingWand, "Solved wardrobe must grant and equip orb.");
            Require(inventory.SelectSlot(1) && player.HoldingWand && inventory.HasOrb, "Slot one must retain orb ownership.");
            Require(inventory.SelectSlot(2) && !player.HoldingWand, "Slot two must hide wand.");
            var before=player.transform.position; var rotation=player.transform.rotation; var view=player.ViewRotation;
            bool fog=RenderSettings.fog; Color fogColor=RenderSettings.fogColor;
            var camera=player.GetComponentInChildren<Camera>();
            Capture(camera, "Backups/CrystalWorld-outside-preview.png");
            Require(inventory.UseOrb() && travel.IsInside, "Equipped orb must enter crystal world.");
            await Task.Delay(300);
            Require(Vector3.Distance(player.transform.position,before+Vector3.right*300)<0.1f, "Travel must preserve matching room position.");
            var effect=camera.GetComponent<CrystalVisionEffect>(); Require(effect.IsSupported && effect.IsEffectActive, "Dream blur shader must be supported and enabled.");
            Capture(camera, "Backups/CrystalWorld-inside-preview.png");
            Require(inventory.SelectSlot(1) && player.HoldingWand && travel.IsInside, "Wand must remain usable inside.");
            inventory.SelectSlot(2); Require(inventory.UseOrb() && !travel.IsInside, "Orb must return outside.");
            Require(Vector3.Distance(player.transform.position,before)<0.02f && Quaternion.Angle(rotation,player.transform.rotation)<0.1f && Quaternion.Angle(view,player.ViewRotation)<0.1f, "Return position and view must be restored.");
            Require(RenderSettings.fog==fog && RenderSettings.fogColor==fogColor && !effect.IsEffectActive, "Reality rendering must be restored.");
            Require(inventory.UseOrb() && inventory.UseOrb(), "Repeated round trips must work.");
            File.AppendAllText(Result, "CRYSTAL_ITEMS_CHECK_PASSED\nExisting drawer/wand/color checks; locked pickup; wardrobe solve; slots; travel; return pose; shader; fog restoration; repeat trips.\n");
            Debug.Log("CRYSTAL_ITEMS_CHECK_PASSED");
        }
        catch (Exception e) { string details=$"\nframe={Time.frameCount} scale={Time.timeScale} paused={EditorApplication.isPaused}\n"; foreach(var p in UnityEngine.Object.FindObjectsByType<CandleDrawerPuzzle>(FindObjectsSortMode.None)) details += $"{p.name} enabled={p.enabled} active={p.gameObject.activeInHierarchy} reset={p.IsResetting} solved={p.IsSolved}\n"; File.AppendAllText(Result, "CRYSTAL_ITEMS_CHECK_FAILED\n"+e+details); Debug.LogError(details); Debug.LogException(e); }
        finally { checking = false; EditorApplication.isPlaying=false; if (Application.isBatchMode || SessionState.GetBool("CrystalCheckExit", false)) { SessionState.SetBool("CrystalCheckExit", false); bool passed=File.ReadAllText(Result).Contains("CRYSTAL_ITEMS_CHECK_PASSED"); EditorApplication.delayCall += () => EditorApplication.Exit(passed ? 0 : 1); } }
    }
}
