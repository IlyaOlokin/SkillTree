using System;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>Authors the combat summary on its prefab without saving the open scene.</summary>
public static class CombatLogSummaryAuthoring
{
    private const string PrefabPath = "Assets/Prefabs/UI/CombatLog/CombatLog.prefab";
    private static readonly Color Cream = new Color32(231, 215, 189, 255);
    private static readonly Color Muted = new Color32(185, 166, 141, 255);
    private static readonly Color Outgoing = new Color32(139, 215, 124, 255);
    private static readonly Color Incoming = new Color32(231, 132, 114, 255);
    private static readonly Color Defense = new Color32(200, 179, 141, 255);
    private static readonly Color ValueInk = new Color32(40, 31, 24, 255);
    private static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/Fonts/RubikFont.asset");

    [MenuItem("Tools/UI/Author Combat Log Summary")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Author the combat summary in Edit Mode.");
        var viewType = RequireType("UI.CombatLogSummaryView");
        var barType = RequireType("UI.CombatLogSummaryBar");
        if (Font == null) throw new InvalidOperationException("The project's Rubik font asset is missing.");

        var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var controller = contents.GetComponent<UI.CombatLogWindow>();
            var window = contents.transform.Find("Window") as RectTransform;
            var scroll = contents.transform.Find("Window/ScrollView") as RectTransform;
            var empty = contents.transform.Find("Window/Empty") as RectTransform;
            if (controller == null || window == null || scroll == null || empty == null)
                throw new InvalidOperationException("The existing combat-log window, list and empty label are required.");

            window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 820f);
            SetTopInset(scroll, 366f);
            SetTopInset(empty, 366f);
            MarkChanged(window);
            MarkChanged(scroll);
            MarkChanged(empty);

            var summary = Rect("Summary", window);
            Top(summary, 14, 14, 52, 302);
            summary.gameObject.SetActive(true);
            var view = Component(summary.gameObject, viewType);
            var so = new SerializedObject(view);

            var outgoingSection = Rect("Outgoing", summary);
            Top(outgoingSection, 0, 0, 0, 134);
            var incomingSection = Rect("Incoming", summary);
            Top(incomingSection, 0, 0, 146, 156);
            Ref(so, "outgoingSection", outgoingSection);
            Ref(so, "incomingSection", incomingSection);

            var dealtLabel = Label(outgoingSection, "DamageDealtLabel", "Damage dealt", 12, Muted);
            var dealtValue = Label(outgoingSection, "DamageDealtValue", "0", 25, Outgoing, FontStyles.Bold);
            var dpsLabel = Label(outgoingSection, "AverageDpsLabel", "Average DPS", 12, Muted);
            var dpsValue = Label(outgoingSection, "AverageDpsValue", "0 /s", 19, Cream, FontStyles.Bold);
            Metric(dealtLabel, dealtValue, false);
            Metric(dpsLabel, dpsValue, true);
            Ref(so, "dealtLabel", dealtLabel);
            Ref(so, "dealtValue", dealtValue);
            Ref(so, "dpsLabel", dpsLabel);
            Ref(so, "dpsValue", dpsValue);

            var takenLabel = Label(incomingSection, "DamageTakenLabel", "Damage taken", 12, Muted);
            var takenValue = Label(incomingSection, "DamageTakenValue", "0", 25, Incoming, FontStyles.Bold);
            var preventedLabel = Label(incomingSection, "DamagePreventedLabel", "Damage prevented", 12, Muted);
            var preventedValue = Label(incomingSection, "DamagePreventedValue", "0 · 0%", 19, Cream, FontStyles.Bold);
            Metric(takenLabel, takenValue, false);
            Metric(preventedLabel, preventedValue, true);
            Ref(so, "takenLabel", takenLabel);
            Ref(so, "takenValue", takenValue);
            Ref(so, "preventedLabel", preventedLabel);
            Ref(so, "preventedValue", preventedValue);

            var incomingLabel = Label(incomingSection, "IncomingDamageLabel", "Incoming damage", 11, Muted);
            var incomingValue = Label(incomingSection, "IncomingDamageValue", "0", 11, Muted);
            var shareLabel = Label(incomingSection, "IncomingShareLabel", "Share of incoming damage", 11, Muted);
            Place(incomingLabel.rectTransform, 0, 48, 105, 16);
            Place(incomingValue.rectTransform, 108, 48, 73, 16);
            Top(shareLabel.rectTransform, 184, 0, 48, 16);
            shareLabel.alignment = TextAlignmentOptions.MidlineRight;
            Ref(so, "incomingLabel", incomingLabel);
            Ref(so, "incomingValue", incomingValue);
            Ref(so, "shareLabel", shareLabel);

