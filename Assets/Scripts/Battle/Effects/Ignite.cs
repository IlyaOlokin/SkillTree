using System.Collections.Generic;
using UnityEngine;

namespace Battle
{
    public class Ignite : BaseEffect
    {
        private const float BASE_DAMAGE_PERCENTAGE = 0.3f;
        private const float BASE_TOTAL_DAMAGE_PERCENTAGE_PER_SECOND = 0.4f;
        private float _totalDamage;
        private float _playerDamageRemaining;

        public override bool IsStackable { get; set; } = true;
        public override EffectVisualType VisualType => EffectVisualType.Ignite;

        public Ignite(DamageInfo damageInfo, Unit defender, float fireDamageDealt)
        {
            _totalDamage = CalculateTotalDamage(damageInfo, defender, fireDamageDealt);
            _playerDamageRemaining = damageInfo.Owner is PlayerUnit ? Mathf.Max(0f, _totalDamage) : 0f;
        }

        public override void OnStack(Unit unit, BaseEffect newEffect, ActiveEffect existing)
        {
            if (newEffect is Ignite ignite)
            {
                _totalDamage += ignite._totalDamage;
                _playerDamageRemaining += ignite._playerDamageRemaining;
            }
        }

        public override void OnTick(Unit unit, float dt)
        {
            float igniteDamage = _totalDamage * BASE_TOTAL_DAMAGE_PERCENTAGE_PER_SECOND * dt;
            if (_totalDamage < 1) igniteDamage = 1 * dt; // ?????????
            ApplyIgniteDamage(unit, igniteDamage);
        }

        public override string GetIconText(IReadOnlyList<ActiveEffect> activeEffects)
        {
            return Mathf.CeilToInt(_totalDamage).ToString();
        }

        public override bool IsReadyToBeRemoved(Unit unit)
        {
            return _totalDamage <= 0;
        }

        public void TriggerBurst(Unit unit, float percent)
        {
            if (_totalDamage <= 0f) return;

            float clampedPercent = Mathf.Clamp01(percent);
            if (clampedPercent <= 0f) return;

            float burstDamage = _totalDamage * clampedPercent;
            ApplyIgniteDamage(unit, burstDamage);
        }

        private float CalculateTotalDamage(DamageInfo damageInfo, Unit defender, float fireDamageDealt)
        {
            float mitigation = Mathf.Min(1f, defender.BaseUnitModifiers.GetStatValue(StatType.IgniteMitigation));
            float power = BASE_DAMAGE_PERCENTAGE *
                damageInfo.BaseUnitModifiers.GetStatValue(StatType.IgnitePower);
            return fireDamageDealt * power * (1f - mitigation);
        }

        public static void Apply(Unit attacker, DamageInfo damageInfo, Unit defender)
        {
            if (damageInfo.AttackEffectPayload.IsSuppressed<Ignite>()) return;
            float fireDamage = damageInfo.DamageInstance.Damage[DamageType.Fire];
            float igniteBaseDamage = GetIgniteBaseDamage(damageInfo);
            if (fireDamage <= 0) return;
            float damagePercentOfMaxHealth = fireDamage / defender.health.MaxHealth;
            damagePercentOfMaxHealth *= damageInfo.BaseUnitModifiers.GetStatValue(StatType.IgniteChance);
            if (Random.Range(0f, 1f) < damagePercentOfMaxHealth)
            {
                Unit effectTarget = damageInfo.AttackEffectPayload.IsRedirectedToOwner<Ignite>() ? attacker : defender;
                if (AilmentAbsorption.TryAbsorbIncomingAilment(effectTarget)) return;

                effectTarget.effectController.AddEffect(() => new Ignite(damageInfo, effectTarget, igniteBaseDamage), attacker);
                attacker.AilmentApplied(effectTarget);
            }
        }

        private static float GetIgniteBaseDamage(DamageInfo damageInfo)
        {
            float baseDamage = damageInfo.DamageInstance.Damage[DamageType.Fire];
            if (damageInfo.AttackEffectPayload.ShouldIncludeLightningDamageInIgnite())
            {
                baseDamage += damageInfo.DamageInstance.Damage[DamageType.Lightning];
            }

            return baseDamage;
        }

        private void ApplyIgniteDamage(Unit unit, float requestedDamage)
        {
            if (requestedDamage <= 0f || _totalDamage <= 0f) return;

            float damageToDeal = Mathf.Min(requestedDamage, _totalDamage);
            float playerCreditFraction = Mathf.Clamp01(_playerDamageRemaining / _totalDamage);
            _playerDamageRemaining = Mathf.Max(0f, _playerDamageRemaining - damageToDeal * playerCreditFraction);

            DamageInstance damage = new DamageInstance();
            if (!damage.Damage.TryAdd(DamageType.Fire, damageToDeal))
            {
                damage.Damage[DamageType.Fire] += damageToDeal;
            }

            _totalDamage -= damageToDeal;
            unit.ReceiveUnlistedHealthDamage(damage, playerCreditFraction);
        }
    }
}

