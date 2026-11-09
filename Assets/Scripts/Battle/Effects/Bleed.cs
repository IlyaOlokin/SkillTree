using System.Collections.Generic;
using SkillTree;
using UnityEngine;

namespace Battle
{
    public class Bleed : BaseEffect
    {
        private const float BASE_DAMAGE_PERCENTAGE = 0.3f;
        private const float BASE_DURATION = 5f;
        private float _remainingDamage;
        private float _playerDamageRemaining;
        private readonly float _damagePerSecond;
        private float _remainingDuration;

        public override bool IsStackable { get; set; } = false;
        public override EffectVisualType VisualType => EffectVisualType.Bleed;
        public override bool CanDisplayMultipleIcons => true;
        public float RemainingDamage => _remainingDamage;

        private Bleed(DamageInfo damageInfo, Unit defender, float physicalDamageDealt, float duration)
        {
            _remainingDamage = Mathf.Max(0f, CalculateTotalDamage(damageInfo, defender, physicalDamageDealt));
            _playerDamageRemaining = damageInfo.Owner is PlayerUnit ? _remainingDamage : 0f;
            Duration = duration;
            _remainingDuration = duration;
            _damagePerSecond = _remainingDamage / Mathf.Max(duration, Mathf.Epsilon);
        }

        private Bleed(float remainingDamage, float duration, float playerDamageRemaining = 0f)
        {
            _remainingDamage = Mathf.Max(0f, remainingDamage);
            _playerDamageRemaining = Mathf.Clamp(playerDamageRemaining, 0f, _remainingDamage);
            Duration = duration;
            _remainingDuration = duration;
            _damagePerSecond = _remainingDamage / Mathf.Max(duration, Mathf.Epsilon);
        }

        public override void OnTick(Unit unit, float dt)
        {
            if (_remainingDamage <= 0f || dt <= 0f)
            {
                return;
            }

            float tickDuration = Mathf.Min(dt, Mathf.Max(0f, _remainingDuration));
            _remainingDuration = Mathf.Max(0f, _remainingDuration - tickDuration);
            if (_remainingDuration <= 0.00001f)
                _remainingDuration = 0f;
            // Finish the remainder on the last tick to avoid floating-point residue.
            float bleedDamage = _remainingDuration <= 0f
                ? _remainingDamage
                : _damagePerSecond * tickDuration;

            ApplyBleedDamage(unit, bleedDamage);
        }

        public override bool IsReadyToBeRemoved(Unit unit)
        {
            return _remainingDamage <= 0f;
        }

        public void TriggerBurst(Unit unit, ActiveEffect activeEffect, float percent)
        {
            if (unit == null || activeEffect == null || _remainingDamage <= 0f)
            {
                return;
            }

            float clampedPercent = Mathf.Clamp01(percent);
            if (clampedPercent <= 0f)
            {
                return;
            }

            float burstDamage = _remainingDamage * clampedPercent;
            ApplyBleedDamage(unit, burstDamage);

            if (_remainingDamage <= 0f)
            {
                activeEffect.TimeLeft = 0f;
            }
        }

        public override string GetIconText(IReadOnlyList<ActiveEffect> activeEffects)
        {
            if (activeEffects == null || activeEffects.Count == 0 || Duration <= 0f)
            {
                return string.Empty;
            }

            return Mathf.CeilToInt(_remainingDamage).ToString();
        }
        
        private float CalculateTotalDamage(DamageInfo damageInfo, Unit defender, float physicalDamageDealt)
        {
            float mitigation = BleedHealsInsteadOfDamage.IsActive(defender)
                ? 0f
                : Mathf.Min(1f, defender.BaseUnitModifiers.GetStatValue(StatType.BleedMitigation));
            float power = BASE_DAMAGE_PERCENTAGE *
                damageInfo.BaseUnitModifiers.GetStatValue(StatType.BleedPower);
            return physicalDamageDealt * power * (1f - mitigation);
        }
        
        public static void Apply(Unit attacker, DamageInfo damageInfo, Unit defender)
        {
            if (damageInfo.AttackEffectPayload.IsSuppressed<Bleed>()) return;
            if (damageInfo.DamageInstance.Damage[DamageType.Physical] <= 0) return;
            Unit effectTarget = damageInfo.AttackEffectPayload.IsRedirectedToOwner<Bleed>() ? attacker : defender;

            if (damageInfo.AttackEffectPayload.IsGuaranteed<Bleed>())
            {
                if (AilmentAbsorption.TryAbsorbIncomingAilment(effectTarget)) return;

                effectTarget.effectController.AddEffect(() => new Bleed(damageInfo, effectTarget, damageInfo.DamageInstance.Damage[DamageType.Physical], BASE_DURATION), attacker);
                attacker.BleedApplied(effectTarget);
                return;
            }

            float damagePercentOfMaxHealth = damageInfo.DamageInstance.Damage[DamageType.Physical] / defender.health.MaxHealth;
            damagePercentOfMaxHealth *= damageInfo.BaseUnitModifiers.GetStatValue(StatType.BleedChance);
            if (Random.Range(0f, 1f) < damagePercentOfMaxHealth)
            {
                if (AilmentAbsorption.TryAbsorbIncomingAilment(effectTarget)) return;

                effectTarget.effectController.AddEffect(() => new Bleed(damageInfo, effectTarget, damageInfo.DamageInstance.Damage[DamageType.Physical], BASE_DURATION), attacker);
                attacker.BleedApplied(effectTarget);
            }
        }

        public static void TryMergeStacks(Unit unit, int stackThreshold, float moreDamage)
        {
            if (unit?.effectController == null || stackThreshold <= 1)
            {
                return;
            }

            List<ActiveEffect> bleedEffects = unit.effectController.GetAllEffectsOfType<Bleed>();
            if (bleedEffects.Count < stackThreshold)
            {
                return;
            }

            float mergedDamage = 0f;
            float mergedPlayerDamage = 0f;
            for (int i = 0; i < bleedEffects.Count; i++)
            {
                if (bleedEffects[i].Effect is Bleed bleed)
                {
                    mergedDamage += bleed.RemainingDamage;
                    mergedPlayerDamage += bleed._playerDamageRemaining;
                }
            }

            for (int i = bleedEffects.Count - 1; i >= 0; i--)
            {
                unit.effectController.RemoveEffect(bleedEffects[i]);
            }

            if (mergedDamage <= 0f)
            {
                return;
            }

            float damageMultiplier = 1f + Mathf.Max(0f, moreDamage);
            unit.effectController.AddEffect(() => new Bleed(mergedDamage * damageMultiplier, BASE_DURATION,
                mergedPlayerDamage * damageMultiplier));
        }

        private void ApplyBleedDamage(Unit unit, float requestedDamage)
        {
            if (requestedDamage <= 0f || _remainingDamage <= 0f)
            {
                return;
            }

            float damageToDeal = Mathf.Min(requestedDamage, _remainingDamage);
            float playerCreditFraction = Mathf.Clamp01(_playerDamageRemaining / _remainingDamage);
            _playerDamageRemaining = Mathf.Max(0f, _playerDamageRemaining - damageToDeal * playerCreditFraction);
            _remainingDamage -= damageToDeal;
            if (BleedHealsInsteadOfDamage.IsActive(unit))
            {
                unit.health.TakeHeal(damageToDeal);
                return;
            }

            DamageInstance damage = new DamageInstance();
            damage.Damage[DamageType.Physical] = damageToDeal;
            unit.ReceiveUnlistedHealthDamage(damage, playerCreditFraction);
        }

    }
}

