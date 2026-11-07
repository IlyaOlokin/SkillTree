using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Modifier Container If Target Has Effect", fileName = "New ModifierContainerIfTargetHasEffect")]
    public class TargetHasEffectModifier : Modifier
    {
        [SerializeField] private ModifierContainer modifierContainer;
        [SerializeField] private EffectVisualType targetEffect = EffectVisualType.Bleed;

        public override bool RunsBeforeEvasion => modifierContainer?.statType == StatType.Accuracy;

        public override void ApplyEffect(DamageInfo damageInfo)
        {
            ApplyEffect(damageInfo, ModifierPowerContext.None);
        }

        public override void ApplyEffect(DamageInfo damageInfo, ModifierPowerContext powerContext)
        {
            ApplyEffect(damageInfo, damageInfo?.Target?.UnitObject, powerContext);
        }

        public override void ApplyEffect(AttackContext context)
        {
            ApplyEffect(context, ModifierPowerContext.None);
        }

        public override void ApplyEffect(AttackContext context, ModifierPowerContext powerContext)
        {
            ApplyEffect(context?.DamageInfo, context?.Defender?.UnitObject, powerContext);
        }

        private void ApplyEffect(DamageInfo damageInfo, Unit targetUnit, ModifierPowerContext powerContext)
        {
            if (damageInfo == null || targetUnit?.effectController == null || modifierContainer == null)
            {
                return;
            }

            if (!targetUnit.effectController.HasEffectOfVisualType(targetEffect))
            {
                return;
            }

            damageInfo.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer));
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (modifierContainer == null)
            {
                return GameLocalization.GetModifier(
                    "modifier.modifierContainerIfTargetHasEffect.noModifier",
                    "Applies modifier if target has effect");
            }

            string plainEffectName = GameLocalization.GetContent(
                $"effect.{targetEffect}.name",
                GameLocalization.HumanizeIdentifier(targetEffect.ToString()));
            string effectName = GameLocalization.GetModifier(
                $"effect.{targetEffect}.linkedName",
                plainEffectName);

            return GameLocalization.FormatModifier(
                "modifier.modifierContainerIfTargetHasEffect.description",
                "[[0]] if target has [[1]]",
                powerContext.Scale(modifierContainer).GetDescription(),
                effectName);
        }
    }
}
