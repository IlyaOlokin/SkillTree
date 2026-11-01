using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Battle.MiniGames;
using DG.Tweening;
using SkillTree;
using TMPro;
using TooltipSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

// Explicit Pipeline authoring only. Never runs on import or edits scene/node content.
public static class CriticalFocusAuthoring
{
    private const string Prefabs = "Assets/Prefabs/UI/MiniGames/";
    private const string EventPath = "Assets/Scripts/Battle/MiniGames/Events/CriticalFocus.asset";
    private static readonly Color Ink = new Color(.025f, .035f, .046f, 1f);
    private static readonly Color Gold = new Color(.75f, .57f, .3f);
    private static readonly Color Accent = new Color(.75f, 1f, .32f);
    private static TMP_FontAsset _font;
    private static Sprite _circle, _ring, _arrow, _check, _cross;

    private static void LoadReferences()
    {
        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/Fonts/RubikFont.asset");
        _circle = Sprite("Assets/Sprites/UI/MiniGames/MiniGameCircle.png");
        _ring = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Hits/Ring.png").OfType<Sprite>().First();
        _arrow = Sprite("Assets/Sprites/UI/MiniGames/DirectionChevron.png");
        var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "DamageBuffMiniGame.prefab");
        _check = reference.GetComponentsInChildren<UnityEngine.UI.Image>(true).First(i => i.name == "SuccessIcon").sprite;
        _cross = reference.GetComponentsInChildren<UnityEngine.UI.Image>(true).First(i => i.name == "FailIcon").sprite;
        if (_font == null || _circle == null || _arrow == null || _check == null || _cross == null)
            throw new InvalidOperationException("Existing mini-game visual references are missing.");
    }

    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Author in Edit Mode.");
        LoadReferences();
        MakeGame();
        MakeActivator();
        MakeContent();
        return "Created CriticalFocus game, activator, event, Crit Chance reward, unlock modifier, tooltip and six English entries. Scenes and nodes unchanged.";
    }

    private static Sprite Sprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
            || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void MakeGame()
    {
        var root = Rect("CriticalFocusMiniGame", null, Vector2.zero, Vector2.one * 340);
        root.localScale = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "EchoRunesMiniGame.prefab").transform.localScale;
        try
        {
            var view = root.gameObject.AddComponent<DirectionalDragMiniGameView>();
            var art = Rect("Artwork", root, Vector2.zero, Vector2.one * 340);
            var group = art.gameObject.AddComponent<CanvasGroup>();
            Image("TimerTrack", art, Vector2.zero, 204, _circle, new Color(.18f, .19f, .16f));
            var timer = RadialTimer(art, 204, Gold);
            Image("Board", art, Vector2.zero, 196, _circle, Ink);
            Plaque(art, "TitlePlate", new Vector2(0, 146), new Vector2(220, 32));
            Plaque(art, "InstructionPlate", new Vector2(0, -139), new Vector2(300, 34));
            var title = Label("Title", art, new Vector2(0, 146), "CRITICAL FOCUS", 17, 270);
            var hint = Label("Instruction", art, new Vector2(0, -139), "DRAG TO THE LIT TARGET", 13, 294);
            var board = Rect("BoardContents", art, Vector2.zero, Vector2.one * 196);
            var serialized = new SerializedObject(view);
            var directions = serialized.FindProperty("targets"); directions.arraySize = 4;
            var points = new[] { new Vector2(0, 76), new Vector2(-76, 0), new Vector2(76, 0), new Vector2(0, -76) };
            var angles = new[] { 0f, 90f, -90f, 180f };
            var names = new[] { "Up", "Left", "Right", "Down" };
            for (int i = 0; i < 4; i++)
            {
                var socket = Rect(names[i] + "Target", board, points[i], Vector2.one * 40);
                bool lit = i == 0;
                var ring = Image("Ring", socket, Vector2.zero, 40, _circle,
                    lit ? Accent : new Color(.18f, .22f, .23f));
                Image("Face", socket, Vector2.zero, 35, _circle, Ink);
                var arrow = Image("Arrow", socket, Vector2.zero, 18, _arrow,
                    lit ? new Color(.94f, 1f, .8f) : new Color(.35f, .4f, .41f));
                arrow.rectTransform.localEulerAngles = new Vector3(0, 0, angles[i]);
                var target = directions.GetArrayElementAtIndex(i);
                target.FindPropertyRelative("socket").objectReferenceValue = socket;
                target.FindPropertyRelative("ring").objectReferenceValue = ring;
                target.FindPropertyRelative("arrow").objectReferenceValue = arrow;
            }
            Image("HomeRing", board, Vector2.zero, 38, _circle, new Color(.18f, .22f, .23f));
            Image("HomeFace", board, Vector2.zero, 33, _circle, Ink);
            var token = Rect("DraggableOrb", board, Vector2.zero, Vector2.one * 40);
            var tokenGroup = token.gameObject.AddComponent<CanvasGroup>();
            Image("Orb", token, Vector2.zero, 25, _circle, new Color(.97f, .94f, .84f));
            Image("Core", token, Vector2.zero, 9, _circle, Accent);
            var hit = Image("HitArea", token, Vector2.zero, 40, _circle, Color.clear);
            hit.raycastTarget = true; hit.canvasRenderer.cullTransparentMesh = false;
            var progress = serialized.FindProperty("progressMarks"); progress.arraySize = 3;
            for (int i = 0; i < 3; i++)
                progress.GetArrayElementAtIndex(i).objectReferenceValue = Image("Progress" + (i + 1), board,
                    new Vector2((i - 1) * 14, -112), 7, _circle, new Color(.24f, .25f, .2f));
            var success = Image("SuccessIcon", art, Vector2.zero, 72, _check, new Color(1f, .86f, .46f));
            var fail = Image("FailIcon", art, Vector2.zero, 68, _cross, new Color(1f, .48f, .43f));
            success.gameObject.SetActive(false); fail.gameObject.SetActive(false);
            Set(serialized, "artworkGroup", group); Set(serialized, "artwork", art);
            Set(serialized, "boardContents", board.gameObject); Set(serialized, "dragSpace", board);
            Set(serialized, "token", token); Set(serialized, "tokenGroup", tokenGroup);
            Set(serialized, "tokenHitArea", hit); Set(serialized, "timerFill", timer);
            Set(serialized, "titleText", title); Set(serialized, "instructionText", hint);
            Set(serialized, "successRoot", success.gameObject); Set(serialized, "failRoot", fail.gameObject);
            serialized.FindProperty("requiredTransfers").intValue = 3;
            serialized.FindProperty("timeLimitSeconds").floatValue = 4;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            ConfigureCrossLayout(root, view);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, Prefabs + "CriticalFocusMiniGame.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    public static string UpdateCrossLayout()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Author in Edit Mode.");
        LoadReferences();
        string path = Prefabs + "CriticalFocusMiniGame.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            ConfigureCrossLayout((RectTransform)root.transform, root.GetComponent<DirectionalDragMiniGameView>());
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return "Critical Focus now has a cross backdrop, four 114-unit rails and a horizontal timer. Event, reward, activator and gameplay settings preserved.";
    }

    private static void ConfigureCrossLayout(RectTransform root, DirectionalDragMiniGameView view)
    {
        var serialized = new SerializedObject(view);
        var art = (RectTransform)serialized.FindProperty("artwork").objectReferenceValue;
        var board = ((GameObject)serialized.FindProperty("boardContents").objectReferenceValue).GetComponent<RectTransform>();
        root.sizeDelta = art.sizeDelta = new Vector2(400, 460);
        board.sizeDelta = Vector2.one * 286;
        var oldBoard = art.Find("Board");
        if (oldBoard != null) UnityEngine.Object.DestroyImmediate(oldBoard.gameObject);

        var backdrop = EnsureRect("CrossBackground", art);
        backdrop.sizeDelta = Vector2.one * 286;
        backdrop.SetAsFirstSibling();
        Color border = new Color(.19f, .17f, .12f);
        Panel("HorizontalBorder", backdrop, Vector2.zero, new Vector2(286, 56), border);
        Panel("VerticalBorder", backdrop, Vector2.zero, new Vector2(56, 286), border);
        Panel("HorizontalFill", backdrop, Vector2.zero, new Vector2(282, 52), Ink);
        Panel("VerticalFill", backdrop, Vector2.zero, new Vector2(52, 282), Ink);

        var track = Panel("TimerTrack", art, new Vector2(0, -174), new Vector2(220, 4), new Color(.18f, .19f, .16f));
        var timer = (UnityEngine.UI.Image)serialized.FindProperty("timerFill").objectReferenceValue;
        timer.sprite = null;
        timer.transform.SetParent(track.transform, false);
        timer.rectTransform.anchorMin = timer.rectTransform.anchorMax = timer.rectTransform.pivot = new Vector2(0, .5f);
        timer.rectTransform.anchoredPosition = Vector2.zero;
        timer.rectTransform.sizeDelta = new Vector2(220, 4);
        timer.type = UnityEngine.UI.Image.Type.Simple;
        timer.color = Gold;
        Set(serialized, "timerTrack", track.rectTransform);

        ((TMP_Text)serialized.FindProperty("titleText").objectReferenceValue).rectTransform.anchoredPosition = new Vector2(0, 188);
        ((TMP_Text)serialized.FindProperty("instructionText").objectReferenceValue).rectTransform.anchoredPosition = new Vector2(0, -201);
        ((RectTransform)art.Find("TitlePlate")).anchoredPosition = new Vector2(0, 188);
        ((RectTransform)art.Find("InstructionPlate")).anchoredPosition = new Vector2(0, -201);
        var marks = serialized.FindProperty("progressMarks");
        for (int i = 0; i < marks.arraySize; i++)
        {
            var mark = ((UnityEngine.UI.Image)marks.GetArrayElementAtIndex(i).objectReferenceValue).rectTransform;
            mark.anchoredPosition = new Vector2(mark.anchoredPosition.x, -154);
        }

        var rails = EnsureRect("Rails", board); rails.SetAsFirstSibling();
        rails.sizeDelta = Vector2.one * 286;
        var points = new[] { new Vector2(0, 114), new Vector2(-114, 0), new Vector2(114, 0), new Vector2(0, -114) };
        var targets = serialized.FindProperty("targets");
        if (targets.arraySize != 4) throw new InvalidOperationException("Four direction targets are required.");
        for (int i = 0; i < 4; i++)
        {
            var target = targets.GetArrayElementAtIndex(i);
            var socket = (RectTransform)target.FindPropertyRelative("socket").objectReferenceValue;
            socket.anchoredPosition = points[i];
            Vector2 size = i == 1 || i == 2 ? new Vector2(114, 8) : new Vector2(8, 114);
            var rail = Panel(socket.name + "Rail", rails, points[i] * .5f, size,
                i == 0 ? new Color(.42f, .54f, .19f) : new Color(.13f, .18f, .16f));
            target.FindPropertyRelative("rail").objectReferenceValue = rail;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        ConfigureTargetFeedback(view);
    }

    public static string UpdateTargetFeedback()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Author in Edit Mode.");
        LoadReferences();
        string path = Prefabs + "CriticalFocusMiniGame.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            ConfigureTargetFeedback(root.GetComponent<DirectionalDragMiniGameView>());
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return "Added authored recoil artwork and acceptance flash to four sockets. Existing layout, gameplay and event settings preserved.";
    }

    private static void ConfigureTargetFeedback(DirectionalDragMiniGameView view)
    {
        var serialized = new SerializedObject(view);
        var targets = serialized.FindProperty("targets");
        for (int i = 0; i < targets.arraySize; i++)
        {
            var target = targets.GetArrayElementAtIndex(i);
            var socket = (RectTransform)target.FindPropertyRelative("socket").objectReferenceValue;
            var artwork = EnsureRect("FeedbackArtwork", socket);
            artwork.sizeDelta = Vector2.one * 40;
            artwork.anchoredPosition = Vector2.zero;
            artwork.localScale = Vector3.one;
            foreach (string name in new[] { "Ring", "Face", "Arrow" })
            {
                var child = socket.Find(name);
                if (child != null) child.SetParent(artwork, false);
            }
            var flashRect = EnsureRect("AcceptFlash", artwork);
            flashRect.sizeDelta = Vector2.one * (46f * 256f / 222f);
            flashRect.anchoredPosition = Vector2.zero;
            flashRect.localScale = Vector3.one;
            flashRect.SetAsFirstSibling();
            var flash = flashRect.GetComponent<UnityEngine.UI.Image>();
            if (flash == null) flash = flashRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            flash.sprite = _ring;
            flash.color = new Color(1f, .93f, .65f, 0f);
            flash.raycastTarget = false;
            target.FindPropertyRelative("feedbackRoot").objectReferenceValue = artwork;
            target.FindPropertyRelative("acceptFlash").objectReferenceValue = flash;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform EnsureRect(string name, Transform parent)
    {
        var existing = parent.Find(name) as RectTransform;
        return existing != null ? existing : Rect(name, parent, Vector2.zero, Vector2.zero);
    }

    private static UnityEngine.UI.Image Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var rect = EnsureRect(name, parent);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = rect.GetComponent<UnityEngine.UI.Image>();
        if (image == null) image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = null; image.type = UnityEngine.UI.Image.Type.Simple;
        image.color = color; image.raycastTarget = false;
        return image;
    }

    private static void MakeActivator()
    {
        var root = Rect("CriticalFocusActivator", null, Vector2.zero, Vector2.one * 100);
        try
        {
            var activator = root.gameObject.AddComponent<BattleMiniGameActivator>();
            var feedback = root.gameObject.AddComponent<EchoRunesActivatorFeedback>();
            var art = Rect("Artwork", root, Vector2.zero, Vector2.one * 100);
            var group = art.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            Image("TimerTrack", art, Vector2.zero, 86, _circle, new Color(.18f, .19f, .16f));
            var timer = RadialTimer(art, 86, Accent);
            Image("Board", art, Vector2.zero, 80, _circle, Ink);
            var points = new[] { new Vector2(0, 23), new Vector2(-23, 0), new Vector2(23, 0), new Vector2(0, -23) };
            float[] angles = { 0, 90, -90, 180 };
            for (int i = 0; i < 4; i++)
            {
                var arrow = Image("Direction" + i, art, points[i], 15, _arrow, new Color(.94f, 1f, .8f));
                arrow.rectTransform.localEulerAngles = new Vector3(0, 0, angles[i]);
            }
            Image("Orb", art, Vector2.zero, 10, _circle, Accent);
            var hit = Image("Button", root, Vector2.zero, 96, _circle, Color.clear);
            hit.raycastTarget = true; hit.canvasRenderer.cullTransparentMesh = false;
            var button = hit.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = hit; button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var serialized = new SerializedObject(activator);
            Set(serialized, "button", button); Set(serialized, "timerFill", timer);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            serialized = new SerializedObject(feedback);
            Set(serialized, "artworkGroup", group); Set(serialized, "artwork", art);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, Prefabs + "CriticalFocusActivator.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    private static void MakeContent()
    {
        var reward = Asset<MiniGameCritChanceBuffReward>("Assets/Scripts/Battle/MiniGames/Rewards/CritChanceBuffReward.asset");
        var serialized = new SerializedObject(reward);
        serialized.FindProperty("duration").floatValue = 5;
        serialized.FindProperty("moreCritChance").floatValue = .3f;
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(reward);
        var definition = Asset<BattleMiniGameEventDefinition>(EventPath);
        serialized = new SerializedObject(definition);
        serialized.FindProperty("id").stringValue = "criticalFocus";
        Set(serialized, "activatorPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "CriticalFocusActivator.prefab"));
        Set(serialized, "miniGamePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "CriticalFocusMiniGame.prefab"));
        Set(serialized, "reward", reward);
        serialized.FindProperty("activationTime").floatValue = 4;
        serialized.FindProperty("miniGameTime").floatValue = 4;
        serialized.FindProperty("basePower").floatValue = 1;
        serialized.FindProperty("miniGameSpawnPlacement").enumValueIndex = 0;
        serialized.FindProperty("randomSpawnEnabled").boolValue = true;
        serialized.FindProperty("randomMinInterval").floatValue = 60;
        serialized.FindProperty("randomMaxInterval").floatValue = 120;
        serialized.FindProperty("triggerCooldown").floatValue = 30;
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(definition);
        var unlock = Asset<UnlockMiniGameEventModifier>("Assets/Scripts/SkillTree/Modifiers/MiniGames/UnlockCriticalFocusMiniGame.asset");
        serialized = new SerializedObject(unlock); Set(serialized, "eventDefinition", definition);
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(unlock);

        var tooltip = Asset<TooltipDescriptionData>("Assets/Scripts/TooltipSystem/Descriptions/MiniGameCritChanceBuff.asset");
        serialized = new SerializedObject(tooltip);
        serialized.FindProperty("title").stringValue = "effect.miniGameCritChanceBuff.name";
        serialized.FindProperty("showTooltipTitle").boolValue = true;
        var lines = serialized.FindProperty("descriptions"); lines.arraySize = 1;
        lines.GetArrayElementAtIndex(0).stringValue = "effect.miniGameCritChanceBuff.description";
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(tooltip);
        var database = AssetDatabase.LoadAssetAtPath<TooltipTermDatabase>("Assets/Scripts/TooltipSystem/TooltipTerms.asset");
        serialized = new SerializedObject(database); var entries = serialized.FindProperty("entries");
        int index = -1;
        for (int i = 0; i < entries.arraySize; i++)
            if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "miniGameCritChanceBuff") index = i;
        if (index < 0) { index = entries.arraySize; entries.arraySize++; }
        var entry = entries.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("id").stringValue = "miniGameCritChanceBuff";
        entry.FindPropertyRelative("description").objectReferenceValue = tooltip;
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(database);

        Strings("GameUI", new[,] {
            {"minigame.criticalFocus", "CRITICAL FOCUS"}, {"minigame.dragToTarget", "DRAG TO THE LIT TARGET"},
            {"minigame.wrongDirection", "WRONG DIRECTION"}, {"minigame.critChanceReward", "CRIT CHANCE BOOSTED"}
        });
        Strings("Descriptions", new[,] {
            {"effect.miniGameCritChanceBuff.name", "Critical Focus"},
            {"effect.miniGameCritChanceBuff.description", "Grants [[0]]% more {crit|Crit} Chance for [[1]] seconds."}
        });
    }

    private static T Asset<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
    }

    private static void Strings(string name, string[,] values)
    {
        var table = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/Localization/" + name + "_en.asset");
        for (int i = 0; i < values.GetLength(0); i++) table.AddEntry(values[i, 0], values[i, 1]);
        Save(table); Save(table.SharedData);
    }

    private static void Save(UnityEngine.Object asset) { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
    private static void Set(SerializedObject target, string name, UnityEngine.Object value) => target.FindProperty(name).objectReferenceValue = value;

    private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var root = new GameObject(name, typeof(RectTransform)); root.layer = LayerMask.NameToLayer("UI");
        var rect = (RectTransform)root.transform;
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
    }

    private static UnityEngine.UI.Image Image(string name, Transform parent, Vector2 position, float size, Sprite sprite, Color color)
    {
        var rect = Rect(name, parent, position, Vector2.one * size);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprite; image.color = color; image.raycastTarget = false; return image;
    }

    private static UnityEngine.UI.Image RadialTimer(Transform parent, float size, Color color)
    {
        // Its visible circle is 222 px wide inside a 256 px texture.
        var image = Image("Timer", parent, Vector2.zero, size * 256f / 222f, _ring, color);
        image.type = UnityEngine.UI.Image.Type.Filled;
        image.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
        image.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
        image.fillClockwise = false; return image;
    }

    private static void Plaque(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = Rect(name, parent, position, size);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = Ink; image.raycastTarget = false;
    }

    private static TMP_Text Label(string name, Transform parent, Vector2 position, string value, float size, float width)
    {
        var rect = Rect(name, parent, position, new Vector2(width, 32));
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = _font; label.fontSize = size; label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center; label.color = new Color(.97f, .94f, .84f);
        label.raycastTarget = false; label.text = value; return label;
    }

    public static string Preview()
    {
        LoadReferences();
        var randomState = UnityEngine.Random.state;
        var scene = EditorSceneManager.NewPreviewScene();
        RenderTexture target = null; Texture2D pixels = null; Camera camera = null;
        try
        {
            var cameraRoot = new GameObject("PreviewCamera", typeof(Camera)); SceneManager.MoveGameObjectToScene(cameraRoot, scene);
            camera = cameraRoot.GetComponent<Camera>(); camera.scene = scene; camera.orthographic = true; camera.orthographicSize = 220;
            camera.transform.position = new Vector3(0, 0, -1000);
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.035f, .043f, .052f);
            var canvasRoot = new GameObject("PreviewCanvas", typeof(RectTransform), typeof(Canvas)); SceneManager.MoveGameObjectToScene(canvasRoot, scene);
            var canvas = canvasRoot.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1300, 440);
            string[] headings = { "ACTIVATOR", "DRAG", "ACCEPTED", "SUCCESS", "WRONG DIRECTION" };
            for (int i = 0; i < 5; i++)
            {
                var position = new Vector2((i - 2) * 255, 0);
                Label("PreviewLabel", canvas.transform, position + new Vector2(0, 170), headings[i], 13, 245);
                string name = i == 0 ? "CriticalFocusActivator" : "CriticalFocusMiniGame";
                var instance = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab"));
                SceneManager.MoveGameObjectToScene(instance, scene); instance.transform.SetParent(canvas.transform, false);
                ((RectTransform)instance.transform).anchoredPosition = position;
                if (i == 0) continue;
                var view = instance.GetComponent<DirectionalDragMiniGameView>();
                view.StartGame(new BattleMiniGameRunContext(null, null, 1, 4));
                var fields = new SerializedObject(view);
                if (i >= 3)
                {
                    typeof(DirectionalDragMiniGameView).GetMethod("Resolve", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(view, new object[] { i == 3 ? BattleMiniGameResult.Success() : BattleMiniGameResult.Fail() });
                    if (i == 3)
                    {
                        ((Sequence)typeof(DirectionalDragMiniGameView).GetField("_resolveSequence", BindingFlags.Instance | BindingFlags.NonPublic)
                            .GetValue(view)).Goto(.3f, false);
                        typeof(DirectionalDragMiniGameView).GetMethod("HideBoardContents", BindingFlags.Instance | BindingFlags.NonPublic)
                            .Invoke(view, null);
                    }
                }
                else
                {
                    // Freeze only the visual board. Live pointer behavior is checked separately.
                    int lit = i == 1 ? 0 : 2;
                    var targets = fields.FindProperty("targets");
                    for (int j = 0; j < 4; j++)
                    {
                        var entry = targets.GetArrayElementAtIndex(j);
                        ((UnityEngine.UI.Image)entry.FindPropertyRelative("ring").objectReferenceValue).color = j == lit ? Accent : new Color(.18f, .22f, .23f);
                        ((UnityEngine.UI.Image)entry.FindPropertyRelative("arrow").objectReferenceValue).color = j == lit ? new Color(.94f, 1f, .8f) : new Color(.35f, .4f, .41f);
                        ((UnityEngine.UI.Image)entry.FindPropertyRelative("rail").objectReferenceValue).color = j == lit ? new Color(.42f, .54f, .19f) : new Color(.13f, .18f, .16f);
                    }
                    if (i == 1) ((RectTransform)fields.FindProperty("token").objectReferenceValue).anchoredPosition = new Vector2(0, 52.5f);
                    var progress = fields.FindProperty("progressMarks");
                    for (int j = 0; j < (i == 1 ? 1 : 2); j++)
                        ((UnityEngine.UI.Image)progress.GetArrayElementAtIndex(j).objectReferenceValue).color = new Color(1, .86f, .46f);
                    var timerRect = ((UnityEngine.UI.Image)fields.FindProperty("timerFill").objectReferenceValue).rectTransform;
                    float width = ((RectTransform)fields.FindProperty("timerTrack").objectReferenceValue).rect.width;
                    timerRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * (i == 1 ? .85f : .5f));
                    if (i == 2)
                    {
                        typeof(DirectionalDragMiniGameView).GetMethod("PlayTargetFeedback", BindingFlags.Instance | BindingFlags.NonPublic)
                            .Invoke(view, new object[] { lit });
                        var slots = (Array)typeof(DirectionalDragMiniGameView).GetField("targets", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
                        var slot = slots.GetValue(lit);
                        ((Sequence)slot.GetType().GetField("acceptSequence").GetValue(slot)).Goto(.055f, false);
                    }
                }
                ((CanvasGroup)fields.FindProperty("artworkGroup").objectReferenceValue).alpha = 1;
            }
            Canvas.ForceUpdateCanvases();
            target = new RenderTexture(1950, 660, 24) { antiAliasing = 4 }; target.Create(); camera.targetTexture = target; camera.Render();
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target; pixels = new Texture2D(1950, 660, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, 1950, 660), 0, 0); pixels.Apply();
                Directory.CreateDirectory("Temp/MiniGames"); File.WriteAllBytes("Temp/MiniGames/critical-focus-preview.png", pixels.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; }
            return Path.GetFullPath("Temp/MiniGames/critical-focus-preview.png");
        }
        finally
        {
            UnityEngine.Random.state = randomState;
            if (camera != null) camera.targetTexture = null;
            if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); }
            if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
