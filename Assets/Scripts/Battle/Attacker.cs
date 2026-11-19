using UnityEngine;
using System;
using System.Collections.Generic;
using Battle.MiniGames;
using SkillTree;

namespace Battle
{
    public class Attacker : MonoBehaviour, IUnitComponent
    {
        private const float AttackCycleProgress = 1f;
        // Bound self-feeding progress callbacks without discarding accumulated progress.
        private const int MaxAttackCyclesPerTick = 128;

        private Unit _owner;
        private BaseUnitModifiers _attackSnapshot;
        private DamageInfo _attackDamageInfo;
        public ITarget Target { get; private set; }

        public float AttackProgress => (float)_attackTimer;
        public bool ExternalAttackProgressLocked => _externalAttackProgressLockCount > 0;
        public bool HasOffHandAttack => _offHandAttackMoments.Count > 0;
        internal int AttackCooldownResetVersion { get; private set; }

        public event Action<AttackProgressChange> OnAttackProgressChanged;
        public event Action<AttackPresentation> OnAttackPresentation;

        private double _attackTimer;
        private bool _isAttacking;
        private int _externalAttackProgressLockCount;
        private bool _lethalStrikePending;
        private int _lethalStrikeVersion;
        private BattleMiniGameController _lethalStrikeController;
        private readonly List<float> _extraAttackMoments = new List<float>();
        private readonly List<float> _offHandAttackMoments = new List<float>();
        private readonly List<float> _triggeredExtraAttackMomentsThisCycle = new List<float>();

        private void Start()
        {
            ResetAttackCooldownHard();
        }
        
        public void Init(Unit owner)
        {
            _owner = owner;
            _attackSnapshot = new BaseUnitModifiers();
            _attackDamageInfo = new DamageInfo(_owner, _attackSnapshot);
        }

        public void SetTarget(ITarget target)
        {
            Target = target;
            OnAttackProgressChanged?.Invoke(AttackProgressChange.ScheduleChanged);
        }

        public AttackPreparationState GetPreparationState()
        {
            float mainMoment = AttackCycleProgress;
            float offHandMoment = -1f;
            for (int i = 0; i < _extraAttackMoments.Count; i++)
            {
                float moment = _extraAttackMoments[i];
                if (moment <= _attackTimer ||
                    ContainsMoment(_triggeredExtraAttackMomentsThisCycle, moment)) continue;

                if (ContainsMoment(_offHandAttackMoments, moment))
                {
                    if (offHandMoment < 0f || moment < offHandMoment) offHandMoment = moment;
                }
                else if (moment < mainMoment)
                {
                    mainMoment = moment;
                }
            }

            bool isSuppressed = IsAttackSuppressed();
            Unit target = Target?.UnitObject;
            bool canPrepare = _owner != null && _owner.IsCombatActive &&
                              target != null && target.IsCombatActive;
            return new AttackPreparationState(AttackProgress, mainMoment, offHandMoment,
                AttackCooldownResetVersion, isSuppressed, _lethalStrikePending, canPrepare);
        }

        public void CombatTick(float deltaTime)
        {
            try
            {
                AdvanceCombat(deltaTime);
            }
            finally
            {
                // Observe the completed tick, including progress changed by attack callbacks.
                OnAttackProgressChanged?.Invoke(AttackProgressChange.Tick);
            }
        }

        private void AdvanceCombat(float deltaTime)
        {
            if (_lethalStrikePending) return;
            double remainingTime = Mathf.Max(0f, deltaTime);
            for (int cycle = 0; cycle < MaxAttackCyclesPerTick; cycle++)
            {
                if (!_owner.IsCombatActive || IsAttackSuppressed()) return;

                if (_attackTimer < AttackCycleProgress)
                {
                    float speed = GetCalculatedAttackSpeed();
                    if (speed <= 0f || remainingTime <= 0f) return;

                    double step = System.Math.Min(remainingTime, (AttackCycleProgress - _attackTimer) / speed);
                    remainingTime = System.Math.Max(0d, remainingTime - step);
                    AddAttackProgress(speed * step);
                    if (System.Math.Abs(_attackTimer - AttackCycleProgress) <= 1e-7)
                        _attackTimer = AttackCycleProgress;
                }

                if (_attackTimer < AttackCycleProgress || Target?.UnitObject == null ||
                    !_owner.IsCombatActive || IsAttackSuppressed()) return;

                if (TryDeferLethalStrike()) return;
                AttackTarget();
                ConsumeAttackCycle();
                TryTriggerExtraAttacks(0f, _attackTimer);
            }

            _attackTimer += Mathf.Max(0f, GetCalculatedAttackSpeed()) * remainingTime;
        }

