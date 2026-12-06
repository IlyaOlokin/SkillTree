using MenuTree;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MenuConnectionRenderer))]
public class MenuConnectionRendererEditor : Editor
{
    private void OnEnable()
    {
        // This Editor subscription is removed in OnDisable, not by a runtime initializer.
#pragma warning disable UDR0001
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
#pragma warning restore UDR0001
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    public override void OnInspectorGUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.LabelField("Inspector disabled during Play Mode");
            return;
        }

        DrawDefaultInspector();

        MenuConnectionRenderer component = (MenuConnectionRenderer)target;

        if (GUILayout.Button("Rebuild Connections Full Pipeline"))
        {
            component.RebuildConnectionsFullPipeline();
            GUIUtility.ExitGUI();
        }

        if (GUILayout.Button("Construct Splines"))
        {
            component.ConstructNodeConnections();
            GUIUtility.ExitGUI();
        }

        if (GUILayout.Button("Build Spline Mesh"))
        {
            component.BuildMesh();
            GUIUtility.ExitGUI();
        }

        if (GUILayout.Button("Remove Empty Connections"))
        {
            int removed = component.RemoveEmptyNodeConnections();
            Debug.Log($"Removed {removed} empty menu node connections.");
            GUIUtility.ExitGUI();
        }

        if (GUILayout.Button("Remove Duplicate Connections"))
        {
            int removed = component.RemoveDuplicateNodeConnections();
            Debug.Log($"Removed {removed} duplicate menu node connections.");
            GUIUtility.ExitGUI();
        }

        if (GUILayout.Button("Remove Unreferenced Children"))
        {
            int removed = component.RemoveUnreferencedConnectionChildren();
            Debug.Log($"Removed {removed} unreferenced child connection objects.");
            GUIUtility.ExitGUI();
        }

        if (GUILayout.Button("Strip Spline Connection Objects"))
        {
            int removed = component.StripSplineConnectionObjects();
            Debug.Log($"Stripped {removed} menu spline connection objects.", component);
            GUIUtility.ExitGUI();
        }

        if (GUILayout.Button("Force Create Spline Connection Objects"))
        {
            int created = component.ForceCreateSplineConnectionObjects();
            Debug.Log($"Created {created} menu spline connection objects from connection data.", component);
            GUIUtility.ExitGUI();
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
            Selection.activeObject = null;
    }
}
