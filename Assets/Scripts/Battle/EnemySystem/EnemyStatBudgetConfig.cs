using System.Collections.Generic;
using SkillTree;
using UnityEngine;

namespace Battle
{
    public enum EnemyBudgetScaling
    {
        Linear,
        Power,
        SoftCap,
        Step,
        AllocationLinearCap
    }

    [System.Serializable]
    public class EnemyStatBudgetRule
    {
        public StatType statType;
        public ModifierType modifierType = ModifierType.Added;
        public EnemyBudgetScaling scaling = EnemyBudgetScaling.Linear;
        [Min(0f)] public float multiplier = 1f;
        [Min(0f)] public float exponent = 1f;
        [Min(0f)] public float maxValue = 1f;
        [Min(0.0001f)] public float stepSize = 1f;

        public float Evaluate(float budget, float allocationRatio = 0f)
        {
            budget = Mathf.Max(0f, budget);
            allocationRatio = Mathf.Clamp01(allocationRatio);

            return scaling switch
            {
                EnemyBudgetScaling.Linear => budget * multiplier,
                EnemyBudgetScaling.Power => Mathf.Pow(budget, Mathf.Max(0.01f, exponent)) * multiplier,
                EnemyBudgetScaling.SoftCap => maxValue * (1f - Mathf.Exp(-budget * multiplier)),
                EnemyBudgetScaling.Step => Mathf.Floor(budget / Mathf.Max(0.0001f, stepSize)) * multiplier,
                EnemyBudgetScaling.AllocationLinearCap => Mathf.Min(maxValue, allocationRatio * multiplier),
                _ => budget
            };
        }

        public EnemyStatBudgetRule Clone()
        {
            return new EnemyStatBudgetRule
            {
                statType = statType,
                modifierType = modifierType,
                scaling = scaling,
                multiplier = multiplier,
                exponent = exponent,
                maxValue = maxValue,
                stepSize = stepSize
            };
        }
    }

    [CreateAssetMenu(menuName = "Enemies/Stat Budget Config")]
    public class EnemyStatBudgetConfig : ScriptableObject
    {
        public const float DefaultSurvivabilityStartPower = 12f;
        public const float DefaultSurvivabilityGrowth = 0.1f;
        public const float DefaultDamageStartPower = 15f;
        public const float DefaultDamageGrowthReduction = 0.1f;

        [Tooltip("Enemy power up to which health and barrier capacity retain their existing scaling.")]
        [SerializeField, Min(0.0001f)] private float survivabilityStartPower = DefaultSurvivabilityStartPower;
        [Tooltip("Additional health and barrier capacity growth above the starting power. Zero disables it.")]
        [SerializeField, Min(0f)] private float survivabilityGrowth = DefaultSurvivabilityGrowth;
        [Tooltip("Enemy power up to which damage retains its existing scaling.")]
        [SerializeField, Min(0.0001f)] private float damageStartPower = DefaultDamageStartPower;
        [Tooltip("Slows damage growth above the starting power. Zero keeps the original growth; one makes linear budget damage stop growing.")]
        [SerializeField, Range(0f, 1f)] private float damageGrowthReduction = DefaultDamageGrowthReduction;
        [SerializeField] private List<EnemyStatBudgetRule> rules = new();

        public IReadOnlyList<EnemyStatBudgetRule> Rules => rules;

        public float GetSurvivabilityMultiplier(float power)
        {
            return CalculateSurvivabilityMultiplier(power, survivabilityStartPower, survivabilityGrowth);
        }

        public static float CalculateSurvivabilityMultiplier(
            float power,
            float startPower = DefaultSurvivabilityStartPower,
            float growth = DefaultSurvivabilityGrowth)
        {
            return Mathf.Pow(
                Mathf.Max(1f, power / Mathf.Max(0.0001f, startPower)),
                Mathf.Max(0f, growth));
        }

        public float GetDamageMultiplier(float power)
        {
            return CalculateDamageMultiplier(power, damageStartPower, damageGrowthReduction);
        }

        public static float CalculateDamageMultiplier(
            float power,
            float startPower = DefaultDamageStartPower,
            float growthReduction = DefaultDamageGrowthReduction)
        {
            return Mathf.Pow(
                Mathf.Max(1f, power / Mathf.Max(0.0001f, startPower)),
                -Mathf.Clamp01(growthReduction));
        }

        public EnemyStatBudgetRule GetRule(StatType statType)
        {
            if (rules != null)
            {
                for (int i = 0; i < rules.Count; i++)
                {
                    var rule = rules[i];
                    if (rule != null && rule.statType == statType)
                        return rule;
                }
            }

            return EnemyStatBudgetRuleDefaults.Get(statType);
        }

        [ContextMenu("Populate Missing Default Rules")]
        private void PopulateMissingDefaultRules()
        {
            if (rules == null)
                rules = new List<EnemyStatBudgetRule>();

            foreach (var defaultRule in EnemyStatBudgetRuleDefaults.All)
            {
                bool exists = false;
                for (int i = 0; i < rules.Count; i++)
                {
                    if (rules[i] != null && rules[i].statType == defaultRule.statType)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                    rules.Add(defaultRule.Clone());
            }
        }
    }

