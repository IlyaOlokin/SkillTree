using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Modifier Container Per Target Absorption Stack", fileName = "New ModifierContainerPerTargetAbsorptionStack")]
    public class ModifierContainerPerTargetAbsorptionStack : Modifier
    {
        [SerializeField] private MysticAbsorptionType absorptionType = MysticAbsorptionType.Light;
        [SerializeField] private ModifierContainer modifierContainer =
            new ModifierContainer(ModifierType.Added, StatType.Damage, 0f);

        public override bool IsInPriority(ModifierPriority priority) => priority == ModifierPriority.OnAttack;
        public override bool RunsBeforeEvasion => modifierContainer?.statType == StatType.Accuracy;

        private bool HasValidConfiguration => modifierContainer != null
            && modifierContainer.statType != StatType.Empty
            && (absorptionType == MysticAbsorptionType.Light || absorptionType == MysticAbsorptionType.Darkness);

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

            int stacks = CountStacks(targetUnit.effectController);
            if (stacks <= 0)
            {
                return;
            }

            // More is one contribution scaled by stacks, rather than one factor per stack.
            damageInfo.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer) * stacks);
        }

        private int CountStacks(EffectController effectController)
        {
            int stacks = 0;
            foreach (ActiveEffect activeEffect in effectController.Effects)
            {
                if (absorptionType == MysticAbsorptionType.Light && activeEffect?.Effect is LightAbsorption light)
                {
                    stacks += Mathf.Max(0, light.Stacks);
                }
                else if (absorptionType == MysticAbsorptionType.Darkness && activeEffect?.Effect is DarknessAbsorption darkness)
                {
                    stacks += Mathf.Max(0, darkness.Stacks);
                }
            }

            return stacks;
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (!HasValidConfiguration)
            {
                return GameLocalization.GetModifier(
                    "modifier.modifierContainerPerTargetAbsorptionStack.unconfigured",
                    "Requires an Absorption type and a stat modifier");
            }

            string absorptionName = absorptionType == MysticAbsorptionType.Light
                ? GameLocalization.GetModifier("effect.LightAbsorptionDebuff.linkedName", "{lightAbsorption|Light Absorption}")
                : GameLocalization.GetModifier("effect.DarknessAbsorptionDebuff.linkedName", "{darknessAbsorption|Darkness Absorption}");

            return GameLocalization.FormatModifier(
                "modifier.modifierContainerPerTargetAbsorptionStack.description",
                "For this attack, gain '[[0]]' per stack of [[1]] on the target",
                powerContext.Scale(modifierContainer).GetDescription(),
                absorptionName);
        }
    }
}
