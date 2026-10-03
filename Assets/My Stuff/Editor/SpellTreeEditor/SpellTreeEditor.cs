using AgeOfEnlightenment.Spellcasting;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps the normal asset inspector useful while providing a focused entry point
/// for the route graph editor.
/// </summary>
[CustomEditor(typeof(SpellDefinitionSO))]
public class SpellTreeEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        using (new EditorGUI.DisabledScope(target == null))
        {
            if (GUILayout.Button("Open Spell Route Editor", GUILayout.Height(28)))
            {
                SpellTreeEditorWindow.OpenWindow((SpellDefinitionSO)target);
            }
        }
    }
}
