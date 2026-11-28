using AudioSystem;
using System;
using Battle;
using Battle.CombatLog;
using Battle.MiniGames;
using DG.Tweening;
using LocalizationSupport;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using Zenject;

namespace UI
{
    /// <summary>The ten visible rows and their static hierarchy are authored in the prefab.</summary>
    public sealed class CombatLogWindow : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button toggleButton;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text emptyLabel;
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private CanvasGroup windowGroup;
        [SerializeField] private GameObject resultBackdrop;
        [SerializeField] private TMP_Text[] resultButtonLabels = Array.Empty<TMP_Text>();
        [SerializeField] private UnityEngine.UI.ScrollRect scrollRect;
        [SerializeField] private RectTransform content;
        [SerializeField] private CombatLogRowView[] rows = Array.Empty<CombatLogRowView>();
        [SerializeField] private CombatLogSummaryView summaryView;
        [SerializeField] private LocationFlowController locationFlow;
        [SerializeField] private BattleMiniGameController miniGameController;
        [SerializeField] private GameObject[] blockingWindows = Array.Empty<GameObject>();
        [SerializeField, Min(0f)] private float fadeDuration = 0.12f;
        [SerializeField, Min(0f)] private float revealDuration = 0.18f;

        private readonly CombatLogEntry[] _displayed = new CombatLogEntry[10];
        private CombatLogService _service;
        [Inject(Optional = true)] private BattleTickSystem _battleTicks;
        private Tween _fade;
        private Tween _scrollReveal;
        private UnityEngine.UI.Button _resultOpener;
        private bool _serviceSubscribed;
        private bool _localeSubscribed;
        private bool _refreshPending;
        private bool _summaryPending;
        private long _expandedId = -1;
        private int _displayedCount;
        private readonly long[] _anchorIds = new long[10];
        private readonly float[] _anchorPositions = new float[10];
        private readonly Vector3[] _corners = new Vector3[4];
        private int _anchorCount;

        public bool IsOpen { get; private set; }
        public bool IsInspectingHistory => _expandedId >= 0;
        public bool IsAvailable => isActiveAndEnabled && windowRoot != null &&
            (locationFlow == null || locationFlow.IsBattleMode);

        [Inject]
        private void Construct(CombatLogService service)
        {
            _service = service;
            if (isActiveAndEnabled) SubscribeService();
        }

        private void Awake() => HideInstant();

        private void OnEnable()
        {
            if (toggleButton != null) toggleButton.onClick.AddListener(Toggle);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            foreach (CombatLogRowView row in rows) if (row != null) row.Clicked += HandleRowClicked;
            if (locationFlow != null) locationFlow.OnModeChanged += HandleModeChanged;
            if (LocalizationSettings.HasSettings)
            {
                LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
                _localeSubscribed = true;
            }
            SubscribeService();
            RefreshLabels();
        }

        private void Start() => SubscribeService();

        private void OnDisable()
        {
            if (toggleButton != null) toggleButton.onClick.RemoveListener(Toggle);
            if (closeButton != null) closeButton.onClick.RemoveListener(Hide);
            foreach (CombatLogRowView row in rows) if (row != null) row.Clicked -= HandleRowClicked;
            if (locationFlow != null) locationFlow.OnModeChanged -= HandleModeChanged;
            if (_localeSubscribed)
            {
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
                _localeSubscribed = false;
            }
            if (_serviceSubscribed && _service != null)
            {
                _service.Changed -= HandleEntriesChanged;
                _service.SummaryChanged -= HandleSummaryChanged;
            }
            _serviceSubscribed = false;
            HideInstant();
        }

        private void OnDestroy()
        {
            _fade?.Kill();
            CancelScrollReveal(null);
        }

        private void LateUpdate()
        {
            if (toggleButton != null) toggleButton.interactable = !IsBlocked();
            if (IsOpen && (IsBlocked() || (_resultOpener != null && !_resultOpener.isActiveAndEnabled)))
            {
                HideInstant();
                return;
            }
            if (_refreshPending && IsOpen)
            {
                _refreshPending = false;
                RefreshLiveRows(true);
            }
            if (_summaryPending && IsOpen) RefreshSummary(true);
        }

        private void SubscribeService()
        {
            if (_serviceSubscribed || _service == null) return;
            _service.Changed += HandleEntriesChanged;
            _service.SummaryChanged += HandleSummaryChanged;
            _serviceSubscribed = true;
        }

        public void Toggle()
        {
            if (IsOpen) Hide();
            else Show();
        }

        public void Show() => Open(null);

