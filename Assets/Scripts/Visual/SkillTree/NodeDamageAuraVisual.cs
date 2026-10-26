using System.Collections.Generic;
using SkillTree;
using UnityEngine;

namespace Visual
{
    /// <summary>Owns persistent damage-type renderers. NodeVisual supplies event-driven state updates.</summary>
    [DisallowMultipleComponent]
    public sealed class NodeDamageAuraVisual : MonoBehaviour
    {
        private static readonly int VisibilityId = Shader.PropertyToID("_Visibility");
        private static readonly int AnimationWeightId = Shader.PropertyToID("_AnimationWeight");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        [Header("Visual identity")]
        [SerializeField] private NodeDamageAuraMode mode = NodeDamageAuraMode.Auto;
        [SerializeField] private GameObject lightAuraPrefab;
        [SerializeField] private GameObject darknessAuraPrefab;

        [Header("State")]
        [SerializeField, Range(0f, 1f)] private float inactiveBrightness = 0.22f;
        [SerializeField, Range(0f, 1f)] private float combinedTypeBrightness = 0.65f;

        private readonly List<Renderer> _renderers = new();
        private readonly List<bool> _initialRendererStates = new();
        private readonly List<ParticleSystem> _particles = new();
        private readonly List<GameObject> _instances = new();
        private MaterialPropertyBlock _properties;
        private Node _node;
        private SpriteRenderer _border;
        private Mesh _darknessMesh;
        private int _seed;
        private bool _initialized;
        private bool _presentationVisible = true;
        private bool _active;
        private bool _hasAppliedState;
        private bool _appliedVisible;
        private bool _appliedActive;
        private NodeDamageAuraKind _appliedKind;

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
            Kind = NodeDamageAuraClassifier.Classify(node, mode);
            _active = node != null && node.IsActive;
            _initialized = true;
            CreateVisuals();
            ApplyPresentation();
        }

        public void RefreshState(Node node)
        {
            if (!_initialized || _node != node)
                Initialize(node, _border);

            _active = node != null && node.IsActive;
            ApplyPresentation();
        }

        /// <summary>Call after changing the authored modifier list, modifier values, override or prefab references.</summary>
        public void RefreshContent()
        {
            if (!_initialized)
                return;

            Node node = _node;
            SpriteRenderer border = _border;
            NodeDamageAuraClassifier.InvalidateCache();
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

        private void OnDestroy()
        {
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

            Quaternion rotation = Quaternion.Inverse(transform.rotation) * _border.transform.rotation;
            if ((Kind & NodeDamageAuraKind.Light) != 0 && lightAuraPrefab != null)
            {
                GameObject instance = CreateInstance(lightAuraPrefab, "Light Damage Aura", center, rotation);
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

            if ((Kind & NodeDamageAuraKind.Darkness) != 0 && darknessAuraPrefab != null)
            {
                GameObject instance = CreateInstance(darknessAuraPrefab, "Darkness Damage Aura", center, rotation);
                instance.transform.localScale = Vector3.one * radius;
                MeshFilter meshFilter = instance.GetComponentInChildren<MeshFilter>(true);
                if (meshFilter != null)
                {
                    _darknessMesh = NodeDarknessAuraMeshBuilder.Build(_seed);
                    meshFilter.sharedMesh = _darknessMesh;
                }
                RegisterInstance(instance);
            }
        }

        private GameObject CreateInstance(GameObject prefab, string instanceName, Vector3 center, Quaternion rotation)
        {
            GameObject instance = Instantiate(prefab, transform, false);
            instance.name = instanceName;
            instance.transform.localPosition = center;
            instance.transform.localRotation = rotation;
            instance.transform.localScale = Vector3.one;
            _instances.Add(instance);
            return instance;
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
            }
        }

        private void ApplyPresentation()
        {
            bool visible = isActiveAndEnabled && _presentationVisible;
            if (_hasAppliedState && _appliedVisible == visible && _appliedActive == _active && _appliedKind == Kind)
                return;

            _hasAppliedState = true;
            _appliedVisible = visible;
            _appliedActive = _active;
            _appliedKind = Kind;

            float brightness = (_active ? 1f : inactiveBrightness) * (Kind == NodeDamageAuraKind.Both ? combinedTypeBrightness : 1f);
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                    continue;

                bool isParticle = renderer is ParticleSystemRenderer;
                renderer.enabled = visible && _initialRendererStates[i] && (!isParticle || _active);
                if (isParticle)
                    continue;

                renderer.GetPropertyBlock(_properties);
                _properties.SetFloat(VisibilityId, brightness);
                _properties.SetFloat(AnimationWeightId, _active ? 1f : 0f);
                _properties.SetFloat(SeedId, _seed & 0xffff);
                renderer.SetPropertyBlock(_properties);
            }

            bool playParticles = visible && _active;
            for (int i = 0; i < _particles.Count; i++)
            {
                ParticleSystem particle = _particles[i];
                if (particle == null)
                    continue;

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

        private void ReleaseVisuals()
        {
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
            if (_darknessMesh != null)
                DestroyOwned(_darknessMesh);

            _instances.Clear();
            _renderers.Clear();
            _initialRendererStates.Clear();
            _particles.Clear();
            _darknessMesh = null;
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
