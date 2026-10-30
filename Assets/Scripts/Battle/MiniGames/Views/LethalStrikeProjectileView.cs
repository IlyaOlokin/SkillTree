using UnityEngine;

namespace Battle.MiniGames
{
    /// <summary>Moves an authored shader head, native TrailRenderer and optional backward sparks.</summary>
    [DisallowMultipleComponent]
    public sealed class LethalStrikeProjectileView : MonoBehaviour
    {
        [SerializeField] private MeshRenderer head;
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField, Min(.0001f)] private float unitsPerPixel = .01f;

        private static readonly int AnimationTimeId = Shader.PropertyToID("_AnimationTime");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int DirectionId = Shader.PropertyToID("_Direction");
        private static readonly int GeometryScaleId = Shader.PropertyToID("_GeometryScale");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private ParticleSystemRenderer _sparksRenderer;
        private MaterialPropertyBlock _properties;
        private Color _sparksEmission = Color.white;
        private Vector2 _lastPosition, _direction = Vector2.down;
        private bool _sparksHaveEmission, _visible;
        private double _startedAt;

        public bool IsConfigured => head != null && trail != null;

        private void Awake() => CacheRenderers();

        public void Show(Vector2 position, float alpha, float seed)
        {
            Vector2 motion = position - _lastPosition;
            Show(position, _visible && motion.sqrMagnitude > .00001f ? motion.normalized : _direction, alpha, seed);
        }

        public void Show(Vector2 position, Vector2 direction, float alpha, float seed)
        {
            alpha = Mathf.Clamp01(alpha);
            if (alpha <= 0f) { Hide(); return; }
            bool begin = !_visible;
            if (begin) ResetVisual();
            _direction = direction.sqrMagnitude > .00001f ? direction.normalized : Vector2.down;
            _lastPosition = position;
            Vector3 local = transform.localPosition;
            local.x = position.x * unitsPerPixel;
            local.y = position.y * unitsPerPixel;
            transform.localPosition = local;

            // The parent and TrailRenderer never rotate. Only the spark emitter aims backward.
            if (sparks != null)
                sparks.transform.localRotation = Quaternion.LookRotation(
                    new Vector3(-_direction.x, -_direction.y, 0f), Vector3.forward);

            if (begin)
            {
                _visible = true;
                _startedAt = Time.unscaledTimeAsDouble;
                if (head != null) head.enabled = true;
                if (trail != null)
                {
                    // Seed the new path after moving; no segment may bridge from the previous spawn.
                    trail.Clear();
                    trail.AddPosition(trail.transform.position);
                    trail.emitting = true;
                }
                if (sparks != null)
                {
                    sparks.randomSeed = (unchecked((uint)seed.GetHashCode()) ^ 0x6C8E9CF5u) | 1u;
                    sparks.Play(false);
                }
            }

            float clock = (float)(Time.unscaledTimeAsDouble - _startedAt);
            if (head != null)
            {
                head.GetPropertyBlock(_properties);
                _properties.SetFloat(AnimationTimeId, clock);
                _properties.SetFloat(SeedId, seed);
                _properties.SetFloat(OpacityId, alpha);
                _properties.SetVector(DirectionId, new Vector4(_direction.x, _direction.y, 0f, 0f));
                head.SetPropertyBlock(_properties);
            }
            if (trail != null)
            {
                trail.GetPropertyBlock(_properties);
                _properties.SetFloat(AnimationTimeId, clock);
                _properties.SetFloat(SeedId, seed);
                _properties.SetFloat(OpacityId, alpha);
                _properties.SetFloat(GeometryScaleId, Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.x)));
                trail.SetPropertyBlock(_properties);
            }
            if (_sparksRenderer != null)
            {
                _sparksRenderer.GetPropertyBlock(_properties);
                _properties.SetFloat(AnimationTimeId, clock);
                _properties.SetFloat(SeedId, seed);
                _properties.SetFloat(OpacityId, alpha);
                _properties.SetVector(DirectionId, new Vector4(-_direction.x, -_direction.y, 0f, 0f));
                if (_sparksHaveEmission)
                {
                    var emission = _sparksEmission;
                    emission.a *= alpha;
                    _properties.SetColor(EmissionColorId, emission);
                }
                _sparksRenderer.SetPropertyBlock(_properties);
            }
        }

        public void Hide()
        {
            if (!_visible) return;
            _visible = false;
            if (head != null) head.enabled = false;
            if (trail != null) trail.emitting = false;
            if (sparks != null) sparks.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        public void ResetVisual()
        {
            CacheRenderers();
            _visible = false;
            _lastPosition = Vector2.zero;
            _direction = Vector2.down;
            if (head != null) head.enabled = false;
            if (trail != null) { trail.emitting = false; trail.Clear(); }
            if (sparks != null) sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void CacheRenderers()
        {
            _properties ??= new MaterialPropertyBlock();
            if (_sparksRenderer == null && sparks != null)
            {
                _sparksRenderer = sparks.GetComponent<ParticleSystemRenderer>();
                Material material = _sparksRenderer != null ? _sparksRenderer.sharedMaterial : null;
                _sparksHaveEmission = material != null && material.HasProperty(EmissionColorId);
                if (_sparksHaveEmission) _sparksEmission = material.GetColor(EmissionColorId);
            }
        }

        private void OnDisable() => ResetVisual();
    }
}