        public void ShowFromResult(UnityEngine.UI.Button opener) => Open(opener);

        private void Open(UnityEngine.UI.Button opener)
        {
            if (!IsAvailable || IsBlocked()) return;
            if (!IsOpen) UiAudio.Play(UiAudio.Open);
            _fade?.Kill();
            _resultOpener = opener;
            if (resultBackdrop != null) resultBackdrop.SetActive(opener != null);
            IsOpen = true;
            windowRoot.SetActive(true);
            if (windowGroup != null)
            {
                windowGroup.interactable = true;
                windowGroup.blocksRaycasts = true;
                if (fadeDuration > 0f) _fade = windowGroup.DOFade(1f, fadeDuration).SetUpdate(true);
                else windowGroup.alpha = 1f;
            }
            ToLatest();
            RefreshSummary(false);
            if (opener != null && closeButton != null) closeButton.Select();
        }

        public void Hide()
        {
            if (!IsOpen) return;
            if (summaryView != null) summaryView.StopAnimations();
            CancelScrollReveal(null);
            _fade?.Kill();
            IsOpen = false;
            UiAudio.Play(UiAudio.Close);
            if (windowGroup == null || fadeDuration <= 0f) { HideInstant(); return; }
            windowGroup.interactable = false;
            _fade = windowGroup.DOFade(0f, fadeDuration).SetUpdate(true).OnComplete(HideInstant);
        }

        public void ToLatest()
        {
            _refreshPending = false;
            _expandedId = -1;
            RefreshLiveRows(false);
        }

        private void RefreshLiveRows(bool keepPosition)
        {
            bool revealing = _scrollReveal != null && _scrollReveal.IsActive();
            CancelScrollReveal(null);
            bool followTop = !keepPosition || (_expandedId < 0 && scrollRect != null && scrollRect.verticalNormalizedPosition >= 0.985f);
            CaptureAnchors();
            _displayedCount = _service != null ? Mathf.Min(_service.Entries.Count, _displayed.Length) : 0;
            for (int i = 0; i < _displayed.Length; i++)
                _displayed[i] = i < _displayedCount ? _service.Entries[_service.Entries.Count - 1 - i] : null;
            bool expandedStillPresent = false;
            for (int i = 0; i < _displayedCount; i++)
                if (_displayed[i].Id == _expandedId) expandedStillPresent = true;
            if (!expandedStillPresent) _expandedId = -1;
            RenderRows();
            if (scrollRect != null)
            {
                if (followTop) scrollRect.verticalNormalizedPosition = 1f;
                else RestoreAnchor();
            }
            if (revealing && expandedStillPresent) RevealExpanded();
        }

        private void HideInstant()
        {
            CancelScrollReveal(null);
            if (summaryView != null) summaryView.StopAnimations();
            _fade?.Kill();
            _fade = null;
            IsOpen = false;
            _expandedId = -1;
            if (windowGroup != null)
            {
                windowGroup.alpha = 0f;
                windowGroup.interactable = false;
                windowGroup.blocksRaycasts = false;
            }
            if (windowRoot != null) windowRoot.SetActive(false);
            if (resultBackdrop != null) resultBackdrop.SetActive(false);
            if (_resultOpener != null && _resultOpener.isActiveAndEnabled) _resultOpener.Select();
            _resultOpener = null;
        }

        private bool IsBlocked()
        {
            if (_battleTicks != null && _battleTicks.HasPauseOwners) return true;
            if (miniGameController != null && (miniGameController.IsMiniGameActive || miniGameController.IsLethalStrikePending)) return true;
            foreach (GameObject blocker in blockingWindows)
                if (blocker != null && blocker.activeInHierarchy) return true;
            return false;
        }

        private void HandleModeChanged(LocationFlowController.FlowMode mode)
        {
            if (mode != LocationFlowController.FlowMode.Battle) HideInstant();
        }

        private void HandleEntriesChanged()
        {
            if (!IsOpen) return;
            _refreshPending = true;
        }

        private void HandleSummaryChanged() => _summaryPending = true;

        private void RefreshSummary(bool animate)
        {
            _summaryPending = false;
            if (summaryView != null) summaryView.Display(_service != null ? _service.Summary : null, animate);
        }

        public void CancelScrollReveal(BaseEventData _)
        {
            _scrollReveal?.Kill(false);
            _scrollReveal = null;
        }

        private void HandleRowClicked(CombatLogRowView row)
        {
            _expandedId = _expandedId == row.EntryId ? -1 : row.EntryId;
            UiAudio.Play(UiAudio.Click);
            RefreshLiveRows(true);
            RevealExpanded();
        }

