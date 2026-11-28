using System;
using AudioSystem;
using Battle;
using DG.Tweening;
using LocalizationSupport;
using SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zenject;

namespace UI
{
    // Keep this component outside popupRoot, on an always-active scene object.
    public sealed class GameMenuController : MonoBehaviour
    {
        private const float CombatLogRowHeight = 48f;

        [Inject] private BattleTickSystem _battleTickSystem;
        [Inject] private GameSaveCoordinator _saveCoordinator;

        [SerializeField] private Button menuButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button combatLogButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button dismissButton;
        [SerializeField] private CombatLogWindow combatLogWindow;
        [SerializeField] private GameObject popupRoot;
        [SerializeField] private CanvasGroup popupCanvasGroup;
        [SerializeField] private RectTransform popupPanel;
        [SerializeField] private TMP_Text continueLabel;
        [SerializeField] private TMP_Text combatLogLabel;
        [SerializeField] private TMP_Text mainMenuLabel;
        [SerializeField] private TMP_Text errorLabel;
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField, Min(0f)] private float fadeDuration = 0.12f;

        private Tween _fadeTween;
        private bool _pauseHeld;
        private bool _isLeaving;
        private bool _showReturnError;
        private bool _localeSubscribed;
        private RectTransform _mainMenuButtonRect;
        private float _mainMenuButtonY;
        private float _errorLabelY;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (popupCanvasGroup == null && popupRoot != null)
                popupCanvasGroup = popupRoot.GetComponent<CanvasGroup>();
            if (continueLabel == null && continueButton != null)
                continueLabel = continueButton.GetComponentInChildren<TMP_Text>(true);
            if (mainMenuLabel == null && mainMenuButton != null)
                mainMenuLabel = mainMenuButton.GetComponentInChildren<TMP_Text>(true);
            if (mainMenuButton != null)
                _mainMenuButtonRect = mainMenuButton.transform as RectTransform;
            if (_mainMenuButtonRect != null)
                _mainMenuButtonY = _mainMenuButtonRect.anchoredPosition.y;
            if (errorLabel != null)
                _errorLabelY = errorLabel.rectTransform.anchoredPosition.y;

