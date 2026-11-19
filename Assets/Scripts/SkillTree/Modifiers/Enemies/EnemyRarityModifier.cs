using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Enemies/Increased Rarity", fileName = "New EnemyRarityModifier")]
    public sealed class EnemyRarityModifier : Modifier
    {
        [SerializeField, Min(0f)] private float increasedRarity = 0.1f;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            return EnemySpawner.For(unit)?.AffixRules.BindIncreasedRarity(powerContext.Scale(increasedRarity));
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            return GameLocalization.FormatModifier("modifier.enemyRarity.description",
                "[[0]]% increased enemy rarity",
                powerContext.HighlightValue(powerContext.Scale(increasedRarity) * 100f));
        }
    }
}
