using System;
using System.Collections.Generic;
using UnityEngine;

namespace Battle
{
    public class Barrier : MonoBehaviour, IUnitComponent
    {
        private Unit _owner;

        private int _regularBarrierCount;
        private int _maxBarrierCount;

        public static readonly float BarrierCooldown = 4f;

        private float _cooldownProgress;
        private float _regenSpeedMult;
        private float _barrierPower;

        private DamageType _blockedTypes;

        public int BarrierCount => _regularBarrierCount + TemporaryBarrierCount;
        public int RegularBarrierCount => _regularBarrierCount;
        public int TemporaryBarrierCount { get; private set; }
        public int MaxBarrierCount => _maxBarrierCount;
        public float CooldownProgress => _cooldownProgress;

        public bool HasBarrier => _maxBarrierCount > 0;
        public bool IsFull => _regularBarrierCount >= _maxBarrierCount;
        public bool IsRestoringAdditionalBarrier { get; private set; }

        public event Action OnBarrierCountChanged;
        public event Action OnMaxBarrierChanged;
        public event Action OnBarrierRestored;
        public event Action<int> OnBarriersLost;
        internal event Action OnTemporaryBarriersSpent;

        public void Init(Unit unit)
        {
            _owner = unit;
            _owner.OnStatsRecalculated += UpdateBarrierValues;
        }

        private void OnDestroy()
        {
            if (_owner != null)
                _owner.OnStatsRecalculated -= UpdateBarrierValues;
        }

        public void CombatTick(float deltaTime)
        {
            Regenerate(deltaTime);
        }

        public void TakeDamage(DamageInstance damage, float barrierDamageMultiplier = 1f,
            int maxBarriersLostPerAttack = int.MaxValue)
            => TakeDamage(damage, barrierDamageMultiplier, maxBarriersLostPerAttack, null);

        internal void TakeDamage(DamageInstance damage, float barrierDamageMultiplier,
            int maxBarriersLostPerAttack, CombatLog.CombatLogEntryBuilder capture)
        {
            var before = capture != null ? CombatLog.CombatLogDamage.Capture(damage) : default;
            float blockedDamage = 0f;

            foreach (var pair in damage.Damage)
            {
                if (_blockedTypes.HasFlag(pair.Key))
                    blockedDamage += pair.Value;
            }

            int availableBarrierCount = BarrierCount;
            if (blockedDamage <= 0f || availableBarrierCount <= 0)
            {
                capture?.RecordBarrier(before, damage, 0);
                return;
            }

            float remainingBarrierDamage = blockedDamage * Mathf.Max(0f, barrierDamageMultiplier);
            int consumedBarrierCount = 0;
            int attackLossLimit = Mathf.Max(1, maxBarriersLostPerAttack);
            int barrierLossLimit = Mathf.Min(availableBarrierCount, attackLossLimit);

            while (remainingBarrierDamage > 0f && consumedBarrierCount < barrierLossLimit)
            {
                consumedBarrierCount++;
                remainingBarrierDamage -= _barrierPower;
            }

            bool reachedAttackLossLimit = attackLossLimit < int.MaxValue && consumedBarrierCount == attackLossLimit;
            float absorbedDamage = reachedAttackLossLimit
                ? blockedDamage
                : Mathf.Min(blockedDamage, consumedBarrierCount * _barrierPower);
            float remainingDamage = Mathf.Max(0f, blockedDamage - absorbedDamage);
            float multiplier = remainingDamage / blockedDamage;

            var damageTypes = new List<DamageType>(damage.Damage.Keys);
            foreach (var damageType in damageTypes)
            {
                if (_blockedTypes.HasFlag(damageType))
                {
                    damage.Damage[damageType] *= multiplier;
                }
            }

            capture?.RecordBarrier(before, damage, consumedBarrierCount);
            if (consumedBarrierCount > 0)
                SpendCharges(consumedBarrierCount);
        }
        
        private void UpdateBarrierValues()
        {
            _maxBarrierCount = Mathf.Max(0, (int)_owner.BaseUnitModifiers.GetStatValue(StatType.BarrierCount));
            _regularBarrierCount = Mathf.Clamp(_regularBarrierCount, 0, _maxBarrierCount);
            _barrierPower = Mathf.Max(1f, _owner.BaseUnitModifiers.GetStatValue(StatType.BarrierCapacity));
            _regenSpeedMult = _owner.BaseUnitModifiers.GetStatValue(StatType.BarrierRegenerationSpeed);
            _blockedTypes = (DamageType) _owner.BaseUnitModifiers.GetStatValue(StatType.BarrierDamageTypeMask);

            OnMaxBarrierChanged?.Invoke();
            OnBarrierCountChanged?.Invoke();
        }

        private void Regenerate(float deltaTime)
        {
            if (IsFull)
                return;

            _cooldownProgress += (deltaTime / BarrierCooldown) * _regenSpeedMult;

            if (_cooldownProgress >= 1f)
            {
                _cooldownProgress -= 1f;
                int previousBarrierCount = _regularBarrierCount;
                _regularBarrierCount = Mathf.Min(_regularBarrierCount + 1, _maxBarrierCount);

                OnBarrierCountChanged?.Invoke();

                if (_regularBarrierCount > previousBarrierCount)
                {
                    OnBarrierRestored?.Invoke();
                }
            }
        }

        public void RestoreFull()
        {
            _regularBarrierCount = _maxBarrierCount;
            _cooldownProgress = 0f;
            OnBarrierCountChanged?.Invoke();
        }

        internal void ResetCombatState()
        {
            TemporaryBarrierCount = 0;
            RestoreFull();
        }

        public void GrantTemporary(int amount)
        {
            if (amount <= 0)
                return;

            TemporaryBarrierCount += amount;
            OnBarrierCountChanged?.Invoke();
        }

        internal void ClearTemporary()
        {
            if (TemporaryBarrierCount == 0)
                return;

            TemporaryBarrierCount = 0;
            OnBarrierCountChanged?.Invoke();
        }

        // Spend an exact cost and publish the same count notification as damage loss.
        public bool TryConsume(int amount)
        {
            if (amount <= 0 || BarrierCount < amount)
                return false;

            SpendCharges(amount);
            return true;
        }

        private void SpendCharges(int amount)
        {
            int temporarySpent = Mathf.Min(TemporaryBarrierCount, amount);
            TemporaryBarrierCount -= temporarySpent;
            _regularBarrierCount -= amount - temporarySpent;
            if (temporarySpent > 0)
                OnTemporaryBarriersSpent?.Invoke();
            OnBarrierCountChanged?.Invoke();
            OnBarriersLost?.Invoke(amount);
        }

        // Keep normal restoration notifications, but prevent bonus restoration chains
        // across all modifier bindings on this barrier.
        public int RestoreAdditional(int amount)
        {
            if (IsRestoringAdditionalBarrier)
            {
                return 0;
            }

            IsRestoringAdditionalBarrier = true;
            try
            {
                return Restore(amount);
            }
            finally
            {
                IsRestoringAdditionalBarrier = false;
            }
        }

        public int Restore(int amount)
        {
            if (amount <= 0 || IsFull)
            {
                return 0;
            }

            int restoredAmount = Mathf.Min(amount, _maxBarrierCount - _regularBarrierCount);
            _regularBarrierCount += restoredAmount;

            if (restoredAmount <= 0)
            {
                return 0;
            }

            OnBarrierCountChanged?.Invoke();

            for (int i = 0; i < restoredAmount; i++)
            {
                OnBarrierRestored?.Invoke();
            }

            return restoredAmount;
        }
    }
}
