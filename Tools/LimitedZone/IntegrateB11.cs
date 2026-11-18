using System;
using System.IO;
using System.Linq;
using TMPro;
using TooltipSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.U2D;
using Visual;

public static class IntegrateLimitedZoneB11
{
    const string FontPath = "Assets/Sprites/Fonts/SkillTreeRubik-VariableFont_wght.ttf";
    const string TmpPath = "Assets/Sprites/Fonts/RubikFont.asset";
    const string PrefabPath = "Assets/Prefabs/UI/LimitedZoneCounter.prefab";
    const string Output = "output/LimitedZone/B11Integration/";

    [Serializable] public class Point { public float x, y; }
    [Serializable] public class Placement
    {
        public string name;
        public float zoneX, zoneY;
        public Point[] points;
        public Point center;
        public float faceWidth, faceHeight, emSizeWorld;
    }
    [Serializable] public class PlacementFile { public Placement[] placements; }

    static void Ready()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new InvalidOperationException("Authoring requires a ready Editor in Edit Mode.");
    }
    static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) throw new InvalidOperationException("Missing serialized field " + field);
        prop.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent != null ? parent.gameObject.layer : 5;
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f,.5f);
        return rt;
    }
    static TextMeshProUGUI Label(string name, Transform parent, TMP_FontAsset font, float size, float height)
    {
        var rt = Rect(name,parent);
        rt.sizeDelta = new Vector2(12,height);
        var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSharedMaterial = font.material;
        label.fontSize = size;
        label.enableAutoSizing = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.alignment = TextAlignmentOptions.Midline;
        label.margin = Vector4.zero;
        label.color = Color.white;
        label.raycastTarget = false;
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = height;
        le.flexibleHeight = 0;
        return label;
    }
    public static string PrepareAssets()
    {
        Ready();
        AssetDatabase.ImportAsset(FontPath, ImportAssetOptions.ForceSynchronousImport);
        var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpPath);
        if (source == null || font == null) throw new InvalidOperationException("Font source/assets unavailable.");
        Undo.RecordObject(font,"Add Limited Zone information glyph");
        var fso = new SerializedObject(font);
        fso.FindProperty("m_SourceFontFile").objectReferenceValue = source;
        fso.FindProperty("m_SourceFontFileGUID").stringValue = AssetDatabase.AssetPathToGUID(FontPath);
        fso.ApplyModifiedProperties();
        font.ReadFontAssetDefinition();
        string missing;
        if (!font.TryAddCharacters("\u24d8", out missing) || !font.HasCharacter('\u24d8'))
            throw new InvalidOperationException("Information glyph did not populate: " + missing);
        EditorUtility.SetDirty(font);
        foreach (var tex in font.atlasTextures) EditorUtility.SetDirty(tex);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            var area = Rect("LimitedZoneCounter",null);
            area.sizeDelta = new Vector2(12,7.3f);
            var hit = area.gameObject.AddComponent<UnityEngine.UI.Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            hit.canvasRenderer.cullTransparentMesh = false;
            area.gameObject.AddComponent<TooltipPointerHandler>();
            var content = Rect("Content",area);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = .45f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var count = Label("CountRow",content,font,3,3.2f);
            count.text = "0/1 <color=#E8D8BD>\u24d8</color>";
            var next = Label("NextLevelRow",content,font,2,2.3f);
            next.color = new Color(.83f,.81f,.77f,1);
            next.text = "Lv. 25";
            PrefabUtility.SaveAsPrefabAsset(area.gameObject, PrefabPath);
            UnityEngine.Object.DestroyImmediate(area.gameObject);
        }
        AssetDatabase.SaveAssets();
        return "Font source connected; U+24D8 in existing Rubik SDF. Counter prefab authored.";
    }
    public static string ApplyScene()
    {
        return ApplyInternal(false);
    }
    public static string ApplyPrototype()
    {
        return ApplyInternal(true);
    }
    static string ApplyInternal(bool prototype)
    {
        Ready();
        var jsonType = Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json");
        var deserialize = jsonType.GetMethod("DeserializeObject",new[]{typeof(string),typeof(Type)});
        var data = (PlacementFile)deserialize.Invoke(null,new object[]{File.ReadAllText(Output+"placements.json"),typeof(PlacementFile)});
        if(data == null || data.placements == null || data.placements.Length!=11)
            throw new InvalidOperationException("Expected 11 planned placements.");
        var zones = UnityEngine.Object.FindObjectsByType<SkillTree.LimitedZone>(FindObjectsInactive.Include);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var tooltip = UnityEngine.Object.FindAnyObjectByType<TooltipUI>(FindObjectsInactive.Include);
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Author Limited Zone B1.1 counters");
        int undoGroup = Undo.GetCurrentGroup();
        int authored = 0;
        foreach(var p in data.placements)
        {
            if(prototype && !(Mathf.Abs(p.zoneX-36)<.01f && Mathf.Abs(p.zoneY-15)<.01f)) continue;
            var zone = zones.Single(z=>z.name==p.name && Vector2.Distance(z.transform.position,new Vector2(p.zoneX,p.zoneY))<.01f);
            var canvas = zone.GetComponentInChildren<Canvas>(true);
            if(canvas==null)throw new InvalidOperationException("Missing authored Canvas.");
            var visual = zone.GetComponent<LimitedZoneVisual>();
            var stone = zone.GetComponent<LimitedZoneStoneVisual>();
            var previous = new SerializedObject(visual);
            var oldCount = previous.FindProperty("text").objectReferenceValue as TMP_Text;
            var oldNext = previous.FindProperty("nextLimitText").objectReferenceValue as TMP_Text;
            if(zone.transform.Find("CounterOutline")!=null && canvas.transform.Find("LimitedZoneCounter")!=null)
                continue;
            var partialOutline = zone.transform.Find("CounterOutline");
            if(partialOutline!=null && new SerializedObject(stone).FindProperty("outlineSource").objectReferenceValue==null)
                Undo.DestroyObjectImmediate(partialOutline.gameObject);
            if(zone.transform.Find("CounterOutline")!=null || canvas.transform.Find("LimitedZoneCounter")!=null)
                throw new InvalidOperationException("Partial counter authoring found; inspect before proceeding.");
            var outlineGo = new GameObject("CounterOutline");
            Undo.RegisterCreatedObjectUndo(outlineGo,"Author counter outline");
            outlineGo.transform.SetParent(zone.transform,false);
            var shape = outlineGo.AddComponent<SpriteShapeController>();
            shape.enabled = false;
            shape.spriteShapeRenderer.enabled = false;
            shape.spline.Clear();
            // Append an open contour before closing it. Union shoulders can
            // contain short valid edges in the nonuniformly scaled local frame.
            shape.spline.isOpenEnded = true;
            for(int i=0;i<p.points.Length;i++)
            {
                var w = new Vector3(p.points[i].x,p.points[i].y,zone.transform.position.z);
                shape.spline.InsertPointAt(i,zone.transform.InverseTransformPoint(w));
                shape.spline.SetTangentMode(i,ShapeTangentMode.Linear);
            }
            shape.spline.isOpenEnded = false;
            SetReference(stone,"outlineSource",shape);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab,canvas.transform);
            instance.name = "LimitedZoneCounter";
            Undo.RegisterCreatedObjectUndo(instance,"Author counter content");
            var rt = instance.GetComponent<RectTransform>();
            float scale = p.emSizeWorld / 3f;
            var parentScale = canvas.transform.lossyScale;
            rt.localScale = new Vector3(scale/parentScale.x,scale/parentScale.y,1);
            rt.sizeDelta = new Vector2(p.faceWidth/scale,p.faceHeight/scale);
            rt.position = new Vector3(p.center.x,p.center.y,canvas.transform.position.z);
            var count = instance.transform.Find("Content/CountRow").GetComponent<TMP_Text>();
            var next = instance.transform.Find("Content/NextLevelRow").GetComponent<TMP_Text>();
            var pointer = instance.GetComponent<TooltipPointerHandler>();
            SetReference(pointer,"tooltipSource",zone);
            SetReference(pointer,"tooltipUI",tooltip);
            var pso = new SerializedObject(pointer);
            pso.FindProperty("canvasTarget").enumValueIndex = (int)TooltipCanvasTarget.SkillTree;
            pso.ApplyModifiedProperties();
            SetReference(visual,"text",count);
            SetReference(visual,"nextLimitText",next);
            SetReference(visual,"tooltipPointerHandler",pointer);
            SetReference(visual,"tooltipUI",tooltip);
            if(oldCount!=null){Undo.RecordObject(oldCount.gameObject,"Retire old counter");oldCount.gameObject.SetActive(false);}
            if(oldNext!=null){Undo.RecordObject(oldNext.gameObject,"Retire old next-level label");oldNext.gameObject.SetActive(false);}
            visual.Refresh();
            PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
            EditorUtility.SetDirty(stone);
            EditorUtility.SetDirty(visual);
            authored++;
        }
        Undo.CollapseUndoOperations(undoGroup);
        Canvas.ForceUpdateCanvases();
        EditorSceneManager.MarkSceneDirty(zones[0].gameObject.scene);
        return "Authored "+authored+" continuous outlines and counter instances; scene not saved yet.";
    }
    public static string SaveScene()
    {
        Ready();
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/MainScene.unity")throw new InvalidOperationException("Wrong active scene.");
        if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Scene save failed.");
        AssetDatabase.SaveAssets();
        return "MainScene and authored font/prefab assets saved.";
    }
    public static string Inspect()
    {
        var zones=UnityEngine.Object.FindObjectsByType<SkillTree.LimitedZone>(FindObjectsInactive.Include);
        var sb=new System.Text.StringBuilder();
        foreach(var z in zones){
            var v=new SerializedObject(z.GetComponent<LimitedZoneVisual>());
            var t=(TMP_Text)v.FindProperty("text").objectReferenceValue;
            var h=(TooltipPointerHandler)v.FindProperty("tooltipPointerHandler").objectReferenceValue;
            var s=new SerializedObject(z.GetComponent<LimitedZoneStoneVisual>());
            var outline=(SpriteShapeController)s.FindProperty("outlineSource").objectReferenceValue;
            sb.AppendLine(z.name+" at "+z.transform.position.ToString("F2")+" text="+t.text+" pos="+h.transform.position.ToString("F2")+" vertices="+(outline!=null?outline.spline.GetPointCount():0));
        }
        return sb.ToString();
    }
    public static string CapturePrototype() => Capture(36.1f,17,3.1f,"rectangles.png",false);
    public static string CaptureIrregular() => Capture(-22.7f,54.3f,4.6f,"irregular.png",false);
    public static string CaptureLarge() => Capture(.4f,42,5.2f,"large-square.png",false);
    public static string CaptureBottom() => Capture(.5f,-6.5f,3.1f,"broad-rectangle.png",false);
    public static string CaptureCopper() => Capture(36.1f,17,3.1f,"rectangles-copper.png",true);
    public static string CaptureAuthoredViews()
    {
        CapturePrototype();CaptureIrregular();CaptureLarge();CaptureBottom();
        Capture(23.5f,54.5f,5,"irregular-right.png",false);
        Capture(8.6f,42,3.8f,"irregular-center.png",false);
        return "Captured authored rectangle, square and three irregular placements.";
    }
    static string Capture(float x,float y,float size,string name,bool copper)
    {
        var cam=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).First(c=>c.name.Contains("SkillTree"));
        var position=cam.transform.position;
        var oldSize=cam.orthographicSize;
        var oldRect=cam.rect;
        var target=cam.targetTexture;
        var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1280,900,24);
        var renderers=UnityEngine.Object.FindObjectsByType<LimitedZoneStoneVisual>(FindObjectsInactive.Include)
            .Select(s=>(MeshRenderer)new SerializedObject(s).FindProperty("stoneRenderer").objectReferenceValue).ToArray();
        var blocks=new MaterialPropertyBlock[renderers.Length];
        try
        {
            for(int i=0;i<renderers.Length;i++)
            {
                blocks[i]=new MaterialPropertyBlock();renderers[i].GetPropertyBlock(blocks[i]);
                if(copper){var temp=new MaterialPropertyBlock();renderers[i].GetPropertyBlock(temp);temp.SetFloat("_LimitReached",1);renderers[i].SetPropertyBlock(temp);}
            }
            Canvas.ForceUpdateCanvases();
            cam.transform.position=new Vector3(x,y,position.z);
            cam.orthographicSize=size;
            cam.rect=new UnityEngine.Rect(0,0,1,1);
            cam.targetTexture=rt;
            cam.Render();
            RenderTexture.active=rt;
            var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);
            try{tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();File.WriteAllBytes(Output+name,tex.EncodeToPNG());}
            finally{UnityEngine.Object.DestroyImmediate(tex);}
        }
        finally
        {
            for(int i=0;i<renderers.Length;i++)if(blocks[i]!=null)renderers[i].SetPropertyBlock(blocks[i]);
            cam.transform.position=position;cam.orthographicSize=oldSize;cam.rect=oldRect;cam.targetTexture=target;
            RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        return Output+name;
    }
}
