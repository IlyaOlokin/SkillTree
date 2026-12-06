using System;
using System.Collections.Generic;
using System.Linq;
using MenuTree;
using SkillTree;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Visual;

[EditorTool("Skill Tree Tool")]
public class SkillTreeTool : EditorTool
{
    public SkillTreeToolConfig config;

    private Scene contextScene;
    private Scene previousActiveScene;
    private int loadedSceneCount = -1;
    private Transform hierarchySelection;
    private Component editingTree;
    private Component[] trees = Array.Empty<Component>();
    private string[] treeNames = Array.Empty<string>();
    private MenuConnectionRenderer menuRenderer;
    private Component selectedNode;
    private Component[] nodes = Array.Empty<Component>();
    private MenuNode[] menuPickNodes = Array.Empty<MenuNode>();
    private bool hierarchyDirty = true;
    private bool cacheDirty = true;
    private readonly List<(Component A, Component B)> connectionLines = new();
    private readonly List<(Component A, Component B)> asymmetricLines = new();
    private readonly HashSet<Component> corruptedNodes = new();
    private readonly HashSet<Component> asymmetricNodes = new();

    private MenuTreeController MenuTreeContext => editingTree as MenuTreeController;

    private GameObject CurrentPrefab
    {
        get
        {
            if (config == null)
                return null;

            if (MenuTreeContext != null)
                return config.menuNodePrefab;

            return config.nodePrefabs.Count > 0
                ? config.nodePrefabs[Mathf.Clamp(config.currentPrefabIndex, 0, config.nodePrefabs.Count - 1)]
                : null;
        }
    }

    private void OnEnable()
    {
        config = FindConfig();
        EditorApplication.hierarchyChanged += MarkHierarchyDirty;
        Undo.undoRedoPerformed += MarkHierarchyDirty;
        Selection.selectionChanged += SceneView.RepaintAll;
    }

    private void OnDisable()
    {
        EditorApplication.hierarchyChanged -= MarkHierarchyDirty;
        Undo.undoRedoPerformed -= MarkHierarchyDirty;
        Selection.selectionChanged -= SceneView.RepaintAll;
    }

    public override void OnActivated()
    {
        base.OnActivated();
        hierarchySelection = null;
        selectedNode = null;
        MarkHierarchyDirty();
        SceneView.RepaintAll();
    }

    private SkillTreeToolConfig FindConfig()
    {
        string[] guids = AssetDatabase.FindAssets("t:SkillTreeToolConfig");
        if (guids.Length == 0)
            return null;

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<SkillTreeToolConfig>(path);
    }

    public override void OnToolGUI(EditorWindow window)
    {
        if (window is not SceneView || EditorApplication.isPlayingOrWillChangePlaymode ||
            PrefabStageUtility.GetCurrentPrefabStage() != null)
            return;

        RefreshContext();
        if (trees.Length == 0 && CurrentPrefab == null)
            return;

        if (cacheDirty)
            RebuildCache();

        float panelHeight = trees.Length == 0 ? 34 : MenuTreeContext != null ? 76 : 55;
        Rect panel = new(44, 14, 278, panelHeight);
        DrawToolPanel(panel);
        HandleInput(panel);

        DrawConnections();
        DrawAsymmetricConnections();
        DrawNodeHighlights(corruptedNodes, Color.red, 0.8f);
        DrawNodeHighlights(asymmetricNodes, new Color(1f, 0.5f, 0f), 0.65f);
        DrawSelectedNodeHighlight();
    }

    private void RefreshContext()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        bool activeSceneChanged = previousActiveScene != activeScene;
        previousActiveScene = activeScene;

        Transform selection = Selection.activeTransform;
        bool selectionChanged = selection != hierarchySelection;
        hierarchySelection = selection;

        if (hierarchyDirty || activeSceneChanged || loadedSceneCount != SceneManager.sceneCount ||
            trees.Any(tree => tree == null))
        {
            RefreshTreeList();
        }

        bool hasEditingTree = editingTree != null && trees.Contains(editingTree);
        if (selection != null && (selectionChanged || !hasEditingTree))
        {
            Component selectedTree = FindOwningTree(selection);
            if (selectedTree != null && trees.Contains(selectedTree))
            {
                SetTree(selectedTree, activeScene);
                return;
            }
        }