        private void HandleLocaleChanged(Locale _)
        {
            RefreshLabels();
            if (IsOpen) RefreshLiveRows(true);
            if (IsOpen) RefreshSummary(false);
        }

        private void RefreshLabels()
        {
            string title = GameLocalization.GetGameUI("ui.combatLog.title", "Combat log");
            if (titleLabel != null) titleLabel.text = title;
            foreach (var label in resultButtonLabels)
                if (label != null) label.text = title;
            if (emptyLabel != null) emptyLabel.text = GameLocalization.GetGameUI("ui.combatLog.empty", "No attacks yet.");
            if (summaryView != null) summaryView.RefreshLabels();
        }

        private void CaptureAnchors()
        {
            _anchorCount = 0;
            if (scrollRect == null || scrollRect.viewport == null) return;
            Rect viewport = scrollRect.viewport.rect;
            foreach (var row in rows)
            {
                if (row == null || !row.gameObject.activeInHierarchy || row.EntryId < 0) continue;
                var rect = (RectTransform)row.transform;
                rect.GetWorldCorners(_corners);
                float top = scrollRect.viewport.InverseTransformPoint(_corners[1]).y;
                float bottom = scrollRect.viewport.InverseTransformPoint(_corners[0]).y;
                if (top <= viewport.yMin || bottom >= viewport.yMax) continue;
                _anchorIds[_anchorCount] = row.EntryId;
                _anchorPositions[_anchorCount++] = top;
                if (_anchorCount == _anchorIds.Length) break;
            }
        }

        private void RestoreAnchor()
        {
            if (content == null || scrollRect == null || scrollRect.viewport == null) return;
            bool restored = false;
            for (int i = 0; i < _anchorCount && !restored; i++)
                foreach (var row in rows)
                    if (row != null && row.EntryId == _anchorIds[i])
                    {
                        ((RectTransform)row.transform).GetWorldCorners(_corners);
                        float top = scrollRect.viewport.InverseTransformPoint(_corners[1]).y;
                        content.anchoredPosition += new Vector2(0, _anchorPositions[i] - top);
                        restored = true;
                        break;
                    }
            float hidden = Mathf.Max(0, content.rect.height - scrollRect.viewport.rect.height);
            var position = content.anchoredPosition;
            position.y = Mathf.Clamp(position.y, 0, hidden);
            content.anchoredPosition = position;
        }

        private void RevealExpanded()
        {
            if (_expandedId < 0 || scrollRect == null || content == null || scrollRect.viewport == null) return;
            CombatLogRowView selected = null;
            foreach (var row in rows) if (row != null && row.EntryId == _expandedId) { selected = row; break; }
            if (selected == null || selected.DetailRoot == null) return;
            CancelScrollReveal(null);
            Canvas.ForceUpdateCanvases();
            var viewport = scrollRect.viewport;
            selected.DetailRoot.GetWorldCorners(_corners);
            float bottom = viewport.InverseTransformPoint(_corners[0]).y;
            float top = viewport.InverseTransformPoint(_corners[1]).y;
            float delta = 0f;
            if (top - bottom > viewport.rect.height - 16f)
                delta = viewport.rect.yMax - 8f - top;
            else if (bottom < viewport.rect.yMin + 8f)
                delta = viewport.rect.yMin + 8f - bottom;
            float hidden = Mathf.Max(0f, content.rect.height - viewport.rect.height);
            if (hidden <= 0f || Mathf.Abs(delta) < 0.5f) return;
            float targetY = Mathf.Clamp(content.anchoredPosition.y + delta, 0f, hidden);
            float target = 1f - targetY / hidden;
            scrollRect.StopMovement();
            if (revealDuration <= 0f) { scrollRect.verticalNormalizedPosition = target; return; }
            _scrollReveal = DOTween.To(() => scrollRect.verticalNormalizedPosition,
                value => scrollRect.verticalNormalizedPosition = value, target, revealDuration)
                .SetEase(Ease.OutQuad).SetUpdate(true).OnComplete(() => _scrollReveal = null);
        }

        private void RenderRows()
        {
            if (scrollRect != null) scrollRect.StopMovement();
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                CombatLogEntry entry = i < _displayedCount ? _displayed[i] : null;
                rows[i].Display(entry, entry != null && entry.Id == _expandedId);
            }
            if (emptyLabel != null) emptyLabel.gameObject.SetActive(_displayedCount == 0);
            if (content != null) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            Canvas.ForceUpdateCanvases();
        }
    }
}
