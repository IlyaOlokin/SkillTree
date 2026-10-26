using System.Collections.Generic;
using DG.Tweening;
using SkillTree;
using UnityEngine;
using UnityEngine.Serialization;

namespace Visual
{
    /// <summary>Owns a manually authored node aura. NodeVisual supplies event-driven state updates.</summary>
    [DisallowMultipleComponent]
    public sealed class NodeDamageAuraVisual : MonoBehaviour
    {
        private static readonly int VisibilityId = Shader.PropertyToID("_Visibility");
        private static readonly int StateScaleId = Shader.PropertyToID("_StateScale");
        private static readonly int AnimationWeightId = Shader.PropertyToID("_AnimationWeight");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        [Header("Manual aura")]
        [Tooltip("Show the selected aura on this node. Damage modifiers do not enable an aura.")]
        [SerializeField] private bool hasAura;
        [SerializeField] private NodeDamageAuraType auraType = NodeDamageAuraType.Light;
        [Tooltip("Scales the aura outside the node frame without moving its inner edge.")]
        [SerializeField, Range(0.1f, 1.5f)] private float auraSize = 1f;

        [SerializeField, HideInInspector] private GameObject lightAuraPrefab;
        [SerializeField, HideInInspector] private GameObject darknessAuraPrefab;

        [Header("Unallocated state")]
        [FormerlySerializedAs("inactiveBrightness")]
        [SerializeField, Range(0f, 1f)] private float unallocatedBrightness = 0.22f;
        [SerializeField, Range(0.1f, 1f)] private float unallocatedSize = 0.7f;

        [Header("Size transition")]
        [Tooltip("Seconds to blend aura size after allocation or refund. Zero changes it immediately.")]
        [SerializeField, Min(0f)] private float sizeTransitionDuration = 0.35f;

        private readonly List<Renderer> _renderers = new();
        private readonly List<bool> _initialRendererStates = new();
        private readonly List<ParticleSystem> _particles = new();
        private readonly List<Vector3> _particleBaseScales = new();
        private readonly List<GameObject> _instances = new();
        private MaterialPropertyBlock _properties;
        private Node _node;
        private SpriteRenderer _border;
        private int _seed;
        private bool _initialized;
        private bool _presentationVisible = true;
        private bool _allocated;
        private bool _hasAppliedState;
        private bool _appliedVisible;
        private bool _appliedAllocated;
        private float _appliedBrightness;
        private float _appliedSize;
        private NodeDamageAuraKind _appliedKind;
        private Tween _sizeTransition;
        private float _displayedSize;
        private float _targetSize;
        private bool _sizeInitialized;
#if UNITY_EDITOR
        private bool _inspectorRefreshQueued;
#endif

        public bool HasAura => hasAura;
        public NodeDamageAuraType AuraType => auraType;
        public float AuraSize => auraSize;
        public NodeDamageAuraKind Kind { get; private set; }
        public IReadOnlyList<Renderer> ManagedRenderers => _renderers;

        public void Initialize(Node node, SpriteRenderer border)
        {
            if (_initialized && _node == node && _border == border)
                return;

            ReleaseVisuals();
            _node = node;
            _border = border;
            _properties ??= new MaterialPropertyBlock();
            _seed = StableSeed(node != null ? node.SaveId : gameObject.name);
            Kind = !hasAura ? NodeDamageAuraKind.None
                : auraType == NodeDamageAuraType.Darkness ? NodeDamageAuraKind.Darkness : NodeDamageAuraKind.Light;
            _allocated = node != null && node.IsAllocated;
            _initialized = true;
            CreateVisuals();
            ApplyPresentation();
        }

        public void RefreshState(Node node)
        {
            if (!_initialized || _node != node)
                Initialize(node, _border);

            _allocated = node != null && node.IsAllocated;
            ApplyPresentation();
        }

        /// <summary>Explicitly selects the aura; never reads the node's modifiers.</summary>
        public void SetAura(bool enabled, NodeDamageAuraType type)
        {
            if (hasAura == enabled && auraType == type)
                return;
            hasAura = enabled;
            auraType = type;
            RefreshContent();
        }

        public void SetAuraSize(float size)
        {
            auraSize = Mathf.Clamp(size, 0.1f, 1.5f);
            if (_initialized)
                ApplyPresentation();
        }

