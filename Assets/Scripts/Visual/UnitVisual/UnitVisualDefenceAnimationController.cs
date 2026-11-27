using System;
using Battle;
using DG.Tweening;
using UnityEngine;

namespace Visual
{
    [Serializable]
    public class UnitVisualDefenceAnimationController
    {
        [SerializeField] private Transform evadePoseTransform;
        [SerializeField] private Transform blockRecoilTransform;
        [SerializeField] private Transform shieldTransform;
        [SerializeField] private SpriteRenderer shieldSpriteRenderer;
        [SerializeField] private float evadeDistance = 0.28f;
        [SerializeField] private float evadeBackstepDistance = 0.075f;
        [SerializeField] private float evadeLean = 6f;
        [SerializeField] private float evadeOutDuration = 0.08f;
        [SerializeField] private float evadeHoldDuration = 0.06f;
        [SerializeField] private float evadeReturnDuration = 0.34f;
        [SerializeField] private float shieldFrontDistance = 0.55f;
        [SerializeField] private float shieldRaiseDuration = 0.055f;
        [SerializeField] private float shieldImpactDuration = 0.075f;
        [SerializeField] private float shieldImpactDistance = 0.08f;
        [SerializeField] private float shieldHoldDuration = 0.065f;
        [SerializeField] private float shieldReturnDuration = 0.34f;
        [SerializeField] private float blockRecoilDistance = 0.075f;
        [SerializeField, ColorUsage(false, true)] private Color shieldFlashColor = new Color(2.2f, 2.2f, 2.2f, 1f);

        private Transform _owner;
        private BattleTickSystem _clock;
        private Vector2 _combatDirection;
        private Vector3 _evadePosition, _blockPosition, _shieldPosition;
        private Quaternion _evadeRotation, _shieldRotation;
        private Color _shieldColor;
        private Sequence _evadeSequence, _blockSequence;
        private Action<Vector3> _pendingBlockImpacts;
        private Vector3 _raisedShieldPosition;
        private double _lastEvadeTime, _lastBlockTime;
        private bool _initialized, _shieldVisible;
        private int _evadeSide = 1;

        public void Initialize(Transform owner, BattleTickSystem clock, Vector2 combatDirection)
        {
            _owner = owner;
            _clock = clock;
            _combatDirection = combatDirection.sqrMagnitude > 0.0001f ? combatDirection.normalized : Vector2.up;
            if (_initialized) return;
            _evadePosition = evadePoseTransform != null ? evadePoseTransform.localPosition : Vector3.zero;
            _evadeRotation = evadePoseTransform != null ? evadePoseTransform.localRotation : Quaternion.identity;
            _blockPosition = blockRecoilTransform != null ? blockRecoilTransform.localPosition : Vector3.zero;
            _shieldPosition = shieldTransform != null ? shieldTransform.localPosition : Vector3.zero;
            _shieldRotation = shieldTransform != null ? shieldTransform.localRotation : Quaternion.identity;
            _shieldColor = shieldSpriteRenderer != null ? shieldSpriteRenderer.color : Color.white;
            _initialized = true;
        }

        public void SetShieldVisible(bool visible)
        {
            if (_shieldVisible && !visible)
            {
                _blockSequence?.Kill();
                _blockSequence = null;
                _pendingBlockImpacts = null;
                RestoreBlock();
            }
            _shieldVisible = visible;
            if (shieldSpriteRenderer != null) shieldSpriteRenderer.enabled = visible;
        }

        public Vector2 PlayEvade()
        {
            if (!_initialized || evadePoseTransform == null) return Vector2.zero;
            _evadeSequence?.Kill();
            Vector2 side = new Vector2(-_combatDirection.y, _combatDirection.x) * _evadeSide;
            float lean = -evadeLean * _evadeSide;
            _evadeSide = -_evadeSide;
            Vector3 destination = _evadePosition + (Vector3)(side * evadeDistance - _combatDirection * evadeBackstepDistance);
            Vector3 displacement = destination - evadePoseTransform.localPosition;
            if (evadePoseTransform.parent != null)
                displacement = evadePoseTransform.parent.TransformVector(displacement);
            _evadeSequence = DOTween.Sequence().SetAutoKill(false).Pause();
            _evadeSequence.Append(evadePoseTransform.DOLocalMove(destination, evadeOutDuration).SetEase(Ease.OutCubic))
                .Join(evadePoseTransform.DOLocalRotateQuaternion(_evadeRotation * Quaternion.Euler(0f, 0f, lean), evadeOutDuration))
                .AppendInterval(evadeHoldDuration)
                .Append(evadePoseTransform.DOLocalMove(_evadePosition, evadeReturnDuration).SetEase(Ease.InOutSine))
                .Join(evadePoseTransform.DOLocalRotateQuaternion(_evadeRotation, evadeReturnDuration).SetEase(Ease.InOutSine))
                .OnComplete(RestoreEvade);
            _lastEvadeTime = Now;
            return ((Vector2)displacement).normalized;
        }

