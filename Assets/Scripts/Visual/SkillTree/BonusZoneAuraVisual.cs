using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace SkillTree
{
    /// <summary>Animated presentation derived solely from the authored SpriteShape spline.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(SpriteShapeController))]
    public sealed class BonusZoneAuraVisual : MonoBehaviour
    {
        [SerializeField] private Material borderMaterial;
        [SerializeField] private Color tint = new Color(0.12f, 0.94f, 0.92f, 1f);
        [SerializeField, Range(0f, 0.3f)] private float fillOpacity = 0.065f;
        [SerializeField, Range(1f, 5f)] private float fillContrast = 2.6f;
        [SerializeField, Range(0.1f, 5f)] private float interiorDotDensity = 1.8f;
        [SerializeField, Range(0.003f, 0.06f)] private float interiorDotRadius = 0.018f;
        [SerializeField, Range(0f, 1f)] private float interiorDotIntensity = 0.5f;
        [SerializeField, Range(0f, 1f)] private float interiorDotSpeed = 0.12f;
        [SerializeField, Min(0.01f)] private float noiseScale = 0.8f;
        [SerializeField] private Vector2 flowVelocity = new Vector2(0.035f, 0.022f);
        [SerializeField, Min(0.001f)] private float contourWidth = 0.018f;
        [SerializeField, Min(0.01f)] private float haloWidth = 0.16f;
        [SerializeField, Range(0f, 4f)] private float contourBrightness = 1.25f;
        [SerializeField, Range(0f, 1f)] private float haloBrightness = 0.22f;
        [SerializeField, Min(0.1f)] private float sparkDensity = 10f;
        [SerializeField] private float sparkSpeed = 0.12f;
        [SerializeField, Range(0f, 3f)] private float sparkIntensity = 0.8f;
        [SerializeField] private float phaseSeed = 1.7f;
        [Header("Zone Source")]
        [SerializeField] private Transform source;
        [SerializeField, Min(0.01f)] private float sourceRadius = 0.36f;
        [SerializeField, Range(0f, 2f)] private float sourceStrength = 1f;

        public Color Tint => tint;

        private SpriteShapeController shape;
        private GameObject borderObject;
        private MeshRenderer borderRenderer;
        private Mesh borderMesh;
        private MaterialPropertyBlock properties;
        private MaterialPropertyBlock originalFillProperties;
        private int splineHash;
        private bool dirty;
        private Vector3 sourcePosition;
        private float displayedSourceRadius;
        private bool displayedSourceEnabled;
        private float sourceHover;

        private void OnEnable()
        {
            shape = GetComponent<SpriteShapeController>();
            properties = new MaterialPropertyBlock();
            originalFillProperties = new MaterialPropertyBlock();
            shape.spriteShapeRenderer.GetPropertyBlock(originalFillProperties);
            borderObject = new GameObject("Bonus Zone Aura Contour") { hideFlags = HideFlags.HideAndDontSave, layer = gameObject.layer };
            borderObject.transform.SetParent(transform, false);
            borderMesh = new Mesh { name = "BonusZone spline contour", hideFlags = HideFlags.HideAndDontSave };
            borderObject.AddComponent<MeshFilter>().sharedMesh = borderMesh;
            borderRenderer = borderObject.AddComponent<MeshRenderer>();
            borderRenderer.shadowCastingMode = ShadowCastingMode.Off;
            borderRenderer.receiveShadows = false;
            Refresh();
        }

        private void OnValidate() => dirty = true;

        private void Update()
        {
            // Only source geometry/quality changes rebuild the contour; animation stays on the GPU.
            if (shape != null && (dirty || GeometryHash() != splineHash)) Refresh();
            else if (shape != null && SourceChanged()) RefreshSourceProperties();
        }

        public void Refresh()
        {
            if (shape == null || borderMesh == null) { dirty = true; return; }
            dirty = false;
            splineHash = GeometryHash();
            var spline = shape.spline;
            borderMesh.Clear();
            int sourceCount = spline.GetPointCount();
            if (spline.isOpenEnded || sourceCount < 3) { Warn("requires a simple closed spline with at least three points"); return; }
            var points = new List<Vector2>();
            int samples = Mathf.Max(4, shape.splineDetail);
            for (int i = 0; i < sourceCount; i++)
            {
                int next = (i + 1) % sourceCount;
                Vector3 start = spline.GetPosition(i), end = spline.GetPosition(next);
                Vector3 right = spline.GetTangentMode(i) == ShapeTangentMode.Linear ? Vector3.zero : spline.GetRightTangent(i);
                Vector3 left = spline.GetTangentMode(next) == ShapeTangentMode.Linear ? Vector3.zero : spline.GetLeftTangent(next);
                // Use the same cubic controls and sampling quality as the native SpriteShape fill.
                int steps = right.sqrMagnitude < 0.00000001f && left.sqrMagnitude < 0.00000001f ? 1 : samples - 1;
                for (int step = 0; step < steps; step++)
                {
                    Vector2 point = steps == 1 ? start : BezierUtility.BezierPoint(start + right, start, end, end + left, (float)step / steps);
                    if (points.Count == 0 || (points[points.Count - 1] - point).sqrMagnitude > 0.00000001f)
                        points.Add(point);
                }
            }
            if (points.Count > 1 && (points[points.Count - 1] - points[0]).sqrMagnitude < 0.00000001f)
                points.RemoveAt(points.Count - 1);
            int count = points.Count;
            if (count < 3) { Warn("requires at least three distinct outline points"); return; }
            float perimeter = 0f;
            for (int i = 0; i < count; i++)
            {
                float length = Vector2.Distance(points[i], points[(i + 1) % count]);
                if (length < 0.0001f) { Warn("contains a duplicate point or zero-length edge"); return; }
                perimeter += length;
                for (int j = i + 2; j < count; j++)
                {
                    if (i == 0 && j == count - 1) continue;
                    if (Intersects(points[i], points[(i + 1) % count], points[j], points[(j + 1) % count]))
                    { Warn("contains intersecting edges"); return; }
                }
            }
            var vertices = new Vector3[(count + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[count * 6];
            float distance = 0f;
            float width = Mathf.Max(haloWidth, contourWidth * 3f);
            for (int i = 0; i <= count; i++)
            {
                int index = i % count;
                Vector2 incoming = (points[index] - points[(index + count - 1) % count]).normalized;
                Vector2 outgoing = (points[(index + 1) % count] - points[index]).normalized;
                Vector2 normal = new Vector2(-outgoing.y, outgoing.x);
                Vector2 join = new Vector2(-incoming.y, incoming.x) + normal;
                if (join.sqrMagnitude < 0.0001f) join = normal;
                join.Normalize();
                // Bounded joins prevent long spikes at acute corners, independently of winding.
                Vector2 offset = join * Mathf.Min(width / Mathf.Max(0.2f, Vector2.Dot(join, normal)), width * 3f);
                vertices[i * 2] = points[index] - offset;
                vertices[i * 2 + 1] = points[index] + offset;
                uv[i * 2] = new Vector2(distance / perimeter, -width);
                uv[i * 2 + 1] = new Vector2(distance / perimeter, width);
                if (i < count)
                {
                    int v = i * 2, t = i * 6;
                    triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
                    distance += Vector2.Distance(points[index], points[(index + 1) % count]);
                }
            }
            borderMesh.vertices = vertices;
            borderMesh.uv = uv;
            borderMesh.triangles = triangles;
            borderMesh.RecalculateBounds();
            borderRenderer.sharedMaterial = borderMaterial;
            borderRenderer.sortingLayerID = shape.spriteShapeRenderer.sortingLayerID;
            borderRenderer.sortingOrder = shape.spriteShapeRenderer.sortingOrder + 1;
            properties.Clear();
            properties.SetColor("_Tint", tint);
            properties.SetFloat("_Opacity", fillOpacity);
            properties.SetFloat("_FillContrast", fillContrast);
            properties.SetFloat("_DotDensity", interiorDotDensity);
            properties.SetFloat("_DotRadius", interiorDotRadius);
            properties.SetFloat("_DotIntensity", interiorDotIntensity);
            properties.SetFloat("_DotSpeed", interiorDotSpeed);
            properties.SetFloat("_NoiseScale", noiseScale);
            properties.SetVector("_Flow", new Vector4(flowVelocity.x, flowVelocity.y, -flowVelocity.y * 0.7f, flowVelocity.x * 0.8f));
            properties.SetFloat("_Phase", phaseSeed);
            shape.spriteShapeRenderer.SetPropertyBlock(properties);
            properties.SetFloat("_LineWidth", contourWidth);
            properties.SetFloat("_HaloWidth", width);
            properties.SetFloat("_Brightness", contourBrightness);
            properties.SetFloat("_HaloBrightness", haloBrightness);
            properties.SetFloat("_SparkCount", Mathf.Max(1f, Mathf.Round(perimeter * sparkDensity)));
            properties.SetFloat("_SparkSpeed", sparkSpeed / perimeter);
            properties.SetFloat("_SparkIntensity", sparkIntensity);
            borderRenderer.SetPropertyBlock(properties);
            RefreshSourceProperties();
        }

        public void SetSourceHover(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(sourceHover, value)) return;
            sourceHover = value;
            RefreshSourceProperties();
        }

        private Vector3 SourcePosition() => source != null ? transform.InverseTransformPoint(source.position) : Vector3.zero;
        private bool SourceEnabled() => source != null && source.gameObject.activeInHierarchy;
        private float SourceRadius()
        {
            if (source == null) return sourceRadius;
            Vector3 zoneScale = transform.lossyScale, scale = source.lossyScale;
            return sourceRadius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)) /
                   Mathf.Max(0.0001f, Mathf.Abs(zoneScale.x), Mathf.Abs(zoneScale.y));
        }
        private bool SourceChanged() => sourcePosition != SourcePosition() ||
            !Mathf.Approximately(displayedSourceRadius, SourceRadius()) || displayedSourceEnabled != SourceEnabled();

        private void RefreshSourceProperties()
        {
            if (shape == null || properties == null) return;
            sourcePosition = SourcePosition();
            displayedSourceRadius = SourceRadius();
            displayedSourceEnabled = SourceEnabled();
            shape.spriteShapeRenderer.GetPropertyBlock(properties);
            properties.SetVector("_SourcePosition", sourcePosition);
            properties.SetFloat("_SourceEnabled", displayedSourceEnabled ? 1f : 0f);
            properties.SetFloat("_SourceRadius", displayedSourceRadius);
            properties.SetFloat("_SourceStrength", sourceStrength);
            properties.SetFloat("_SourceHover", sourceHover);
            shape.spriteShapeRenderer.SetPropertyBlock(properties);
        }

        private int GeometryHash() => unchecked(shape.spline.GetHashCode() * 397 ^ shape.splineDetail);
        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        private static bool Intersects(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float denominator = Cross(b - a, d - c);
            if (Mathf.Abs(denominator) < 0.00001f)
                return Mathf.Abs(Cross(c - a, b - a)) < 0.00001f &&
                       Mathf.Max(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x)) <= Mathf.Min(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x)) &&
                       Mathf.Max(Mathf.Min(a.y, b.y), Mathf.Min(c.y, d.y)) <= Mathf.Min(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y));
            float u = Cross(c - a, d - c) / denominator;
            float v = Cross(c - a, b - a) / denominator;
            return u >= 0f && u <= 1f && v >= 0f && v <= 1f;
        }
        private void Warn(string message) => Debug.LogWarning("BonusZone aura " + message + ".", this);

        private void OnDisable()
        {
            if (shape != null && originalFillProperties != null) shape.spriteShapeRenderer.SetPropertyBlock(originalFillProperties);
            Release(borderObject);
            Release(borderMesh);
            borderObject = null;
            borderMesh = null;
        }
        private static void Release(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Destroy(resource); else DestroyImmediate(resource);
        }
    }
}
