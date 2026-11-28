using DG.Tweening;
using UnityEngine;

namespace SkillTree
{
    /// <summary>Presentation for an authored, freely positioned Bonus Zone source.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class BonusZoneSourceVisual : MonoBehaviour
    {
        private const float FrameIdleCycle = 8f;
        private const float FrameTiltDegrees = 2.5f;
        private const float FrameVerticalOffset = 0.008f;

        [SerializeField] private BonusZoneAuraVisual aura;
        [SerializeField] private SpriteRenderer energyRenderer;
        [SerializeField] private SpriteRenderer frameRenderer;
        [SerializeField, Min(0f)] private float hoverDuration = 0.16f;

        private MaterialPropertyBlock properties;
        private Tween hoverTween;
        private Tween frameIdleTween;
        private float hover;
        private Color displayedTint;
        private bool dirty;

        private void OnEnable()
        {
            Refresh();
            if (Application.IsPlaying(gameObject) && frameRenderer != null)
                PlayFrameIdle();
        }

        private void OnValidate() => dirty = true;

        private void Update()
        {
            if (dirty || (aura != null && displayedTint != aura.Tint)) Refresh();
        }

        public void Refresh()
        {
            dirty = false;
            displayedTint = aura != null ? aura.Tint : Color.white;
            properties ??= new MaterialPropertyBlock();
            if (energyRenderer != null)
            {
                energyRenderer.GetPropertyBlock(properties);
                properties.SetColor("_Tint", displayedTint);
                properties.SetFloat("_Hover", hover);
                energyRenderer.SetPropertyBlock(properties);
            }
            // Keep the copper warm, with only a little reflected light from its own zone.
            if (frameRenderer != null)
                frameRenderer.color = Color.Lerp(Color.white, displayedTint, 0.12f);
            if (aura != null) aura.SetSourceHover(hover);
        }

        private void PlayFrameIdle()
        {
            Transform frame = frameRenderer.transform;
            Vector3 restPosition = frame.localPosition;
            Quaternion restRotation = frame.localRotation;
            frameIdleTween = DOVirtual.Float(0f, 2f * Mathf.PI, FrameIdleCycle, phase =>
            {
                float tilt = FrameTiltDegrees * Mathf.Sin(phase);
                float drift = FrameVerticalOffset * Mathf.Sin(2f * phase);
                frame.localRotation = restRotation * Quaternion.AngleAxis(tilt, Vector3.forward);
                frame.localPosition = restPosition + Vector3.up * drift;
            })
                .SetEase(Ease.Linear)
                .SetLoops(-1)
                .SetLink(frame.gameObject)
                .OnKill(() =>
                {
                    frameIdleTween = null;
                    if (frame == null) return;

                    frame.localPosition = restPosition;
                    frame.localRotation = restRotation;
                });
        }

        private void OnMouseEnter() => SetHovered(true);
        private void OnMouseExit() => SetHovered(false);

        private void SetHovered(bool value)
        {
            hoverTween?.Kill(false);
            hoverTween = null;
            float target = value ? 1f : 0f;
            if (!Application.isPlaying || hoverDuration <= 0f)
            {
                hover = target;
                Refresh();
                return;
            }
            hoverTween = DOTween.To(() => hover, v => { hover = v; Refresh(); }, target, hoverDuration)
                .SetEase(Ease.OutSine).SetUpdate(true);
        }

        private void OnDisable()
        {
            frameIdleTween?.Kill(false);
            hoverTween?.Kill(false);
            hoverTween = null;
            hover = 0f;
            Refresh();
        }

        private void OnDestroy()
        {
            frameIdleTween?.Kill(false);
            hoverTween?.Kill(false);
        }
    }
}
