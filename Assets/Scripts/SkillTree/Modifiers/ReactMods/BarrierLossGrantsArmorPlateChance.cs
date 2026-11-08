using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Reactive/Barrier Loss Grants Armor Plate Chance", fileName = "New BarrierLossGrantsArmorPlateChance")]
    public sealed class BarrierLossGrantsArmorPlateChance : Modifier
    {
        public const string Description = "Each lost {barrier|Barrier} has a [[0]]% chance to grant 1 {armorPlates|Armor Plate}.";

        [SerializeField, Range(0f, 1f)] private float chance = 0.1f;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
            => CreateRuntimeBinding(unit, ModifierPowerContext.None);

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            if (unit == null || unit.barrier == null || unit.effectController == null)
                return null;

            Barrier barrier = unit.barrier;
            EffectController controller = unit.effectController;
            float scaledChance = GetChance(powerContext);
            if (scaledChance <= 0f) return null;

            void HandleBarriersLost(int amount)
            {
                if (!unit.isActiveAndEnabled) return;

                for (int i = 0; i < amount; i++)
                {
                    if (scaledChance < 1f && Random.Range(0f, 1f) >= scaledChance)
                        continue;

                    // Each lost charge rolls independently and grants exactly one plate.
                    // Direct self-buffs reuse the existing Armor Plates stacking rules.
                    controller.AddEffect(new ArmorPlates(1));
                }
            }

            return new DelegateModifierRuntimeBinding(
                () => barrier.OnBarriersLost += HandleBarriersLost,
                () => barrier.OnBarriersLost -= HandleBarriersLost);
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
            => GameLocalization.FormatModifier(
                "modifier.barrierLossGrantsArmorPlateChance.description", Description,
                powerContext.HighlightValue(GetChance(powerContext) * 100f));

        private float GetChance(ModifierPowerContext powerContext)
            => Mathf.Clamp01(powerContext.Scale(chance));
    }
}
