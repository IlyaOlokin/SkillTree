using System;
using UnityEngine;
using UnityEngine.U2D;

namespace Visual
{
    public interface ILimitedZoneStatus
    {
        int MaxAllocatedNode { get; }
        int CurrentAllocatedCount { get; }
        event Action OnAllocatedCountChanged;
    }

    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class LimitedZoneStoneVisual : MonoBehaviour
    {
        private const int MaxOutlinePoints = 128;
        private const float BoundsPadding = 0.28f;
        private const float MinPointDistance = 0.0001f;
        private static readonly int QuadSizeId = Shader.PropertyToID("_QuadSize");
        private static readonly int QuadCenterId = Shader.PropertyToID("_QuadCenter");
        private static readonly int ShapeSizeId = Shader.PropertyToID("_ShapeSize");
        private static readonly int CornerCutId = Shader.PropertyToID("_CornerCut");
        private static readonly int OutlineCountId = Shader.PropertyToID("_OutlineCount");
        private static readonly int OutlinePointsId = Shader.PropertyToID("_OutlinePoints");
        private static readonly int LimitReachedId = Shader.PropertyToID("_LimitReached");

        [SerializeField, Tooltip("Render quad fitted to the zone by this component. Edit the outline to reshape the plate.")]
        private MeshRenderer stoneRenderer;
        [SerializeField] private SpriteShapeController outlineSource;

        private readonly Vector4[] outline = new Vector4[MaxOutlinePoints];
        private SpriteShapeController sourceShape;
        private SpriteRenderer plate;
        private ILimitedZoneStatus limitedZone;
        private Renderer sourceRenderer;
        private MaterialPropertyBlock properties;
        private bool sourceHidden;
        private bool sourceWasHidden;
        private bool dirty;
        private bool limitReached;
        private int lastSplineHash;
        private int lastSplineDetail;
        private SpriteShapeController lastOutlineShape;
        private Matrix4x4 lastOutlineToZone;
        private Vector2 lastScale;
        private Bounds lastPlateBounds;
        private Vector3 lastQuadPosition;
        private Vector3 lastQuadScale;

        private void OnEnable()
        {
            sourceShape = GetComponent<SpriteShapeController>();
            plate = GetComponent<SpriteRenderer>();
            sourceRenderer = sourceShape != null ? sourceShape.spriteShapeRenderer : plate;
            limitedZone = Application.IsPlaying(gameObject) ? GetComponent<ILimitedZoneStatus>() : null;
            if (limitedZone != null)
                limitedZone.OnAllocatedCountChanged += UpdateLimitGlow;
            limitReached = IsAtLimit();
            dirty = true;
            RefreshIfNeeded();
        }

        private void OnValidate() => dirty = true;

        private void Update() => RefreshIfNeeded();

        private void OnDisable()
        {
            if (limitedZone != null)
                limitedZone.OnAllocatedCountChanged -= UpdateLimitGlow;
            SetVisualActive(false);
        }

        private bool IsAtLimit() =>
            limitedZone != null && limitedZone.CurrentAllocatedCount >= limitedZone.MaxAllocatedNode;

        private void UpdateLimitGlow()
        {
            bool next = IsAtLimit();
            if (limitReached == next)
                return;

            limitReached = next;
            if (stoneRenderer == null || properties == null)
                return;

            properties.SetFloat(LimitReachedId, limitReached ? 1f : 0f);
            stoneRenderer.SetPropertyBlock(properties);
        }

        private void RefreshIfNeeded()
        {
            if (stoneRenderer == null || sourceRenderer == null)
                return;

            Vector3 scale3 = transform.lossyScale;
            var scale = new Vector2(Mathf.Abs(scale3.x), Mathf.Abs(scale3.y));
            Bounds plateBounds = plate != null ? plate.localBounds : default;
            SpriteShapeController shape = outlineSource != null ? outlineSource : sourceShape;
            Matrix4x4 outlineToZone = shape != null && shape.transform != transform
                ? transform.worldToLocalMatrix * shape.transform.localToWorldMatrix
                : Matrix4x4.identity;
            int splineHash = shape != null ? shape.spline.GetHashCode() : 0;
            int splineDetail = shape != null ? shape.splineDetail : 0;
            Transform quad = stoneRenderer.transform;
            bool quadMoved = sourceHidden && (quad.localPosition != lastQuadPosition ||
                quad.localScale != lastQuadScale || quad.localRotation != Quaternion.identity);
            if (!dirty && scale.Equals(lastScale) && plateBounds.Equals(lastPlateBounds) &&
                shape == lastOutlineShape && outlineToZone.Equals(lastOutlineToZone) &&
                splineHash == lastSplineHash && splineDetail == lastSplineDetail && !quadMoved)
                return;

            dirty = false;
            lastScale = scale;
            lastPlateBounds = plateBounds;
            lastSplineHash = splineHash;
            lastSplineDetail = splineDetail;
            lastOutlineShape = shape;
            lastOutlineToZone = outlineToZone;

            if (stoneRenderer.sharedMaterial == null || scale.x < MinPointDistance || scale.y < MinPointDistance)
            {
                SetVisualActive(false);
                return;
            }

            int count = 0;
            Vector2 min;
            Vector2 max;
            Vector2 origin = Vector2.zero;
            if (shape != null)
            {
                count = ReadOutline(shape, outlineToZone, scale, splineDetail);
                if (count < 3)
                {
                    SetVisualActive(false);
                    return;
                }

                min = max = outline[0];
                for (int i = 1; i < count; i++)
                {
                    min = Vector2.Min(min, outline[i]);
                    max = Vector2.Max(max, outline[i]);
                }
            }
            else
            {
                origin = plateBounds.center;
                max = Vector2.Scale(plateBounds.extents, scale);
                min = -max;
            }

            Vector2 size = max - min;
            if (size.x < MinPointDistance || size.y < MinPointDistance)
            {
                SetVisualActive(false);
                return;
            }

            Vector2 center = (min + max) * 0.5f;
            Vector2 quadSize = size + Vector2.one * (2f * BoundsPadding);
            lastQuadPosition = new Vector3(origin.x + center.x / scale.x, origin.y + center.y / scale.y, 0f);
            lastQuadScale = new Vector3(quadSize.x / scale.x, quadSize.y / scale.y, 1f);
            quad.SetLocalPositionAndRotation(lastQuadPosition, Quaternion.identity);
            quad.localScale = lastQuadScale;

            properties ??= new MaterialPropertyBlock();
            properties.SetVector(QuadSizeId, quadSize);
            properties.SetVector(QuadCenterId, center);
            properties.SetVector(ShapeSizeId, size * 0.5f);
            properties.SetFloat(CornerCutId, Mathf.Min(0.08f, Mathf.Min(size.x, size.y) * 0.1f));
            properties.SetFloat(OutlineCountId, count);
            properties.SetFloat(LimitReachedId, limitReached ? 1f : 0f);
            if (count != 0)
                properties.SetVectorArray(OutlinePointsId, outline);
            stoneRenderer.SetPropertyBlock(properties);
            SetVisualActive(true);
        }

        private int ReadOutline(SpriteShapeController shape, Matrix4x4 outlineToZone, Vector2 scale, int splineDetail)
        {
            Spline spline = shape.spline;
            int pointCount = spline.GetPointCount();
            if (spline.isOpenEnded || pointCount < 3 || pointCount > MaxOutlinePoints)
                return 0;

            int curveSteps = Mathf.Clamp(splineDetail - 1, 3, MaxOutlinePoints);
            int curvedEdges = 0;
            for (int i = 0; i < pointCount; i++)
            {
                if (spline.GetTangentMode(i) != ShapeTangentMode.Linear ||
                    spline.GetTangentMode((i + 1) % pointCount) != ShapeTangentMode.Linear)
                    curvedEdges++;
            }

            if (curvedEdges > 0)
                curveSteps = Mathf.Min(curveSteps, 1 + (MaxOutlinePoints - pointCount) / curvedEdges);

            int count = 0;
            for (int i = 0; i < pointCount; i++)
            {
                int next = (i + 1) % pointCount;
                Vector3 start = spline.GetPosition(i);
                Vector3 end = spline.GetPosition(next);
                Vector3 right = spline.GetTangentMode(i) == ShapeTangentMode.Linear ? Vector3.zero : spline.GetRightTangent(i);
                Vector3 left = spline.GetTangentMode(next) == ShapeTangentMode.Linear ? Vector3.zero : spline.GetLeftTangent(next);
                int steps = right == Vector3.zero && left == Vector3.zero ? 1 : curveSteps;
                for (int j = 0; j < steps; j++)
                {
                    Vector3 sourcePoint = steps == 1 ? start : BezierUtility.BezierPoint(start + right, start, end, end + left, (float)j / steps);
                    Vector2 point = Vector2.Scale(outlineToZone.MultiplyPoint3x4(sourcePoint), scale);
                    if (count == 0 || (point - (Vector2)outline[count - 1]).sqrMagnitude > MinPointDistance * MinPointDistance)
                        outline[count++] = point;
                }
            }

            if (count > 1 && ((Vector2)outline[0] - (Vector2)outline[count - 1]).sqrMagnitude <= MinPointDistance * MinPointDistance)
                count--;
            return count;
        }

        private void SetVisualActive(bool visible)
        {
            if (stoneRenderer != null)
                stoneRenderer.forceRenderingOff = !visible;

            if (sourceRenderer == null || sourceHidden == visible)
                return;

            if (visible)
                sourceWasHidden = sourceRenderer.forceRenderingOff;
            sourceRenderer.forceRenderingOff = visible || sourceWasHidden;
            sourceHidden = visible;
        }
    }
}
