using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Modifier Container If No Ailments", fileName = "New ModifierContainerIfNoAilments")]
    public class ModifierContainerIfNoAilments : Modifier
    {
        [SerializeField] private ModifierContainer modifierContainer;

        public override bool IsApplicable(Unit unit)
        {
            EffectController effectController = unit?.effectController;
            return effectController != null
                   && !effectController.HasEffect<Bleed>()
                   && !effectController.HasEffect<Ignite>()
                   && !effectController.HasEffect<Chill>()
                   && !effectController.HasEffect<Freeze>()
                   && !effectController.HasEffect<Overcharge>();
        }

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
        {
            EffectController effectController = unit?.effectController;
            if (effectController == null)
            {
                return null;
            }

            bool wasApplicable = IsApplicable(unit);

            void HandleEffectsChanged()
            {
                bool isApplicable = IsApplicable(unit);
                if (isApplicable == wasApplicable)
                {
                    return;
                }

                wasApplicable = isApplicable;
                unit.RequestModRecalculation();
            }

            return new DelegateModifierRuntimeBinding(
                () => effectController.OnEffectsChanged += HandleEffectsChanged,
                () => effectController.OnEffectsChanged -= HandleEffectsChanged);
        }

        public override void ApplyEffect(Unit unit)
        {
            if (modifierContainer != null)
            {
                unit.BaseUnitModifiers.ChangeModifierValue(modifierContainer);
            }
        }

        public override void ApplyEffect(Unit unit, ModifierPowerContext powerContext)
        {
            if (modifierContainer != null)
            {
                unit.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer));
            }
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (modifierContainer == null)
            {
                return GameLocalization.GetModifier(
                    "modifier.modifierContainerIfNoAilments.noModifier",
                    "While you have no {ailment|Ailments}, applies modifier");
            }

            return GameLocalization.FormatModifier(
                "modifier.modifierContainerIfNoAilments.description",
                "While you have no {ailment|Ailments}, [[0]]",
                powerContext.Scale(modifierContainer).GetDescription());
        }
    }
}