        public bool PlayBlock(AttackContext context, Action<Vector3> onImpact)
        {
            if (!_initialized || shieldTransform == null) return false;
            _pendingBlockImpacts += onImpact;
            // Several attacks can reach the shield during one raise. Keep its scheduled contact.
            if (_blockSequence != null && _blockSequence.IsActive() && _blockSequence.Elapsed() < shieldRaiseDuration)
                return true;

            _blockSequence?.Kill();
            // An attack-local conditional block can succeed while the idle stat is zero.
            if (shieldSpriteRenderer != null) shieldSpriteRenderer.enabled = true;
            Vector3 direction = _combatDirection;
            if (context?.Attacker?.UnitObject != null && _owner != null)
            {
                direction = context.Attacker.UnitObject.transform.position - _owner.position;
                if (shieldTransform.parent != null) direction = shieldTransform.parent.InverseTransformVector(direction);
                direction.z = 0f;
                if (direction.sqrMagnitude < 0.0001f) direction = _combatDirection;
            }
            direction.Normalize();
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            _raisedShieldPosition = direction * shieldFrontDistance;
            _blockSequence = DOTween.Sequence().SetAutoKill(false).Pause();
            _blockSequence.Append(shieldTransform.DOLocalMove(_raisedShieldPosition, shieldRaiseDuration).SetEase(Ease.OutCubic))
                .Join(shieldTransform.DOLocalRotateQuaternion(Quaternion.Euler(0f, 0f, angle), shieldRaiseDuration))
                .AppendCallback(() => PlayBlockImpacts(shieldSpriteRenderer != null
                    ? shieldSpriteRenderer.bounds.center : shieldTransform.position));
            // Raise first, then let the shield visibly absorb the impact before recovery.
            _blockSequence.Append(shieldTransform.DOLocalMove(direction * (shieldFrontDistance - shieldImpactDistance),
                shieldImpactDuration).SetEase(Ease.OutQuad));
            if (shieldSpriteRenderer != null)
                _blockSequence.Join(shieldSpriteRenderer.DOColor(shieldFlashColor, shieldImpactDuration * 0.4f));
            if (blockRecoilTransform != null)
            {
                Vector3 recoilDirection = _owner != null && context?.Attacker?.UnitObject != null
                    ? _owner.position - context.Attacker.UnitObject.transform.position : -(Vector3)_combatDirection;
                if (blockRecoilTransform.parent != null)
                    recoilDirection = blockRecoilTransform.parent.InverseTransformVector(recoilDirection);
                recoilDirection.z = 0f;
                _blockSequence.Join(blockRecoilTransform.DOLocalMove(_blockPosition + recoilDirection.normalized * blockRecoilDistance,
                    shieldImpactDuration).SetEase(Ease.OutQuad));
            }
            _blockSequence.AppendInterval(shieldHoldDuration)
                .Append(shieldTransform.DOLocalMove(_shieldPosition, shieldReturnDuration).SetEase(Ease.InOutSine))
                .Join(shieldTransform.DOLocalRotateQuaternion(_shieldRotation, shieldReturnDuration).SetEase(Ease.InOutSine));
            if (shieldSpriteRenderer != null) _blockSequence.Join(shieldSpriteRenderer.DOColor(_shieldColor, shieldReturnDuration * 0.65f));
            if (blockRecoilTransform != null) _blockSequence.Join(blockRecoilTransform.DOLocalMove(_blockPosition, shieldReturnDuration).SetEase(Ease.InOutSine));
            _blockSequence.OnComplete(() =>
            {
                RestoreBlock();
                if (shieldSpriteRenderer != null) shieldSpriteRenderer.enabled = _shieldVisible;
            });
            _lastBlockTime = Now;
            return true;
        }

        public void FinishBlockImpacts()
        {
            if (_pendingBlockImpacts == null || shieldTransform == null) return;
            // A lethal hit can remove the defender before the raise finishes.
            Vector3 position = shieldTransform.parent != null
                ? shieldTransform.parent.TransformPoint(_raisedShieldPosition) : _raisedShieldPosition;
            PlayBlockImpacts(position);
        }

        private void PlayBlockImpacts(Vector3 position)
        {
            var impacts = _pendingBlockImpacts;
            _pendingBlockImpacts = null;
            impacts?.Invoke(position);
        }

        public void Tick()
        {
            Advance(_evadeSequence, ref _lastEvadeTime);
            Advance(_blockSequence, ref _lastBlockTime);
        }

        private double Now => _clock != null ? _clock.SimulationTime : Time.timeAsDouble;

        private void Advance(Sequence sequence, ref double lastTime)
        {
            double now = Now;
            float delta = (float)Math.Max(0d, now - lastTime);
            lastTime = now;
            if (sequence != null && sequence.IsActive() && !sequence.IsComplete() && delta > 0f)
                sequence.GotoWithCallbacks(Mathf.Min(sequence.Duration(), sequence.Elapsed() + delta), false);
        }

        public void Dispose()
        {
            _evadeSequence?.Kill();
            _blockSequence?.Kill();
            _evadeSequence = _blockSequence = null;
            _pendingBlockImpacts = null;
            RestoreEvade();
            RestoreBlock();
        }

        private void RestoreEvade()
        {
            if (!_initialized || evadePoseTransform == null) return;
            evadePoseTransform.localPosition = _evadePosition;
            evadePoseTransform.localRotation = _evadeRotation;
        }

        private void RestoreBlock()
        {
            if (!_initialized) return;
            if (blockRecoilTransform != null) blockRecoilTransform.localPosition = _blockPosition;
            if (shieldTransform != null)
            {
                shieldTransform.localPosition = _shieldPosition;
                shieldTransform.localRotation = _shieldRotation;
            }
            if (shieldSpriteRenderer != null) shieldSpriteRenderer.color = _shieldColor;
        }
    }
}
