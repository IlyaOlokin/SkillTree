using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Reactive/Combat Start Grants Armor Plates", fileName = "New CombatStartGrantsArmorPlates")]
    public sealed class CombatStartGrantsArmorPlates : Modifier
    {
        public const string Description = "At the start of combat, gain [[0]] {armorPlates|Armor Plates}.";

        [SerializeField, Min(0)] private int stacks = 3;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
            => CreateRuntimeBinding(unit, ModifierPowerContext.None);

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            EffectController controller = unit?.effectController;
            int count = GetStackCount(powerContext);
            if (controller == null || count <= 0) return null;

            void GrantPlates()
            {
                // Direct self-buff, without generic received-effect repeats or attribution.
                controller.AddEffect(new ArmorPlates(count));
            }

            // Rebinding during stat recalculation must not refill the reserve.
            return new DelegateModifierRuntimeBinding(
                () => unit.OnCombatStateReset += GrantPlates,
                () => unit.OnCombatStateReset -= GrantPlates);
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
            => GameLocalization.FormatModifier(
                "modifier.combatStartGrantsArmorPlates.description", Description,
                powerContext.HighlightValue(GetStackCount(powerContext)));

        private int GetStackCount(ModifierPowerContext powerContext)
            => Mathf.Max(0, Mathf.FloorToInt(powerContext.Scale(Mathf.Max(0, stacks))));
    }
}
