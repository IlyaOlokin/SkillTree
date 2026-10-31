using DG.Tweening;
using UnityEngine;
using UnityEngine.Splines;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum LocationMapPathState { Completed, Current, Incomplete }

// Native line geometry; the material repeats the dash pattern along its length.
[ExecuteAlways, RequireComponent(typeof(SplineContainer), typeof(LineRenderer))]
public sealed class LocationMapPath : MonoBehaviour
{
    [SerializeField] private LocationMapButton from;
    [SerializeField] private LocationMapButton to;
    [SerializeField] private SplineContainer curve;
    [SerializeField] private LineRenderer line;
    [SerializeField] private RectTransform viewport;
    [SerializeField, Min(1f)] private float dashLength = 8f;
    [SerializeField, Min(1f)] private float dashGap = 6f;
    [SerializeField, Min(.5f)] private float width = 3.2f;
    [SerializeField, Range(8, 128)] private int samplesPerCurve = 32;
    [SerializeField] private Color completedColor = new(1f, .87f, .56f, 1f);
    [SerializeField] private Color incompleteColor = new(.2f, .18f, .14f, 1f);
    [SerializeField, Min(.2f)] private float pulsePeriod = 1.6f;

    private static readonly int PathColor = Shader.PropertyToID("_PathColor");
    private static readonly int DashRatio = Shader.PropertyToID("_DashRatio");
    private static readonly int ClipRect = Shader.PropertyToID("_ClipRect");
    private static readonly int WorldToClip = Shader.PropertyToID("_WorldToClip");
    private static readonly int UseClip = Shader.PropertyToID("_UseClip");
    private MaterialPropertyBlock _properties;
    private Tween _pulseTween;
    private float _pulsePhase;
    private LocationMapPathState _state;
    private bool _hasState, _contextValid;
    private Matrix4x4 _lastClipMatrix;
    private Rect _lastClipRect;
    private float _lastWidth, _lastPeriod, _lastRatio;

    public LocationMapButton From => from;
    public LocationMapButton To => to;
    public LocationMapPathState State => _state;

    public void RefreshState()
    {
        var state = from != null && to != null && from.IsCompleted
            ? to.IsCompleted ? LocationMapPathState.Completed : LocationMapPathState.Current
            : LocationMapPathState.Incomplete;
        if (!_hasState || state != _state)
        {
            _pulseTween?.Kill();
            _pulseTween = null;
            _state = state;
            _hasState = true;
        }
        RefreshRenderingContext();
        if (_state == LocationMapPathState.Current && Application.isPlaying && isActiveAndEnabled)
        {
            ApplyPulse(_pulsePhase);
            if (_pulseTween == null || !_pulseTween.IsActive())
                _pulseTween = DOTween.To(() => _pulsePhase, ApplyPulse, _pulsePhase + Mathf.PI * 2f, pulsePeriod)
                    .SetEase(Ease.Linear).SetLoops(-1, LoopType.Incremental).SetUpdate(true);
        }
        else ApplyColor(_state == LocationMapPathState.Completed ? completedColor : incompleteColor);
    }

    private void ApplyPulse(float phase)
    {
        _pulsePhase = phase;
        // Completed paths remain the brightest even at the pulse's peak.
        ApplyColor(Color.Lerp(incompleteColor, completedColor, .48f + .34f * Mathf.Cos(phase)));
    }

    private void ApplyColor(Color color)
    {
        if (line == null) return;
        color.a = 1f;
        if (_properties == null) _properties = new MaterialPropertyBlock();
        _properties.SetColor(PathColor, color);
        line.SetPropertyBlock(_properties);
    }

