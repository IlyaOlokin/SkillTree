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
        private Node _node;
        private int _nodeCount;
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
            Cancel();
            confirmButton.onClick.RemoveListener(Confirm);
            cancelButton.onClick.RemoveListener(Cancel);
            if (_localeSubscribed)
            {
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
                _localeSubscribed = false;
            }
        }

        internal void Show(MainSkillTree tree, Node node, int nodeCount)
        {
            _tree = tree;
            _node = node;
            _nodeCount = nodeCount;
            tree.OnTreeUnavailable += Cancel;

            RefreshLabels();
            skillTreeTooltips.alpha = 0f;
            skillTreeTooltips.blocksRaycasts = false;
            windowRoot.SetActive(true);
            cancelButton.Select();
        }

        private void Confirm()
        {
            if (!IsOpen) return;

            if (_tree.TryDeallocateWithDependents(_node, ImmediateRefundLimit, out int nodeCount, _nodeCount))
                Cancel();
            else if (nodeCount > ImmediateRefundLimit)
            {
                _nodeCount = nodeCount;
                RefreshLabels();
                cancelButton.Select();
            }
            else
            {
                Cancel();
            }
        }

        public void Cancel()
        {
            if (_tree != null) _tree.OnTreeUnavailable -= Cancel;
            _tree = null;
            _node = null;

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem != null && (eventSystem.currentSelectedGameObject == confirmButton.gameObject
                || eventSystem.currentSelectedGameObject == cancelButton.gameObject))
                eventSystem.SetSelectedGameObject(null);

            windowRoot.SetActive(false);
            skillTreeTooltips.alpha = 1f;
            skillTreeTooltips.blocksRaycasts = true;
        }

        private void HandleLocaleChanged(Locale _)
        {
            if (IsOpen) RefreshLabels();
        }

        private void RefreshLabels()
        {
            warningLabel.text = GameLocalization.FormatGameUI("ui.skillTree.refundWarning",
                "This will deallocate [[0]] skill tree nodes.", _nodeCount);
            confirmLabel.text = GameLocalization.GetGameUI("ui.skillTree.refundConfirm", "Confirm");
            cancelLabel.text = GameLocalization.GetGameUI("ui.skillTree.refundCancel", "Cancel");
        }
    }
}