        private float GetCalculatedAttackSpeed()
        {
            return _owner.BaseUnitModifiers.GetStatValue(StatType.AttackSpeed);
        }

        public void ResetAttackCooldownHard()
        {
            AttackCooldownResetVersion++;
            CancelPendingLethalStrike();
            _attackTimer = 0;
            _triggeredExtraAttackMomentsThisCycle.Clear();
            OnAttackProgressChanged?.Invoke(AttackProgressChange.Reset);
        }

        private void OnDisable()
        {
            CancelPendingLethalStrike();
            OnAttackProgressChanged?.Invoke(AttackProgressChange.ScheduleChanged);
        }

        private void CancelPendingLethalStrike()
        {
            _lethalStrikeVersion++;
            _lethalStrikePending = false;
            var controller = _lethalStrikeController;
            _lethalStrikeController = null;
            if (controller != null) controller.CancelLethalStrike(_owner);
        }

        private bool TryDeferLethalStrike()
        {
            // Only the ordinary full attack cycle can become lethal, never an extra attack.
            if (!(_owner is EnemyUnit) || _isAttacking || _lethalStrikePending) return false;
            Unit target = Target?.UnitObject;
            var controller = BattleMiniGameController.For(target);
            if (controller == null) return false;

            int version = ++_lethalStrikeVersion;
            float moreDamage = controller.LethalStrikeMoreDamage;
            _lethalStrikePending = true;
            _lethalStrikeController = controller;
            if (controller.TryBeginLethalStrike(_owner, result =>
                ResolveLethalStrike(version, target, moreDamage, result))) return true;

            _lethalStrikePending = false;
            _lethalStrikeController = null;
            return false;
        }

        private void ResolveLethalStrike(int version, Unit target, float moreDamage,
            BattleMiniGameResult result)
        {
            if (!_lethalStrikePending || version != _lethalStrikeVersion) return;
            _lethalStrikePending = false;
            _lethalStrikeController = null;
            ConsumeAttackCycle();

            if (result.Outcome != BattleMiniGameOutcome.Fail || _owner == null ||
                !_owner.IsCombatActive || target == null || !target.IsCombatActive ||
                (_owner.health != null && _owner.health.CurrentHealth <= 0f) ||
                (target.health != null && target.health.CurrentHealth <= 0f)) return;

            AttackTarget(target, moreDamage);
        }
        
        public void ConsumeAttackCycle()
        {
            _attackTimer = System.Math.Max(0d, _attackTimer - AttackCycleProgress);
            _triggeredExtraAttackMomentsThisCycle.Clear();
            OnAttackProgressChanged?.Invoke(AttackProgressChange.CycleConsumed);
        }

        public void AddExtraAttackMoment(float progressMoment)
        {
            AddExtraAttackMoment(progressMoment, AttackPresentationHand.Main);
        }

        public void AddExtraAttackMoment(float progressMoment, AttackPresentationHand hand)
        {
            float clampedMoment = Mathf.Clamp(progressMoment, 0f, 0.99f);
            bool handChanged = hand == AttackPresentationHand.Off &&
                               !ContainsMoment(_offHandAttackMoments, clampedMoment);
            if (handChanged) _offHandAttackMoments.Add(clampedMoment);
            if (ContainsMoment(_extraAttackMoments, clampedMoment))
            {
                if (handChanged)
                    OnAttackProgressChanged?.Invoke(AttackProgressChange.ScheduleChanged);
                return;
            }

            _extraAttackMoments.Add(clampedMoment);
            _extraAttackMoments.Sort();
            OnAttackProgressChanged?.Invoke(AttackProgressChange.ScheduleChanged);
        }

        public void RemoveExtraAttackMoment(float progressMoment)
        {
            float clampedMoment = Mathf.Clamp(progressMoment, 0f, 0.99f);
            RemoveMoment(_extraAttackMoments, clampedMoment);
            RemoveMoment(_offHandAttackMoments, clampedMoment);
            RemoveMoment(_triggeredExtraAttackMomentsThisCycle, clampedMoment);
            OnAttackProgressChanged?.Invoke(AttackProgressChange.ScheduleChanged);
        }