    public static class EnemyStatBudgetRuleDefaults
    {
        private static readonly EnemyStatBudgetRule[] DefaultRules =
        {
            CreateLinear(StatType.MaximumHealth, 5f),
            CreateLinear(StatType.PhysicalDamage, 1f),
            CreateLinear(StatType.FireDamage, 1f),
            CreateLinear(StatType.ColdDamage, 1f),
            CreateLinear(StatType.LightningDamage, 1f),
            CreateLinear(StatType.LightDamage, 1f),
            CreateLinear(StatType.DarknessDamage, 1f),
            CreateAllocationLinearCap(StatType.CritChance, 1f, 0.5f),
            CreateLinear(StatType.CritDamageBonus, 0.03f),
            CreateLinear(StatType.Armor, 2f),
            CreateLinear(StatType.Evasion, 2f),
            CreateLinear(StatType.BarrierCapacity, 6f),
            CreateAllocationLinearCap(StatType.BarrierCount, 10f, 10f),
            CreateAllocationLinearCap(StatType.HealthRegenerationPerSecond, 1f, 0.05f),
            CreateAllocationLinearCap(StatType.BlockChance, 1.5f, 0.5f),
            CreateLinear(StatType.BlockPower, 2f),
            CreateAllocationLinearCap(StatType.ElementalResistance, 1f, 0.35f),
            CreateAllocationLinearCap(StatType.FireResistance, 2f, 0.5f),
            CreateAllocationLinearCap(StatType.ColdResistance, 2f, 0.5f),
            CreateAllocationLinearCap(StatType.LightningResistance, 2f, 0.5f),
            CreateAllocationLinearCap(StatType.MysticCleansePerSecond, 0.25f, 0.01f),
            CreateLinear(StatType.IgnitePower, 0.04f, ModifierType.Increased),
            CreateSoftCap(StatType.ChillPower, 0.035f, 1f, ModifierType.Increased),
            CreateLinear(StatType.OverchargePower, 0.035f, ModifierType.Increased),
            CreateLinear(StatType.BleedPower, 0.04f, ModifierType.Increased),
            CreateAllocationLinearCap(StatType.IgniteMitigation, 1f, 1f),
            CreateAllocationLinearCap(StatType.ChillDurationReduction, 1f, 1f),
            CreateAllocationLinearCap(StatType.OverchargeAvoidanceChance, 1f, 1f),
            CreateAllocationLinearCap(StatType.BleedMitigation, 1f, 1f),
            CreateLinear(StatType.IgniteChance, 0.025f, ModifierType.Increased),
            CreateLinear(StatType.ChillChance, 0.025f, ModifierType.Increased),
            CreateLinear(StatType.OverchargeChance, 0.025f, ModifierType.Increased),
            CreateLinear(StatType.BleedChance, 0.025f, ModifierType.Increased),
            CreateAllocationLinearCap(StatType.SunderChance, 5f, 0.20f),
            CreateAllocationLinearCap(StatType.DistractChance, 5f, 0.20f),
            CreateAllocationLinearCap(StatType.ExposeChance, 5f, 0.20f),
        };

        public static IEnumerable<EnemyStatBudgetRule> All => DefaultRules;

        public static EnemyStatBudgetRule Get(StatType statType)
        {
            for (int i = 0; i < DefaultRules.Length; i++)
            {
                if (DefaultRules[i].statType == statType)
                    return DefaultRules[i].Clone();
            }

            ModifierType modifierType = statType == StatType.AilmentChance || statType == StatType.AilmentPower
                ? ModifierType.Increased
                : ModifierType.Added;
            return CreateLinear(statType, 1f, modifierType);
        }

        private static EnemyStatBudgetRule CreateLinear(
            StatType statType,
            float multiplier,
            ModifierType modifierType = ModifierType.Added)
        {
            return new EnemyStatBudgetRule
            {
                statType = statType,
                modifierType = modifierType,
                scaling = EnemyBudgetScaling.Linear,
                multiplier = multiplier,
                exponent = 1f,
                maxValue = 0f,
                stepSize = 1f
            };
        }

        private static EnemyStatBudgetRule CreateSoftCap(StatType statType, float rate, float maxValue, ModifierType modifierType)
        {
            return new EnemyStatBudgetRule
            {
                statType = statType,
                modifierType = modifierType,
                scaling = EnemyBudgetScaling.SoftCap,
                multiplier = rate,
                exponent = 1f,
                maxValue = maxValue,
                stepSize = 1f
            };
        }

        private static EnemyStatBudgetRule CreateStep(StatType statType, float budgetPerStep, float valuePerStep = 1f)
        {
            return new EnemyStatBudgetRule
            {
                statType = statType,
                modifierType = ModifierType.Added,
                scaling = EnemyBudgetScaling.Step,
                multiplier = valuePerStep,
                exponent = 1f,
                maxValue = 0f,
                stepSize = budgetPerStep
            };
        }

        private static EnemyStatBudgetRule CreateAllocationLinearCap(StatType statType, float multiplier, float maxValue)
        {
            return new EnemyStatBudgetRule
            {
                statType = statType,
                modifierType = ModifierType.Added,
                scaling = EnemyBudgetScaling.AllocationLinearCap,
                multiplier = multiplier,
                exponent = 1f,
                maxValue = maxValue,
                stepSize = 1f
            };
        }
    }
}
