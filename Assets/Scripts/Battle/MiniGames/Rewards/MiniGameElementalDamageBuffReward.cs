using UnityEngine;

namespace Battle.MiniGames
{
    [CreateAssetMenu(menuName = "Battle/Mini Games/Rewards/Elemental Damage Buff", fileName = "New MiniGameElementalDamageBuffReward")]
    public sealed class MiniGameElementalDamageBuffReward : BattleMiniGameReward
    {
        [SerializeField, Min(0f)] private float duration = 5f;
        [SerializeField, Min(0f)] private float moreElementalDamage = 0.3f;

        public override void Apply(Unit player, BattleMiniGameRewardContext context)
        {
            if (player?.effectController == null) return;

            float scaledDamage = moreElementalDamage * context.Power * context.RewardMultiplier;
            if (scaledDamage <= 0f) return;

            player.effectController.AddEffect(() => new MiniGameElementalDamageBuffEffect(duration, scaledDamage));
        }
    }
}
