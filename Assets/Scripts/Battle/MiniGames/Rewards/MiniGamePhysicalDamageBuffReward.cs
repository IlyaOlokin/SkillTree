using UnityEngine;

namespace Battle.MiniGames
{
    [CreateAssetMenu(menuName = "Battle/Mini Games/Rewards/Physical Damage Buff", fileName = "New MiniGamePhysicalDamageBuffReward")]
    public sealed class MiniGamePhysicalDamageBuffReward : BattleMiniGameReward
    {
        [SerializeField, Min(0f)] private float duration = 15f;
        [SerializeField, Min(0f)] private float morePhysicalDamage = .3f;

        public override void Apply(Unit player, BattleMiniGameRewardContext context)
        {
            if (player?.effectController == null) return;

            float scaledDamage = morePhysicalDamage * context.Power * context.RewardMultiplier;
            if (scaledDamage <= 0f) return;

            player.effectController.AddEffect(() => new MiniGamePhysicalDamageBuffEffect(duration, scaledDamage));
        }
    }
}
