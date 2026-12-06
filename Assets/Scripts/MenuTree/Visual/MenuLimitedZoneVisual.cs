using TMPro;
using TooltipSystem;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using Visual;

namespace MenuTree
{
    public class MenuLimitedZoneVisual : MonoBehaviour
    {
        [SerializeField] private MenuLimitedZone limitedZone;
        [SerializeField] private TMP_Text text;
        [SerializeField] private TooltipPointerHandler tooltipPointerHandler;
        [SerializeField] private TooltipUI tooltipUI;

        private void OnEnable()
        {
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

        private void Refresh()
        {
            if (limitedZone == null)
                return;

            if (text != null)
                text.text = LimitedZoneVisual.FormatCount(limitedZone);

            if (tooltipPointerHandler != null && tooltipUI != null && tooltipUI.IsTooltipOwner(tooltipPointerHandler))
                tooltipUI.RefreshCurrentTooltip();
        }

        private void HandleLocaleChanged(Locale _) => Refresh();
    }
}
