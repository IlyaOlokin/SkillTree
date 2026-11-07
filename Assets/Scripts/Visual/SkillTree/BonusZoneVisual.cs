using System.Collections.Generic;
using System.Globalization;
using TMPro;
using LocalizationSupport;
using TooltipSystem;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace SkillTree
{
    public class BonusZoneVisual : MonoBehaviour, ITooltipDescriptionProvider
    {
        [SerializeField] private BonusZone bonusZone;
        [SerializeField] private TMP_Text text;
        [SerializeField] private TooltipHoverHandler tooltipHoverHandler;
        [SerializeField] private TooltipUI tooltipUI;

        private void OnEnable()
        {
            if (bonusZone == null)
                bonusZone = GetComponent<BonusZone>();

            if (bonusZone != null)
                bonusZone.OnAllocatedCountChanged += Refresh;
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
            Refresh();
        }

        private void Start() => Refresh();

        private void OnDisable()
        {
            if (bonusZone != null)
                bonusZone.OnAllocatedCountChanged -= Refresh;

            if (LocalizationSettings.HasSettings)
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
        }

        /// <summary>Updates the authored numeric label and the currently owned tooltip.</summary>
        public void Refresh()
        {
            if (text != null)
                text.text = FormatBonusValue(bonusZone != null ? bonusZone.GetCurrentBonus() : null);

            if (tooltipUI != null && tooltipUI.IsTooltipOwner(tooltipHoverHandler))
                tooltipUI.RefreshCurrentTooltip();
        }

        public string GetTooltipTitle()
        {
            return GameLocalization.GetGameUI("ui.bonusZone.tooltip.title", "Bonus Zone");
        }

        public bool ShouldShowTooltipTitle() => true;

        public IReadOnlyList<string> GetTooltipDescriptions()
        {
            if (bonusZone == null)
                return System.Array.Empty<string>();

            var descriptions = new List<string>();
            ModifierContainer currentBonus = bonusZone.GetCurrentBonus();
            if (currentBonus != null)
            {
                descriptions.Add(GameLocalization.FormatGameUI(
                    "ui.bonusZone.tooltip.current",
                    "Current bonus: <b>[[0]]</b>",
                    currentBonus.GetDescription()));
                descriptions.Add(GameLocalization.FormatGameUI(
                    "ui.bonusZone.tooltip.perActiveNode",
                    "Gain [[0]] per active node in this zone.",
                    bonusZone.GetCurrentModifierDescription()));
            }

            descriptions.Add(GameLocalization.FormatGameUI(
                "ui.bonusZone.tooltip.activeNodes",
                "Active nodes: <b>[[0]]</b>",
                bonusZone.GetActiveNodesCount()));
            return descriptions;
        }

        private static string FormatBonusValue(ModifierContainer bonus)
        {
            if (bonus == null)
                return "0";

            bool percent = bonus.modifierType != ModifierType.Added
                || StatTypeDisplayRules.IsPercentStat(bonus.statType);
            float value = bonus.modifierType == ModifierType.Added
                ? StatTypeDisplayRules.ScaleForDisplay(bonus.statType, bonus.value)
                : bonus.value * 100f;
            if (float.IsNaN(value))
                return "—";
            if (float.IsPositiveInfinity(value))
                return "+∞";
            if (float.IsNegativeInfinity(value))
                return "−∞";

            return value.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture)
                + (percent ? "%" : string.Empty);
        }

        private void HandleLocaleChanged(Locale _)
        {
            Refresh();
        }
    }

}