        /// <summary>Rebuilds this owner's selected visual after authored settings or prefab changes.</summary>
        public void RefreshContent()
        {
            if (!_initialized)
                return;

            Node node = _node;
            SpriteRenderer border = _border;
            _initialized = false;
            Initialize(node, border);
        }

        public void SetPresentationVisible(bool visible)
        {
            _presentationVisible = visible;
            if (_initialized)
                ApplyPresentation();
        }

        public bool OwnsRenderer(Renderer renderer)
        {
            return renderer != null && _renderers.Contains(renderer);
        }

        private void OnEnable()
        {
            if (_initialized)
                ApplyPresentation();
        }

        private void OnDisable()
        {
            if (_initialized)
                ApplyPresentation();
        }

        private void OnValidate()
        {
            auraSize = Mathf.Clamp(auraSize, 0.1f, 1.5f);
            unallocatedSize = Mathf.Clamp(unallocatedSize, 0.1f, 1f);
            unallocatedBrightness = Mathf.Clamp01(unallocatedBrightness);
            sizeTransitionDuration = Mathf.Max(0f, sizeTransitionDuration);
#if UNITY_EDITOR
            // Inspector validation can run during serialization. Delay object
            // creation/destruction until the next normal Editor callback.
            if (_initialized && !_inspectorRefreshQueued)
            {
                _inspectorRefreshQueued = true;
                UnityEditor.EditorApplication.delayCall += ApplyInspectorChanges;
            }
#endif
        }

#if UNITY_EDITOR
        private void ApplyInspectorChanges()
        {
            if (this == null)
                return;
            _inspectorRefreshQueued = false;
            if (_initialized)
                RefreshContent();
        }
#endif

        private void OnDestroy()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= ApplyInspectorChanges;
#endif
            ReleaseVisuals();
        }

        private void CreateVisuals()
        {
            if (_node == null || _border == null || _border.sprite == null || Kind == NodeDamageAuraKind.None)
                return;

            Bounds bounds = _border.sprite.bounds;
            Vector3 center = transform.InverseTransformPoint(_border.transform.TransformPoint(bounds.center));
            Vector3 xExtent = transform.InverseTransformVector(_border.transform.TransformVector(Vector3.right * bounds.extents.x));
            Vector3 yExtent = transform.InverseTransformVector(_border.transform.TransformVector(Vector3.up * bounds.extents.y));
            float radius = Mathf.Max(xExtent.magnitude, yExtent.magnitude);
            if (radius <= 0f)
                return;

            GameObject prefab = Kind == NodeDamageAuraKind.Darkness ? darknessAuraPrefab : lightAuraPrefab;
            if (prefab == null)
                return;

            Quaternion rotation = Quaternion.Inverse(transform.rotation) * _border.transform.rotation;
            GameObject instance = Instantiate(prefab, transform, false);
            instance.name = Kind == NodeDamageAuraKind.Darkness ? "Darkness Damage Aura" : "Light Damage Aura";
            instance.transform.localPosition = center;
            instance.transform.localRotation = rotation;
            instance.transform.localScale = Vector3.one;
            _instances.Add(instance);

            SpriteRenderer sprite = instance.GetComponentInChildren<SpriteRenderer>(true);
            if (sprite != null && sprite.sprite != null)
            {
                Bounds spriteBounds = sprite.sprite.bounds;
                Vector3 unitX = transform.InverseTransformVector(sprite.transform.TransformVector(Vector3.right * spriteBounds.extents.x));
                Vector3 unitY = transform.InverseTransformVector(sprite.transform.TransformVector(Vector3.up * spriteBounds.extents.y));
                float unitRadius = 0.303f * Mathf.Max(unitX.magnitude, unitY.magnitude);
                instance.transform.localScale = Vector3.one * (radius / Mathf.Max(unitRadius, 0.0001f));
            }
            RegisterInstance(instance);
        }

