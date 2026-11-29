using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(SecondRoomPuzzle))]
public sealed class SecondRoomPuzzleEditor:Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();EditorGUILayout.Space();
        EditorGUILayout.HelpBox("받침 없이 벽에 부착된 수정·문양의 Transform, requiredColors, 그림자 정답과 깃발 이동량을 직접 조절할 수 있습니다.",MessageType.Info);
        if(GUILayout.Button("수정·문양·깃발 배치 동기화"))
        {
            var puzzle=(SecondRoomPuzzle)target;var transforms=puzzle.gameObject.scene.GetRootGameObjects();foreach(var root in transforms)Undo.RecordObjects(root.GetComponentsInChildren<Transform>(true),"Copy realm puzzle layout");
            puzzle.CopyRealityLayoutToCrystal();EditorSceneManager.MarkSceneDirty(puzzle.gameObject.scene);
        }
    }
}
