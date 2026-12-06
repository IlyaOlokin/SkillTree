using SkillTree;
using TMPro;
using TooltipSystem;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Visual
{
    public class LimitedZoneVisual : MonoBehaviour
    {
        [SerializeField] private LimitedZone limitedZone;
        [SerializeField] private TMP_Text text;
        [SerializeField] private TMP_Text nextLimitText;
        [SerializeField] private TooltipPointerHandler tooltipPointerHandler;
        [SerializeField] private TooltipUI tooltipUI;

        private void OnEnable()
        {
            if (limitedZone == null)
                limitedZone = GetComponent<LimitedZone>();

            if (limitedZone == null)
                return;

            limitedZone.OnAllocatedCountChanged += Refresh;
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
            Refresh();
        }

        private void Start() => Refresh();

        private void OnDisable()
        {
            if (limitedZone != null)
                limitedZone.OnAllocatedCountChanged -= Refresh;
            if (LocalizationSettings.HasSettings)
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
        }

        public void Refresh()
        {
            if (limitedZone == null)
                return;

            if (text != null)
                text.text = FormatCount(limitedZone);

            if (nextLimitText != null)
            {
                int requiredPlayerLevel = 0;
                bool showNextLevel = limitedZone.UsesPlayerLevelLimit &&
                                     limitedZone.TryGetNextPlayerLevelLimit(out requiredPlayerLevel, out _);
                nextLimitText.gameObject.SetActive(showNextLevel);
                nextLimitText.text = showNextLevel
                    ? $"Lv. {requiredPlayerLevel}"
                    : string.Empty;
            }

            if (tooltipUI != null && tooltipUI.IsTooltipOwner(tooltipPointerHandler))
                tooltipUI.RefreshCurrentTooltip();
        }

        internal static string FormatCount(ILimitedZoneStatus zone) =>
            $"{zone.CurrentAllocatedCount}/{zone.MaxAllocatedNode} <color=#E8D8BD>\u24D8</color>";

        private void HandleLocaleChanged(Locale _) => Refresh();
    }
}