            var outgoingBar = CreateBar(outgoingSection, "DamageTypes", 48, barType,
                new[] { "Physical", "Fire", "Cold", "Lightning", "Light", "Darkness" },
                new[] { new Color32(190,175,160,255), new Color32(214,147,103,255), new Color32(133,185,202,255),
                    new Color32(215,191,105,255), new Color32(237,223,182,255), new Color32(170,145,186,255) },
                false, out _);
            var incomingBar = CreateBar(incomingSection, "Prevention", 70, barType,
                new[] { "Armor", "Resistances", "Block", "Parry", "Barrier", "Others", "Taken" },
                new[] { (Color32)Defense, (Color32)Defense, (Color32)Defense, (Color32)Defense,
                    (Color32)Defense, (Color32)Defense, (Color32)Incoming }, true, out var othersButton);
            Ref(so, "outgoingBar", outgoingBar);
            Ref(so, "incomingBar", incomingBar);
            Ref(so, "othersButton", othersButton);
            Ref(so, "othersArrow", othersButton != null ? othersButton.transform.Find("Disclosure") as RectTransform : null);

            var othersRoot = Rect("OthersDetails", summary);
            Top(othersRoot, 0, 0, 306, 64);
            Ref(so, "othersRoot", othersRoot.gameObject);
            var othersTitle = Label(othersRoot, "Title", "Others", 12, Cream, FontStyles.Bold);
            Top(othersTitle.rectTransform, 0, 0, 0, 16);
            Ref(so, "othersTitleLabel", othersTitle);
            var rows = Property(so, "detailRows");
            rows.arraySize = 4;
            var detailNames = new[] { "HallowedHealth", "MysticNegation", "DamageMitigation", "OtherModifiers" };
            var detailLabels = new[] { "Hallowed Health", "Mystic negation", "Damage mitigation", "Other modifiers" };
            for (int i = 0; i < 4; i++)
            {
                var row = Rect(detailNames[i], othersRoot);
                Half(row, i % 2 == 1, 18 + (i / 2) * 22, 22, 5);
                var name = Label(row, "Name", detailLabels[i], 11, Muted);
                var value = Label(row, "Amount", "0", 11, Cream);
                var percent = Label(row, "Percent", "0%", 11, Muted);
                Top(name.rectTransform, 0, 83, 0, 22);
                Top(value.rectTransform, 121, 35, 0, 22);
                Top(percent.rectTransform, 173, 0, 0, 22);
                value.alignment = percent.alignment = TextAlignmentOptions.MidlineRight;
                var item = rows.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("root").objectReferenceValue = row.gameObject;
                item.FindPropertyRelative("nameLabel").objectReferenceValue = name;
                item.FindPropertyRelative("valueLabel").objectReferenceValue = value;
                item.FindPropertyRelative("percentLabel").objectReferenceValue = percent;
            }
            othersRoot.gameObject.SetActive(false);
            Ref(so, "scrollRoot", scroll);
            Ref(so, "emptyRoot", empty);
            Ref(so, "windowRect", window);
            so.ApplyModifiedPropertiesWithoutUndo();
            MarkChanged(view);

