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
        [SerializeField] private bool invertCondition;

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
            if (damageInfo == null || targetUnit?.effectController == null || modifierContainer == null
                || targetEffect == EffectVisualType.None)
            {
                return;
            }

            bool hasEffect = targetUnit.effectController.HasEffectOfVisualType(targetEffect);
            if (hasEffect == invertCondition)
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
                    "Requires a stat modifier.");
            }

            string plainEffectName = GameLocalization.GetContent(
                $"effect.{targetEffect}.name",
                GameLocalization.HumanizeIdentifier(targetEffect.ToString()));
            string effectName = GameLocalization.GetModifier(
                $"effect.{targetEffect}.linkedName",
                plainEffectName);

            return GameLocalization.FormatModifier(
                invertCondition
                    ? "modifier.modifierContainerIfTargetHasNoEffect.description"
                    : "modifier.modifierContainerIfTargetHasEffect.description",
                invertCondition ? "[[0]] against targets without [[1]]" : "[[0]] against targets with [[1]]",
                powerContext.Scale(modifierContainer).GetDescription(),
                effectName);
        }
    }
}
