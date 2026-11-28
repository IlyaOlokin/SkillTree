using AudioSystem;
using Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BattlePlaybackControls : MonoBehaviour
{
    [SerializeField] private BattleTickSystem battleTickSystem;
    [SerializeField] private Button speedButton;
    [SerializeField] private TMP_Text speedLabel;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Image pauseIcon;
    [SerializeField] private Sprite pauseSprite;
    [SerializeField] private Sprite resumeSprite;

    private void OnEnable()
    {
        speedButton.onClick.AddListener(CycleSpeed);
        pauseButton.onClick.AddListener(TogglePause);
        Refresh();
    }

    private void OnDisable()
    {
        speedButton.onClick.RemoveListener(CycleSpeed);
        pauseButton.onClick.RemoveListener(TogglePause);
    }

    private void Update() => Refresh();

    public void CycleSpeed()
    {
        float speed = battleTickSystem.SpeedMultiplier;
        battleTickSystem.SpeedMultiplier = speed < 2f ? 2f : speed < 4f ? 4f : 1f;
        UiAudio.Play(UiAudio.Click);
        Refresh();
    }

    public void TogglePause()
    {
        if (battleTickSystem.HasPauseOwners) return;
        if (battleTickSystem.IsPaused) battleTickSystem.Resume();
        else battleTickSystem.Pause();
        UiAudio.Play(UiAudio.Click);
        Refresh();
    }

    private void Refresh()
    {
        if (battleTickSystem == null) return;
        string label = battleTickSystem.SpeedMultiplier.ToString("0") + "x";
        if (speedLabel.text != label) speedLabel.text = label;
        pauseButton.interactable = !battleTickSystem.HasPauseOwners;
        Sprite actionSprite = battleTickSystem.IsPaused ? resumeSprite : pauseSprite;
        if (pauseIcon != null && pauseIcon.sprite != actionSprite)
            pauseIcon.sprite = actionSprite;
    }
}