        private void RegisterInstance(GameObject instance)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                _renderers.Add(renderer);
                _initialRendererStates.Add(renderer.enabled);
                renderer.sortingLayerID = _border.sortingLayerID;
                renderer.sortingOrder = _border.sortingOrder - (renderer is ParticleSystemRenderer ? 9 : 10);
            }

            ParticleSystem[] particles = instance.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                ParticleSystem particle = particles[i];
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particle.useAutoRandomSeed = false;
                particle.randomSeed = (uint)_seed + (uint)i + 1u;
                var main = particle.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.cullingMode = ParticleSystemCullingMode.Pause;
                _particles.Add(particle);
                _particleBaseScales.Add(particle.transform.localScale);
            }
        }

        private void ApplyPresentation()
        {
            bool visible = isActiveAndEnabled && _presentationVisible && Kind != NodeDamageAuraKind.None;
            float brightness = _allocated ? 1f : unallocatedBrightness;
            UpdateTargetSize(auraSize * (_allocated ? 1f : unallocatedSize), visible);
            float size = _displayedSize;
            if (_hasAppliedState && _appliedVisible == visible && _appliedAllocated == _allocated &&
                _appliedKind == Kind && _appliedBrightness == brightness && _appliedSize == size)
                return;

            _hasAppliedState = true;
            _appliedVisible = visible;
            _appliedAllocated = _allocated;
            _appliedKind = Kind;
            _appliedBrightness = brightness;
            _appliedSize = size;
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                    continue;

                bool isParticle = renderer is ParticleSystemRenderer;
                renderer.enabled = visible && _initialRendererStates[i] && (!isParticle || _allocated);
                if (isParticle)
                    continue;

                renderer.GetPropertyBlock(_properties);
                _properties.SetFloat(VisibilityId, brightness);
                _properties.SetFloat(StateScaleId, size);
                _properties.SetFloat(AnimationWeightId, 1f);
                _properties.SetFloat(SeedId, _seed & 0xffff);
                renderer.SetPropertyBlock(_properties);
            }

            bool playParticles = visible && _allocated;
            for (int i = 0; i < _particles.Count; i++)
            {
                ParticleSystem particle = _particles[i];
                if (particle == null)
                    continue;

                particle.transform.localScale = _particleBaseScales[i] * auraSize;
                if (playParticles)
                {
                    if (!particle.isPlaying)
                        particle.Play(true);
                }
                else if (particle.isPlaying || particle.isPaused || particle.particleCount > 0)
                {
                    particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void UpdateTargetSize(float target, bool visible)
        {
            if (!_sizeInitialized || !Application.isPlaying || !visible || sizeTransitionDuration <= 0f)
            {
                StopSizeTransition();
                _sizeInitialized = true;
                _targetSize = _displayedSize = target;
                return;
            }

            // Repeated visual refreshes must not restart the same transition.
            if (Mathf.Approximately(_targetSize, target))
                return;

            _targetSize = target;
            StopSizeTransition();
            Tween transition = DOTween.To(
                    () => _displayedSize,
                    value =>
                    {
                        _displayedSize = value;
                        ApplyDisplayedSize();
                    },
                    target,
                    sizeTransitionDuration)
                .SetEase(Ease.InOutSine)
                .SetAutoKill(true)
                .SetLink(gameObject);
            _sizeTransition = transition;
            transition.OnKill(() =>
            {
                if (_sizeTransition == transition)
                    _sizeTransition = null;
            });
        }

        private void ApplyDisplayedSize()
        {
            _appliedSize = _displayedSize;
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null || renderer is ParticleSystemRenderer)
                    continue;
                renderer.GetPropertyBlock(_properties);
                _properties.SetFloat(StateScaleId, _displayedSize);
                renderer.SetPropertyBlock(_properties);
            }
        }

        private void StopSizeTransition()
        {
            Tween transition = _sizeTransition;
            _sizeTransition = null;
            transition?.Kill();
        }

        private void ReleaseVisuals()
        {
            StopSizeTransition();
            _sizeInitialized = false;
            for (int i = 0; i < _particles.Count; i++)
                if (_particles[i] != null)
                    _particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            for (int i = 0; i < _instances.Count; i++)
            {
                if (_instances[i] == null)
                    continue;
                _instances[i].SetActive(false);
                DestroyOwned(_instances[i]);
            }

            _instances.Clear();
            _renderers.Clear();
            _initialRendererStates.Clear();
            _particles.Clear();
            _particleBaseScales.Clear();
            _hasAppliedState = false;
        }

        private static void DestroyOwned(Object owned)
        {
            if (Application.isPlaying)
                Destroy(owned);
            else
                DestroyImmediate(owned);
        }

        private static int StableSeed(string text)
        {
            unchecked
            {
                uint value = 2166136261u;
                if (text != null)
                    for (int i = 0; i < text.Length; i++)
                        value = (value ^ text[i]) * 16777619u;
                return (int)(value & 0x7fffffffu);
            }
        }
    }
}
