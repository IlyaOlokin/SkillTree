using Battle;
using UnityEngine;
using UnityEngine.VFX;

namespace VFX
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class StaffTracer : MonoBehaviour
    {
        private static readonly int LifeId = Shader.PropertyToID("_Life");
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int[] PaletteIds =
        {
            0, Shader.PropertyToID("PhysicalColor"), Shader.PropertyToID("FireColor"),
            Shader.PropertyToID("ColdColor"), Shader.PropertyToID("LightningColor"),
            Shader.PropertyToID("LightColor"), Shader.PropertyToID("DarknessColor")
        };

        [SerializeField] private LineRenderer line;
        [SerializeField, Min(0.01f)] private float duration = 0.18f;

        private MaterialPropertyBlock _properties;
        private BattleTickSystem _clock;
        private double _startTime;
        private int _launchFrame;

        private double Now => _clock != null ? _clock.SimulationTime : Time.timeAsDouble;

        internal void Play(Vector3 source, VisualEffect burst, int damageType, BattleTickSystem clock)
        {
            // StaffHit emits its core at local zero. Use this spawned burst, including its world transform.
            Vector3 target = burst.transform.position;
            Vector3 path = target - source;
            float length = path.magnitude;
            if (length < 0.001f) return;
            Vector3 direction = path / length;
            line.SetPosition(0, source + direction * Mathf.Min(0.08f, length * 0.15f));
            line.SetPosition(1, target - direction * Mathf.Min(0.12f, length * 0.2f));

            _clock = clock;
            _startTime = Now;
            _launchFrame = Time.frameCount;
            _properties = new MaterialPropertyBlock();
            _properties.SetFloat(LifeId, 0f);
            int property = PaletteIds[damageType];
            Vector4 tint = burst.HasVector4(property) ? burst.GetVector4(property) : Vector4.one;
            _properties.SetVector(TintId, tint);
            line.SetPropertyBlock(_properties);
            line.enabled = true;
        }

        private void LateUpdate()
        {
            // Several combat ticks can run before one render. Always show the full first frame.
            if (!line.enabled || Time.frameCount == _launchFrame) return;
            float life = (float)((Now - _startTime) / duration);
            if (life >= 1f)
            {
                line.enabled = false;
                enabled = false;
                return;
            }
            _properties.SetFloat(LifeId, life);
            line.SetPropertyBlock(_properties);
        }
    }
}
