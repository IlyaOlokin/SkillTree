using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Modifier Container Per Barrier Count", fileName = "New ModifierContainerPerBarrierCount")]
    public class ModifierPerBarrierCount : Modifier
    {
        [SerializeField] private ModifierContainer modifierContainer;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
        {
            Barrier barrier = unit?.barrier;
            if (modifierContainer == null || barrier == null)
                return null;

            int lastTemporaryCount = barrier.TemporaryBarrierCount;

            void HandleBarrierCountChanged()
            {
                int temporaryCount = barrier.TemporaryBarrierCount;
                if (temporaryCount == lastTemporaryCount)
                    return;

                lastTemporaryCount = temporaryCount;
                unit.RequestModRecalculation();
            }

            return new DelegateModifierRuntimeBinding(
                () => barrier.OnBarrierCountChanged += HandleBarrierCountChanged,
                () => barrier.OnBarrierCountChanged -= HandleBarrierCountChanged);
        }

        public override void ApplyEffect(Unit unit) => ApplyEffect(unit, ModifierPowerContext.None);

        public override void ApplyEffect(Unit unit, ModifierPowerContext powerContext)
        {
            if (modifierContainer == null)
            {
                return;
            }

            int regularMaximum = Mathf.Max(0, (int)StatCalculator.GetStat(unit.BaseUnitModifiers, StatType.BarrierCount));
            int barrierCount = regularMaximum + (unit.barrier?.TemporaryBarrierCount ?? 0);
            if (barrierCount <= 0)
            {
                return;
            }

            unit.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer) * barrierCount);
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (modifierContainer == null)
            {
                return GameLocalization.GetModifier(
                    "modifier.modifierPerBarrierCount.noModifier",
                    "Adds modifier per Barrier Count");
            }

            return GameLocalization.FormatModifier(
                "modifier.modifierPerBarrierCount.description",
                "Adds '[[0]]' per Barrier Count",
                powerContext.Scale(modifierContainer).GetDescription());
        }
    }
}