    private void RefreshRenderingContext()
    {
        if (line == null) return;
        float period = Mathf.Max(1f, dashLength + dashGap);
        float ratio = dashLength / period;
        Matrix4x4 matrix = viewport != null ? viewport.worldToLocalMatrix : Matrix4x4.identity;
        Rect rect = viewport != null ? viewport.rect : default;
        if (_contextValid && matrix == _lastClipMatrix && rect == _lastClipRect &&
            Mathf.Approximately(width, _lastWidth) &&
            Mathf.Approximately(period, _lastPeriod) && Mathf.Approximately(ratio, _lastRatio)) return;
        _contextValid = true;
        _lastClipMatrix = matrix; _lastClipRect = rect;
        _lastWidth = width; _lastPeriod = period; _lastRatio = ratio;
        // With local-space positions Unity scales both the ribbon and its tiled UVs
        // with the Canvas transform. Keep these values in the authored UI units.
        line.widthMultiplier = width;
        line.textureScale = new Vector2(1f / period, 1f);
        if (_properties == null) _properties = new MaterialPropertyBlock();
        _properties.SetFloat(DashRatio, ratio);
        _properties.SetFloat(UseClip, viewport != null ? 1f : 0f);
        _properties.SetMatrix(WorldToClip, matrix);
        _properties.SetVector(ClipRect, new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
        line.SetPropertyBlock(_properties);
    }

    private void OnEnable()
    {
        _contextValid = false;
        RefreshState();
        Canvas.willRenderCanvases += RefreshRenderingContext;
#if UNITY_EDITOR
        Spline.Changed += OnSplineChanged;
#endif
    }

    private void OnDisable()
    {
        _pulseTween?.Kill();
        _pulseTween = null;
        Canvas.willRenderCanvases -= RefreshRenderingContext;
#if UNITY_EDITOR
        Spline.Changed -= OnSplineChanged;
        EditorApplication.delayCall -= DelayedRebuild;
        _scheduled = false;
#endif
    }

    private void OnDestroy() => _pulseTween?.Kill();

#if UNITY_EDITOR
    private bool _scheduled;
    private void OnValidate() => ScheduleRebuild();
    private void OnSplineChanged(Spline spline, int knot, SplineModification modification)
    {
        if (curve != null && curve.Spline == spline) ScheduleRebuild();
    }
    private void ScheduleRebuild()
    {
        if (Application.isPlaying || _scheduled) return;
        _scheduled = true;
        EditorApplication.delayCall += DelayedRebuild;
    }
    private void DelayedRebuild()
    {
        _scheduled = false;
        if (this != null && !EditorApplication.isPlayingOrWillChangePlaymode) RebuildLine();
    }

    [ContextMenu("Snap Endpoints To Locations")]
    public void SnapEndpoints()
    {
        if (curve == null || from == null || to == null || curve.Spline.Count < 2) return;
        Undo.RecordObject(curve, "Snap map path endpoints");
        var first = curve.Spline[0];
        var last = curve.Spline[curve.Spline.Count - 1];
        first.Position = curve.transform.InverseTransformPoint(from.RectTransform.TransformPoint(from.RectTransform.rect.center));
        last.Position = curve.transform.InverseTransformPoint(to.RectTransform.TransformPoint(to.RectTransform.rect.center));
        curve.Spline[0] = first;
        curve.Spline[curve.Spline.Count - 1] = last;
        PrefabUtility.RecordPrefabInstancePropertyModifications(curve);
        RebuildLine();
    }

    [ContextMenu("Rebuild Line From Spline")]
    public void RebuildLine()
    {
        if (Application.isPlaying || curve == null || line == null || curve.Spline.Count < 2) return;
        int segments = Mathf.Max(8, samplesPerCurve) * (curve.Spline.Count - 1);
        var points = new Vector3[segments + 1];
        for (int i = 0; i <= segments; i++)
            points[i] = line.transform.InverseTransformPoint(curve.EvaluatePosition(i / (float)segments));
        Undo.RecordObject(line, "Update native map line");
        line.useWorldSpace = false;
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.loop = curve.Spline.Closed;
        _contextValid = false;
        RefreshState();
        EditorUtility.SetDirty(line);
        if (PrefabUtility.IsPartOfPrefabInstance(line)) PrefabUtility.RecordPrefabInstancePropertyModifications(line);
    }
#endif
}
