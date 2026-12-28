using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HexagonMapGenerator))]
public class HexagonMapGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var generator = (HexagonMapGenerator)target;
        
        using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(generator)))
        {
            if (GUILayout.Button("Generate Map / Renewal"))
                generator.GenerateMap();
            if (GUILayout.Button("Delect Tiles"))
                generator.ClearMap();
        }
    }
}