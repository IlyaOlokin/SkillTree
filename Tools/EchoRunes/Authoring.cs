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
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

// Explicit Pipeline authoring only. Never runs on import.
public static class EchoRunesAuthoring
{
    private const string Prefabs = "Assets/Prefabs/UI/MiniGames/";
    private const string Sheet = "Assets/Sprites/UI/MiniGames/EchoRunes.png";
    private const string EventPath = "Assets/Scripts/Battle/MiniGames/Events/EchoRunes.asset";
    private static readonly Color Ink = new Color(.025f, .035f, .046f, .97f);
    private static readonly Color Gold = new Color(.75f, .57f, .3f);
    private static readonly Color Accent = new Color(.69f, .52f, 1f);
    private static TMP_FontAsset _font;
    private static Sprite _circle, _check, _cross;
    private static Sprite[] _runes;

    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Author in Edit Mode.");
        ImportRunes();
        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/Fonts/RubikFont.asset");
        _circle = AssetDatabase.LoadAssetAtPath<Sprite>("Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/Circle.png");
        var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "DamageBuffMiniGame.prefab");
        _check = reference.GetComponentsInChildren<UnityEngine.UI.Image>(true).First(i => i.name == "SuccessIcon").sprite;
        _cross = reference.GetComponentsInChildren<UnityEngine.UI.Image>(true).First(i => i.name == "FailIcon").sprite;
        MakeGame();
        MakeActivator();
        MakeContent();
        return "Created EchoRunes game, activator, reward, event, unlock modifier, tooltip registration and English strings. Nodes and scenes unchanged.";
    }

    private static void ImportRunes()
    {
        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Sheet);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var existing = provider.GetSpriteRects();
        string[] names = { "EchoFork", "EchoDiamond", "EchoBolt", "EchoCrescent" };
        var rects = new SpriteRect[4];
        for (int i = 0; i < 4; i++)
        {
            var old = existing.FirstOrDefault(r => r.name == names[i]);
            rects[i] = new SpriteRect
            {
                name = names[i], spriteID = old != null ? old.spriteID : GUID.Generate(),
                alignment = SpriteAlignment.Center, pivot = new Vector2(.5f, .5f),
                rect = new Rect((i % 2) * texture.width / 2f, (1 - i / 2) * texture.height / 2f,
                    texture.width / 2f, texture.height / 2f)
            };
        }
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();
        _runes = names.Select(name => sprites.Single(s => s.name == name)).ToArray();
    }

    private static void MakeGame()
    {
        var root = Rect("EchoRunesMiniGame", null, Vector2.zero, new Vector2(340, 340));
        root.localScale = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "DamageBuffMiniGame.prefab").transform.localScale;
        try
        {
            var view = root.gameObject.AddComponent<EchoRunesMiniGameView>();
            var art = Rect("Artwork", root, Vector2.zero, new Vector2(340, 340));
            var group = art.gameObject.AddComponent<CanvasGroup>();
            Image("TimerTrack", art, Vector2.zero, 204, _circle, new Color(.18f, .16f, .2f));
            var timer = Image("Timer", art, Vector2.zero, 204, _circle, Gold);
            timer.type = UnityEngine.UI.Image.Type.Filled;
            timer.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            timer.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            timer.fillClockwise = false;
            // Native Image discs leave a thin functional timer around the board.
            Image("Board", art, Vector2.zero, 196, _circle, new Color(Ink.r, Ink.g, Ink.b, 1f));
            Plaque(art, "TitlePlate", new Vector2(0, 146), new Vector2(220, 32));
            Plaque(art, "InstructionPlate", new Vector2(0, -139), new Vector2(300, 34));
            var title = Label("Title", art, new Vector2(0, 146), "ECHO RUNES", 17, 270);
            var hint = Label("Instruction", art, new Vector2(0, -139), "WATCH THE ORDER", 13, 294);
            var runesRoot = Rect("Runes", art, Vector2.zero, new Vector2(196, 196));
            var serialized = new SerializedObject(view);
            var slots = serialized.FindProperty("runes"); slots.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var point = new Vector2(i % 2 == 0 ? -39 : 39, i / 2 == 0 ? 39 : -39);
                var runeRoot = Rect(_runes[i].name, runesRoot, point, Vector2.one * 70);
                var artwork = Rect("Artwork", runeRoot, Vector2.zero, Vector2.one * 66);
                var glow = Image("Glow", artwork, Vector2.zero, 66, _circle, new Color(Accent.r, Accent.g, Accent.b, .12f));
                Image("Face", artwork, Vector2.zero, 59, _circle, new Color(.065f, .065f, .09f));
                var glyph = Image("Glyph", artwork, Vector2.zero, 59, _runes[i], new Color(.73f, .76f, .82f));
                var hit = Image("HitArea", runeRoot, Vector2.zero, 70, _circle, Color.clear);
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                var button = hit.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = hit;
                button.transition = UnityEngine.UI.Selectable.Transition.None;
                button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                var slot = slots.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("button").objectReferenceValue = button;
                slot.FindPropertyRelative("artwork").objectReferenceValue = artwork;
                slot.FindPropertyRelative("glow").objectReferenceValue = glow;
                slot.FindPropertyRelative("glyph").objectReferenceValue = glyph;
            }
            var progress = serialized.FindProperty("progressMarks"); progress.arraySize = 3;
            for (int i = 0; i < 3; i++)
                progress.GetArrayElementAtIndex(i).objectReferenceValue = Image("Progress" + (i + 1), runesRoot,
                    new Vector2((i - 1) * 16, -112), 7, _circle, new Color(.24f, .22f, .3f));
            var success = Image("SuccessIcon", art, Vector2.zero, 72, _check, new Color(1f, .86f, .46f));
            var fail = Image("FailIcon", art, Vector2.zero, 68, _cross, new Color(1f, .48f, .43f));
            success.gameObject.SetActive(false); fail.gameObject.SetActive(false);
            Set(serialized, "artworkGroup", group); Set(serialized, "artwork", art);
            Set(serialized, "runesRoot", runesRoot.gameObject); Set(serialized, "timerFill", timer);
            Set(serialized, "titleText", title); Set(serialized, "instructionText", hint);
            Set(serialized, "successRoot", success.gameObject); Set(serialized, "failRoot", fail.gameObject);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, Prefabs + "EchoRunesMiniGame.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    private static void MakeActivator()
    {
        var root = Rect("EchoRunesActivator", null, Vector2.zero, Vector2.one * 100);
        try
        {
            var activator = root.gameObject.AddComponent<BattleMiniGameActivator>();
            var feedback = root.gameObject.AddComponent<EchoRunesActivatorFeedback>();
            var art = Rect("Artwork", root, Vector2.zero, Vector2.one * 100);
            var group = art.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            Image("TimerTrack", art, Vector2.zero, 86, _circle, new Color(.18f, .16f, .2f));
            var timer = Image("Timer", art, Vector2.zero, 86, _circle, Accent);
            timer.type = UnityEngine.UI.Image.Type.Filled;
            timer.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            timer.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            timer.fillClockwise = false;
            Image("Board", art, Vector2.zero, 80, _circle, new Color(Ink.r, Ink.g, Ink.b, 1f));
            Image("Rune", art, new Vector2(0, 4), 62, _runes[1], new Color(.9f, .8f, 1f));
            for (int i = 0; i < 3; i++)
                Image("Echo" + (i + 1), art, new Vector2((i - 1) * 12, -24), 4, _circle, Gold);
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
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, Prefabs + "EchoRunesActivator.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    private static void MakeContent()
    {
        var reward = Asset<MiniGameElementalDamageBuffReward>("Assets/Scripts/Battle/MiniGames/Rewards/ElementalDamageBuffReward.asset");
        var serialized = new SerializedObject(reward);
        serialized.FindProperty("duration").floatValue = 5f;
        serialized.FindProperty("moreElementalDamage").floatValue = .3f;
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(reward);
        var definition = Asset<BattleMiniGameEventDefinition>(EventPath);
        serialized = new SerializedObject(definition);
        serialized.FindProperty("id").stringValue = "echoRunes";
        Set(serialized, "activatorPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "EchoRunesActivator.prefab"));
        Set(serialized, "miniGamePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "EchoRunesMiniGame.prefab"));
        Set(serialized, "reward", reward);
        serialized.FindProperty("activationTime").floatValue = 4f;
        serialized.FindProperty("miniGameTime").floatValue = 3f;
        serialized.FindProperty("basePower").floatValue = 1f;
        serialized.FindProperty("miniGameSpawnPlacement").enumValueIndex = 0;
        serialized.FindProperty("randomSpawnEnabled").boolValue = true;
        serialized.FindProperty("randomMinInterval").floatValue = 60f;
        serialized.FindProperty("randomMaxInterval").floatValue = 120f;
        serialized.FindProperty("triggerCooldown").floatValue = 30f;
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(definition);

        var unlock = Asset<UnlockMiniGameEventModifier>("Assets/Scripts/SkillTree/Modifiers/MiniGames/UnlockEchoRunesMiniGame.asset");
        serialized = new SerializedObject(unlock);
        Set(serialized, "eventDefinition", definition);
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(unlock);

        var tooltip = Asset<TooltipDescriptionData>("Assets/Scripts/TooltipSystem/Descriptions/MiniGameElementalDamageBuff.asset");
        serialized = new SerializedObject(tooltip);
        serialized.FindProperty("title").stringValue = "effect.miniGameElementalDamageBuff.name";
        serialized.FindProperty("showTooltipTitle").boolValue = true;
        var lines = serialized.FindProperty("descriptions"); lines.arraySize = 1;
        lines.GetArrayElementAtIndex(0).stringValue = "effect.miniGameElementalDamageBuff.description";
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(tooltip);
        var database = AssetDatabase.LoadAssetAtPath<TooltipTermDatabase>("Assets/Scripts/TooltipSystem/TooltipTerms.asset");
        serialized = new SerializedObject(database);
        var entries = serialized.FindProperty("entries");
        int index = -1;
        for (int i = 0; i < entries.arraySize; i++)
            if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "miniGameElementalDamageBuff") index = i;
        if (index < 0) { index = entries.arraySize; entries.arraySize++; }
        var entry = entries.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("id").stringValue = "miniGameElementalDamageBuff";
        entry.FindPropertyRelative("description").objectReferenceValue = tooltip;
        serialized.ApplyModifiedPropertiesWithoutUndo(); Save(database);

        Strings("GameUI", new[,] {
            {"minigame.echoRunes", "ECHO RUNES"}, {"minigame.echoWatch", "WATCH THE ORDER"},
            {"minigame.echoRepeat", "REPEAT THE ORDER"}, {"minigame.echoWrong", "WRONG RUNE"},
            {"minigame.elementalReward", "ELEMENTAL DAMAGE BOOSTED"}
        });
        Strings("Descriptions", new[,] {
            {"effect.miniGameElementalDamageBuff.name", "Runic Echo"},
            {"effect.miniGameElementalDamageBuff.description", "Grants [[0]]% more {elemental|Elemental Damage} for [[1]] seconds."}
        });
    }

    public static string Preview()
    {
        var randomState = UnityEngine.Random.state;
        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/Fonts/RubikFont.asset");
        var scene = EditorSceneManager.NewPreviewScene();
        RenderTexture target = null;
        Texture2D pixels = null;
        Camera camera = null;
        try
        {
            var cameraRoot = new GameObject("PreviewCamera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraRoot, scene);
            camera = cameraRoot.GetComponent<Camera>(); camera.scene = scene;
            camera.orthographic = true; camera.orthographicSize = 390;
            camera.transform.position = new Vector3(0, 0, -1000);
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.035f, .043f, .052f);
            var canvasRoot = new GameObject("PreviewCanvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasRoot, scene);
            var canvas = canvasRoot.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1500, 780);
            string[] headings = { "CURRENT / DAMAGE", "CURRENT / ATTACK SPEED", "ECHO / WATCH", "ECHO / REPEAT", "ECHO / SUCCESS", "ECHO / WRONG RUNE" };
            for (int i = 0; i < 6; i++)
            {
                var position = new Vector2((i % 3 - 1) * 470, i < 3 ? 175 : -180);
                Label("PreviewLabel", canvas.transform, position + new Vector2(0, 166), headings[i], 14, 420);
                string prefabName = i == 0 ? "DamageBuffMiniGame" : i == 1 ? "AttackSpeedBuffMiniGame" : "EchoRunesMiniGame";
                var instance = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefabName + ".prefab"));
                SceneManager.MoveGameObjectToScene(instance, scene);
                instance.transform.SetParent(canvas.transform, false);
                ((RectTransform)instance.transform).anchoredPosition = position;
                if (i < 2)
                {
                    var feedback = instance.GetComponent<MiniGameFeedback>();
                    feedback.Initialize(i == 1, false);
                    if (i == 0) feedback.Timing(1.3f, false); else feedback.Rapid(.75f, 2, 5);
                    SetField(feedback, "_age", 1f);
                    typeof(MiniGameFeedback).GetMethod("Render", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(feedback, null);
                    instance.GetComponentInChildren<CanvasGroup>().alpha = 1f;
                }
                else
                {
                    var view = instance.GetComponent<EchoRunesMiniGameView>();
                    view.StartGame(new BattleMiniGameRunContext(null, null, 1, 3));
                    var sequence = (DG.Tweening.Sequence)GetField(view, "_playbackSequence"); sequence.Pause();
                    if (i >= 4)
                        typeof(EchoRunesMiniGameView).GetMethod("Resolve", BindingFlags.Instance | BindingFlags.NonPublic)
                            .Invoke(view, new object[] { i == 4 ? BattleMiniGameResult.Success() : BattleMiniGameResult.Fail() });
                    else
                    {
                        if (i == 3)
                        {
                            SetField(view, "_acceptingInput", true);
                            typeof(EchoRunesMiniGameView).GetMethod("RefreshText", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
                            typeof(EchoRunesMiniGameView).GetMethod("SetProgress", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, new object[] { 2 });
                        }
                        typeof(EchoRunesMiniGameView).GetMethod("SetRune", BindingFlags.Instance | BindingFlags.NonPublic)
                            .Invoke(view, new object[] { i == 2 ? 1 : 0, true, true });
                        if (i == 3) ((UnityEngine.UI.Image)GetField(view, "timerFill")).fillAmount = .7f;
                    }
                    ((CanvasGroup)GetField(view, "artworkGroup")).alpha = 1f;
                }
            }
            Canvas.ForceUpdateCanvases();
            target = new RenderTexture(1800, 936, 24) { antiAliasing = 4 }; target.Create();
            camera.targetTexture = target; camera.Render();
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target; pixels = new Texture2D(1800, 936, TextureFormat.RGBA32, false);
                pixels.ReadPixels(new Rect(0, 0, 1800, 936), 0, 0); pixels.Apply();
                Directory.CreateDirectory("Temp/MiniGames");
                File.WriteAllBytes("Temp/MiniGames/echo-runes-preview.png", pixels.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; }
            return Path.GetFullPath("Temp/MiniGames/echo-runes-preview.png");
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

    private static object GetField(object target, string name) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static void SetField(object target, string name, object value) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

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
}
