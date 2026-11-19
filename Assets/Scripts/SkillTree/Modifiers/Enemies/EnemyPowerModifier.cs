using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Enemies/Increased Power", fileName = "New EnemyPowerModifier")]
    public sealed class EnemyPowerModifier : TargetedEnemyGenerationModifier
    {
        [SerializeField, Min(0f)] private float increasedPower = 0.1f;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            return EnemySpawner.For(unit)?.AffixRules.BindIncreasedPower(TargetRarity, powerContext.Scale(increasedPower));
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            float percent = powerContext.Scale(increasedPower) * 100f;
            return GameLocalization.FormatModifier("modifier.enemyPower.description",
                "[[0]] have [[1]]% increased power.", GetEnemySubject(), powerContext.HighlightValue(percent));
        }
    }
}
