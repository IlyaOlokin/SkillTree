using Battle;
using Battle.MiniGames;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Mini Games/Ignored Mini Games Grant Partial Reward", fileName = "New IgnoredMiniGamesGrantPartialRewardModifier")]
    public sealed class IgnoredMiniGamesGrantPartialRewardModifier : Modifier
    {
        [SerializeField] private bool affectAllEvents = true;
        [SerializeField] private BattleMiniGameEventDefinition eventDefinition;
        [SerializeField, Range(0f, 1f)] private float rewardPercent = 0.2f;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            BattleMiniGameController controller = BattleMiniGameController.For(unit);
            if (controller == null || (!affectAllEvents && eventDefinition == null))
            {
                return null;
            }

            float scaledPercent = Mathf.Max(0f, powerContext.Scale(rewardPercent));
            BattleMiniGameEventDefinition target = affectAllEvents ? null : eventDefinition;

            return new DelegateModifierRuntimeBinding(
                () => controller.Rules.AddIgnoreRewardPercent(target, scaledPercent),
                () => controller.Rules.AddIgnoreRewardPercent(target, -scaledPercent));
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            return GameLocalization.FormatModifier(
                affectAllEvents ? "modifier.ignoredMiniGamesGrantPartialReward.description"
                    : "modifier.ignoredMiniGamesGrantPartialReward.single.description",
                affectAllEvents ? "Ignored battle mini-games grant [[0]]% of their reward"
                    : "Ignoring the selected battle mini-game grants [[0]]% of its reward",
                powerContext.HighlightValue(Mathf.Clamp01(powerContext.Scale(rewardPercent)) * 100f));
        }
    }
}
