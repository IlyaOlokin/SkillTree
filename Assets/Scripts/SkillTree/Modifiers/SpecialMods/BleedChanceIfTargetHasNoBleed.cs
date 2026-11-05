using Battle;
using LocalizationSupport;
using UnityEngine;
using UnityEngine.Serialization;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Bleed Chance If Target Has No Bleed", fileName = "New BleedChanceIfTargetHasNoBleed")]
    public class BleedChanceIfTargetHasNoBleed : Modifier
    {
        [FormerlySerializedAs("addedBleedChance")]
        [SerializeField, Range(0f, 1f)] private float increasedBleedChance = 0.5f;

        public override void ApplyEffect(DamageInfo damageInfo)
        {
            Unit targetUnit = damageInfo.Target?.UnitObject;
            if (targetUnit?.effectController == null)
            {
                return;
            }

            if (targetUnit.effectController.GetAllEffectsOfType<Bleed>().Count > 0)
            {
                return;
            }

            damageInfo.BaseUnitModifiers.ChangeModifierValue(
                new ModifierContainer(ModifierType.Increased, StatType.BleedChance, increasedBleedChance));
        }

        public override void ApplyEffect(DamageInfo damageInfo, ModifierPowerContext powerContext)
        {
            Unit targetUnit = damageInfo.Target?.UnitObject;
            if (targetUnit?.effectController == null)
            {
                return;
            }

            if (targetUnit.effectController.GetAllEffectsOfType<Bleed>().Count > 0)
            {
                return;
            }

            damageInfo.BaseUnitModifiers.ChangeModifierValue(
                new ModifierContainer(ModifierType.Increased, StatType.BleedChance, powerContext.Scale(increasedBleedChance)));
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            return GameLocalization.FormatModifier(
                "modifier.bleedChanceIfTargetHasNoBleed.description",
                "[[0]]% increased {bleed|Bleed} Chance against targets without {bleed|Bleed}",
                powerContext.HighlightValue(powerContext.Scale(increasedBleedChance) * 100f));
        }
    }
}
