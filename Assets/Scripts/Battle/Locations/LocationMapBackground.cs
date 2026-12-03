using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class LocationMapBackground : MonoBehaviour, IMaterialModifier
{
    [SerializeField] private ScrollRect mapScroll;
    [SerializeField] private RawImage background;
    [SerializeField, Min(1f)] private float textureTileSize = 1254f;

    private static readonly int BottomTint = Shader.PropertyToID("_BottomTint");
    private static readonly int TransitionCount = Shader.PropertyToID("_TransitionCount");
    private static readonly int TransitionData = Shader.PropertyToID("_TransitionData");
    private static readonly int ContentTop = Shader.PropertyToID("_ContentTop");
    private static readonly int MapUvTransform = Shader.PropertyToID("_MapUvTransform");

    private LocationMapBackgroundPalette _palette;
    private Material _sourceMaterial;
    private Material _mapMaterial;
    private Texture2D _transitionTexture;
#if UNITY_EDITOR
    private int _paletteRevision;
    private float _previewTileSize;
#endif

    private void OnEnable()
    {
        if (mapScroll == null || mapScroll.content == null || background == null)
            return;

        _palette = Resources.Load<LocationMapBackgroundPalette>("WorldMapBackgroundPalette");
        mapScroll.onValueChanged.AddListener(OnScrollChanged);
        background.SetMaterialDirty();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.update += RefreshPreview;
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= RefreshPreview;
#endif
        if (mapScroll != null)
            mapScroll.onValueChanged.RemoveListener(OnScrollChanged);

        if (background != null)
            background.SetMaterialDirty();
        Release(_mapMaterial);
        Release(_transitionTexture);
        _transitionTexture = null;
        _mapMaterial = null;
        _sourceMaterial = null;
    }

    public Material GetModifiedMaterial(Material source)
    {
        if (!isActiveAndEnabled || mapScroll == null || mapScroll.content == null ||
            background == null || source == null || !source.HasProperty(TransitionData))
            return source;

        if (_mapMaterial == null || _sourceMaterial != source)
        {
            Release(_mapMaterial);
            _sourceMaterial = source;
            _mapMaterial = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            ApplyPalette();
        }

        RefreshTextureWindow();
        return _mapMaterial;
    }

    private void ApplyPalette()
    {
        Release(_transitionTexture);
        _transitionTexture = null;
        _mapMaterial.SetTexture(TransitionData, null);
        _mapMaterial.SetFloat(TransitionCount, 0f);
        if (_palette == null)
            return;

        float tileSize = Mathf.Max(1f, textureTileSize);
#if UNITY_EDITOR
        _paletteRevision = _palette.Revision;
        _previewTileSize = tileSize;
#endif
        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        Color bottomColor = _palette.BottomColor;
        _mapMaterial.SetVector(BottomTint, linear ? bottomColor.linear : bottomColor);

        int count = _palette.Transitions.Count;
        if (count == 0)
            return;

        _transitionTexture = new Texture2D(2, count, TextureFormat.RGBAFloat, false, true)
        {
            name = "World Map Background Transitions",
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        // Each row stores the transition geometry and the tint above it.
        var pixels = new Color[count * 2];
        int pixel = 0;
        foreach (var transition in _palette.Transitions.OrderByDescending(transition => transition.DistanceFromTop))
        {
            pixels[pixel++] = new Color(-transition.DistanceFromTop / tileSize,
                Mathf.Max(0f, transition.Height) / tileSize, transition.MaskOffset, 0f);
            Color colorAbove = transition.ColorAbove;
            pixels[pixel++] = linear ? colorAbove.linear : colorAbove;
        }

        _transitionTexture.SetPixels(pixels);
        _transitionTexture.Apply(false, true);
        _mapMaterial.SetTexture(TransitionData, _transitionTexture);
        _mapMaterial.SetFloat(TransitionCount, count);
    }

    private void OnScrollChanged(Vector2 _)
    {
        if (_mapMaterial != null)
            RefreshTextureWindow();
    }

    private void RefreshTextureWindow()
    {
        if (mapScroll == null || mapScroll.content == null || background == null)
            return;

        RectTransform content = mapScroll.content;
        RectTransform backgroundRect = background.rectTransform;
        Matrix4x4 backgroundToContent = content.worldToLocalMatrix * backgroundRect.localToWorldMatrix;
        Vector2 lowerLeft = backgroundToContent.MultiplyPoint3x4(backgroundRect.rect.min);
        Vector2 upperRight = backgroundToContent.MultiplyPoint3x4(backgroundRect.rect.max);
        float tileSize = Mathf.Max(1f, textureTileSize);
        Rect sourceUv = background.uvRect;
        Vector2 scale = (upperRight - lowerLeft) / tileSize;
        scale.x /= Mathf.Approximately(sourceUv.width, 0f) ? 1f : sourceUv.width;
        scale.y /= Mathf.Approximately(sourceUv.height, 0f) ? 1f : sourceUv.height;
        Vector2 offset = lowerLeft / tileSize - Vector2.Scale(sourceUv.min, scale);

        // Keep the authored RawImage unchanged when previewing the map in Edit Mode.
        _mapMaterial.SetVector(MapUvTransform, new Vector4(scale.x, scale.y, offset.x, offset.y));
        _mapMaterial.SetFloat(ContentTop, content.rect.yMax / tileSize);
    }

#if UNITY_EDITOR
    private void RefreshPreview()
    {
        if (_mapMaterial == null)
            return;

        if (_palette != null && (_paletteRevision != _palette.Revision ||
            _previewTileSize != Mathf.Max(1f, textureTileSize)))
        {
            ApplyPalette();
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
            UnityEditor.SceneView.RepaintAll();
        }

        if (!Application.IsPlaying(gameObject))
            RefreshTextureWindow();
    }
#endif

    private void Release(Object resource)
    {
        if (resource == null)
            return;

        if (Application.IsPlaying(gameObject))
            Destroy(resource);
        else
            DestroyImmediate(resource);
    }
}
