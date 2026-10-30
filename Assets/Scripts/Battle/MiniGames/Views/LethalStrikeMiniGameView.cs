using System;
using System.Collections.Generic;
using DG.Tweening;
using LocalizationSupport;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace Battle.MiniGames
{
    /// <summary>Controls the authored prefab. Layout, sprites, particles and text live in the prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class LethalStrikeMiniGameView : MonoBehaviour, IBattleMiniGameView,
        IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler, ICanvasRaycastFilter
    {
        [Header("Prefab References")]
        [SerializeField] private CanvasGroup presentation;
        [SerializeField] private RectTransform target;
        [SerializeField] private RectTransform targetVisual;
        [SerializeField] private RectTransform source;
        [SerializeField] private Image targetRing;
        [SerializeField] private Image targetFill;
        [SerializeField] private Image shield;
        [SerializeField] private Image cooldownArc;
        [SerializeField] private Image pressRipple;
        [SerializeField] private TMP_Text instruction;
        [SerializeField] private LethalStrikeProjectileView[] projectiles;
        [SerializeField] private Camera projectileCamera;
        [SerializeField] private RectTransform projectileViewport;
        [SerializeField] private Transform projectileStage;
        [Header("Rhythm")]
        [SerializeField, Min(0f)] private float firstSpawnDelay = .05f;
        [SerializeField, Min(.01f)] private float slotInterval = .28f;
        [SerializeField, Min(.1f)] private float flightSeconds = 1.15f;
        [SerializeField, Range(0f, 1f)] private float feintChance = .33f;
        [SerializeField] private Vector2 horizontalOffset = new Vector2(42f, 75f);
        [Header("Deflection")]
        [Tooltip("The input window is measured from the projectile head touching the outer ring.")]
        [SerializeField, Min(0f)] private float earlyTolerance = .035f;
        [Tooltip("Time allowed to deflect after the projectile reaches the target center.")]
        [SerializeField, Min(0f)] private float lateTolerance = .07f;
        [SerializeField, Min(.01f)] private float reflectCooldown = .45f;
        [SerializeField, Min(.01f)] private float reflectedFlight = .6f;
        [Tooltip("Degrees from vertical. Reflected shots leave toward their incoming side.")]
        [SerializeField, Range(0f, 90f)] private float reflectedAngle = 65f;
        [SerializeField, Min(0f)] private float feintGap = 34f;
        [SerializeField, Min(0f)] private float feintHold = .08f;
        [SerializeField, Min(.01f)] private float feintFade = .36f;
        [Header("Presentation")]
        [SerializeField] private Color readyColor = new Color(1f, .67f, .28f);
        [SerializeField] private Color recoveryColor = new Color(.38f, .42f, .48f);
        [SerializeField] private Color contactColor = new Color(1f, .94f, .75f);
        [SerializeField, Min(0f)] private float resultHold = .4f;
        [SerializeField, Min(.01f)] private float exitFade = .18f;
        [SerializeField, Min(.01f)] private float impactFade = .16f;
        [SerializeField, Min(0f)] private float minimumImpactPresentation = .12f;

        private sealed class Strike
        {
            public Vector2 Start, Target, ReflectedFrom;
            public float LaunchAt, CenterAt, ContactAt, StopAt, StopProgress, ReflectedAt, Seed;
            public bool Real, Reflected, Missed;
        }

        private const int SlotCount = 7;
        private readonly int[] _slots = new int[SlotCount];
        private readonly List<Strike> _strikes = new List<Strike>(5);
        private BattleMiniGameRunContext _context;
        private double _startedAt;
        private float _clockFactor = 1f, _elapsed, _resolvedAt, _cooldownUntil, _scale = 1f, _ripple;
        private Color _tint;
        private bool _resolved, _success, _hovered, _contact, _cooling;
        private int _realCount, _reflectedCount;
        private Tween _fadeTween, _scaleTween, _tintTween, _rippleTween;
        private Sequence _resultSequence;

        public event Action<BattleMiniGameResult> Completed;

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            KillTweens();
            if (projectiles != null)
                foreach (var projectile in projectiles) if (projectile != null) projectile.ResetVisual();
            _context = null;
            _resolved = true;
        }
        private void OnDestroy() => KillTweens();

        public void StartGame(BattleMiniGameRunContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (presentation == null || target == null || targetVisual == null || source == null ||
                targetRing == null || targetFill == null || shield == null || cooldownArc == null ||
                pressRipple == null || instruction == null || projectiles == null || projectiles.Length < 5 ||
                projectileCamera == null || projectileViewport == null || projectileStage == null)
                throw new InvalidOperationException("Lethal-strike prefab references are incomplete.");
            KillTweens();
            foreach (var projectile in projectiles)
            {
                if (projectile == null) throw new InvalidOperationException("A lethal projectile prefab slot is missing.");
                projectile.ResetVisual();
            }
            _context = context;
            _startedAt = Time.unscaledTimeAsDouble;
            float baseDuration = context.Definition != null ? context.Definition.MiniGameTime : 4f;
            _clockFactor = Mathf.Max(.01f, baseDuration) / Mathf.Max(.01f, context.Duration);
            _elapsed = _resolvedAt = _cooldownUntil = _ripple = 0f;
            _scale = 1f;
            _tint = readyColor;
            _resolved = _success = _hovered = _contact = _cooling = false;
            _reflectedCount = 0;
            CreateSeries();
            RefreshInstruction();
            presentation.alpha = 0f;
            _fadeTween = presentation.DOFade(1f, .14f).SetUpdate(true);
            Render();
        }

        private void Update()
        {
            if (_context == null) return;
            _elapsed = ReadElapsed();
            if (!_resolved)
            {
                ResolveMissedStrike();
                if (!_resolved) CompleteSeriesIfReady();
                if (!_resolved) UpdateReadiness();
            }
            Render();
        }

        private void LateUpdate()
        {
            // Native trail widths use world units. Keep this stage independent of Canvas scale.
            if (projectileCamera != null && projectileViewport != null && projectileStage != null)
            {
                Vector3 parentScale = projectileStage.parent != null ? projectileStage.parent.lossyScale : Vector3.one;
                projectileStage.localScale = new Vector3(
                    1f / Mathf.Max(.0001f, Mathf.Abs(parentScale.x)),
                    1f / Mathf.Max(.0001f, Mathf.Abs(parentScale.y)),
                    1f / Mathf.Max(.0001f, Mathf.Abs(parentScale.z)));
                projectileCamera.orthographicSize = projectileViewport.rect.height * .005f;
            }
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (target == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(target, screenPoint, eventCamera, out var local)) return false;
            float radius = target.rect.width * .5f;
            return local.sqrMagnitude <= radius * radius;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data == null || data.button != PointerEventData.InputButton.Left || _context == null || _resolved ||
                !IsRaycastLocationValid(data.position, data.pressEventCamera)) return;
            _elapsed = ReadElapsed();
            ResolveMissedStrike();
            if (_resolved || _elapsed < _cooldownUntil) return;
            foreach (var strike in _strikes)
            {
                if (!strike.Real || strike.Reflected || _elapsed < strike.ContactAt - earlyTolerance ||
                    _elapsed > ReflectionDeadline(strike)) continue;
                strike.Reflected = true;
                strike.ReflectedAt = _elapsed;
                strike.ReflectedFrom = IncomingPosition(strike, _elapsed);
                _reflectedCount++;
                Pulse();
                AnimateScale(1.12f, true);
                _contact = false;
                AnimateTint(readyColor, .07f);
                CompleteSeriesIfReady();
                Render();
                return;
            }
            _cooldownUntil = _elapsed + reflectCooldown;
            _cooling = true;
            _contact = false;
            AnimateTint(recoveryColor, .055f);
            AnimateScale(1.05f, true);
            Render();
        }

        public void OnPointerEnter(PointerEventData data) { _hovered = true; if (!_resolved) AnimateScale(1.035f, false); }
        public void OnPointerExit(PointerEventData data) { _hovered = false; if (!_resolved) AnimateScale(1f, false); }

        private void CreateSeries()
        {
            _strikes.Clear();
            for (int i = 0; i < SlotCount; i++) _slots[i] = i;
            for (int i = SlotCount - 1; i > 0; i--)
            {
                int chosen = UnityEngine.Random.Range(0, i + 1);
                int swap = _slots[i]; _slots[i] = _slots[chosen]; _slots[chosen] = swap;
            }
            int count = UnityEngine.Random.Range(3, 6);
            bool early = false;
            for (int i = 0; i < count; i++) early |= _slots[i] < 2;
            if (!early) _slots[UnityEngine.Random.Range(0, count)] = UnityEngine.Random.Range(0, 2);
            Array.Sort(_slots, 0, count);
            _realCount = 0;
            int previousSign = 0;
            Vector2 center = target.anchoredPosition;
            float radius = target.rect.width * .5f;
            for (int i = 0; i < count; i++)
            {
                int sign = UnityEngine.Random.value < .5f ? -1 : 1;
                if (sign == previousSign) sign = -sign;
                previousSign = sign;
                Vector2 start = source.anchoredPosition + Vector2.right * (sign * UnityEngine.Random.Range(horizontalOffset.x, horizontalOffset.y));
                float length = Vector2.Distance(start, center);
                float launch = firstSpawnDelay + _slots[i] * slotInterval;
                bool real = UnityEngine.Random.value >= feintChance;
                var strike = new Strike
                {
                    Start = start, Target = center, LaunchAt = launch, CenterAt = launch + flightSeconds,
                    ContactAt = launch + flightSeconds * (1f - radius / length),
                    StopProgress = Mathf.Clamp01(1f - (radius + feintGap) / length),
                    Real = real, Seed = (_slots[i] + 1) * 13.37f
                };
                strike.StopAt = launch + flightSeconds * strike.StopProgress;
                _strikes.Add(strike);
                if (real) _realCount++;
            }
            if (_realCount == 0)
            {
                _strikes[UnityEngine.Random.Range(0, count)].Real = true;
                _realCount = 1;
            }
        }

        private void ResolveMissedStrike()
        {
            foreach (var strike in _strikes)
            {
                if (!strike.Real || strike.Reflected) continue;
                if (_elapsed > ReflectionDeadline(strike))
                {
                    strike.Missed = true;
                    Pulse();
                    Resolve(BattleMiniGameResult.Fail());
                }
                return;
            }
        }

        private void CompleteSeriesIfReady()
        {
            if (_reflectedCount != _realCount) return;
            foreach (var strike in _strikes)
                if (!strike.Real && _elapsed < strike.StopAt + feintHold + feintFade) return;
            Resolve(BattleMiniGameResult.Success());
        }

        private void UpdateReadiness()
        {
            bool cooling = _elapsed < _cooldownUntil;
            bool contact = false;
            if (!cooling && !_resolved)
                foreach (var strike in _strikes)
                    contact |= strike.Real && !strike.Reflected && _elapsed >= strike.ContactAt - earlyTolerance &&
                        _elapsed <= ReflectionDeadline(strike);
            if (cooling == _cooling && contact == _contact) return;
            _cooling = cooling; _contact = contact;
            AnimateTint(cooling ? recoveryColor : contact ? contactColor : readyColor, .05f);
        }

        private void Resolve(BattleMiniGameResult result)
        {
            if (_resolved || _context == null) return;
            _resolved = true;
            _success = result.IsSuccess;
            _resolvedAt = _elapsed;
            _hovered = _contact = false;
            RefreshInstruction();
            AnimateTint(_success ? contactColor : new Color(1f, .18f, .16f), .065f);
            AnimateScale(_success ? 1.1f : .96f, false);
            MiniGameTweenUtility.Kill(ref _fadeTween);
            _context.Complete(result);
            if (this == null || !isActiveAndEnabled || _context == null) return;
            float hold = resultHold;
            if (!_success)
                foreach (var strike in _strikes)
                    if (strike.Missed)
                    {
                        // The head stays at the center through the final input allowance, then fades.
                        float remainingImpact = Mathf.Max(0f, ReflectionDeadline(strike) + impactFade - _elapsed);
                        hold = Mathf.Max(hold, remainingImpact / _clockFactor + minimumImpactPresentation);
                    }
            _resultSequence = DOTween.Sequence().SetUpdate(true)
                .AppendInterval(hold).Append(presentation.DOFade(0f, exitFade))
                .OnComplete(() => { _resultSequence = null; _context = null; Completed?.Invoke(result); });
        }

        private void Render()
        {
            targetVisual.localScale = Vector3.one * _scale;
            targetRing.color = _tint;
            shield.color = _tint;
            var fill = _tint; fill.a = _resolved ? .16f : .08f; targetFill.color = fill;
            cooldownArc.fillAmount = !_resolved ? Mathf.Max(0f, _cooldownUntil - _elapsed) / reflectCooldown : 0f;
            pressRipple.color = new Color(_tint.r, _tint.g, _tint.b, _ripple * .55f);
            pressRipple.rectTransform.localScale = Vector3.one * (1f + (1f - _ripple) * .38f);
            for (int i = 0; i < projectiles.Length; i++)
            {
                if (i < _strikes.Count && TryProjectile(_strikes[i], out Vector2 position, out Vector2 direction, out float alpha))
                    projectiles[i].Show(position, direction, alpha, _strikes[i].Seed);
                else projectiles[i].Hide();
            }
        }

        private bool TryProjectile(Strike strike, out Vector2 position, out Vector2 direction, out float alpha)
        {
            position = default; direction = (strike.Target - strike.Start).normalized; alpha = 1f;
            if ((_resolved && strike.LaunchAt > _resolvedAt) || _elapsed < strike.LaunchAt) return false;
            if (strike.Reflected)
            {
                float p = (_elapsed - strike.ReflectedAt) / reflectedFlight;
                if (p > 1f) return false;
                float angle = reflectedAngle * Mathf.Deg2Rad;
                float side = strike.Start.x < strike.Target.x ? -1f : 1f;
                direction = new Vector2(side * Mathf.Sin(angle), Mathf.Cos(angle));
                position = strike.ReflectedFrom + direction * (260f * Mathf.Clamp01(p));
                alpha = 1f - p;
                return true;
            }
            if (!strike.Real && _elapsed >= strike.StopAt)
            {
                float age = _elapsed - strike.StopAt;
                if (age > feintHold + feintFade) return false;
                position = Vector2.Lerp(strike.Start, strike.Target, strike.StopProgress);
                alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - feintHold) / feintFade));
                return true;
            }
            position = IncomingPosition(strike, _elapsed);
            if (strike.Real && strike.Missed)
            {
                float age = Mathf.Max(0f, _elapsed - ReflectionDeadline(strike));
                if (age > impactFade) return false;
                alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / impactFade));
            }
            return true;
        }

        private float ReflectionDeadline(Strike strike) => strike.CenterAt + lateTolerance;

        private Vector2 IncomingPosition(Strike strike, float elapsed) =>
            Vector2.Lerp(strike.Start, strike.Target, (elapsed - strike.LaunchAt) / flightSeconds);
        private float ReadElapsed() => (float)((Time.unscaledTimeAsDouble - _startedAt) * _clockFactor);
        private void LocaleChanged(Locale locale) => RefreshInstruction();
        private void RefreshInstruction()
        {
            if (instruction == null) return;
            string key = !_resolved ? "lethalRule" : _success ? "lethalReflected" : "lethalMissed";
            string fallback = !_resolved ? "CLICK WHEN THE SHOT TOUCHES THE RING" : _success ? "STRIKE DEFLECTED" : "STRIKE LANDED";
            instruction.text = GameLocalization.GetGameUI("minigame." + key, fallback);
            instruction.color = !_resolved ? new Color(.91f, .89f, .82f) : _success ? contactColor : new Color(1f, .3f, .32f);
        }

        private void AnimateScale(float value, bool rebound)
        {
            MiniGameTweenUtility.Kill(ref _scaleTween);
            if (!rebound) { _scaleTween = DOTween.To(() => _scale, v => _scale = v, value, .07f).SetUpdate(true); return; }
            _scaleTween = DOTween.Sequence().SetUpdate(true)
                .Append(DOTween.To(() => _scale, v => _scale = v, value, .045f).SetEase(Ease.OutQuad))
                .Append(DOTween.To(() => _scale, v => _scale = v, _hovered ? 1.035f : 1f, .14f).SetEase(Ease.OutQuad));
        }
        private void AnimateTint(Color value, float duration)
        {
            MiniGameTweenUtility.Kill(ref _tintTween);
            _tintTween = DOTween.To(() => _tint, v => _tint = v, value, duration).SetUpdate(true);
        }
        private void Pulse()
        {
            MiniGameTweenUtility.Kill(ref _rippleTween); _ripple = 1f;
            _rippleTween = DOTween.To(() => _ripple, v => _ripple = v, 0f, .25f).SetUpdate(true).SetEase(Ease.OutQuad);
        }
        private void KillTweens()
        {
            MiniGameTweenUtility.Kill(ref _fadeTween); MiniGameTweenUtility.Kill(ref _scaleTween);
            MiniGameTweenUtility.Kill(ref _tintTween); MiniGameTweenUtility.Kill(ref _rippleTween);
            MiniGameTweenUtility.Kill(ref _resultSequence);
        }
    }
}
