using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Add Attribute Modifier Container", fileName = "New AddAttributeModifierContainer")]
    public class AddAttributeModifierContainer : Modifier
    {
        [SerializeField] private AttributeType attributeType = AttributeType.Strength;
        [SerializeField, Min(1)] private int attributesPerStack = 1;
        [SerializeField] private ModifierContainer modifierContainer;

        public override void ApplyEffect(Unit unit)
        {
            if (unit.attributes == null)
            {
                return;
            }

            unit.attributes.AddRuntimeModifier(attributeType, modifierContainer, attributesPerStack);
        }

        public override void ApplyEffect(Unit unit, ModifierPowerContext powerContext)
        {
            if (unit.attributes == null)
            {
                return;
            }

            unit.attributes.AddRuntimeModifier(attributeType, powerContext.Scale(modifierContainer), attributesPerStack);
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            string localizedAttribute = GameLocalization.LocalizeEnum(attributeType);

            if (modifierContainer == null)
            {
                return GameLocalization.GetModifier(
                    "modifier.addAttributeModifierContainer.noModifier",
                    "Requires a stat modifier.");
            }

            if (attributesPerStack <= 1)
            {
                return GameLocalization.FormatModifier(
                    "modifier.addAttributeModifierContainer.single",
                    "[[0]] per [[1]].",
                    powerContext.Scale(modifierContainer).GetDescription(),
                    localizedAttribute);
            }

            return GameLocalization.FormatModifier(
                "modifier.addAttributeModifierContainer.multi",
                "[[0]] per [[1]] [[2]].",
                powerContext.Scale(modifierContainer).GetDescription(),
                attributesPerStack,
                localizedAttribute);
        }
    }
}
