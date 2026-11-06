using System;
using System.Linq;
using Battle;
using Battle.MiniGames;
using TMPro;
using UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Explicit authoring command; never runs automatically or constructs runtime UI.</summary>
public static class CombatLogAuthoring
{
    private const string Folder = "Assets/Prefabs/UI/CombatLog";
    private const string RowPath = Folder + "/CombatLogRow.prefab";
    private const string WindowPath = Folder + "/CombatLog.prefab";
    private const string DisclosureSpritePath = "Assets/Sprites/UI/InterfaceDisclosureArrow.png";
    private static readonly Color Cream = new Color32(231, 215, 189, 255);
    private static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/Fonts/RubikFont.asset");
    private static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    [MenuItem("Tools/UI/Author Combat Log")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Author the combat log in Edit Mode.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/MainScene.unity") throw new InvalidOperationException("Open MainScene first.");
        RequireDisclosureSprite();
        var battle = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(t => t.name == "BattleRoot" && t.gameObject.scene == scene);
        if (battle.Find("CombatLog") != null) { UpgradeExisting(); return; }
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs/UI", "CombatLog");

        var row = BuildRow();
        var rowAsset = PrefabUtility.SaveAsPrefabAsset(row.gameObject, RowPath);
        UnityEngine.Object.DestroyImmediate(row.gameObject);

        var root = Rect("CombatLog", battle);
        Stretch(root, 0, 0, 0, 0);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Author combat log");
        var controller = root.gameObject.AddComponent<CombatLogWindow>();
        var toggle = GetOrCreateSceneToggle(battle, root);

        var panelAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/InterfacePanel.prefab");
        var panel = (GameObject)PrefabUtility.InstantiatePrefab(panelAsset, root);
        panel.name = "Window";
        var panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = new Vector2(0, 0);
        panelRect.anchorMax = new Vector2(1, 0);
        panelRect.pivot = new Vector2(0.5f, 0);
        panelRect.anchoredPosition = new Vector2(0, 180);
        panelRect.sizeDelta = new Vector2(-24, 500);
        var group = panel.AddComponent<CanvasGroup>();

        var title = Label(panelRect, "Title", "Combat log", 20, FontStyles.Bold);
        Top(title.rectTransform, 18, 58, 14, 28);
        var close = Square(panelRect, "CloseButton", null, 32);
        Corner((RectTransform)close.transform, new Vector2(1, 1), new Vector2(-28, -24), new Vector2(32, 32));
        var cross = Label((RectTransform)close.transform, "X", "X", 18);
        Stretch(cross.rectTransform, 0, 0, 0, 0);
        cross.alignment = TextAlignmentOptions.Center;
        cross.color = new Color32(247, 230, 194, 255);

        var scrollRoot = Rect("ScrollView", panelRect);
        Stretch(scrollRoot, 14, 14, 52, 14);
        var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 26;
        var viewport = Rect("Viewport", scrollRoot);
        Stretch(viewport, 0, 0, 0, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hitArea = viewport.gameObject.AddComponent<UnityEngine.UI.Image>();
        hitArea.color = Color.clear;
        hitArea.raycastTarget = true;
        var content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = Vector2.zero;
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;
        WireScrollCancellation(scrollRoot, controller);
        ConfigureScrollbar(scrollRoot, controller);
        var rows = new CombatLogRowView[10];
        for (int i = 0; i < rows.Length; i++)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(rowAsset, content);
            instance.name = "Attack " + (i + 1);
            rows[i] = instance.GetComponent<CombatLogRowView>();
        }
        var empty = Label(panelRect, "Empty", "No attacks yet.", 15);
        Stretch(empty.rectTransform, 20, 20, 70, 70);
        empty.alignment = TextAlignmentOptions.Center;
        var so = new SerializedObject(controller);
        Reference(so, "toggleButton", null);
        Reference(so, "closeButton", close);
        Reference(so, "titleLabel", title);
        Reference(so, "emptyLabel", empty);
        Reference(so, "windowRoot", panel);
        Reference(so, "windowGroup", group);
        Reference(so, "scrollRect", scroll);
        Reference(so, "content", content);
        var rowRefs = so.FindProperty("rows");
        rowRefs.arraySize = 10;
        for (int i = 0; i < 10; i++) rowRefs.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        // The toolbar button and service/mode references belong to MainScene.
        panel.SetActive(false);
        group.alpha = 0;
        group.interactable = false;
        group.blocksRaycasts = false;
        PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, WindowPath, InteractionMode.AutomatedAction);
        so = new SerializedObject(controller);
        Reference(so, "toggleButton", toggle);
        Reference(so, "locationFlow", UnityEngine.Object.FindAnyObjectByType<LocationFlowController>(FindObjectsInactive.Include));
        Reference(so, "miniGameController", UnityEngine.Object.FindAnyObjectByType<BattleMiniGameController>(FindObjectsInactive.Include));
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Authored CombatLog prefab, ten rows, toggle and close control in MainScene.");
    }

    /// <summary>
    /// Updates only the authored combat-log objects. It operates on the current MainScene
    /// and preserves its existing unsaved edits; it never opens or reloads a scene.
    /// </summary>
    [MenuItem("Tools/UI/Upgrade Combat Log")]
    public static void UpgradeExisting()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Upgrade the combat log in Edit Mode.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/MainScene.unity")
            throw new InvalidOperationException("Open MainScene first.");
        RequireDisclosureSprite();
        var battle = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(t => t.name == "BattleRoot" && t.gameObject.scene == scene);
        var sceneRoot = battle.Find("CombatLog");
        if (sceneRoot == null || sceneRoot.GetComponent<CombatLogWindow>() == null)
            throw new InvalidOperationException("The authored CombatLog scene root is missing. Use Build for first-time setup.");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RowPath) == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(WindowPath) == null)
            throw new InvalidOperationException("The existing CombatLog row and window prefabs are required for an upgrade.");

        // Preserve a legacy contained button before saving the prefab without it.
        var sceneToggle = GetOrCreateSceneToggle(battle, sceneRoot);
        var sceneController = sceneRoot.GetComponent<CombatLogWindow>();
        Undo.RecordObject(sceneController, "Move combat log toggle to scene");
        var sceneReferences = new SerializedObject(sceneController);
        Reference(sceneReferences, "toggleButton", sceneToggle);
        sceneReferences.ApplyModifiedPropertiesWithoutUndo();
        MarkChanged(sceneController);

        var rowContents = PrefabUtility.LoadPrefabContents(RowPath);
        try
        {
            UpgradeRow(rowContents.GetComponent<CombatLogRowView>());
            PrefabUtility.SaveAsPrefabAsset(rowContents, RowPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(rowContents); }

        var windowContents = PrefabUtility.LoadPrefabContents(WindowPath);
        try
        {
            UpgradeWindow(windowContents.transform, false);
            PrefabUtility.SaveAsPrefabAsset(windowContents, WindowPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(windowContents); }

        UpgradeWindow(sceneRoot, true);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Upgraded CombatLog row/window prefabs and current MainScene: toolbar toggle, darker cards, disclosure arrows and live-history viewport.");
    }

    private static void UpgradeWindow(Transform root, bool sceneObjects)
    {
        var controller = root.GetComponent<CombatLogWindow>();
        var scroll = root.Find("Window/ScrollView") as RectTransform;
        if (controller == null || scroll == null)
            throw new InvalidOperationException("The existing CombatLog hierarchy is incomplete.");
        var toggle = sceneObjects ? GetOrCreateSceneToggle(root.parent as RectTransform, root) : null;
        if (sceneObjects) Undo.RecordObjects(new UnityEngine.Object[] {controller, scroll}, "Upgrade combat log");
        Stretch(scroll, 14, 14, 52, 14);
        WireScrollCancellation(scroll, controller);
        ConfigureScrollbar(scroll, controller);

        // Clear legacy fields if this helper is compiled before the runtime cleanup.
        var so = new SerializedObject(controller);
        Reference(so, "toggleButton", toggle);
        var latestButton = so.FindProperty("latestButton");
        var latestLabel = so.FindProperty("latestLabel");
        if (latestButton != null) latestButton.objectReferenceValue = null;
        if (latestLabel != null) latestLabel.objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();
        var legacyToggle = root.Find("CombatLogButton");
        if (legacyToggle != null)
        {
            if (sceneObjects) Undo.DestroyObjectImmediate(legacyToggle.gameObject);
            else UnityEngine.Object.DestroyImmediate(legacyToggle.gameObject);
        }
        var obsoleteFooter = root.Find("Window/ToLatestButton");
        if (obsoleteFooter != null)
        {
            if (sceneObjects) Undo.DestroyObjectImmediate(obsoleteFooter.gameObject);
            else UnityEngine.Object.DestroyImmediate(obsoleteFooter.gameObject);
        }

        foreach (var row in root.GetComponentsInChildren<CombatLogRowView>(true)) UpgradeRow(row);
        MarkChanged(controller);
        MarkChanged(scroll);
    }

    private static UnityEngine.UI.Button GetOrCreateSceneToggle(RectTransform battle, Transform logRoot)
    {
        if (battle == null || battle.name != "BattleRoot")
            throw new InvalidOperationException("The scene CombatLog must be a direct child of BattleRoot.");

        var toggleRect = battle.Find("CombatLogButton") as RectTransform;
        if (toggleRect == null)
        {
            var legacy = logRoot.Find("CombatLogButton");
            if (legacy != null)
            {
                // Clone rather than reparent an inherited prefab child. The reusable
                // window prefab loses that child separately during the upgrade.
                var copy = UnityEngine.Object.Instantiate(legacy.gameObject, battle, false);
                copy.name = "CombatLogButton";
                toggleRect = (RectTransform)copy.transform;
            }
            else
            {
                toggleRect = (RectTransform)Square(battle, "CombatLogButton",
                    "Assets/Sprites/UI/InterfaceCombatLogIcon.png", 40).transform;
                Corner(toggleRect, new Vector2(0, 1), new Vector2(84, -32), new Vector2(40, 40));
            }
            Undo.RegisterCreatedObjectUndo(toggleRect.gameObject, "Author scene combat log toggle");
        }

        var toggle = toggleRect.GetComponent<UnityEngine.UI.Button>();
        if (toggle == null) throw new InvalidOperationException("BattleRoot/CombatLogButton must contain a Button.");
        MarkChanged(toggleRect);
        return toggle;
    }

    private static void UpgradeRow(CombatLogRowView row)
    {
        if (row == null) throw new InvalidOperationException("CombatLogRowView is missing from the row prefab.");
        var root = (RectTransform)row.transform;
        var background = row.GetComponent<UnityEngine.UI.Image>();
        if (background == null) throw new InvalidOperationException("The combat-log row background is missing.");
        background.color = new Color(0, 0, 0, 0.23f);
        var actor = root.Find("Participants") as RectTransform;
        if (actor != null) { Top(actor, 14, 34, 3, 20); MarkChanged(actor); }

        var arrow = root.Find("DisclosureArrow") as RectTransform;
        if (arrow == null) arrow = Rect("DisclosureArrow", root);
        Corner(arrow, Vector2.one, new Vector2(-16, -13), new Vector2(14, 14));
        arrow.localRotation = Quaternion.identity;
        var arrowImage = arrow.GetComponent<UnityEngine.UI.Image>();
        if (arrowImage == null) arrowImage = arrow.gameObject.AddComponent<UnityEngine.UI.Image>();
        arrowImage.sprite = RequireDisclosureSprite();
        arrowImage.color = Cream;
        arrowImage.preserveAspect = true;
        arrowImage.raycastTarget = false;

        var so = new SerializedObject(row);
        var arrowReference = so.FindProperty("disclosureArrow");
        if (arrowReference == null)
            throw new InvalidOperationException("CombatLogRowView must declare the serialized RectTransform disclosureArrow before authoring.");
        arrowReference.objectReferenceValue = arrow;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Type labels take their actual TMP preferred width instead of a fixed cell.
        var types = root.Find("DamageTypes");
        if (types != null)
        {
            foreach (Transform slot in types)
            {
                var slotSize = slot.GetComponent<UnityEngine.UI.LayoutElement>();
                if (slotSize != null)
                {
                    slotSize.preferredWidth = -1;
                    slotSize.minWidth = 0;
                    slotSize.flexibleWidth = 0;
                    MarkChanged(slotSize);
                }
                var icon = slot.Find("Icon") as RectTransform;
                var amount = slot.Find("Amount") as RectTransform;
                if (icon == null || amount == null) continue;
                var layout = slot.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                if (layout == null) layout = slot.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                layout.spacing = 5;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                var iconSize = icon.GetComponent<UnityEngine.UI.LayoutElement>();
                if (iconSize == null) iconSize = icon.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                iconSize.minWidth = iconSize.preferredWidth = 22;
                iconSize.minHeight = iconSize.preferredHeight = 22;
                iconSize.flexibleWidth = iconSize.flexibleHeight = 0;
                var amountSize = amount.GetComponent<UnityEngine.UI.LayoutElement>();
                if (amountSize != null)
                {
                    amountSize.preferredWidth = -1;
                    amountSize.minWidth = 0;
                    amountSize.flexibleWidth = 0;
                    MarkChanged(amountSize);
                }
                MarkChanged(layout);
                MarkChanged(iconSize);
            }
        }
        MarkChanged(background);
        MarkChanged(arrow);
        MarkChanged(arrowImage);
        MarkChanged(row);
    }

    private static Sprite RequireDisclosureSprite()
    {
        var sprite = Sprite(DisclosureSpritePath);
        if (sprite == null) throw new InvalidOperationException("Import a static right-pointing disclosure triangle as a Sprite at " + DisclosureSpritePath);
        return sprite;
    }

    private static void WireScrollCancellation(RectTransform scrollRoot, CombatLogWindow controller)
    {
        // The target belongs to this same prefab, so its persistent reference maps
        // correctly in both prefab instances and the scene's authored instance.
        var trigger = scrollRoot.GetComponent<UnityEngine.EventSystems.EventTrigger>();
        if (trigger == null) trigger = scrollRoot.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        AddScrollCancellation(trigger, UnityEngine.EventSystems.EventTriggerType.Scroll, controller);
        AddScrollCancellation(trigger, UnityEngine.EventSystems.EventTriggerType.BeginDrag, controller);
        MarkChanged(trigger);
    }

    private static void ConfigureScrollbar(RectTransform scrollRoot, CombatLogWindow controller)
    {
        var scroll = scrollRoot.GetComponent<UnityEngine.UI.ScrollRect>();
        if (scroll == null || scroll.viewport == null)
            throw new InvalidOperationException("Combat-log ScrollRect and Viewport are required before authoring its scrollbar.");
        Stretch(scroll.viewport, 0, 16, 0, 0);

        var barRect = scrollRoot.Find("VerticalScrollbar") as RectTransform;
        if (barRect == null) barRect = Rect("VerticalScrollbar", scrollRoot);
        barRect.anchorMin = new Vector2(1, 0);
        barRect.anchorMax = Vector2.one;
        barRect.pivot = new Vector2(1, 0.5f);
        barRect.anchoredPosition = Vector2.zero;
        barRect.sizeDelta = new Vector2(12, 0);
        barRect.gameObject.SetActive(true);

        // Reuse the native Image sprites and warm colors of PlayerStatsWindow's
        // existing authored scrollbar. Built-in sprite paths cover prefab-only use.
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var stats = UnityEngine.Object.FindObjectsByType<PlayerStatsWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(t => t.gameObject.scene == scene);
        var style = stats != null ? stats.GetComponentInChildren<UnityEngine.UI.Scrollbar>(true) : null;
        var styleTrack = style != null ? style.GetComponent<UnityEngine.UI.Image>() : null;
        var styleHandle = style != null && style.handleRect != null
            ? style.handleRect.GetComponent<UnityEngine.UI.Image>() : null;
        var trackImage = barRect.GetComponent<UnityEngine.UI.Image>();
        if (trackImage == null) trackImage = barRect.gameObject.AddComponent<UnityEngine.UI.Image>();
        trackImage.sprite = styleTrack != null ? styleTrack.sprite
            : AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        trackImage.type = UnityEngine.UI.Image.Type.Sliced;
        trackImage.color = styleTrack != null ? styleTrack.color : new Color32(41, 27, 20, 255);
        trackImage.raycastTarget = true;

        var slidingArea = barRect.Find("SlidingArea") as RectTransform;
        if (slidingArea == null) slidingArea = Rect("SlidingArea", barRect);
        Stretch(slidingArea, 2, 2, 2, 2);
        var handle = slidingArea.Find("Handle") as RectTransform;
        if (handle == null) handle = Rect("Handle", slidingArea);
        Stretch(handle, 0, 0, 0, 0);
        var handleImage = handle.GetComponent<UnityEngine.UI.Image>();
        if (handleImage == null) handleImage = handle.gameObject.AddComponent<UnityEngine.UI.Image>();
        handleImage.sprite = styleHandle != null ? styleHandle.sprite
            : AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        handleImage.type = UnityEngine.UI.Image.Type.Sliced;
        handleImage.color = styleHandle != null ? styleHandle.color : new Color32(165, 116, 78, 255);
        handleImage.raycastTarget = true;

        var scrollbar = barRect.GetComponent<UnityEngine.UI.Scrollbar>();
        if (scrollbar == null) scrollbar = barRect.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        scrollbar.numberOfSteps = 0;
        scrollbar.navigation = new UnityEngine.UI.Navigation {mode = UnityEngine.UI.Navigation.Mode.None};
        scrollbar.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
        if (style != null) scrollbar.colors = style.colors;
        scrollbar.interactable = true;
        scrollbar.size = 1;
        scrollbar.value = 0;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbarSpacing = 4;

        var trigger = barRect.GetComponent<UnityEngine.EventSystems.EventTrigger>();
        if (trigger == null) trigger = barRect.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        AddScrollCancellation(trigger, UnityEngine.EventSystems.EventTriggerType.PointerDown, controller);
        AddScrollCancellation(trigger, UnityEngine.EventSystems.EventTriggerType.BeginDrag, controller);

        MarkChanged(scroll.viewport);
        MarkChanged(barRect);
        MarkChanged(trackImage);
        MarkChanged(slidingArea);
        MarkChanged(handle);
        MarkChanged(handleImage);
        MarkChanged(scrollbar);
        MarkChanged(scroll);
        MarkChanged(trigger);
    }

    private static void AddScrollCancellation(UnityEngine.EventSystems.EventTrigger trigger,
        UnityEngine.EventSystems.EventTriggerType eventType, CombatLogWindow controller)
    {
        UnityEngine.EventSystems.EventTrigger.Entry matchingEntry = null;
        foreach (var entry in trigger.triggers)
        {
            if (entry.eventID != eventType) continue;
            if (matchingEntry == null) matchingEntry = entry;
            if (entry.callback == null) continue;
            for (int i = 0; i < entry.callback.GetPersistentEventCount(); i++)
                if (entry.callback.GetPersistentTarget(i) == controller &&
                    entry.callback.GetPersistentMethodName(i) == nameof(CombatLogWindow.CancelScrollReveal)) return;
        }
        if (matchingEntry == null)
        {
            matchingEntry = new UnityEngine.EventSystems.EventTrigger.Entry {eventID = eventType};
            trigger.triggers.Add(matchingEntry);
        }
        if (matchingEntry.callback == null) matchingEntry.callback = new UnityEngine.EventSystems.EventTrigger.TriggerEvent();
        UnityEditor.Events.UnityEventTools.AddPersistentListener<UnityEngine.EventSystems.BaseEventData>(
            matchingEntry.callback, controller.CancelScrollReveal);
    }

    private static void MarkChanged(UnityEngine.Object value)
    {
        EditorUtility.SetDirty(value);
        if (PrefabUtility.IsPartOfPrefabInstance(value)) PrefabUtility.RecordPrefabInstancePropertyModifications(value);
    }

    private static CombatLogRowView BuildRow()
    {
        var root = Rect("CombatLogRow", null);
        root.sizeDelta = new Vector2(428, 92);
        var row = root.gameObject.AddComponent<CombatLogRowView>();
        var height = root.gameObject.AddComponent<LayoutElement>();
        height.preferredHeight = 92;
        var background = root.gameObject.AddComponent<UnityEngine.UI.Image>();
        background.color = new Color(0, 0, 0, 0.23f);
        var button = root.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.None;
        var accentRect = Rect("DirectionAccent", root);
        accentRect.anchorMin = new Vector2(0, 0);
        accentRect.anchorMax = new Vector2(0, 1);
        accentRect.pivot = new Vector2(0, 0.5f);
        accentRect.sizeDelta = new Vector2(3, 0);
        var accent = accentRect.gameObject.AddComponent<UnityEngine.UI.Image>();
        accent.color = new Color32(139, 215, 124, 255);
        accent.raycastTarget = false;
        var actor = Label(root, "Participants", "You → Enemy", 13);
        Top(actor.rectTransform, 14, 8, 3, 20);
        var damage = Label(root, "Damage", "<b>0</b> damage", 17, FontStyles.Bold);
        Top(damage.rectTransform, 14, 105, 25, 25);
        var crit = Label(root, "Critical", "CRIT", 14, FontStyles.Bold);
        Top(crit.rectTransform, 320, 8, 26, 22);
        crit.alignment = TextAlignmentOptions.Right;
        crit.color = new Color32(237, 196, 120, 255);
        var types = Rect("DamageTypes", root);
        Top(types, 14, 8, 51, 23);
        var typeLayout = types.gameObject.AddComponent<HorizontalLayoutGroup>();
        typeLayout.spacing = 12;
        typeLayout.childControlWidth = true;
        typeLayout.childControlHeight = true;
        typeLayout.childForceExpandWidth = false;
        typeLayout.childForceExpandHeight = false;
        var so = new SerializedObject(row);
        var fields = so.FindProperty("damageFields");
        fields.arraySize = 6;
        var allTypes = new[] {DamageType.Physical, DamageType.Fire, DamageType.Cold, DamageType.Lightning, DamageType.Light, DamageType.Darkness};
        var icons = new[] {"PhysicalIcon", "FireIcon", "ColdIcon", "LightningIcon", "LightDamageIcon", "DarknessDamageIcon"};
        for (int i = 0; i < allTypes.Length; i++)
        {
            var slot = Rect(allTypes[i].ToString(), types);
            var size = slot.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = 132;
            size.preferredHeight = 23;
            var iconRect = Rect("Icon", slot);
            Corner(iconRect, new Vector2(0, 0.5f), new Vector2(11, 0), new Vector2(22, 22));
            var icon = iconRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            icon.sprite = Sprite("Assets/Sprites/Icons/" + icons[i] + ".png");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            if (icon.sprite == null) throw new InvalidOperationException("Missing damage icon: " + icons[i]);
            var amount = Label(slot, "Amount", "<b>0</b>", 13);
            Stretch(amount.rectTransform, 27, 0, 0, 0);
            var field = fields.GetArrayElementAtIndex(i);
            field.FindPropertyRelative("type").intValue = (int)allTypes[i];
            field.FindPropertyRelative("root").objectReferenceValue = slot.gameObject;
            field.FindPropertyRelative("icon").objectReferenceValue = icon;
            field.FindPropertyRelative("amount").objectReferenceValue = amount;
        }
        var more = Label(types, "AdditionalTypes", "+4 types", 12);
        more.gameObject.AddComponent<LayoutElement>().preferredWidth = 70;
        more.alignment = TextAlignmentOptions.MidlineLeft;
        var summary = Label(root, "Defences", "", 12);
        Top(summary.rectTransform, 14, 8, 75, 17);
        var detail = Rect("Details", root);
        Top(detail, 14, 8, 100, 180);
        var fill = detail.gameObject.AddComponent<UnityEngine.UI.Image>();
        fill.sprite = Sprite("Assets/Sprites/UI/InterfaceTooltipFill.png");
        fill.type = UnityEngine.UI.Image.Type.Tiled;
        fill.raycastTarget = false;
        var detailText = Label(detail, "Text", "", 13);
        Stretch(detailText.rectTransform, 8, 8, 6, 6);
        detailText.alignment = TextAlignmentOptions.TopLeft;
        Reference(so, "entryButton", button);
        Reference(so, "directionAccent", accent);
        Reference(so, "actorLabel", actor);
        Reference(so, "damageLabel", damage);
        Reference(so, "criticalLabel", crit);
        Reference(so, "summaryLabel", summary);
        Reference(so, "additionalTypesLabel", more);
        Reference(so, "detailRoot", detail);
        Reference(so, "detailLabel", detailText);
        Reference(so, "rowLayout", height);
        so.FindProperty("collapsedHeight").floatValue = 100;
        so.ApplyModifiedPropertiesWithoutUndo();
        detail.gameObject.SetActive(false);
        UpgradeRow(row);
        return row;
    }

    private static UnityEngine.UI.Button Square(RectTransform parent, string name, string iconPath, float size)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/InterfaceIconButton_Map.prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
        go.name = name;
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(size, size);
        var icon = go.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>();
        icon.gameObject.SetActive(iconPath != null);
        if (iconPath != null) { icon.sprite = Sprite(iconPath); icon.preserveAspect = true; }
        var result = go.GetComponent<UnityEngine.UI.Button>();
        result.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        result.navigation = new Navigation {mode = Navigation.Mode.None};
        return result;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        if (parent != null) rect.SetParent(parent, false);
        return rect;
    }

    private static TextMeshProUGUI Label(RectTransform parent, string name, string value, float size, FontStyles style = FontStyles.Normal)
    {
        var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = Font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = Cream;
        text.text = value;
        text.richText = true;
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private static void Reference(SerializedObject so, string name, UnityEngine.Object value)
        => so.FindProperty(name).objectReferenceValue = value;

    private static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void Top(RectTransform rect, float left, float right, float top, float height)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2((left-right)*0.5f, -top);
        rect.sizeDelta = new Vector2(-left-right, height);
    }

    private static void Corner(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
