using Battle;
using LocalizationSupport;
using UnityEngine;
using UnityEngine.Serialization;

namespace SkillTree
{
    public abstract class TargetedEnemyGenerationModifier : Modifier
    {
        private enum RaritySelection
        {
            All = -1,
            Normal = (int)EnemyRarity.Normal,
            Magic = (int)EnemyRarity.Magic,
            Rare = (int)EnemyRarity.Rare,
            Elite = (int)EnemyRarity.Elite,
            Boss = (int)EnemyRarity.Boss
        }

        [SerializeField, FormerlySerializedAs("rarity")] private RaritySelection targetRarity = RaritySelection.All;

        protected EnemyRarity? TargetRarity => targetRarity == RaritySelection.All
            ? (EnemyRarity?)null
            : (EnemyRarity)targetRarity;

        protected string GetEnemySubject()
        {
            if (TargetRarity is EnemyRarity rarity)
                return GameLocalization.FormatModifier("modifier.enemyGeneration.rarityEnemies",
                    "[[0]] enemies", GameLocalization.LocalizeEnum(rarity));

            return GameLocalization.GetModifier("modifier.enemyGeneration.enemies", "Enemies");
        }

        public sealed override string GetDescription() => GetDescription(ModifierPowerContext.None);
        public abstract override string GetDescription(ModifierPowerContext powerContext);
    }
}