            var controllerData = new SerializedObject(controller);
            Ref(controllerData, "summaryView", view);
            controllerData.ApplyModifiedPropertiesWithoutUndo();
            MarkChanged(controller);
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }

        Debug.Log("Authored combat-log summary on CombatLog.prefab. Existing rows/list retained; open scene was not saved.");
    }

    private static Component CreateBar(RectTransform section, string name, float top, Type barType,
        string[] names, Color32[] colors, bool defenses, out UnityEngine.UI.Button othersButton)
    {
        var rect = Rect(name, section);
        Top(rect, 0, 0, top, 86);
        var bar = Component(rect.gameObject, barType);
        var data = new SerializedObject(bar);
        Property(data, "barHeight").floatValue = 28;
        Property(data, "labelGap").floatValue = 14;
        Property(data, "laneHeight").floatValue = 44;
        var background = Image(Rect("Track", rect), new Color32(34, 28, 23, 255));
        Top(background.rectTransform, 0, 0, 0, 28);
        var backgroundProperty = data.FindProperty("background");
        if (backgroundProperty != null) backgroundProperty.objectReferenceValue = background;
        var segments = Property(data, "segments");
        segments.arraySize = names.Length;
        othersButton = null;
        for (int i = 0; i < names.Length; i++)
        {
            var segment = Rect(names[i], rect);
            Stretch(segment);
            var fill = Rect("Fill", segment);
            float cell = 428f / names.Length;
            Place(fill, i * cell, 0, cell - 2, 28);
            var image = Image(fill, colors[i]);
            var inside = Label(fill, "Amount", "0", 11, ValueInk, FontStyles.Bold);
            Stretch(inside.rectTransform);
            inside.alignment = TextAlignmentOptions.Center;

            var labelRoot = Rect("Label", segment);
            float initialLabelWidth = Mathf.Min(68f, cell - 2f);
            Place(labelRoot, i * cell + cell * .5f - initialLabelWidth * .5f, 42, initialLabelWidth, 44);
            var nameLabel = Label(labelRoot, "Name", names[i], 11, Muted);
            var amount = Label(labelRoot, "Amount", "0", 11, Cream);
            var percent = Label(labelRoot, "Percent", "0%", 11, Cream);
            Top(nameLabel.rectTransform, 0, 0, 0, 14);
            Top(amount.rectTransform, 0, 0, 14, 14);
            Top(percent.rectTransform, 0, 0, 28, 14);
            nameLabel.alignment = amount.alignment = percent.alignment = TextAlignmentOptions.Center;
            nameLabel.overflowMode = TextOverflowModes.Ellipsis;
            UnityEngine.UI.Button optionalButton = null;
            if (names[i] == "Others")
            {
                var hit = Image(labelRoot, Color.clear);
                hit.raycastTarget = true;
                optionalButton = labelRoot.GetComponent<UnityEngine.UI.Button>();
                if (optionalButton == null) optionalButton = labelRoot.gameObject.AddComponent<UnityEngine.UI.Button>();
                optionalButton.targetGraphic = hit;
                optionalButton.transition = UnityEngine.UI.Selectable.Transition.None;
                optionalButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                nameLabel.fontStyle = FontStyles.Underline;
                othersButton = optionalButton;
                var arrow = Image(Rect("Disclosure", labelRoot), Cream);
                arrow.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/InterfaceDisclosureArrow.png");
                arrow.preserveAspect = true;
                Place(arrow.rectTransform, initialLabelWidth - 9, 2, 9, 9);
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            }

            var item = segments.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("root").objectReferenceValue = segment.gameObject;
            item.FindPropertyRelative("fill").objectReferenceValue = fill;
            item.FindPropertyRelative("image").objectReferenceValue = image;
            item.FindPropertyRelative("insideValue").objectReferenceValue = inside;
            item.FindPropertyRelative("nameLabel").objectReferenceValue = nameLabel;
            item.FindPropertyRelative("amountLabel").objectReferenceValue = amount;
            item.FindPropertyRelative("percentLabel").objectReferenceValue = percent;
            item.FindPropertyRelative("labelRoot").objectReferenceValue = labelRoot;
            item.FindPropertyRelative("optionalOthersButton").objectReferenceValue = optionalButton;
            var guides = item.FindPropertyRelative("guides");
            guides.arraySize = 3;
            for (int guide = 0; guide < 3; guide++)
            {
                var line = Image(Rect("Guide" + (guide + 1), segment), new Color(0.85f, 0.78f, 0.65f, .31f));
                Place(line.rectTransform, i * cell + cell * .5f, 29 + guide * 3, 1, 3);
                guides.GetArrayElementAtIndex(guide).objectReferenceValue = line.rectTransform;
            }
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        MarkChanged(bar);
        return bar;
    }

    private static void Metric(TMP_Text label, TMP_Text value, bool right)
    {
        Half(label.rectTransform, right, 0, 18, 0);
        Half(value.rectTransform, right, 18, 30, 0);
        label.alignment = value.alignment = right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
    }

    private static void Half(RectTransform rect, bool right, float top, float height, float gutter)
    {
        rect.anchorMin = new Vector2(right ? .5f : 0f, 1);
        rect.anchorMax = new Vector2(right ? 1f : .5f, 1);
        rect.pivot = new Vector2(.5f, 1);
        rect.anchoredPosition = new Vector2(right ? gutter * .5f : -gutter * .5f, -top);
        rect.sizeDelta = new Vector2(-gutter, height);
    }

    private static TextMeshProUGUI Label(RectTransform parent, string name, string text, float size, Color color,
        FontStyles style = FontStyles.Normal)
    {
        var rect = Rect(name, parent);
        var label = rect.GetComponent<TextMeshProUGUI>();
        if (label == null) label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = Font;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.text = text;
        label.richText = true;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.overflowMode = TextOverflowModes.Overflow;
        label.enableWordWrapping = false;
        return label;
    }

    private static UnityEngine.UI.Image Image(RectTransform rect, Color color)
    {
        var image = rect.GetComponent<UnityEngine.UI.Image>();
        if (image == null) image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var found = parent.Find(name) as RectTransform;
        if (found != null) return found;
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.gameObject.layer = parent.gameObject.layer;
        return rect;
    }

    private static Type RequireType(string name)
        => typeof(UI.CombatLogWindow).Assembly.GetType(name, true);

    private static Component Component(GameObject target, Type type)
        => target.GetComponent(type) ?? target.AddComponent(type);

    private static SerializedProperty Property(SerializedObject data, string name)
        => data.FindProperty(name) ?? throw new InvalidOperationException(data.targetObject.GetType().Name + "." + name + " is missing.");

    private static void Ref(SerializedObject data, string name, UnityEngine.Object value)
        => Property(data, name).objectReferenceValue = value;

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Top(RectTransform rect, float left, float right, float top, float height)
    {
        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1);
        rect.anchoredPosition = new Vector2((left - right) * .5f, -top);
        rect.sizeDelta = new Vector2(-left - right, height);
    }

    private static void Place(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(left, -top); rect.sizeDelta = new Vector2(width, height);
    }

    private static void SetTopInset(RectTransform rect, float top)
    {
        rect.offsetMin = new Vector2(rect.offsetMin.x, 14);
        rect.offsetMax = new Vector2(rect.offsetMax.x, -top);
    }

    private static void MarkChanged(UnityEngine.Object target)
    {
        EditorUtility.SetDirty(target);
        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
}
