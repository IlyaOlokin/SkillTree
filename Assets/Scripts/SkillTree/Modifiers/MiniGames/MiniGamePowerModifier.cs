using Battle;
using Battle.MiniGames;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Mini Games/Mini Game Power", fileName = "New MiniGamePowerModifier")]
    public sealed class MiniGamePowerModifier : Modifier
    {
        [SerializeField] private bool affectAllEvents = true;
        [SerializeField] private BattleMiniGameEventDefinition eventDefinition;
        [SerializeField] private float increasedPower = 0.2f;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            BattleMiniGameController controller = BattleMiniGameController.For(unit);
            if (controller == null || (!affectAllEvents && eventDefinition == null))
            {
                return null;
            }

            float scaledPower = powerContext.Scale(increasedPower);
            BattleMiniGameEventDefinition target = affectAllEvents ? null : eventDefinition;

            return new DelegateModifierRuntimeBinding(
                () => controller.Rules.AddPowerBonus(target, scaledPower),
                () => controller.Rules.AddPowerBonus(target, -scaledPower));
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            return GameLocalization.FormatModifier(
                affectAllEvents ? "modifier.miniGamePower.description" : "modifier.miniGamePower.single.description",
                affectAllEvents ? "[[0]]% increased battle mini-game reward power"
                    : "[[0]]% increased reward power for the selected battle mini-game",
                powerContext.HighlightValue(powerContext.Scale(increasedPower) * 100f));
        }
    }
}
