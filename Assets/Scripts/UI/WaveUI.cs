using Battle;
using LocalizationSupport;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class WaveUI : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;

    [SerializeField] private TMP_Text locationNameText;
    [FormerlySerializedAs("waveNumberText")]
    [SerializeField] private TMP_Text levelAndWaveText;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button previousLevelButton;

    private void OnEnable()
    {
        spawner.OnLevelChanged += UpdateUI;
        spawner.OnWaveCleared += UpdateUI;
        LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        UpdateUI();
    }

    private void OnDisable()
    {
        spawner.OnLevelChanged -= UpdateUI;
        spawner.OnWaveCleared -= UpdateUI;

        if (LocalizationSettings.HasSettings)
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
    }

    private void UpdateUI()
    {
        int wavesInLevel = Mathf.Max(1, spawner.WavesToUnlockNextLevel);
        int currentWave = Mathf.Clamp(spawner.CurrentClearedWaves + 1, 1, wavesInLevel);

        if (locationNameText != null)
            locationNameText.text = GetLocationTitle();

        string level = GameLocalization.Format(
            "ui.wave.level",
            "Lvl [[0]]",
            spawner.SelectedLevel);
        string wave = GameLocalization.Format(
            "ui.wave.progress",
            "Wave [[0]]/[[1]]",
            currentWave,
            wavesInLevel);
        levelAndWaveText.text = $"{level}  |  {wave}";
        nextLevelButton.interactable = spawner.SelectedLevel < spawner.MaxUnlockedLevel;
        previousLevelButton.interactable = spawner.SelectedLevel > spawner.CurrentLocationStartingLevel;
    }

    private string GetLocationTitle()
    {
        string displayName = spawner.SelectedLocation?.DisplayName ?? string.Empty;
        const string levelPrefix = "Level ";
        if (displayName.Length > levelPrefix.Length &&
            displayName.StartsWith(levelPrefix, System.StringComparison.Ordinal) &&
            char.IsDigit(displayName[levelPrefix.Length]))
        {
            return GameLocalization.Format("ui.wave.location", "Location [[0]]",
                displayName.Substring(levelPrefix.Length));
        }

        return displayName;
    }

    private void HandleLocaleChanged(Locale _)
    {
        UpdateUI();
    }
}
