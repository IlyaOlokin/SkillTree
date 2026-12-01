using UnityEditor;
using UnityEditor.UI;

[CustomEditor(typeof(InterfaceActionButton))]
[CanEditMultipleObjects]
public sealed class InterfaceActionButtonEditor : ButtonEditor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("disabledTint"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("tintGraphics"));
        serializedObject.ApplyModifiedProperties();
    }
}
