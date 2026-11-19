using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Player Reward Gain", fileName = "New PlayerRewardGainModifier")]
    public sealed class PlayerRewardGainModifier : Modifier
    {
        private enum RewardType { Experience, EnemyGold }

        [SerializeField] private RewardType rewardType;
        [SerializeField, Min(0f)] private float increasedGain = 0.1f;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            if (unit is not PlayerUnit player)
                return null;

            float bonus = powerContext.Scale(increasedGain);
            if (rewardType == RewardType.EnemyGold)
                return new DelegateModifierRuntimeBinding(
                    () => player.IncreasedEnemyGoldGain += bonus,
                    () => player.IncreasedEnemyGoldGain -= bonus);

            return new DelegateModifierRuntimeBinding(
                () => player.IncreasedExperienceGain += bonus,
                () => player.IncreasedExperienceGain -= bonus);
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            object percent = powerContext.HighlightValue(powerContext.Scale(increasedGain) * 100f);
            return rewardType == RewardType.EnemyGold
                ? GameLocalization.FormatModifier("modifier.enemyGoldGain.description",
                    "[[0]]% increased gold from enemies", percent)
                : GameLocalization.FormatModifier("modifier.playerExperienceGain.description",
                    "[[0]]% increased experience gained", percent);
        }
    }
}
