using UnityEngine;

namespace Battle.MiniGames
{
    [CreateAssetMenu(menuName = "Battle/Mini Games/Rewards/Crit Chance Buff", fileName = "New MiniGameCritChanceBuffReward")]
    public sealed class MiniGameCritChanceBuffReward : BattleMiniGameReward
    {
        [SerializeField, Min(0f)] private float duration = 5f;
        [SerializeField, Min(0f)] private float moreCritChance = .3f;

        public override void Apply(Unit player, BattleMiniGameRewardContext context)
        {
            if (player?.effectController == null) return;

            float scaledChance = moreCritChance * context.Power * context.RewardMultiplier;
            if (scaledChance <= 0f) return;

            player.effectController.AddEffect(() => new MiniGameCritChanceBuffEffect(duration, scaledChance));
        }
    }
}
