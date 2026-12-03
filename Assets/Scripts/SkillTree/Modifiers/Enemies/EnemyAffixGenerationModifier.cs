using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Enemies/Affix Generation", fileName = "New EnemyAffixGenerationModifier")]
    public sealed class EnemyAffixGenerationModifier : TargetedEnemyGenerationModifier
    {
        [SerializeField] private int addedMinAffixes;
        [SerializeField] private int addedMaxAffixes;
        [SerializeField] private float addedExtraAffixChance;
        [SerializeField] private float increasedExtraAffixChance;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            int minAffixes = Mathf.RoundToInt(powerContext.Scale(addedMinAffixes));
            int maxAffixes = Mathf.RoundToInt(powerContext.Scale(addedMaxAffixes));
            float extraChance = powerContext.Scale(addedExtraAffixChance);
            float increasedChance = powerContext.Scale(increasedExtraAffixChance);

            return EnemySpawner.For(unit)?.AffixRules.BindAffixGeneration(
                TargetRarity, minAffixes, maxAffixes, extraChance, increasedChance);
        }

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            string enemySubject = GetEnemySubject();
            int maxAffixes = Mathf.RoundToInt(powerContext.Scale(addedMaxAffixes));
            if (maxAffixes != 0 && addedMinAffixes == 0 && Mathf.Approximately(addedExtraAffixChance, 0f) && Mathf.Approximately(increasedExtraAffixChance, 0f))
            {
                return GameLocalization.FormatModifier(
                    "modifier.enemyAffixGeneration.maxAffixes.description",
                    "[[1]] have [[0]] maximum affixes",
                    powerContext.HighlightValue(maxAffixes.ToString("+0;-0;0")),
                    enemySubject);
            }

            return GameLocalization.FormatModifier(
                "modifier.enemyAffixGeneration.description",
                "[[0]] have modified affix generation",
                enemySubject);
        }
    }
}
