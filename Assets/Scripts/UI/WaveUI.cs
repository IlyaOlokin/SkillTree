using System.Collections.Generic;
using Battle;
using LocalizationSupport;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class WaveUI : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private TMP_Text locationNumberText;
    [SerializeField] private TMP_Text waveProgressText;
    [SerializeField] private RectTransform stageRow;
    [SerializeField] private WaveStageCell stageCellPrefab;

    private readonly List<WaveStageCell> _cells = new();
    private int _stageCount;
    private int _shownChallengeSeconds = -1;

    private void OnEnable()
    {
        if (spawner == null || stageRow == null || stageCellPrefab == null)
            return;

        spawner.OnLocationChanged += UpdateLocationNumber;
        spawner.OnLevelChanged += UpdateUI;
        spawner.OnWaveCleared += UpdateUI;
        LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        UpdateLocationNumber();
        UpdateUI();
    }

    private void OnDisable()
    {
        if (spawner != null)
        {
            spawner.OnLocationChanged -= UpdateLocationNumber;
            spawner.OnLevelChanged -= UpdateUI;
            spawner.OnWaveCleared -= UpdateUI;
        }

        if (LocalizationSettings.HasSettings)
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
    }

    private void UpdateLocationNumber()
    {
        locationNumberText.text = spawner.SelectedLocation?.BattleHudNumber ?? string.Empty;
    }

    private void UpdateUI()
    {
        UpdateWaveLabel();
        bool isChallenge = spawner.SelectedLocation?.IsChallenge == true;
        stageRow.gameObject.SetActive(!isChallenge);
        if (isChallenge)
            return;

        int stageCount = spawner.CurrentLocationStageCount;
        if (_stageCount != stageCount)
            ResizeStageRow(stageCount);

        int start = spawner.CurrentLocationStartingLevel;
        int selected = spawner.SelectedLevel;
        int lastUnlocked = spawner.MaxUnlockedLevel;
        spawner.TryGetLocationProgress(spawner.SelectedLocationId, out _, out _, out int lastCompleted);
        float waveProgress = (float)spawner.CurrentClearedWaves / Mathf.Max(1, spawner.WavesToUnlockNextLevel);
        for (int i = 0; i < _stageCount; i++)
        {
            int level = start + i;
            _cells[i].Show(level == selected, level <= lastUnlocked, level <= lastCompleted, waveProgress);
        }
    }

    private void UpdateWaveLabel()
    {
        if (spawner.SelectedLocation?.IsChallenge == true)
        {
            _shownChallengeSeconds = (int)System.Math.Ceiling(spawner.ChallengeSecondsRemaining);
            waveProgressText.text = GameLocalization.FormatGameUI("ui.challenge.timeLeft", "[[0]] s left",
                _shownChallengeSeconds);
            return;
        }

        _shownChallengeSeconds = -1;
        int wavesInLevel = Mathf.Max(1, spawner.WavesToUnlockNextLevel);
        int currentWave = Mathf.Clamp(spawner.CurrentClearedWaves + 1, 1, wavesInLevel);
        waveProgressText.text = GameLocalization.Format(
            "ui.wave.progress", "Wave [[0]]/[[1]]", currentWave, wavesInLevel);
    }

    private void LateUpdate()
    {
        if (spawner != null && spawner.SelectedLocation?.IsChallenge == true &&
            _shownChallengeSeconds != (int)System.Math.Ceiling(spawner.ChallengeSecondsRemaining))
            UpdateWaveLabel();
    }

    private void ResizeStageRow(int stageCount)
    {
        while (_cells.Count < stageCount)
        {
            int offset = _cells.Count;
            WaveStageCell cell = Instantiate(stageCellPrefab, stageRow);
            cell.Initialize(offset + 1, () => spawner.SelectLevel(spawner.CurrentLocationStartingLevel + offset));
            _cells.Add(cell);
        }

        for (int i = 0; i < _cells.Count; i++)
            _cells[i].gameObject.SetActive(i < stageCount);

        _stageCount = stageCount;
    }

    private void HandleLocaleChanged(Locale _)
    {
        UpdateWaveLabel();
    }
}
