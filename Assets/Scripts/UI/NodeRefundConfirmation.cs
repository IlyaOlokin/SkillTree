using System;
using AudioSystem;
using LocalizationSupport;
using SkillTree;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace UI
{
    public sealed class NodeRefundConfirmation : MonoBehaviour
    {
        internal const int ImmediateRefundLimit = 15;

        [SerializeField] private GameObject windowRoot;
        [SerializeField] private CanvasGroup skillTreeTooltips;
        [SerializeField] private TMP_Text warningLabel;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private TMP_Text cancelLabel;
        [SerializeField] private UnityEngine.UI.Button confirmButton;
        [SerializeField] private UnityEngine.UI.Button cancelButton;

        private MainSkillTree _tree;
        private Action _onConfirm;
        private string _warningKey;
        private string _warningFallback;
        private long _warningAmount;
        private bool _localeSubscribed;

        internal bool IsOpen => _tree != null;

        private void OnEnable()
        {
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Cancel);
            if (LocalizationSettings.HasSettings)
            {
                LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
                _localeSubscribed = true;
            }
        }

        private void OnDisable()
        {
            if (confirmButton != null) confirmButton.onClick.RemoveListener(Confirm);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);
            if (_localeSubscribed)
            {
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
                _localeSubscribed = false;
            }
            Hide();
        }

        internal void Show(MainSkillTree tree, int nodeCount, Action onConfirm)
        {
            Show(tree, "ui.skillTree.refundWarning", "This will deallocate [[0]] skill tree nodes.",
                nodeCount, onConfirm);
        }

        internal void ShowGoldCost(MainSkillTree tree, long goldCost, bool canAfford, Action onConfirm)
        {
            if (canAfford)
            {
                Show(tree, "ui.skillTree.refundGoldWarning", "Deallocation costs [[0]] gold.", goldCost, onConfirm);
            }
            else
            {
                Show(tree, "ui.skillTree.refundInsufficientGold", "You need [[0]] gold to deallocate.",
                    goldCost, null);
            }
        }

        private void Show(MainSkillTree tree, string warningKey, string warningFallback, long warningAmount,
            Action onConfirm)
        {
            _tree = tree;
            _onConfirm = onConfirm;
            _warningKey = warningKey;
            _warningFallback = warningFallback;
            _warningAmount = warningAmount;
            tree.OnTreeUnavailable += Hide;

            RefreshLabels();
            confirmButton.interactable = onConfirm != null;
            skillTreeTooltips.alpha = 0f;
            skillTreeTooltips.blocksRaycasts = false;
            windowRoot.SetActive(true);
            UiAudio.Play(onConfirm != null ? UiAudio.Open : UiAudio.Reject);
            cancelButton.Select();
        }

        private void Confirm()
        {
            if (!IsOpen || _onConfirm == null) return;

            Action onConfirm = _onConfirm;
            Hide();
            onConfirm();
        }

        public void Cancel()
        {
            if (IsOpen) UiAudio.Play(UiAudio.Close);
            Hide();
        }

        private void Hide()
        {
            if (_tree != null) _tree.OnTreeUnavailable -= Hide;
            _tree = null;
            _onConfirm = null;

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem != null)
            {
                GameObject selected = eventSystem.currentSelectedGameObject;
                if ((confirmButton != null && selected == confirmButton.gameObject)
                    || (cancelButton != null && selected == cancelButton.gameObject))
                    eventSystem.SetSelectedGameObject(null);
            }

            if (windowRoot != null) windowRoot.SetActive(false);
            if (skillTreeTooltips == null) return;
            skillTreeTooltips.alpha = 1f;
            skillTreeTooltips.blocksRaycasts = true;
        }

        private void HandleLocaleChanged(Locale _)
        {
            if (IsOpen) RefreshLabels();
        }

        private void RefreshLabels()
        {
            warningLabel.text = GameLocalization.FormatGameUI(_warningKey, _warningFallback, _warningAmount);
            confirmLabel.text = GameLocalization.GetGameUI("ui.skillTree.refundConfirm", "Confirm");
            cancelLabel.text = GameLocalization.GetGameUI("ui.skillTree.refundCancel", "Cancel");
        }
    }
}
