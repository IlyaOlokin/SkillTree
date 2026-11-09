using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Modifier Container Per Unique Ailment On Target", fileName = "New ModifierContainerPerUniqueAilmentOnTarget")]
    public class ModifierContainerPerUniqueAilmentOnTarget : Modifier
    {
        [SerializeField] private ModifierContainer modifierContainer =
            new ModifierContainer(ModifierType.Added, StatType.Damage, 0f);

        public override bool IsInPriority(ModifierPriority priority) => priority == ModifierPriority.OnAttack;
        public override bool RunsBeforeEvasion => modifierContainer?.statType == StatType.Accuracy;

        private bool HasValidConfiguration => modifierContainer != null
            && modifierContainer.statType != StatType.Empty;

        public override void ApplyEffect(DamageInfo damageInfo) => ApplyEffect(damageInfo, ModifierPowerContext.None);

        public override void ApplyEffect(DamageInfo damageInfo, ModifierPowerContext powerContext)
        {
            ApplyEffect(damageInfo, damageInfo?.Target?.UnitObject, powerContext);
        }

        public override void ApplyEffect(AttackContext context) => ApplyEffect(context, ModifierPowerContext.None);

        public override void ApplyEffect(AttackContext context, ModifierPowerContext powerContext)
        {
            ApplyEffect(context?.DamageInfo, context?.Defender?.UnitObject, powerContext);
        }

        private void ApplyEffect(DamageInfo damageInfo, Unit targetUnit, ModifierPowerContext powerContext)
        {
            if (!HasValidConfiguration || damageInfo?.BaseUnitModifiers == null
                || targetUnit?.effectController == null)
            {
                return;
            }

            int uniqueAilmentCount = CountUniqueAilments(targetUnit.effectController);
            if (uniqueAilmentCount <= 0)
            {
                return;
            }

            // More is one contribution scaled by count, rather than one factor per ailment.
            damageInfo.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer) * uniqueAilmentCount);
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (!HasValidConfiguration)
            {
                return GameLocalization.GetModifier(
                    "modifier.modifierContainerPerUniqueAilmentOnTarget.unconfigured",
                    "Requires a stat modifier");
            }

            return GameLocalization.FormatModifier(
                "modifier.modifierContainerPerUniqueAilmentOnTarget.description",
                "For this attack, gain '[[0]]' per unique {ailment|Ailment} on the target",
                powerContext.Scale(modifierContainer).GetDescription());
        }

        private static int CountUniqueAilments(EffectController effectController)
        {
            int count = 0;

            if (effectController.HasEffect<Bleed>())
            {
                count++;
            }

            if (effectController.HasEffect<Ignite>())
            {
                count++;
            }

            if (effectController.HasEffect<Chill>() || effectController.HasEffect<Freeze>())
            {
                count++;
            }

            if (effectController.HasEffect<Overcharge>())
            {
                count++;
            }

            return count;
        }
    }
}