        if (activeSceneChanged || !hasEditingTree)
        {
            Component fallback = trees.FirstOrDefault(tree => tree.gameObject.scene == activeScene);
            SetTree(fallback ?? trees.FirstOrDefault(), activeScene);
        }
    }

    private void RefreshTreeList()
    {
        loadedSceneCount = SceneManager.sceneCount;
        var available = new List<Component>();
        for (int i = 0; i < loadedSceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded)
                continue;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                available.AddRange(root.GetComponentsInChildren<MainSkillTree>(true));
                available.AddRange(root.GetComponentsInChildren<MenuTreeController>(true));
            }
        }

        trees = available.ToArray();
        bool labelScenes = trees.Select(tree => tree.gameObject.scene).Distinct().Skip(1).Any();
        treeNames = trees
            .Select(tree => labelScenes ? $"{tree.gameObject.scene.name} / {tree.name}" : tree.name)
            .ToArray();
        hierarchyDirty = false;
        cacheDirty = true;
    }

    private static Component FindOwningTree(Transform item)
    {
        MenuTreeController menu = item.GetComponentInParent<MenuTreeController>(true);
        return menu != null ? menu : item.GetComponentInParent<MainSkillTree>(true);
    }

    private void SetTree(Component tree, Scene fallbackScene)
    {
        Scene scene = tree != null ? tree.gameObject.scene : fallbackScene;
        if (ReferenceEquals(editingTree, tree) && contextScene == scene)
            return;

        editingTree = tree;
        contextScene = scene;
        selectedNode = null;
        cacheDirty = true;
    }

    private void SelectTree(Component tree)
    {
        SetTree(tree, SceneManager.GetActiveScene());
        hierarchySelection = tree.transform;
        Selection.activeGameObject = tree.gameObject;
        RebuildCache();
        SceneView.RepaintAll();
    }

    private void DrawToolPanel(Rect panel)
    {
        Handles.BeginGUI();
        GUI.Box(panel, GUIContent.none);
        Rect row = new(panel.x + 8, panel.y + 6, panel.width - 16, 18);

        if (trees.Length > 0)
        {
            int current = Array.IndexOf(trees, editingTree);
            int next = EditorGUI.Popup(row, current, treeNames);
            if (next != current && next >= 0 && next < trees.Length)
            {
                SelectTree(trees[next]);
            }

            row.y += 21;
        }

        GameObject prefab = CurrentPrefab;
        EditorGUI.LabelField(row, prefab != null ? prefab.name : "Assign a node prefab in Skill Tree Tool Config");
        if (MenuTreeContext != null)
        {
            row.y += 21;
            using (new EditorGUI.DisabledScope(menuRenderer == null))
            {
                if (GUI.Button(row, "Rebuild Connections Full Pipeline"))
                    menuRenderer.RebuildConnectionsFullPipeline();
            }
        }

        Handles.EndGUI();
    }

    private void HandleInput(Rect panel)
    {
        Event e = Event.current;
        if (HandlePrefabSwitchInput(e))
        {
            e.Use();
            return;
        }

        if (e.type == EventType.KeyDown &&
            (e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace))
        {
            if (DeleteSelectedNode())
                e.Use();
            return;
        }

        if (e.type != EventType.MouseDown || e.button != 0 || panel.Contains(e.mousePosition) ||
            !TryGetMouseWorldPosition(e.mousePosition, out Vector3 worldPos))
            return;

        Component node = GetNodeUnderMouse(worldPos);
        bool copyFromSelected = e.control || e.command;
        if (node != null)
            HandleNodeClick(node, copyFromSelected);
        else if (CurrentPrefab != null)
            CreateNode(worldPos, copyFromSelected, e.alt);

        e.Use();
        SceneView.RepaintAll();
    }

    private bool DeleteSelectedNode()
    {
        if (selectedNode == null)
            return false;

        Component nodeToDelete = selectedNode;
        MenuTreeController menuTree = MenuTreeContext;
        if (nodeToDelete is MenuNode menuNode && (menuNode.IsPersistentRoot || (menuTree != null && menuNode == menuTree.Root)))
        {
            Debug.LogWarning("The root of a menu tree cannot be deleted with Skill Tree Tool.", menuNode);
            return true;
        }

        selectedNode = null;
        foreach (Component node in nodes)
        {
            if (node != null && node != nodeToDelete)
                RemoveReference(node, "connectedNodes", nodeToDelete);
        }

        if (nodeToDelete is MenuNode && menuTree != null)
        {
            foreach (MenuVolumeZone zone in menuTree.GetComponentsInChildren<MenuVolumeZone>(true))
                RemoveReference(zone, "nodes", nodeToDelete);

            foreach (MenuLimitedZone zone in menuTree.GetComponentsInChildren<MenuLimitedZone>(true))
                RemoveReference(zone, "nodes", nodeToDelete);
        }

        Undo.DestroyObjectImmediate(nodeToDelete.gameObject);
        MarkHierarchyDirty();
        SceneView.RepaintAll();
        return true;
    }

    private static bool TryGetMouseWorldPosition(Vector2 mousePosition, out Vector3 worldPosition)
    {
        Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
        Plane plane = new(Vector3.forward, Vector3.zero);
        if (plane.Raycast(ray, out float distance))
        {
            worldPosition = ray.GetPoint(distance);
            return true;
        }

        worldPosition = default;
        return false;
    }

    private Component GetNodeUnderMouse(Vector3 worldPosition)
    {
        Component closest = null;
        float closestDistance = float.PositiveInfinity;
        Component[] candidates = MenuTreeContext != null ? menuPickNodes : nodes;
        foreach (Component node in candidates)
        {
            if (node == null || !node.gameObject.activeInHierarchy)
                continue;

            float distance = ((Vector2)(worldPosition - node.transform.position)).sqrMagnitude;
            if (distance >= closestDistance || !IsWithinPickRadius(node, worldPosition, distance))
                continue;

            closest = node;
            closestDistance = distance;
        }

        return closest;
    }

    private static bool IsWithinPickRadius(Component node, Vector3 worldPosition, float distance)
    {
        if (node is MenuNode && node.TryGetComponent(out CircleCollider2D circle))
        {
            Vector2 localPosition = node.transform.InverseTransformPoint(worldPosition);
            return (localPosition - circle.offset).sqrMagnitude <= circle.radius * circle.radius;
        }

        return distance <= 0.3f * 0.3f;
    }

    private void CreateNode(Vector3 position, bool copyFromSelected, bool snapToGrid)
    {
        if (snapToGrid)
            position = SnapPosition(position);

        Component newNode = CreateNodeFromPrefab(position);
        if (newNode == null)
            return;

        if (selectedNode != null)
        {
            if (copyFromSelected)
                CopyNodeData(selectedNode, newNode);

            Connect(selectedNode, newNode);
        }

        selectedNode = newNode;
        cacheDirty = true;
    }

    private static Vector3 SnapPosition(Vector3 position)
    {
        return new Vector3(
            Mathf.Round(position.x * 2f) / 2f,
            Mathf.Round(position.y * 2f) / 2f,
            position.z
        );
    }

    private static void CopyNodeData(Component source, Component target)
    {
        if (source is Node skillNode && target is Node skillTarget)
        {
            CopyModifiers(skillNode, skillTarget);
            CopyIcon(skillNode, skillTarget);
        }
        else if (source is MenuNode menuNode && target is MenuNode menuTarget)
        {
            CopyMenuNodePresentation(menuNode, menuTarget);
        }
    }

    private static void CopyModifiers(Node source, Node target)
    {
        Undo.RecordObject(target, "Copy Modifiers");

        target.Modifiers.Clear();
        foreach (Modifier modifier in source.Modifiers)
        {
            if (modifier != null)
                target.Modifiers.Add(modifier);
        }

        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        EditorUtility.SetDirty(target);
    }

    private static void CopyIcon(Node source, Node target)
    {
        NodeVisual sourceVisual = source.GetComponentInChildren<NodeVisual>(true);
        NodeVisual targetVisual = target.GetComponentInChildren<NodeVisual>(true);
        if (sourceVisual == null || targetVisual == null)
            return;

        Undo.RecordObject(targetVisual, "Copy Node Icon");
        targetVisual.NodeIcon = sourceVisual.NodeIcon;
        EditorUtility.SetDirty(targetVisual);
    }

    private static void CopyMenuNodePresentation(MenuNode source, MenuNode target)
    {
        var from = new SerializedObject(source);
        var to = new SerializedObject(target);
        var descriptions = from.FindProperty("tooltipDescriptions");
        var targetDescriptions = to.FindProperty("tooltipDescriptions");
        targetDescriptions.arraySize = descriptions.arraySize;
        for (int i = 0; i < descriptions.arraySize; i++)
            targetDescriptions.GetArrayElementAtIndex(i).stringValue = descriptions.GetArrayElementAtIndex(i).stringValue;

        to.CopyFromSerializedProperty(from.FindProperty("showTooltipTitle"));
        to.ApplyModifiedProperties();

        SpriteRenderer sourceIcon = GetMenuIcon(source);
        SpriteRenderer targetIcon = GetMenuIcon(target);
        if (sourceIcon == null || targetIcon == null)
            return;

        Undo.RecordObject(targetIcon, "Copy Menu Node Icon");
        targetIcon.sprite = sourceIcon.sprite;
        PrefabUtility.RecordPrefabInstancePropertyModifications(targetIcon);
    }

    private static SpriteRenderer GetMenuIcon(MenuNode node)
    {
        if (!node.TryGetComponent(out MenuNodeVisual visual))
            return null;

        return new SerializedObject(visual).FindProperty("nodeImage").objectReferenceValue as SpriteRenderer;
    }

    private Component CreateNodeFromPrefab(Vector3 position)
    {
        GameObject prefab = CurrentPrefab;
        if (prefab == null)
            return null;

        MenuTreeController menuTree = MenuTreeContext;
        bool isMenu = menuTree != null;
        if (isMenu ? prefab.GetComponent<MenuNode>() == null : prefab.GetComponent<Node>() == null)
        {
            Debug.LogWarning("The selected skill tree tool prefab does not match the current tree.", prefab);
            return null;
        }

        Transform parent = FindNodeParent();
        if (parent == null && isMenu)
        {
            Debug.LogWarning("The current menu tree has no Nodes parent.", menuTree);
            return null;
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, contextScene);
        if (parent != null)
            instance.transform.SetParent(parent, true);
        instance.transform.position = position;
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        Undo.RegisterCreatedObjectUndo(instance, "Create Node");

        if (parent == null)
            Debug.LogWarning("SkillTreeTool: Parent object \"Nodes\" was not found. Node created without parent.", instance);

        return isMenu ? instance.GetComponent<MenuNode>() : instance.GetComponent<Node>();
    }

    private Transform FindNodeParent()
    {
        if (editingTree != null)
            return editingTree.transform.Find("Nodes");

        foreach (Transform transform in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (transform != null && transform.name == "Nodes" && transform.gameObject.scene == contextScene)
                return transform;
        }

        return null;
    }

    private void HandleNodeClick(Component node, bool copyFromSelected)
    {
        if (node is MenuNode)
        {
            Component owner = FindOwningTree(node.transform);
            if (owner == null || !trees.Contains(owner))
                return;

            if (owner != editingTree)
                SelectTree(owner);
        }

        if (selectedNode == null)
        {
            selectedNode = node;
        }
        else if (selectedNode == node)
        {
            selectedNode = null;
        }
        else if (copyFromSelected)
        {
            CopyNodeData(selectedNode, node);
        }
        else
        {
            if (GetConnections(selectedNode).Contains(node) || GetConnections(node).Contains(selectedNode))
            {
                RemoveReference(selectedNode, "connectedNodes", node);
                RemoveReference(node, "connectedNodes", selectedNode);
            }
            else
            {
                Connect(selectedNode, node);
            }

            selectedNode = null;
        }

        cacheDirty = true;
    }

    private static IReadOnlyList<Component> GetConnections(Component node) => node switch
    {
        MenuNode menuNode => menuNode.ConnectedNodes,
        Node skillNode => skillNode.ConnectedNodes,
        _ => Array.Empty<Component>()
    };

    private static void Connect(Component first, Component second)
    {
        AddConnection(first, second);
        AddConnection(second, first);
    }

    private static void AddConnection(Component from, Component to)
    {
        if (GetConnections(from).Contains(to))
            return;

        var serialized = new SerializedObject(from);
        SerializedProperty list = serialized.FindProperty("connectedNodes");
        int index = list.arraySize++;
        list.GetArrayElementAtIndex(index).objectReferenceValue = to;
        serialized.ApplyModifiedProperties();
    }

    private static void RemoveReference(Component owner, string propertyName, Component target)
    {
        var serialized = new SerializedObject(owner);
        SerializedProperty list = serialized.FindProperty(propertyName);
        for (int i = list.arraySize - 1; i >= 0; i--)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue != target)
                continue;

            int size = list.arraySize;
            list.DeleteArrayElementAtIndex(i);
            if (list.arraySize == size)
                list.DeleteArrayElementAtIndex(i);
        }

        serialized.ApplyModifiedProperties();
    }

    private bool HandlePrefabSwitchInput(Event e)
    {
        if (e.type != EventType.KeyDown || MenuTreeContext != null || config == null || config.nodePrefabs.Count == 0)
            return false;

        int direction = e.keyCode switch
        {
            KeyCode.LeftArrow => -1,
            KeyCode.RightArrow => 1,
            _ => 0
        };
        if (direction == 0)
            return false;

        int count = config.nodePrefabs.Count;
        int index = Mathf.Clamp(config.currentPrefabIndex, 0, count - 1);
        config.currentPrefabIndex = (index + direction + count) % count;
        SceneView.RepaintAll();
        return true;
    }

    private void DrawSelectedNodeHighlight()
    {
        if (selectedNode == null)
            return;

        Handles.color = Color.yellow;
        float radius = selectedNode is MenuNode ? GetMenuHighlightRadius(selectedNode) : 0.7f;
        Handles.DrawWireDisc(selectedNode.transform.position, Vector3.forward, radius);
    }

    private void DrawConnections()
    {
        Handles.color = Color.white;
        foreach (var (a, b) in connectionLines)
        {
            if (a != null && b != null)
                Handles.DrawLine(a.transform.position, b.transform.position);
        }
    }

    private static void DrawNodeHighlights(HashSet<Component> highlighted, Color color, float skillNodeRadius)
    {
        Handles.color = color;
        foreach (Component node in highlighted)
        {
            if (node != null)
            {
                float radius = node is MenuNode ? GetMenuHighlightRadius(node) : skillNodeRadius;
                Handles.DrawWireDisc(node.transform.position, Vector3.forward, radius);
            }
        }
    }

    private static float GetMenuHighlightRadius(Component node) =>
        0.7f * Mathf.Max(Mathf.Abs(node.transform.lossyScale.x), Mathf.Abs(node.transform.lossyScale.y));

    private void DrawAsymmetricConnections()
    {
        Handles.color = new Color(1f, 0.5f, 0f);
        foreach (var (a, b) in asymmetricLines)
        {
            if (a != null && b != null)
                Handles.DrawDottedLine(a.transform.position, b.transform.position, 5f);
        }
    }

    private void RebuildCache()
    {
        connectionLines.Clear();
        asymmetricLines.Clear();
        corruptedNodes.Clear();
        asymmetricNodes.Clear();

        MenuTreeController menuTree = MenuTreeContext;
        if (menuTree != null)
        {
            menuPickNodes = contextScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MenuNode>(true))
                .Where(node => FindOwningTree(node.transform) is MenuTreeController)
                .ToArray();
            nodes = menuPickNodes.Where(node => FindOwningTree(node.transform) == menuTree).ToArray();
        }
        else
        {
            menuPickNodes = Array.Empty<MenuNode>();
            nodes = editingTree is MainSkillTree gameplay && gameplay != null
                ? gameplay.GetComponentsInChildren<Node>()
                : FindObjectsByType<Node>().Where(node => node.gameObject.scene == contextScene).ToArray();
        }

        menuRenderer = menuTree != null
            ? menuTree.GetComponentsInChildren<MenuConnectionRenderer>(true)
                .FirstOrDefault(renderer => renderer.GetComponentInParent<MenuTreeController>(true) == menuTree)
            : null;

        var scopedNodes = new HashSet<Component>(nodes);
        if (selectedNode != null && !scopedNodes.Contains(selectedNode))
            selectedNode = null;

        var seen = new HashSet<Component>();
        foreach (Component node in nodes)
        {
            seen.Clear();
            foreach (Component connected in GetConnections(node))
            {
                if (connected == null || connected == node ||
                    (menuTree != null && !scopedNodes.Contains(connected)) || !seen.Add(connected))
                {
                    corruptedNodes.Add(node);
                    continue;
                }

                bool symmetric = GetConnections(connected).Contains(node);
                if (!symmetric)
                {
                    asymmetricLines.Add((node, connected));
                    asymmetricNodes.Add(node);
                    asymmetricNodes.Add(connected);
                }
                else if (node.GetEntityId().CompareTo(connected.GetEntityId()) < 0)
                {
                    connectionLines.Add((node, connected));
                }
            }
        }

        cacheDirty = false;
    }

    private void MarkHierarchyDirty()
    {
        hierarchyDirty = true;
        cacheDirty = true;
    }
}