            HideInstant();
        }

        private void OnEnable()
        {
            if (menuButton != null) menuButton.onClick.AddListener(Toggle);
            if (continueButton != null) continueButton.onClick.AddListener(Close);
            if (combatLogButton != null) combatLogButton.onClick.AddListener(OpenCombatLog);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            if (dismissButton != null) dismissButton.onClick.AddListener(Close);
            if (LocalizationSettings.HasSettings)
            {
                LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
                _localeSubscribed = true;
            }
            RefreshLabels();
        }

        private void OnDisable()
        {
            if (menuButton != null) menuButton.onClick.RemoveListener(Toggle);
            if (continueButton != null) continueButton.onClick.RemoveListener(Close);
            if (combatLogButton != null) combatLogButton.onClick.RemoveListener(OpenCombatLog);
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
            if (dismissButton != null) dismissButton.onClick.RemoveListener(Close);
            if (_localeSubscribed)
            {
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
                _localeSubscribed = false;
            }
            HideInstant();
        }

        private void OnDestroy()
        {
            _fadeTween?.Kill();
            ReleasePause();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (_isLeaving || popupRoot == null) return;

            _fadeTween?.Kill();
            if (!IsOpen) UiAudio.Play(UiAudio.Open);
            IsOpen = true;
            _showReturnError = false;
            RefreshLabels();
            if (!_pauseHeld && _battleTickSystem != null)
            {
                _battleTickSystem.AcquirePause(this);
                _pauseHeld = true;
            }
            popupRoot.SetActive(true);
            if (mainMenuButton != null) mainMenuButton.interactable = true;
            if (popupCanvasGroup == null) return;

            popupCanvasGroup.interactable = true;
            popupCanvasGroup.blocksRaycasts = true;
            if (fadeDuration <= 0f)
                popupCanvasGroup.alpha = 1f;
            else
                _fadeTween = popupCanvasGroup.DOFade(1f, fadeDuration).SetUpdate(true);
        }

        public void Close() => ClosePopup();

        private void OpenCombatLog()
        {
            if (combatLogWindow != null && combatLogWindow.IsAvailable)
                ClosePopup(openCombatLog: true);
        }

        private void ClosePopup(bool openCombatLog = false)
        {
            if (_isLeaving || !IsOpen) return;

            _fadeTween?.Kill();
            IsOpen = false;
            if (!openCombatLog) UiAudio.Play(UiAudio.Close);
            if (popupCanvasGroup == null || fadeDuration <= 0f)
            {
                FinishClose();
                return;
            }

            popupCanvasGroup.interactable = false;
            // Retain the raycast and pause ownership until the fading window is gone.
            _fadeTween = popupCanvasGroup.DOFade(0f, fadeDuration)
                .SetUpdate(true)
                .OnComplete(FinishClose);

            void FinishClose()
            {
                HideInstant();
                if (openCombatLog && combatLogWindow != null) combatLogWindow.Show();
            }
        }

        public void ReturnToMainMenu()
        {
            if (_isLeaving || !IsOpen) return;

            _isLeaving = true;
            _showReturnError = false;
            RefreshLabels();
            if (mainMenuButton != null) mainMenuButton.interactable = false;
            try
            {
                if (_saveCoordinator == null || _saveCoordinator.ActiveProfile == null)
                    throw new InvalidOperationException("An active profile is required before leaving gameplay.");
                if (string.IsNullOrWhiteSpace(mainMenuSceneName))
                    throw new InvalidOperationException("The main-menu scene is not configured.");

                _saveCoordinator.SaveNow();
                SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
                UiAudio.Play(UiAudio.Confirm);
            }
            catch (Exception exception)
            {
                UiAudio.Play(UiAudio.Reject);
                _isLeaving = false;
                _showReturnError = true;
                if (mainMenuButton != null) mainMenuButton.interactable = true;
                RefreshLabels();
                Debug.LogException(exception, this);
            }
        }

        private void HideInstant()
        {
            _fadeTween?.Kill();
            _fadeTween = null;
            IsOpen = false;
            _isLeaving = false;
            _showReturnError = false;
            if (popupCanvasGroup != null)
            {
                popupCanvasGroup.alpha = 0f;
                popupCanvasGroup.interactable = false;
                popupCanvasGroup.blocksRaycasts = false;
            }
            if (popupRoot != null) popupRoot.SetActive(false);
            if (errorLabel != null) errorLabel.gameObject.SetActive(false);
            ReleasePause();
        }

        private void ReleasePause()
        {
            if (!_pauseHeld) return;
            if (_battleTickSystem != null) _battleTickSystem.ReleasePause(this);
            _pauseHeld = false;
        }

        private void HandleLocaleChanged(Locale _) => RefreshLabels();

        private void RefreshLabels()
        {
            bool hasCombatLogRow = combatLogButton != null;
            bool showCombatLog = hasCombatLogRow && combatLogWindow != null && combatLogWindow.IsAvailable;
            if (hasCombatLogRow)
            {
                combatLogButton.gameObject.SetActive(showCombatLog);
                float offset = showCombatLog ? 0f : CombatLogRowHeight;
                if (_mainMenuButtonRect != null)
                    SetVerticalPosition(_mainMenuButtonRect, _mainMenuButtonY + offset);
                if (errorLabel != null)
                    SetVerticalPosition(errorLabel.rectTransform, _errorLabelY + offset);
            }
            if (popupPanel != null)
                popupPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    (_showReturnError ? 164f : 112f) + (showCombatLog ? CombatLogRowHeight : 0f));
            if (continueLabel != null)
                continueLabel.text = GameLocalization.GetGameUI("ui.gameMenu.continue", "Continue");
            if (combatLogLabel != null)
                combatLogLabel.text = GameLocalization.GetGameUI("ui.combatLog.title", "Combat log");
            if (mainMenuLabel != null)
                mainMenuLabel.text = GameLocalization.GetGameUI("ui.gameMenu.mainMenu", "Main menu");
            if (errorLabel != null)
            {
                errorLabel.text = GameLocalization.GetGameUI("ui.gameMenu.returnFailed",
                    "Could not return to the main menu. Try again.");
                errorLabel.gameObject.SetActive(_showReturnError);
            }
        }

        private static void SetVerticalPosition(RectTransform rect, float y)
        {
            Vector2 position = rect.anchoredPosition;
            position.y = y;
            rect.anchoredPosition = position;
        }
    }
}
