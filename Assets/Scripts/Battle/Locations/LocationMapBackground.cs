using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public sealed class LocationMapBackground : MonoBehaviour
{
    [SerializeField] private ScrollRect mapScroll;
    [SerializeField] private RawImage background;
    [FormerlySerializedAs("biomeBoundary")]
    [SerializeField] private RectTransform mossBoundary;
    [SerializeField] private RectTransform patinaBoundary;
    [SerializeField, Min(1f)] private float textureTileSize = 1254f;

    private static readonly int BiomeCenters = Shader.PropertyToID("_BiomeCenters");
    private Material _originalMaterial;
    private Material _mapMaterial;

    private void OnEnable()
    {
        if (mapScroll == null || mapScroll.content == null || background == null ||
            mossBoundary == null || patinaBoundary == null)
            return;

        RectTransform content = mapScroll.content;
        float tileSize = Mathf.Max(1f, textureTileSize);
        float mossY = content.InverseTransformPoint(mossBoundary.position).y / tileSize;
        float patinaY = content.InverseTransformPoint(patinaBoundary.position).y / tileSize;
        _originalMaterial = background.material;
        _mapMaterial = new Material(_originalMaterial) { hideFlags = HideFlags.DontSave };
        _mapMaterial.SetVector(BiomeCenters, new Vector4(mossY, patinaY, 0f, 0f));
        background.material = _mapMaterial;

        RefreshTextureWindow();
        mapScroll.onValueChanged.AddListener(OnScrollChanged);
    }

    private void OnDisable()
    {
        if (mapScroll != null)
            mapScroll.onValueChanged.RemoveListener(OnScrollChanged);

        if (_mapMaterial == null)
            return;

        if (background != null && background.material == _mapMaterial)
            background.material = _originalMaterial;

        Destroy(_mapMaterial);
        _mapMaterial = null;
        _originalMaterial = null;
    }

    private void OnScrollChanged(Vector2 _)
    {
        RefreshTextureWindow();
    }

    private void RefreshTextureWindow()
    {
        RectTransform content = mapScroll.content;
        RectTransform backgroundRect = background.rectTransform;
        Matrix4x4 backgroundToContent = content.worldToLocalMatrix * backgroundRect.localToWorldMatrix;
        Vector2 lowerLeft = backgroundToContent.MultiplyPoint3x4(backgroundRect.rect.min);
        Vector2 upperRight = backgroundToContent.MultiplyPoint3x4(backgroundRect.rect.max);
        float tileSize = Mathf.Max(1f, textureTileSize);
        background.uvRect = new Rect(lowerLeft / tileSize, (upperRight - lowerLeft) / tileSize);
    }
}
