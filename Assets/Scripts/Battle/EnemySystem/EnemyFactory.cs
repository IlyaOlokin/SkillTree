using System.Collections.Generic;
using SkillTree;
using UnityEngine;

namespace Battle
{
    public class EnemyFactory
    {
        private readonly EnemyStatPackageBuilder _builder = new();
        private readonly EnemyConfigDatabase _database;

        public EnemyFactory(EnemyConfigDatabase database)
        {
            _database = database;
        }

        public EnemySpawnData CreateEnemyStats(
            WaveContext context,
            EnemyRarity rarity,
            int enemyIndex,
            float enemyWeight,
            float totalPower,
            EnemyAffixGenerationRules affixRules = null)
        {
            if (_database == null)
                return null;

            if (!_database.TryGenerateEnemyDefinition(context, rarity, enemyIndex, enemyWeight, out var definition))
                return null;

            float power = totalPower * definition.WaveWeight;
            if (affixRules != null)
                power *= affixRules.GetPowerMultiplier(rarity);

            var spawnData = _builder.Build(
                power,
                totalPower,
                definition,
                rarity,
                _database != null ? _database.StatBudgetConfig : null,
                _database != null ? _database.AffixRollSettings : null,
                GetAffixRollModifier(context, rarity, affixRules),
                GetExperienceRewardMultiplier(affixRules),
                fallbackAffixPool: GetFallbackAffixPool(rarity));

            ApplyGlobalModifiers(spawnData);
            affixRules?.ApplyBaseModifiers(rarity, spawnData.Modifiers);
            return spawnData;
        }

        internal EnemySpawnData CreateChallengeEnemy(EnemyBossDefinition template, EnemyRarity rarity, float totalPower)
        {
            if (template == null || !template.TryCreateDefinition(out var definition))
                return null;

            var spawnData = _builder.Build(totalPower * definition.WaveWeight, totalPower, definition, rarity,
                _database.StatBudgetConfig, affixRollModifier: new EnemyAffixRollModifier(maxAffixCap: 0),
                experienceRewardMultiplier: 0f, applyRandomVariance: false);
            ApplyGlobalModifiers(spawnData);
            return spawnData;
        }

        private void ApplyGlobalModifiers(EnemySpawnData spawnData)
        {
            var globalModifiers = _database.GlobalModifiers;
            if (globalModifiers != null && globalModifiers.Count > 0)
            {
                spawnData.Modifiers.AddRange(globalModifiers);
            }

        }

        private static EnemyAffixRollModifier GetAffixRollModifier(
            WaveContext context,
            EnemyRarity rarity,
            EnemyAffixGenerationRules affixRules)
        {
            int? maxAffixCap = rarity == EnemyRarity.Boss && context.BossAffixLimit > 0
                ? context.BossAffixLimit
                : null;

            if (affixRules == null)
                return maxAffixCap.HasValue
                    ? new EnemyAffixRollModifier(maxAffixCap: maxAffixCap)
                    : default;

            return affixRules.GetModifier(rarity, maxAffixCap);
        }

        private static float GetExperienceRewardMultiplier(EnemyAffixGenerationRules affixRules)
        {
            return affixRules != null ? affixRules.ExperienceRewardMultiplier : 1f;
        }

        private IReadOnlyList<EnemyAffix> GetFallbackAffixPool(EnemyRarity rarity)
        {
            return rarity == EnemyRarity.Boss
                ? _database.GetLocationAffixPool()
                : null;
        }
    }
}
