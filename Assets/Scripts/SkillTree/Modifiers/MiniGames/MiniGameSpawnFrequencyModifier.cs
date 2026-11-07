using Battle;
using Battle.MiniGames;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Mini Games/Spawn Frequency", fileName = "New MiniGameSpawnFrequencyModifier")]
    public sealed class MiniGameSpawnFrequencyModifier : Modifier
    {
        [SerializeField] private bool affectAllEvents = true;
        [SerializeField] private BattleMiniGameEventDefinition eventDefinition;
        [SerializeField, Min(0f)] private float increasedFrequency = 0.2f;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            BattleMiniGameController controller = BattleMiniGameController.For(unit);
            if (controller == null || (!affectAllEvents && eventDefinition == null))
            {
                return null;
            }

            BattleMiniGameEventDefinition target = affectAllEvents ? null : eventDefinition;
            float bonus = Mathf.Max(0f, powerContext.Scale(increasedFrequency));
            return new DelegateModifierRuntimeBinding(
                () => controller.Rules.AddSpawnFrequencyBonus(target, bonus),
                () => controller.Rules.AddSpawnFrequencyBonus(target, -bonus));
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            return GameLocalization.FormatModifier(
                affectAllEvents ? "modifier.miniGameSpawnFrequency.description"
                    : "modifier.miniGameSpawnFrequency.single.description",
                affectAllEvents ? "Battle mini-games appear [[0]]% more frequently"
                    : "The selected battle mini-game appears [[0]]% more frequently",
                powerContext.HighlightValue(Mathf.Max(0f, powerContext.Scale(increasedFrequency)) * 100f));
        }
    }
}
