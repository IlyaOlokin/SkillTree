using UnityEngine;

namespace Battle
{
    public static class MysticNegation
    {
        public static void ApplyMysticNegationMitigation(DamageInstance damage, Unit defender,
            float additionalNegation = 0f, BaseUnitModifiers defenderModifiers = null)
        {
            defenderModifiers ??= defender?.BaseUnitModifiers;
            if (damage?.Damage == null || defenderModifiers == null || defender?.health == null)
            {
                return;
            }

            float negationPercent = Mathf.Max(0f, defenderModifiers.GetStatValue(StatType.MysticNegation));
            float maximumHealth = Mathf.Max(0f, defender.health.MaxHealth);
            float barrierCapacity = Mathf.Max(0f, defenderModifiers.GetStatValue(StatType.BarrierCapacity));
            float armor = Mathf.Max(0f, defenderModifiers.GetStatValue(StatType.Armor));
            float armorFraction = Mathf.Max(0f, defenderModifiers.GetStatValue(StatType.ArmorAsMysticNegation));
            float negationAmount = (maximumHealth + barrierCapacity) * negationPercent
                                   + armor * armorFraction
                                   + Mathf.Max(0f, additionalNegation);
            if (negationAmount <= 0f)
            {
                return;
            }

            float signedMysticDamage = damage.Damage[DamageType.Light] - damage.Damage[DamageType.Darkness];
            if (Mathf.Approximately(signedMysticDamage, 0f))
            {
                return;
            }

            float mitigatedDamage = Mathf.Max(0f, Mathf.Abs(signedMysticDamage) - negationAmount);
            damage.Damage[DamageType.Light] = signedMysticDamage > 0f ? mitigatedDamage : 0f;
            damage.Damage[DamageType.Darkness] = signedMysticDamage < 0f ? mitigatedDamage : 0f;
        }
    }
}
