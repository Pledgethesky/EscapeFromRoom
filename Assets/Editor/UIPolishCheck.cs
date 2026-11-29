using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class UIPolishCheck
{
    private const string Result="Backups/UI-polish-check.txt";
    private static bool checking;
    static UIPolishCheck(){EditorApplication.playModeStateChanged+=OnPlay;EditorApplication.update+=()=>{if(checking&&EditorApplication.isPlaying&&EditorApplication.isPaused)EditorApplication.isPaused=false;};}
    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    public static void Run()
    {
        Directory.CreateDirectory("Backups");File.WriteAllText(Result,"RUNNING\n");EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var window=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));window.Show();window.Focus();
        checking=true;SessionState.SetBool("UIPolishCheck",true);EditorApplication.isPlaying=true;
    }
    private static async void OnPlay(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("UIPolishCheck",false))return;
        checking=true;SessionState.SetBool("UIPolishCheck",false);bool ok=false;
        try
        {
            Application.runInBackground=true;await Task.Delay(1000);
            var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var inventory=player.GetComponent<PlayerInventory>();var picker=player.GetComponent<CandleColorPicker>();
            Require(!inventory.SelectSlot(1)&&!inventory.SelectSlot(2),"Unacquired slots must remain unavailable.");inventory.AcquireWand();Require(player.HoldingWand,"Wand slot must equip the wand.");inventory.AcquireOrb();Require(inventory.HoldingOrb&&!player.HoldingWand,"Orb slot must hide the wand.");inventory.SelectSlot(1);
            await CandleColorPickerCheck.RunAsync();
            foreach(CandleFlameColor color in Enum.GetValues(typeof(CandleFlameColor))){var t=EscapeUI.LightTexture(color);Require(t.GetPixel(0,0).a<.01f&&t.GetPixel(64,64).a>.95f,"Color lights must have transparent corners and a solid center.");}
            Require(EscapeUI.ItemIcon(false).width==192&&EscapeUI.ItemIcon(true).width==192,"Both inventory icons must render.");
            var camera=player.GetComponentInChildren<Camera>();var target=new Vector3(-10.5f,1.1f,2.1f);var delta=target-new Vector3(-10.5f,1.6f,-1.2f);player.Teleport(new Vector3(-10.5f,0,-1.2f),Quaternion.identity,Quaternion.Euler(-Mathf.Atan2(delta.y,delta.z)*Mathf.Rad2Deg,0,0));
            // Batch editors have no input focus. Render the same HUD method for its visual capture.
            var preview=player.gameObject.AddComponent<UIPolishPreviewOverlay>();
            preview.Draw=()=>{if(!player.CanUseItems)inventory.SendMessage("DrawHUD",SendMessageOptions.RequireReceiver);};
            Cursor.lockState=CursorLockMode.Locked;await Capture("Backups/UI-inventory-preview.png");preview.Draw=null;
            var candle=UnityEngine.Object.FindObjectsByType<CandleToggle>(FindObjectsSortMode.None).First(c=>c.CanInteract(true));candle.SetLit(false);picker.BeginSelection(candle);
            await Capture("Backups/UI-color-picker-preview.png");
            float paused=Time.timeScale;Require(paused==0&&picker.IsOpen,"Picker capture must show an open modal.");
            if(Keyboard.current==null)InputSystem.AddDevice<Keyboard>();InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Escape));await Task.Delay(150);Require(!picker.IsOpen&&!candle.IsLit&&Time.timeScale>0,"Escape must cancel color choice and restore time.");InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(100);
            picker.BeginSelection(candle);picker.Choose(CandleFlameColor.Purple);Require(picker.BlocksInput,"Modal closing frame must suppress inventory input.");await Task.Delay(100);Require(!picker.BlocksInput,"Inventory input must resume after the closing frame.");
            var book=UnityEngine.Object.FindObjectsByType<BookHintViewer>(FindObjectsSortMode.None).First(b=>{var so=new SerializedObject(b);return so.FindProperty("firstHint").objectReferenceValue!=null;});
            float speed=Time.timeScale;player.ReadBook(book);Require(book.IsOpen&&book.Page==0&&Time.timeScale==0,"Book must open and pause.");book.NextPage();Require(book.Page==1,"Next page must work.");book.PreviousPage();Require(book.Page==0,"Previous page must work.");
            await Capture("Backups/UI-book-preview.png");book.Close();Require(Time.timeScale==speed,"Closing the book must restore time.");player.ReadBook(book);book.enabled=false;Require(!book.IsOpen&&Time.timeScale==speed,"Disabling a book must release its pause.");book.enabled=true;
            inventory.SelectSlot(2);player.Teleport(new Vector3(-6.5f,0,-1.25f),Quaternion.identity,Quaternion.identity);Require(!inventory.UseOrb()&&!player.GetComponent<CrystalWorldTravel>().IsInside,"Corridor restriction must survive the UI revision.");
            player.Teleport(new Vector3(-2,0,0),Quaternion.identity,Quaternion.identity);Require(inventory.UseOrb(),"Room entry must remain available.");
            var exit=player.GetComponent<WorldExitPuzzle>();foreach(var crystal in exit.Crystals)crystal.SetLinkedState(false,CandleFlameColor.Yellow);exit.Submit();
            Require(exit.IsChecking&&!exit.IsUnlocked,"Wrong input must show the seal feedback without unlocking.");
            preview.Draw=()=>{if(!player.CanUseItems)inventory.SendMessage("DrawHUD",SendMessageOptions.RequireReceiver);};
            await Capture("Backups/UI-seal-preview.png");preview.Draw=null;Require(inventory.UseOrb(),"Return must remain available during seal feedback.");
            File.AppendAllText(Result,"UI_POLISH_PASSED\nSlots and models; four flame gradients; pause/resume; keyboard Escape cancellation; close-frame input guard; book paging and cleanup; corridor guard; icon and light transparency; four runtime screenshots.\n");ok=true;
        }
        catch(Exception e){File.AppendAllText(Result,"FAILED\n"+e);Debug.LogException(e);}
        finally{checking=false;EditorApplication.isPlaying=false;EditorApplication.delayCall+=()=>EditorApplication.Exit(ok?0:1);}
    }
    private static async Task Capture(string path)
    {
        await Task.Delay(500);var image=ScreenCapture.CaptureScreenshotAsTexture();Require(image!=null&&image.width>100,"Game view screenshot unavailable.");File.WriteAllBytes(path,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
    }
}

public sealed class UIPolishPreviewOverlay:MonoBehaviour
{
    public Action Draw;
    private void OnGUI(){Draw?.Invoke();}
}
