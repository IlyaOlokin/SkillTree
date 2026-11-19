using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Enemies/Grant Base Modifier", fileName = "New EnemyBaseModifierGrant")]
    public sealed class EnemyBaseModifierGrant : TargetedEnemyGenerationModifier
    {
        [SerializeField] private BaseModifier baseModifier;

        private bool IsConfigured => baseModifier != null && baseModifier.modifierContainer != null
            && baseModifier.modifierContainer.statType != StatType.Empty;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            if (!IsConfigured)
                return null;

            return EnemySpawner.For(unit)?.AffixRules.BindBaseModifier(TargetRarity,
                new CollectedModifier(baseModifier, powerContext));
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (!IsConfigured)
                return GameLocalization.GetModifier("modifier.modifierContainerAgainstEnemyRarity.unconfigured",
                    "Requires a stat modifier");

            return GameLocalization.FormatModifier("modifier.enemyBaseModifierGrant.description",
                "[[0]] — [[1]]", GetEnemySubject(), baseModifier.GetDescription(powerContext));
        }
    }
}
