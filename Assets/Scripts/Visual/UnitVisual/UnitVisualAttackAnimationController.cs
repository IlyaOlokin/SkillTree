using Battle;
using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Visual
{
    [Serializable]
    public class UnitVisualAttackAnimationController
    {
        private static readonly int VeinTintId = Shader.PropertyToID("_VeinTint");
        private MaterialPropertyBlock _weaponProperties;
        [SerializeField] private Transform attackVisualTransform;
        [SerializeField] private Transform weaponSwingTransform;
        [SerializeField] private SpriteRenderer weaponSpriteRenderer;
        [SerializeField] private Transform offHandSwingTransform;
        [SerializeField] private SpriteRenderer offHandSpriteRenderer;
        [SerializeField] private Transform attackPoseTransform;
        [Header("Weapon Sprites")]
        [SerializeField] private Sprite swordAttackSprite;
        [SerializeField] private Sprite hammerAttackSprite;
        [SerializeField] private Sprite staffAttackSprite;
        [Header("Staff Tracer")]
        [SerializeField] private Transform mainStaffTip;
        [SerializeField] private Transform offHandStaffTip;
        [Header("Swing")]
        [FormerlySerializedAs("attackMoveDirection")]
        [SerializeField] private Vector2 combatDirection = Vector2.right;
        [SerializeField] private float frontOffset = 0.12f;
        [SerializeField] private float arcHalfAngle = 68f;
        [SerializeField] private bool invertSwingDirection;
        [SerializeField] private bool mirrorSwingWhenAttackingDown = true;
        [SerializeField] private float windupDuration = 0.11f;
        [SerializeField] private float strikeDuration = 0.09f;
        [SerializeField] private float returnDuration = 0.42f;
        [Header("Preparation")]
        [SerializeField, Range(0.01f, 0.5f)] private float preparationProgressWindow = 0.2f;
        [SerializeField, Min(0.001f)] private float progressCatchupDuration = 0.04f;
        [SerializeField, Min(0f)] private float windupPullbackDistance = 0.14f;
        [SerializeField, Range(0f, 90f)] private float windupAngle = 24f;
        [Header("Body")]
        [SerializeField, Min(0f)] private float anticipationDistance = 0.065f;
        [SerializeField, Min(0f)] private float lungeDistance = 0.14f;
        [SerializeField, Min(0f)] private float bodyTilt = 4f;

        private Transform _ownerTransform;
        private GameObject _ownerGameObject;
        private Attacker _attacker;
        private BattleTickSystem _clock;
        private HandAnimation _main;
        private HandAnimation _off;
        private Vector3 _bodyBasePosition;
        private Quaternion _bodyBaseRotation;
        private Vector3 _bodyBaseScale;
        private WeaponType _currentWeaponType = WeaponType.Unarmed;
        private bool _isInitialized;
        private bool _subscribed;
        private bool _dualWielding;
        private int _resetVersion;
        private double _animationTime;
        private double _lastClockTime;

        private struct Pose
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float GripAngle;
            public Vector3 BodyPosition;
            public float BodyAngle;
            public Vector3 BodyScale;

            public static Pose Blend(Pose from, Pose to, float amount) => new Pose
            {
                Position = Vector3.LerpUnclamped(from.Position, to.Position, amount),
                Rotation = Quaternion.SlerpUnclamped(from.Rotation, to.Rotation, amount),
                GripAngle = Mathf.LerpAngle(from.GripAngle, to.GripAngle, amount),
                BodyPosition = Vector3.LerpUnclamped(from.BodyPosition, to.BodyPosition, amount),
                BodyAngle = Mathf.LerpUnclamped(from.BodyAngle, to.BodyAngle, amount),
                BodyScale = Vector3.LerpUnclamped(from.BodyScale, to.BodyScale, amount)
            };
        }

        private sealed class HandAnimation
        {
            public Transform Transform;
            public bool IsOffHand;
            public Vector3 SwordGripOffset;
            public Vector2 RestBladeDirection;
            public Pose Rest;
            public Pose Displayed;
            public Pose Desired;
            public Pose Impact;
            public Pose FollowThrough;
            public Sequence Preparation;
            public Tween Catchup;
            public Sequence Recovery;
            public double CatchupStarted;
            public double RecoveryStarted;
            public ITarget PreparationTarget;
            public WeaponType PreparationWeapon;
            public float Moment = -1f;
            public float LastStrikeMoment = -1f;
            public int LastStrikeFrame = -1;
        }

        public Vector2 CombatDirection => GetFallbackAttackDirection();

        public void Initialize(Transform ownerTransform, GameObject ownerGameObject)
        {
            if (_isInitialized) return;
            _ownerTransform = ownerTransform;
            _ownerGameObject = ownerGameObject;
            AutoAssignWeaponVisuals(ownerTransform);
            Transform mainTransform = weaponSwingTransform != null ? weaponSwingTransform : attackVisualTransform;
            _main = CreateHand(mainTransform != null ? mainTransform : ownerTransform, weaponSpriteRenderer, false);
            _off = CreateHand(offHandSwingTransform, offHandSpriteRenderer, true);
            if (attackPoseTransform != null)
            {
                _bodyBasePosition = attackPoseTransform.localPosition;
                _bodyBaseRotation = attackPoseTransform.localRotation;
                _bodyBaseScale = attackPoseTransform.localScale;
            }
            _isInitialized = true;
            ApplyWeaponSprite(_currentWeaponType);
            SetDualWielding(_dualWielding);
        }

        public void ConfigureCombat(Attacker attacker, BattleTickSystem clock)
        {
            Unsubscribe();
            if (_attacker != attacker && _isInitialized) ResetAnimations();
            _attacker = attacker;
            _clock = clock;
            _lastClockTime = ReadClock();
            if (_attacker == null) return;
            _resetVersion = _attacker.GetPreparationState().ResetVersion;
            _attacker.OnAttackProgressChanged += OnProgressChanged;
            _attacker.OnAttackPresentation += OnAttackPresentation;
            _subscribed = true;
            SetDualWielding(_attacker.HasOffHandAttack);
        }

        public void SetWeaponType(WeaponType weaponType)
        {
            _currentWeaponType = weaponType;
            ApplyWeaponSprite(weaponType);
        }

        internal void SetVeinTint(AttackPresentationHand hand, Vector4 tint)
        {
            var renderer = hand == AttackPresentationHand.Off ? offHandSpriteRenderer : weaponSpriteRenderer;
            if (renderer == null) return;
            _weaponProperties ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_weaponProperties);
            _weaponProperties.SetVector(VeinTintId, tint);
            renderer.SetPropertyBlock(_weaponProperties);
        }

        public void SetDualWielding(bool enabled)
        {
            _dualWielding = enabled;
            if (offHandSpriteRenderer != null) offHandSpriteRenderer.enabled = enabled;
            if (!enabled && _off != null) ResetHand(_off);
        }

        public void Tick()
        {
            if (!CanAnimate()) return;
            if (_attacker == null)
            {
                AdvanceTime(false);
                SampleRecoveries();
                return;
            }
            var state = _attacker.GetPreparationState();
            AdvanceTime(state.IsSuppressed || state.IsLethalStrikePending);
            CheckReset(state);
            SampleRecoveries();
            RefreshPreparation(state, false);
        }

        // Standalone callers still get a committed strike. Combat uses the hand-aware event.
        public void PlayAttackAnimation(ITarget target) => PlayAttackAnimation(GetAttackDirection(target));

        public void PlayAttackAnimation(Vector2 direction)
        {
            if (!CanAnimate()) return;
            AdvanceTime(false);
            CommitStrike(_main, NormalizeDirection(direction), -1f);
        }

        public void Dispose()
        {
            Unsubscribe();
            if (_isInitialized) ResetAnimations();
        }

        private void Unsubscribe()
        {
            if (!_subscribed || _attacker == null) return;
            _attacker.OnAttackProgressChanged -= OnProgressChanged;
            _attacker.OnAttackPresentation -= OnAttackPresentation;
            _subscribed = false;
        }

        private void OnProgressChanged(AttackProgressChange change)
        {
            if (!CanAnimate() || _attacker == null) return;
            var state = _attacker.GetPreparationState();
            AdvanceTime(state.IsSuppressed || state.IsLethalStrikePending);
            CheckReset(state);
            if (change == AttackProgressChange.Reset)
            {
                ResetAnimations();
                return;
            }
            if (change == AttackProgressChange.CycleConsumed)
            {
                _main.LastStrikeMoment = -1f;
                _off.LastStrikeMoment = -1f;
            }
            if (change == AttackProgressChange.ScheduleChanged)
                SetDualWielding(_attacker.HasOffHandAttack);
            SampleRecoveries();
            RefreshPreparation(state, change == AttackProgressChange.External);
        }

        private void OnAttackPresentation(AttackPresentation attack)
        {
            if (!CanAnimate()) return;
            var state = _attacker.GetPreparationState();
            AdvanceTime(state.IsSuppressed || state.IsLethalStrikePending);
            CheckReset(state);
            var hand = attack.Hand == AttackPresentationHand.Off ? _off : _main;
            if (hand.IsOffHand && !_dualWielding) SetDualWielding(true);
            CommitStrike(hand, GetAttackDirection(attack.Target), attack.Moment);
        }

        internal Transform GetStaffTip(AttackPresentationHand hand) =>
            hand == AttackPresentationHand.Off ? offHandStaffTip : mainStaffTip;

        private void CheckReset(AttackPreparationState state)
        {
            if (_resetVersion == state.ResetVersion) return;
            _resetVersion = state.ResetVersion;
            ResetAnimations();
        }

        private void RefreshPreparation(AttackPreparationState state, bool catchup)
        {
            // Freeze and the lethal-strike mini-game hold the exact displayed preparation.
            if (state.IsSuppressed || state.IsLethalStrikePending) return;
            if (!state.CanPrepare)
            {
                RelaxPreparation(_main);
                RelaxPreparation(_off);
                return;
            }
            SamplePreparation(_main, state.Progress, state.MainMoment, catchup);
            if (_dualWielding) SamplePreparation(_off, state.Progress, state.OffHandMoment, catchup);
        }

        private void SamplePreparation(HandAnimation hand, float progress, float moment, bool catchup)
        {
            if (hand.Transform == null || hand.LastStrikeFrame == Time.frameCount ||
                (moment >= 0f && Mathf.Approximately(hand.LastStrikeMoment, moment))) return;
            float window = Mathf.Max(0.01f, preparationProgressWindow);
            if (moment < 0f || progress < moment - window || progress >= moment)
            {
                RelaxPreparation(hand);
                return;
            }

            ITarget target = _attacker.Target;
            bool weaponChanged = hand.Preparation != null && hand.PreparationWeapon != _currentWeaponType;
            if (hand.Preparation == null || weaponChanged || !Mathf.Approximately(hand.Moment, moment) ||
                !ReferenceEquals(hand.PreparationTarget, target))
            {
                KillTracks(hand);
                hand.Moment = moment;
                hand.PreparationTarget = target;
                hand.PreparationWeapon = _currentWeaponType;
                BuildPreparation(hand, GetAttackDirection(target));
            }

            float factor = Mathf.Clamp01((progress - (moment - window)) / window);
            // Seek a desired pose, not the actual Transform: progress jumps can catch up
            // from the displayed pose without first teleporting the weapon or body.
            hand.Preparation.Goto(factor, false);
            if (catchup || weaponChanged)
            {
                hand.Catchup?.Kill();
                Pose from = hand.Displayed;
                hand.CatchupStarted = _animationTime;
                hand.Catchup = DOVirtual.Float(0f, 1f, Mathf.Max(0.001f, progressCatchupDuration),
                    value => ApplyPose(hand, Pose.Blend(from, hand.Desired, value)))
                    .SetEase(Ease.OutCubic).SetAutoKill(false).Pause();
            }
            if (hand.Catchup == null)
            {
                ApplyPose(hand, hand.Desired);
                return;
            }
            float elapsed = (float)(_animationTime - hand.CatchupStarted);
            hand.Catchup.Goto(elapsed, false);
            if (elapsed >= Mathf.Max(0.001f, progressCatchupDuration))
            {
                hand.Catchup.Kill();
                hand.Catchup = null;
                ApplyPose(hand, hand.Desired);
            }
        }

        private void BuildPreparation(HandAnimation hand, Vector2 direction)
        {
            BuildStrikePoses(hand, direction, out Pose windup);
            float total = Mathf.Max(0.001f, windupDuration + strikeDuration);
            float split = Mathf.Clamp(windupDuration / total, 0.5f, 0.8f);
            Pose from = hand.Displayed;
            hand.Desired = from;
            hand.Preparation = DOTween.Sequence().SetAutoKill(false).Pause();
            hand.Preparation.Append(DOVirtual.Float(0f, 1f, split,
                value => hand.Desired = Pose.Blend(from, windup, value)).SetEase(Ease.OutQuad));
            hand.Preparation.Append(DOVirtual.Float(0f, 1f, 1f - split,
                value => hand.Desired = Pose.Blend(windup, hand.Impact, value)).SetEase(Ease.InCubic));
        }

        private void CommitStrike(HandAnimation hand, Vector2 direction, float moment)
        {
            if (hand == null || hand.Transform == null) return;
            KillTracks(hand);
            BuildStrikePoses(hand, direction, out _);
            hand.LastStrikeMoment = moment;
            hand.LastStrikeFrame = Time.frameCount;
            // Ordinary progress approaches contact before the event. A crossed window
            // goes straight here instead of playing an obsolete windup after damage.
            ApplyPose(hand, hand.Impact);
            BeginRecovery(hand, true);
        }

        private void BeginRecovery(HandAnimation hand, bool followThrough)
        {
            hand.Recovery?.Kill();
            hand.RecoveryStarted = _animationTime;
            hand.Recovery = DOTween.Sequence().SetAutoKill(false).Pause();
            Pose from = hand.Displayed;
            float duration = Mathf.Max(0.01f, returnDuration);
            if (followThrough)
            {
                Pose through = hand.FollowThrough;
                float followDuration = duration * 0.35f;
                if (_currentWeaponType == WeaponType.Hammer)
                {
                    // Let the head land before it rolls past contact, within the same recovery budget.
                    float contactHold = Mathf.Min(0.04f, followDuration * 0.4f);
                    hand.Recovery.AppendInterval(contactHold);
                    followDuration -= contactHold;
                }
                hand.Recovery.Append(PoseTween(hand, from, through, followDuration, Ease.OutQuad));
                hand.Recovery.Append(PoseTween(hand, through, hand.Rest, duration * 0.65f, Ease.InOutSine));
            }
            else hand.Recovery.Append(PoseTween(hand, from, hand.Rest, duration, Ease.InOutSine));
        }

        private Tween PoseTween(HandAnimation hand, Pose from, Pose to, float duration, Ease ease) =>
            DOVirtual.Float(0f, 1f, Mathf.Max(0.001f, duration),
                value => ApplyPose(hand, Pose.Blend(from, to, value))).SetEase(ease);

        private void SampleRecoveries()
        {
            SampleRecovery(_main);
            SampleRecovery(_off);
        }

        private void SampleRecovery(HandAnimation hand)
        {
            if (hand?.Recovery == null) return;
            float elapsed = (float)(_animationTime - hand.RecoveryStarted);
            hand.Recovery.Goto(elapsed, false);
            if (elapsed < hand.Recovery.Duration()) return;
            hand.Recovery.Kill();
            hand.Recovery = null;
            ApplyPose(hand, hand.Rest);
        }

        private void RelaxPreparation(HandAnimation hand)
        {
            if (hand?.Preparation == null) return;
            hand.Preparation.Kill();
            hand.Preparation = null;
            hand.Catchup?.Kill();
            hand.Catchup = null;
            hand.Moment = -1f;
            BeginRecovery(hand, false);
        }

        private void BuildStrikePoses(HandAnimation hand, Vector2 direction, out Pose windup)
        {
            direction = NormalizeDirection(direction);
            if (_currentWeaponType == WeaponType.Sword)
            {
                BuildSwordThrust(hand, direction, out windup);
                return;
            }
            float side = invertSwingDirection ? -1f : 1f;
            if (mirrorSwingWhenAttackingDown && direction.y < -0.001f) side *= -1f;
            if (hand.IsOffHand) side *= -1f;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + (hand.IsOffHand ? 180f : 0f);
            float arc = Mathf.Max(1f, arcHalfAngle);
            float strength = hand.IsOffHand ? 0.75f : 1f;
            bool hammer = _currentWeaponType == WeaponType.Hammer;
            bool staff = _currentWeaponType is WeaponType.FireStaff or WeaponType.ColdStaff or WeaponType.LightningStaff;
            // The striking ends sit above the hand in the authored sprites.
            float headOffsetAngle = staff ? 27f : hammer ? 18f : 0f;
            angle += hand.IsOffHand ? headOffsetAngle : -headOffsetAngle;
            Vector3 direction3 = new Vector3(direction.x, direction.y, 0f);
            Quaternion impactRotation = hand.Rest.Rotation * Quaternion.Euler(0f, 0f, angle);
            float swingDelta = Mathf.DeltaAngle(hand.Rest.Rotation.eulerAngles.z, impactRotation.eulerAngles.z);
            float swingSign = Mathf.Abs(swingDelta) > 0.001f ? Mathf.Sign(swingDelta) : side;

            windup = hand.Rest;
            float load = hammer ? 1.5f : 1f;
            windup.Position -= direction3 * (Mathf.Max(0f, windupPullbackDistance) * load);
            float pullbackAngle = Mathf.Min(windupAngle * load, Mathf.Max(0f, 179f - Mathf.Abs(swingDelta)));
            windup.Rotation = staff
                ? Quaternion.Slerp(hand.Rest.Rotation, impactRotation, 0.85f)
                : hand.Rest.Rotation * Quaternion.Euler(0f, 0f, -swingSign * pullbackAngle);
            windup.BodyPosition = -direction3 * anticipationDistance * strength * load;
            windup.BodyAngle = -side * bodyTilt * strength;
            windup.BodyScale = DirectionalScale(direction, 0.955f, 1.025f, strength);

            hand.Impact = hand.Rest;
            float reach = staff ? 2.5f : hammer ? 2f : 1f;
            hand.Impact.Position += direction3 * frontOffset * reach;
            hand.Impact.Rotation = impactRotation;
            hand.Impact.BodyPosition = direction3 * lungeDistance * strength;
            hand.Impact.BodyAngle = side * bodyTilt * strength;
            hand.Impact.BodyScale = DirectionalScale(direction, 1.055f, 0.975f, strength);

            hand.FollowThrough = hand.Impact;
            if (staff)
                hand.FollowThrough.Position += direction3 * frontOffset * 0.45f;
            else
                hand.FollowThrough.Rotation = impactRotation * Quaternion.Euler(0f, 0f, arc * side);
            hand.FollowThrough.BodyPosition *= 0.65f;
            hand.FollowThrough.BodyAngle *= 0.6f;
            hand.FollowThrough.BodyScale = Vector3.one;
        }

        private static Vector3 DirectionalScale(Vector2 direction, float along, float across, float strength) =>
            Vector3.LerpUnclamped(Vector3.one, new Vector3(
                Mathf.Lerp(across, along, direction.x * direction.x),
                Mathf.Lerp(across, along, direction.y * direction.y), 1f), strength);

        private void BuildSwordThrust(HandAnimation hand, Vector2 direction, out Pose guard)
        {
            Vector3 forward = direction;
            Vector3 restGrip = hand.Rest.Rotation * hand.SwordGripOffset;
            Vector3 lateral = restGrip - forward * Vector3.Dot(restGrip, forward);
            if (lateral.sqrMagnitude < 0.0001f)
                lateral = new Vector3(direction.y, -direction.x) * (hand.IsOffHand ? -1f : 1f);
            Vector3 side = lateral.normalized;
            // Keep the hilt outside the body and angle the point toward the near edge of the target.
            Vector3 guardLine = hand.Rest.Position - restGrip + side * (restGrip.magnitude + frontOffset);
            Vector3 thrustDirection = (forward - side * 0.2f).normalized;
            float strength = hand.IsOffHand ? 0.75f : 1f;

            guard = hand.Rest;
            guard.GripAngle = Vector2.SignedAngle(hand.RestBladeDirection, thrustDirection);
            guard.Position = guardLine - thrustDirection * windupPullbackDistance;
            guard.BodyPosition = -forward * anticipationDistance * strength;
            guard.BodyScale = DirectionalScale(direction, 0.955f, 1.025f, strength);

            hand.Impact = guard;
            hand.Impact.Position = guardLine + thrustDirection * (frontOffset * 4.5f);
            hand.Impact.BodyPosition = forward * (lungeDistance * 1.4f * strength);
            hand.Impact.BodyScale = DirectionalScale(direction, 1.07f, 0.97f, strength);

            // Withdraw the extended blade along the same line before turning it back to rest.
            hand.FollowThrough = hand.Impact;
            hand.FollowThrough.Position = Vector3.Lerp(hand.Impact.Position, guard.Position, 0.75f);
            hand.FollowThrough.BodyPosition *= 0.3f;
            hand.FollowThrough.BodyScale = Vector3.one;
        }

        private HandAnimation CreateHand(Transform target, SpriteRenderer weapon, bool offHand)
        {
            Pose rest = new Pose
            {
                Position = target != null ? target.localPosition : Vector3.zero,
                Rotation = target != null ? target.localRotation : Quaternion.identity,
                BodyScale = Vector3.one
            };
            var hand = new HandAnimation { Transform = target, IsOffHand = offHand, Rest = rest, Displayed = rest, Desired = rest };
            hand.RestBladeDirection = rest.Rotation * Vector3.up;
            if (target != null && weapon != null)
            {
                // The sword points up in its sprite, with the grip near the bottom of the blade art.
                Bounds bounds = swordAttackSprite != null ? swordAttackSprite.bounds : new Bounds();
                Vector3 grip = bounds.center - Vector3.up * (bounds.extents.y * 0.8f);
                if (weapon.flipX) grip.x = -grip.x;
                if (weapon.flipY) grip.y = -grip.y;
                Vector3 localGrip = target.InverseTransformPoint(weapon.transform.TransformPoint(grip));
                hand.SwordGripOffset = Vector3.Scale(target.localScale, localGrip);
                Vector3 axis = weapon.transform.TransformVector(weapon.flipY ? Vector3.down : Vector3.up);
                hand.RestBladeDirection = rest.Rotation * Vector3.Scale(target.localScale, target.InverseTransformVector(axis));
            }
            return hand;
        }

        private void ApplyPose(HandAnimation hand, Pose pose)
        {
            hand.Displayed = pose;
            if (hand.Transform != null)
            {
                Quaternion rotation = pose.Rotation;
                Vector3 position = pose.Position;
                if (pose.GripAngle != 0f)
                {
                    // Turn around the hilt while the authored swing pivot stays at the unit centre.
                    rotation *= Quaternion.AngleAxis(pose.GripAngle, Vector3.forward);
                    position += pose.Rotation * hand.SwordGripOffset - rotation * hand.SwordGripOffset;
                }
                hand.Transform.SetLocalPositionAndRotation(position, rotation);
            }
            if (attackPoseTransform == null) return;
            attackPoseTransform.localPosition = _bodyBasePosition + _main.Displayed.BodyPosition + _off.Displayed.BodyPosition;
            attackPoseTransform.localRotation = _bodyBaseRotation * Quaternion.Euler(0f, 0f,
                _main.Displayed.BodyAngle + _off.Displayed.BodyAngle);
            attackPoseTransform.localScale = Vector3.Scale(_bodyBaseScale,
                Vector3.Scale(_main.Displayed.BodyScale, _off.Displayed.BodyScale));
        }

        private void ResetAnimations()
        {
            ResetHand(_main);
            ResetHand(_off);
        }

        private void ResetHand(HandAnimation hand)
        {
            if (hand == null) return;
            KillTracks(hand);
            hand.LastStrikeMoment = -1f;
            hand.LastStrikeFrame = -1;
            ApplyPose(hand, hand.Rest);
        }

        private static void KillTracks(HandAnimation hand)
        {
            hand.Preparation?.Kill();
            hand.Catchup?.Kill();
            hand.Recovery?.Kill();
            hand.Preparation = null;
            hand.Catchup = null;
            hand.Recovery = null;
            hand.Moment = -1f;
            hand.PreparationTarget = null;
        }

        private void AdvanceTime(bool held)
        {
            double now = ReadClock();
            if (!held) _animationTime += Math.Max(0d, now - _lastClockTime);
            _lastClockTime = now;
        }

        private double ReadClock() => _clock != null ? _clock.SimulationTime : Time.timeAsDouble;
        private bool CanAnimate() => _isInitialized && _ownerGameObject != null && _ownerGameObject.activeInHierarchy;

        private Vector2 GetAttackDirection(ITarget target)
        {
            if (target?.UnitObject == null || _ownerTransform == null) return GetFallbackAttackDirection();
            Vector3 worldDirection = target.UnitObject.transform.position - _ownerTransform.position;
            Transform parent = attackPoseTransform != null ? attackPoseTransform.parent : _main?.Transform?.parent;
            if (parent != null) worldDirection = parent.InverseTransformVector(worldDirection);
            return NormalizeDirection(new Vector2(worldDirection.x, worldDirection.y));
        }

        private Vector2 NormalizeDirection(Vector2 direction) => direction.sqrMagnitude > 0.0001f
            ? direction.normalized : GetFallbackAttackDirection();

        private Vector2 GetFallbackAttackDirection() => combatDirection.sqrMagnitude > 0.0001f
            ? combatDirection.normalized : Vector2.right;

        private void AutoAssignWeaponVisuals(Transform ownerTransform)
        {
            if (ownerTransform == null) return;
            if (weaponSpriteRenderer == null)
            {
                foreach (var renderer in ownerTransform.GetComponentsInChildren<SpriteRenderer>(true))
                    if (renderer.name == "Weapon") { weaponSpriteRenderer = renderer; break; }
            }
            if (weaponSwingTransform != null || weaponSpriteRenderer == null) return;
            Transform weapon = weaponSpriteRenderer.transform;
            weaponSwingTransform = weapon.parent != null && weapon.parent.name == "WeaponParent" ? weapon.parent : weapon;
        }

        private void ApplyWeaponSprite(WeaponType weaponType)
        {
            Sprite sprite = GetWeaponSprite(weaponType);
            if (sprite != null)
            {
                if (weaponSpriteRenderer != null) weaponSpriteRenderer.sprite = sprite;
                if (offHandSpriteRenderer != null) offHandSpriteRenderer.sprite = sprite;
            }
            if (weaponSpriteRenderer != null && offHandSpriteRenderer != null)
                offHandSpriteRenderer.flipX = !weaponSpriteRenderer.flipX;
        }

        private Sprite GetWeaponSprite(WeaponType weaponType) => weaponType switch
        {
            WeaponType.Sword => swordAttackSprite,
            WeaponType.Hammer => hammerAttackSprite,
            WeaponType.FireStaff or WeaponType.ColdStaff or WeaponType.LightningStaff => staffAttackSprite,
            _ => null
        };
    }
}