        public void ModifyAttackProgress(float deltaProgress)
        {
            if (ExternalAttackProgressLocked || _owner == null || !_owner.IsCombatActive)
            {
                return;
            }

            AddAttackProgress(deltaProgress);
            // Extra attacks can synchronously change progress again; publish their final state.
            OnAttackProgressChanged?.Invoke(AttackProgressChange.External);
        }

        public void AddExternalAttackProgressLock()
        {
            _externalAttackProgressLockCount++;
        }

        public void RemoveExternalAttackProgressLock()
        {
            _externalAttackProgressLockCount = Mathf.Max(0, _externalAttackProgressLockCount - 1);
        }

        private void AddAttackProgress(double deltaProgress)
        {
            if (deltaProgress == 0d)
            {
                return;
            }

            double previousProgress = _attackTimer;
            _attackTimer = System.Math.Max(0d, _attackTimer + deltaProgress);

            TryTriggerExtraAttacks(previousProgress, _attackTimer);
        }

        private void TryTriggerExtraAttacks(double previousProgress, double currentProgress)
        {
            if (_isAttacking || _lethalStrikePending || !_owner.IsCombatActive) return;
            if (_extraAttackMoments.Count == 0)
            {
                return;
            }

            if (Target?.UnitObject == null)
            {
                return;
            }

            if (IsAttackSuppressed())
            {
                return;
            }

            for (int i = 0; i < _extraAttackMoments.Count; i++)
            {
                float extraAttackMoment = _extraAttackMoments[i];
                bool crossedMoment = previousProgress < extraAttackMoment && currentProgress >= extraAttackMoment;
                if (!crossedMoment || ContainsMoment(_triggeredExtraAttackMomentsThisCycle, extraAttackMoment))
                {
                    continue;
                }

                _triggeredExtraAttackMomentsThisCycle.Add(extraAttackMoment);
                AttackPresentationHand hand = ContainsMoment(_offHandAttackMoments, extraAttackMoment)
                    ? AttackPresentationHand.Off : AttackPresentationHand.Main;
                AttackTarget(hand: hand, moment: extraAttackMoment);
                if (!_owner.IsCombatActive || Target?.UnitObject == null || IsAttackSuppressed()) return;
            }
        }

        private bool IsAttackSuppressed()
        {
            return _owner?.effectController != null &&
                   _owner.effectController.HasEffect<Freeze>();
        }

        private static bool ContainsMoment(List<float> moments, float value)
        {
            for (int i = 0; i < moments.Count; i++)
            {
                if (Mathf.Approximately(moments[i], value))
                {
                    return true;
                }
            }

            return false;
        }

        private static void RemoveMoment(List<float> moments, float value)
        {
            for (int i = 0; i < moments.Count; i++)
            {
                if (Mathf.Approximately(moments[i], value))
                {
                    moments.RemoveAt(i);
                    return;
                }
            }
        }

        private void AttackTarget(Unit pinnedTarget = null, float moreDamage = 0f,
            AttackPresentationHand hand = AttackPresentationHand.Main, float moment = AttackCycleProgress)
        {
            if (_isAttacking) return;
            // Resolve before callbacks: selection changes only affect subsequent attacks.
            Unit attackTarget = pinnedTarget != null ? pinnedTarget : Target?.UnitObject;
            if (attackTarget == null || !attackTarget.IsCombatActive)
            {
                return;
            }

            _isAttacking = true;
            try
            {
                OnAttackPresentation?.Invoke(new AttackPresentation(attackTarget, hand, moment));
                _owner.OnAttackStarted(attackTarget);
                _attackSnapshot.CopyFrom(_owner.BaseUnitModifiers);
                _attackDamageInfo.Reset(_owner, _attackSnapshot, hand);
                if (moreDamage > 0f)
                    _attackSnapshot.ChangeModifierValue(
                        new ModifierContainer(ModifierType.More, StatType.Damage, moreDamage));
                _owner.PrepareAttack(_attackDamageInfo);

                AttackProcessor.HandleAttack(_owner, _attackDamageInfo, attackTarget);
                _owner.OnAttackFinished(attackTarget);
            }
            finally
            {
                _isAttacking = false;
            }
        }
    }
}
