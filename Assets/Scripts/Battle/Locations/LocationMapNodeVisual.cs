using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum LocationMapVisualKind { Auto, Location, Shop, Boss, Trial }

public sealed class LocationMapNodeVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private LocationMapVisualKind visualKind;
    [SerializeField] private RectTransform animatedRoot;
    [SerializeField] private Image frame;
    [SerializeField] private Image icon;
    [SerializeField] private GameObject completionBadge;
    [SerializeField] private GameObject lockBadge;
    [SerializeField] private Sprite[] icons = new Sprite[4];
    [SerializeField] private Sprite iconOverride;
    [SerializeField] private Color locationColor = new(.96f, .89f, .72f, 1f);
    [SerializeField] private Color shopColor = new(1f, .62f, .16f, 1f);
    [SerializeField] private Color bossColor = new(1f, .19f, .12f, 1f);
    [SerializeField] private Color trialColor = new(.23f, .65f, 1f, 1f);
    [SerializeField] private float rimBrightness = 1.4f;
    [SerializeField] private float hoverBrightness = 3.2f;
    [SerializeField, Range(0f, 1f)] private float lockedBrightness = .3f;
    [SerializeField] private float hoverScale = 1.06f;
    [SerializeField] private float hoverDuration = .18f;

    private static readonly int RimIntensity = Shader.PropertyToID("_RimIntensity");
    private static readonly int SurfaceBrightness = Shader.PropertyToID("_SurfaceBrightness");
    private Tween _scaleTween, _brightnessTween;
    private Material _frameMaterial;
    private Vector3 _baseScale = Vector3.one;
    private float _brightness = 1.4f;
    private bool _unlocked = true, _hovered, _selected;

    private void Awake()
    {
        if (animatedRoot != null) _baseScale = animatedRoot.localScale;
        EnsureMaterial();
    }

    private void OnEnable() => RetargetHover();

    public void SetState(Battle.LocationDefinition location, bool unlocked, bool completed)
    {
        _unlocked = unlocked;
        int kind = visualKind == LocationMapVisualKind.Auto
            ? (location != null && location.IsShop ? 1 : 0) : (int)visualKind - 1;
        kind = Mathf.Clamp(kind, 0, 3);
        Color color = kind == 1 ? shopColor : kind == 2 ? bossColor : kind == 3 ? trialColor : locationColor;
        color.a = 1f;
        if (frame != null) frame.color = color;
        if (icon != null)
        {
            icon.sprite = iconOverride != null ? iconOverride : kind < icons.Length ? icons[kind] : null;
            float brightness = unlocked ? 1f : .42f;
            icon.color = new Color(color.r * brightness, color.g * brightness, color.b * brightness, 1f);
        }
        if (completionBadge != null) completionBadge.SetActive(completed);
        if (lockBadge != null) lockBadge.SetActive(!unlocked);
        if (!unlocked) { _hovered = false; _selected = false; }
        RetargetHover();
    }

    public void OnPointerEnter(PointerEventData eventData) { _hovered = _unlocked; RetargetHover(); }
    public void OnPointerExit(PointerEventData eventData) { _hovered = false; RetargetHover(); }
    public void OnSelect(BaseEventData eventData) { _selected = _unlocked; RetargetHover(); }
    public void OnDeselect(BaseEventData eventData) { _selected = false; RetargetHover(); }

    private void EnsureMaterial()
    {
        if (!Application.isPlaying || frame == null || _frameMaterial != null || frame.material == null) return;
        _frameMaterial = new Material(frame.material) { name = "Location Frame (Instance)" };
        frame.material = _frameMaterial;
    }

    private void RetargetHover()
    {
        _scaleTween?.Kill();
        _brightnessTween?.Kill();
        bool active = _unlocked && (_hovered || _selected);
        Vector3 scale = _baseScale * (active ? hoverScale : 1f);
        float brightness = !_unlocked ? lockedBrightness : active ? hoverBrightness : rimBrightness;
        if (!Application.isPlaying || !isActiveAndEnabled)
        {
            if (animatedRoot != null) animatedRoot.localScale = scale;
            SetBrightness(brightness);
            return;
        }
        EnsureMaterial();
        if (animatedRoot != null)
            _scaleTween = animatedRoot.DOScale(scale, hoverDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        _brightnessTween = DOTween.To(() => _brightness, SetBrightness, brightness, hoverDuration)
            .SetEase(Ease.OutQuad).SetUpdate(true);
    }

    private void SetBrightness(float value)
    {
        _brightness = value;
        if (_frameMaterial == null || frame == null) return;
        float surface = _unlocked ? 1f : .65f;
        _frameMaterial.SetFloat(RimIntensity, value);
        _frameMaterial.SetFloat(SurfaceBrightness, surface);
        // uGUI uses a stencil-material copy inside the Scroll View's mask.
        var rendered = frame.materialForRendering;
        if (rendered != null && rendered != _frameMaterial)
        {
            rendered.SetFloat(RimIntensity, value);
            rendered.SetFloat(SurfaceBrightness, surface);
        }
    }

    private void OnDisable()
    {
        KillTweens();
        _hovered = _selected = false;
        if (animatedRoot != null) animatedRoot.localScale = _baseScale;
        SetBrightness(_unlocked ? rimBrightness : lockedBrightness);
    }

    private void OnDestroy()
    {
        KillTweens();
        if (_frameMaterial != null) Destroy(_frameMaterial);
    }

    private void KillTweens() { _scaleTween?.Kill(); _brightnessTween?.Kill(); }
}
