using System.Collections.Generic;
using LocalizationSupport;
using TMPro;
using TooltipSystem;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Serialization;

namespace MenuTree
{
    public class MenuVolumeZoneVisual : MonoBehaviour, ITooltipDescriptionProvider
    {
        [SerializeField] private MenuVolumeZone volumeZone;
        [SerializeField, FormerlySerializedAs("text")] private TMP_Text title;
        [SerializeField] private TMP_Text value;
        [SerializeField] private TooltipHoverHandler tooltipHoverHandler;
        [SerializeField] private TooltipUI tooltipUI;

        private void OnEnable()
        {
            if (volumeZone != null)
                volumeZone.OnAllocatedCountChanged += Refresh;

            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
            Refresh();
        }

        private void Start() => Refresh();

        private void OnDisable()
        {
            if (volumeZone != null)
                volumeZone.OnAllocatedCountChanged -= Refresh;

            if (LocalizationSettings.HasSettings)
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
        }

        private void Refresh()
        {
            if (volumeZone == null)
                return;

            if (title != null)
                title.text = GetTooltipTitle();
            if (value != null)
                value.text = FormatPercent(volumeZone.CurrentVolume);

            if (tooltipUI != null && tooltipHoverHandler != null && tooltipUI.IsTooltipOwner(tooltipHoverHandler))
                tooltipUI.RefreshCurrentTooltip();
        }

        public string GetTooltipTitle() => volumeZone == null ? string.Empty : volumeZone.VolumeTarget switch
        {
            MenuVolumeTarget.Master => GameLocalization.GetGameUI("ui.volumeZone.master", "Master Volume"),
            MenuVolumeTarget.Sfx => GameLocalization.GetGameUI("ui.volumeZone.sfx", "SFX Volume"),
            MenuVolumeTarget.Music => GameLocalization.GetGameUI("ui.volumeZone.music", "Music Volume"),
            _ => string.Empty
        };

        public bool ShouldShowTooltipTitle() => true;

        public IReadOnlyList<string> GetTooltipDescriptions()
        {
            if (volumeZone == null)
                return System.Array.Empty<string>();

            return new[]
            {
                GameLocalization.FormatGameUI(
                    "ui.volumeZone.description",
                    "Gain [[0]] [[1]] for every allocated node in this zone\nCurrent [[1]]: [[2]]",
                    FormatPercent(MenuVolumeZone.VolumePerAllocatedNode),
                    GetTooltipTitle(),
                    FormatPercent(volumeZone.CurrentVolume))
            };
        }

        private static string FormatPercent(float value) => Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";

        private void HandleLocaleChanged(Locale _) => Refresh();
    }
}
