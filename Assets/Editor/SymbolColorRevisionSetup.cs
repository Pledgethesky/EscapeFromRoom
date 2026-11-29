using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SymbolColorRevisionSetup
{
    private static T[] Read<T>(UnityEngine.Object o,string key) where T:UnityEngine.Object{var p=new SerializedObject(o).FindProperty(key);return Enumerable.Range(0,p.arraySize).Select(i=>(T)p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();}
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();var puzzle=player.GetComponent<SecondRoomPuzzle>();var travel=player.GetComponent<CrystalWorldTravel>();var dream=(Transform)new SerializedObject(travel).FindProperty("crystalWorld").objectReferenceValue;
        var clue=dream.GetComponentsInChildren<WardrobeAngleClue>(true).Single();var fragments=Read<Renderer>(clue,"fragments");var glyphs=Read<CandleToggle>(puzzle,"receivingCandles");string[] names={"Sun","Moon","Star","Eye"};int[] atlas={1,0,2,3};
        for(int i=0;i<4;i++)
        {
            var door=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Door inset glyph "+atlas[i]+".mat");fragments[i].sharedMaterial=door;fragments[i].gameObject.name="Door inset "+names[i];
            string path="Assets/Materials/Receiver wall glyph "+atlas[i]+".mat";var wall=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(wall==null){wall=new Material(door);wall.name="Receiver wall glyph "+atlas[i];wall.SetColor("_Color",new Color(.5f,.4f,.26f));AssetDatabase.CreateAsset(wall,path);}
            var target=glyphs[i].GetComponentsInChildren<MeshRenderer>(true).Single();target.sharedMaterial=wall;target.gameObject.name=names[i]+" wall inscription";
        }
        var settings=new SerializedObject(puzzle);var colors=settings.FindProperty("requiredColors");colors.arraySize=4;for(int i=0;i<4;i++)colors.GetArrayElementAtIndex(i).enumValueIndex=(int)SymbolColorRules.InDoorOrder[i];settings.ApplyModifiedPropertiesWithoutUndo();
        var viewer=dream.Find("Second Room/Light apparatus journal").GetComponent<BookHintViewer>();var vs=new SerializedObject(viewer);var pages=vs.FindProperty("pages");pages.arraySize=2;for(int i=0;i<2;i++)pages.GetArrayElementAtIndex(i).objectReferenceValue=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Hints/PuzzleSetV1/r1-0"+(i+1)+".png");
        vs.FindProperty("textHint").stringValue="빛과 그림자의 봉인\n\n"+SymbolColorRules.Legend+"\n두 세계에서 같은 문양은 같은 빛을 따른다.\n촛불의 색을 맞춰 네 문양에 빛을 보내라.\n\n방이 깨어나면 해와 눈의 빛만 남겨라.\n달과 별의 길은 천으로 가려라.\n\n깃발은 E를 눌러 바닥을 따라 옮긴다.\n이곳의 천은 바깥에서 보이지 않아도 빛을 가린다.";vs.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);if(!EditorSceneManager.SaveScene(player.gameObject.scene))throw new IOException("Could not save mapped symbols");AssetDatabase.SaveAssets();VisualPolishCheck.RunInstalled();
    }
}
