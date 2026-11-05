using System;
using System.Collections.Generic;
using System.Globalization;
using Battle;
using UnityEngine;
using Zenject;

namespace TooltipSystem
{
    public enum StatFormulaCalculation
    {
        Stat = 0,
        TotalHitDamage = 1,
        EstimatedDps = 2,
        MysticDamage = 3
    }

    public class StatFormulaTooltipDescriptionProvider : MonoBehaviour, ITooltipDescriptionProvider
    {
        [Inject] private PlayerUnit _player;
        [SerializeField] private StatType statType;
        [SerializeField] private StatFormulaCalculation calculation;

        public string GetTooltipTitle()
        {
            return string.Empty;
        }

        public bool ShouldShowTooltipTitle()
        {
            return false;
        }

        public void SetStatType(StatType value)
        {
            statType = value;
        }

        public void SetCalculation(StatFormulaCalculation value)
        {
            calculation = value;
        }

        public IReadOnlyList<string> GetTooltipDescriptions()
        {
            if (_player == null || _player.BaseUnitModifiers == null)
            {
                return Array.Empty<string>();
            }

            return calculation switch
            {
                StatFormulaCalculation.TotalHitDamage => new[] { GetHitDamageFormula() },
                StatFormulaCalculation.EstimatedDps => new[] { GetDpsFormula() },
                StatFormulaCalculation.MysticDamage => new[] { GetMysticFormula() },
                _ => new[] { GetStatFormula() }
            };
        }

        private string GetStatFormula()
        {
            BaseUnitModifiers modifiers = _player.BaseUnitModifiers;
            StatModifier modifier = modifiers.GetModifier(statType);
            float finalValue = modifiers.GetStatValue(statType);

            if (statType == StatType.BarrierRegenerationSpeed)
            {
                // A disabled regeneration rate has no positive recovery interval.
                if (finalValue <= 0f || float.IsNaN(finalValue))
                    return $"{BuildExpression(modifier, false)} = {FormatNumber(finalValue)} → —";

                return $"{FormatNumber(Barrier.BarrierCooldown)} / ({BuildExpression(modifier, false)}) = {FormatNumber(Barrier.BarrierCooldown / finalValue)}";
            }

            bool percent = StatTypeDisplayRules.IsPercentStat(statType);
            float arithmeticValue = modifier.Added.Value * (1f + modifier.Increased.Value);
            if (modifier.More != null)
                foreach (float more in modifier.More) arithmeticValue *= 1f + more;

            string formula = $"{BuildExpression(modifier, percent)} = {FormatValue(arithmeticValue, percent)}";
            // Wisp and stack stats normalize their arithmetic result before caching it.
            if (!Mathf.Approximately(arithmeticValue, finalValue))
                formula += $" → {FormatValue(finalValue, percent)}";

            float displayValue = StatTypeDisplayRules.GetDisplayValue(statType, finalValue, modifiers.GetStatValue);
            if (StatTypeDisplayRules.IsAilmentMultiplierStat(statType))
                return $"{formula} → {FormatValue(finalValue, percent)} − 100% = {FormatNumber(displayValue)}%";

            float uncappedDisplayValue = StatTypeDisplayRules.ScaleForDisplay(statType, finalValue);
            if (!Mathf.Approximately(displayValue, uncappedDisplayValue))
                formula += $" → {FormatNumber(displayValue)}{(percent ? "%" : string.Empty)}";
            return formula;
        }

        private static string BuildExpression(StatModifier modifier, bool percent)
        {
            List<string> parts = new()
            {
                FormatValue(modifier.Added.Value, percent)
            };

            if (!Mathf.Approximately(modifier.Increased.Value, 0f))
            {
                parts.Add(FormatFactor(1f + modifier.Increased.Value));
            }

            if (modifier.More != null)
            {
                for (int i = 0; i < modifier.More.Count; i++)
                {
                    parts.Add(FormatFactor(1f + modifier.More[i]));
                }
            }

            return string.Join(" * ", parts);
        }

        private string GetHitDamageFormula()
        {
            float damage = GetHitDamage(out string sum);
            return $"{sum} = {FormatNumber(damage)}";
        }

        private float GetHitDamage(out string sum)
        {
            BaseUnitModifiers modifiers = _player.BaseUnitModifiers;
            float physical = modifiers.GetStatValue(StatType.PhysicalDamage);
            float fire = modifiers.GetStatValue(StatType.FireDamage);
            float cold = modifiers.GetStatValue(StatType.ColdDamage);
            float lightning = modifiers.GetStatValue(StatType.LightningDamage);
            sum = $"{FormatNumber(physical)} + {FormatNumber(fire)} + {FormatNumber(cold)} + {FormatNumber(lightning)}";
            return physical + fire + cold + lightning;
        }

        private string GetDpsFormula()
        {
            BaseUnitModifiers modifiers = _player.BaseUnitModifiers;
            float damage = GetHitDamage(out string sum);
            float attackSpeed = Mathf.Max(0f, modifiers.GetStatValue(StatType.AttackSpeed));
            float critChance = modifiers.GetStatValue(StatType.CritChance);
            float critBonus = modifiers.GetStatValue(StatType.CritDamageBonus);
            bool allowsMultiCrit = false;
            foreach (var mod in _player.GetAllModifiers())
            {
                if (mod.Modifier is SkillTree.MultiCritModifier
                    && mod.IsInPriority(ModifierPriority.OnAttack) && mod.IsApplicable(_player))
                {
                    allowsMultiCrit = true;
                    break;
                }
            }
            float layers = DamageCalculator.GetExpectedCriticalLayerCount(critChance, allowsMultiCrit);
            float result = damage * attackSpeed * (1f + layers * critBonus);
            return $"({sum}) * {FormatFactor(attackSpeed)} * (1 + {FormatFactor(layers)} * {FormatFactor(critBonus)}) = {FormatNumber(result)}";
        }

        private string GetMysticFormula()
        {
            float light = _player.BaseUnitModifiers.GetStatValue(StatType.LightDamage);
            float darkness = _player.BaseUnitModifiers.GetStatValue(StatType.DarknessDamage);
            return $"|{FormatNumber(light)} - {FormatNumber(darkness)}| = {FormatNumber(Mathf.Abs(light - darkness))}";
        }

        private static string FormatValue(float value, bool percent)
        {
            return $"{FormatNumber(percent ? value * 100f : value)}{(percent ? "%" : string.Empty)}";
        }

        private static string FormatNumber(float value)
        {
            if (float.IsNaN(value)) return "—";
            if (float.IsPositiveInfinity(value)) return "∞";
            if (float.IsNegativeInfinity(value)) return "−∞";
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private static string FormatFactor(float value)
        {
            string number = FormatNumber(value);
            return value < 0f ? $"({number})" : number;
        }
    }
}
