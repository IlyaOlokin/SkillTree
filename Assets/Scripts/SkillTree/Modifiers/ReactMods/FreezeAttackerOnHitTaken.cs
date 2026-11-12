using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Reactive/Freeze Attacker On Hit Taken", fileName = "New FreezeAttackerOnHitTaken")]
    public sealed class FreezeAttackerOnHitTaken : Modifier
    {
        public const string DescriptionKey = "modifier.freezeAttackerOnHitTaken.description";
        public const string Description = "When you receive a hit, [[0]]% chance to {freeze|Freeze} the attacker. This chance scales with {chill|Chill} Chance.";

        [SerializeField, Range(0f, 1f)] private float chance = 0.05f;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
        {
            return CreateRuntimeBinding(unit, ModifierPowerContext.None);
        }

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            if (unit == null)
                return null;

            float baseChance = powerContext.Scale(Mathf.Clamp01(chance));

            void HandleGettingHit(DamageInfo damageInfo)
            {
                Unit attacker = damageInfo?.Owner;
                if (attacker == null || attacker == unit || attacker.effectController == null ||
                    unit.BaseUnitModifiers == null)
                    return;

                float chillChance = unit.BaseUnitModifiers.GetStatValue(StatType.ChillChance);
                float finalChance = Mathf.Clamp01(baseChance * Mathf.Max(0f, chillChance));
                if (finalChance <= 0f ||
                    (finalChance < 1f && Random.Range(0f, 1f) >= finalChance))
                    return;

                if (FreezeImmunity.IsActive(attacker) || AilmentAbsorption.TryAbsorbIncomingAilment(attacker))
                    return;

                // Direct Freeze has no Chill snapshot to restore when it expires.
                if (attacker.effectController.AddEffect(() => new Freeze(null), unit))
                    unit.AilmentApplied(attacker);
            }

            return new DelegateModifierRuntimeBinding(
                () => unit.OnGettingHit += HandleGettingHit,
                () => unit.OnGettingHit -= HandleGettingHit);
        }

        public override string GetDescription()
        {
            return GetDescription(ModifierPowerContext.None);
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            return GameLocalization.FormatModifier(
                DescriptionKey,
                Description,
                powerContext.HighlightValue(powerContext.Scale(Mathf.Clamp01(chance)) * 100f));
        }
    }
}
