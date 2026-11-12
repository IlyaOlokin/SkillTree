using LocalizationSupport;

namespace TooltipSystem
{
    public static class StatTypeTooltipFormatter
    {
        public static string Format(StatType statType)
        {
            string localizedText = GameLocalization.LocalizeEnum(statType);
            if (string.IsNullOrWhiteSpace(localizedText))
            {
                return string.Empty;
            }

            // These stats and numeric rules are intentionally displayed without a glossary link.
            if (statType == StatType.AttackProgressOnHitTaken
                || statType == StatType.AttackProgressOnMiss
                || statType == StatType.AttackProgressOnAilmentApplied
                || statType == StatType.AttackProgressOnEvade
                || statType == StatType.AttackProgressOnCrit
                || statType == StatType.AttackProgressOnKill
                || statType == StatType.HealthRestoredOnKill
                || statType == StatType.ElementalDamageTakenAsPhysicalChance
                || statType == StatType.ArmorAsMysticNegation
                || statType == StatType.AllAttributes
                || statType == StatType.AttackSpeed
                || statType == StatType.BarrierCount
                || statType == StatType.BarrierRegenerationSpeed
                || statType == StatType.DistractMitigation
                || statType == StatType.SunderMitigation
                || statType == StatType.ElementalResistance
                || statType == StatType.ParryPower)
                return localizedText;

            if (statType == StatType.CritChance || statType == StatType.CritDamageBonus)
            {
                return FormatLeadingTerm(localizedText, "crit", "Critical", "Crit");
            }

            if (statType == StatType.AilmentChance)
            {
                return FormatLeadingTerm(localizedText, "ailment", "Ailment");
            }

            return $"{{{GetTooltipId(statType)}|{localizedText}}}";
        }

        private static string FormatLeadingTerm(string localizedText, string tooltipId, params string[] englishTerms)
        {
            foreach (string term in englishTerms)
            {
                if (localizedText.StartsWith(term + " ", System.StringComparison.Ordinal))
                {
                    return $"{{{tooltipId}|{term}}}" + localizedText.Substring(term.Length);
                }
            }

            return $"{{{tooltipId}|{localizedText}}}";
        }

        private static string GetTooltipId(StatType statType)
        {
            if (Battle.FortificationController.IsStackStat(statType)) return "fortification";
            string statName = statType.ToString();
            if (string.IsNullOrEmpty(statName))
            {
                return string.Empty;
            }

            if (statName.Length == 1)
            {
                return statName.ToLowerInvariant();
            }

            return char.ToLowerInvariant(statName[0]) + statName.Substring(1);
        }
    }
}
