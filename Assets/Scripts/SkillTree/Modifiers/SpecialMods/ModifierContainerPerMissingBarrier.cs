using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Modifier Container Per Missing Barrier", fileName = "New ModifierContainerPerMissingBarrier")]
    public class ModifierContainerPerMissingBarrier : Modifier
    {
        [SerializeField] private ModifierContainer modifierContainer;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
        {
            if (modifierContainer == null || unit?.barrier == null)
            {
                return null;
            }

            int lastMissingBarrierCount = GetMissingBarrierCount(unit);

            void HandleBarrierCountChanged()
            {
                int missingBarrierCount = GetMissingBarrierCount(unit);
                if (missingBarrierCount == lastMissingBarrierCount)
                {
                    return;
                }

                lastMissingBarrierCount = missingBarrierCount;
                unit.RequestModRecalculation();
            }

            // The count event also follows maximum changes and charge clamping.
            return new DelegateModifierRuntimeBinding(
                () => unit.barrier.OnBarrierCountChanged += HandleBarrierCountChanged,
                () => unit.barrier.OnBarrierCountChanged -= HandleBarrierCountChanged);
        }

        public override void ApplyEffect(Unit unit)
        {
            ApplyEffect(unit, ModifierPowerContext.None);
        }

        public override void ApplyEffect(Unit unit, ModifierPowerContext powerContext)
        {
            int missingBarrierCount = GetMissingBarrierCount(unit);
            if (modifierContainer == null || missingBarrierCount <= 0)
            {
                return;
            }

            unit.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer) * missingBarrierCount);
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (modifierContainer == null)
            {
                return GameLocalization.GetModifier(
                    "modifier.modifierContainerPerMissingBarrier.noModifier",
                    "Applies a modifier per missing {barrier|Barrier}");
            }

            return GameLocalization.FormatModifier(
                "modifier.modifierContainerPerMissingBarrier.description",
                "Gain '[[0]]' per missing {barrier|Barrier}",
                powerContext.Scale(modifierContainer).GetDescription());
        }

        private static int GetMissingBarrierCount(Unit unit)
        {
            var barrier = unit?.barrier;
            return barrier != null
                ? Mathf.Max(0, barrier.MaxBarrierCount - barrier.RegularBarrierCount)
                : 0;
        }
    }
}
