using System;
using System.Collections.Generic;

namespace Battle
{
    public static class EnemyRarityHelper
    {
        internal const int RarityCount = (int)EnemyRarity.Boss + 1;
        private static readonly double[] DefaultWeights = { 80, 12, 5, 2, 1 };

        public static float GetMultiplier(EnemyRarity rarity)
        {
            return rarity switch
            {
                EnemyRarity.Normal => 1f,
                EnemyRarity.Magic => 1.2f,
                EnemyRarity.Rare => 1.4f,
                EnemyRarity.Elite => 1.65f,
                EnemyRarity.Boss => 2f,
                _ => 1f
            };
        }

        public static EnemyRarity Roll(
            WaveContext context,
            EnemyRarityBalanceConfig config,
            IReadOnlyDictionary<EnemyRarity, int> countsInWave = null,
            float increasedRarity = 0f)
        {
            if (config != null && config.Rules != null && config.Rules.Count > 0)
            {
                if (config.TryRoll(context, countsInWave, out var configuredRarity, increasedRarity))
                    return configuredRarity;

                return EnemyRarity.Normal;
            }

            TryRollWeights(DefaultWeights, increasedRarity, out var rarity);
            return rarity;
        }

        internal static bool TryRollWeights(ReadOnlySpan<double> weights, float increasedRarity, out EnemyRarity rarity)
        {
            rarity = EnemyRarity.Normal;
            double normalWeight = weights[(int)EnemyRarity.Normal];
            double higherWeight = 0d;
            for (int i = (int)EnemyRarity.Magic; i < weights.Length; i++)
                higherWeight += weights[i];

            double totalWeight = normalWeight + higherWeight;
            if (totalWeight <= 0d)
                return false;

            // Each higher rarity gains the same relative share, funded by Normal.
            double transferredWeight = Math.Min(normalWeight, higherWeight * Math.Max(0f, increasedRarity));
            double higherMultiplier = higherWeight > 0d ? 1d + transferredWeight / higherWeight : 1d;
            double roll = UnityEngine.Random.value * totalWeight;
            for (int i = 0; i < weights.Length; i++)
            {
                double weight = i == (int)EnemyRarity.Normal
                    ? normalWeight - transferredWeight
                    : weights[i] * higherMultiplier;
                if (weight <= 0d)
                    continue;

                rarity = (EnemyRarity)i;
                roll -= weight;
                if (roll < 0d)
                    break;
            }
            // Random.value can equal 1. In that case use the last eligible rarity.
            return true;
        }
    }
}
