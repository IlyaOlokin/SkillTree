using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Critical Hits Consume Elemental Charges", fileName = "CriticalHitsConsumeElementalCharges")]
    public sealed class CriticalHitsConsumeElementalCharges : Modifier
    {
        public override bool IsInPriority(ModifierPriority priority) => priority == ModifierPriority.AfterCriticalHit;

        public static bool IsActive(Unit unit)
        {
            if (unit == null) return false;

            foreach (var collected in unit.GetAllModifiers())
            {
                if (collected.Modifier is CriticalHitsConsumeElementalCharges && collected.IsApplicable(unit))
                    return true;
            }

            return false;
        }

        public override void ApplyEffect(AttackContext context)
        {
            if (context?.DamageInfo?.IsCritical != true) return;

            foreach (var active in context.Attacker.effectController.Effects)
            {
                if (active.Effect is ElementalChargeEffect charges)
                    charges.PrepareCriticalAttack(context.DamageInfo);
            }
        }

        public override void ApplyEffect(AttackContext context, ModifierPowerContext powerContext)
        {
            ApplyEffect(context);
        }

        public override string GetDescription()
        {
            return GameLocalization.GetModifier(
                "modifier.criticalHitsConsumeElementalCharges.description",
                "Only {crit|Critical} hits can consume {embers|Embers}, {rime|Rime} and {sparks|Sparks} charges.");
        }
    }
}
