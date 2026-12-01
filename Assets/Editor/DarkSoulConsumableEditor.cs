using Items;
using SkillTree;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DarkSoulConsumableDefinition))]
public sealed class DarkSoulConsumableEditor : Editor
{
    private SerializedProperty _targetNodeId;
    private string _resolvedId;
    private Node _resolvedNode;
    private string _assignmentError;

    private void OnEnable()
    {
        _targetNodeId = serializedObject.FindProperty("targetNodeId");
        EditorApplication.hierarchyChanged += InvalidateTarget;
    }

    private void OnDisable()
    {
        EditorApplication.hierarchyChanged -= InvalidateTarget;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "targetNodeId");

        string targetId = _targetNodeId.stringValue;
        if (_resolvedId != targetId)
        {
            _resolvedId = targetId;
            _resolvedNode = FindTargetNode(targetId);
        }

        EditorGUI.BeginChangeCheck();
        var node = (Node)EditorGUILayout.ObjectField("Target Node", _resolvedNode, typeof(Node), true);
        if (EditorGUI.EndChangeCheck())
        {
            _assignmentError = null;
            string nodeId = node != null ? node.ExplicitSaveId : string.Empty;
            if (node == null || FindTargetNode(nodeId) == node)
            {
                _targetNodeId.stringValue = nodeId;
                _resolvedId = nodeId;
                _resolvedNode = node;
            }
            else
            {
                _assignmentError = "Choose a node with a valid save ID connected to the scene's skill tree.";
            }
        }

        if (_assignmentError != null)
            EditorGUILayout.HelpBox(_assignmentError, MessageType.Warning);
        else if (_resolvedNode == null && !string.IsNullOrEmpty(_targetNodeId.stringValue))
            EditorGUILayout.HelpBox("The saved target is unavailable. Open its scene to view it.", MessageType.Info);

        serializedObject.ApplyModifiedProperties();
    }

    private void InvalidateTarget() => _resolvedId = null;

    private static Node FindTargetNode(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
            return null;

        foreach (MainSkillTree tree in FindObjectsByType<MainSkillTree>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            foreach (Node node in tree.EnumerateNodes())
            {
                if (node.ExplicitSaveId == nodeId)
                    return node;
            }
        }

        return null;
    }
}
