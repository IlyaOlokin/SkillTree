using Battle;
using LocalizationSupport;
using UnityEngine;


namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/HasBarrierModifier", fileName = "New HasBarrierModifier")]
    public class HasBarrierModifier : Modifier
    {
            [SerializeField] public ModifierContainer modifierContainer;

            public override bool IsApplicable(Unit unit) =>
                unit?.barrier != null && unit.barrier.BarrierCount > 0;

            public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
            {
                if (unit?.barrier == null)
                {
                    return null;
                }

                bool wasApplicable = IsApplicable(unit);

                void OnBarrierCountChanged()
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
                    () => unit.barrier.OnBarrierCountChanged += OnBarrierCountChanged,
                    () => unit.barrier.OnBarrierCountChanged -= OnBarrierCountChanged);
            }
            
            public override void ApplyEffect(Unit unit)
            {
                unit.BaseUnitModifiers.ChangeModifierValue(modifierContainer);
            }

            public override void ApplyEffect(Unit unit, ModifierPowerContext powerContext)
            {
                unit.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer));
            }

            public override string GetDescription(ModifierPowerContext powerContext)
            {
                if (modifierContainer == null)
                {
                    return GameLocalization.GetModifier(
                        "modifier.hasBarrier.noModifier",
                        "While you have at least one charged {barrier|Barrier}, applies modifier");
                }

                return GameLocalization.FormatModifier(
                    "modifier.hasBarrier.withModifier",
                    "While you have at least one charged {barrier|Barrier}, [[0]]",
                    powerContext.Scale(modifierContainer).GetDescription());
            }

        
    }
}
