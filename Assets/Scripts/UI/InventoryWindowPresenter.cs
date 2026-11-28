using AudioSystem;
using System.Collections.Generic;
using InventorySystem;
using Items;
using LocalizationSupport;
using TMPro;
using TooltipSystem;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using Zenject;

namespace UI
{
    public class InventoryWindowPresenter : MonoBehaviour
    {
        [SerializeField] private Transform slotsRoot;
        [SerializeField] private InventorySlotUI slotPrefab;

        [Header("Gallery")]
        [SerializeField] private RectTransform windowRect;
        [SerializeField] private RectTransform viewportRect;
        [SerializeField] private UnityEngine.UI.ScrollRect scrollRect;
        [SerializeField] private UnityEngine.UI.GridLayoutGroup gridLayout;
        [SerializeField, Min(1)] private int maxVisibleRows = 6;
        [SerializeField, Min(0f)] private float verticalChromeHeight = 92f;
        [SerializeField, Min(0f)] private float emptyViewportHeight = 44f;
        [SerializeField] private TMP_Text itemCountText;
        [SerializeField] private GameObject emptyState;
        [SerializeField] private TMP_Text emptyStateText;
        [SerializeField] private UnityEngine.UI.Button closeButton;

        [Header("Type filters")]
        [SerializeField] private UnityEngine.UI.Button allFilterButton;
        [SerializeField] private UnityEngine.UI.Button gemsFilterButton;
        [SerializeField] private UnityEngine.UI.Button itemsFilterButton;
        [SerializeField] private TMP_Text allFilterText;
        [SerializeField] private TMP_Text gemsFilterText;
        [SerializeField] private TMP_Text itemsFilterText;
        [SerializeField] private GameObject allFilterHighlight;
        [SerializeField] private GameObject gemsFilterHighlight;
        [SerializeField] private GameObject itemsFilterHighlight;

        [Inject] private PlayerInventory _playerInventory;
        [Inject] private GemPlacementService _gemPlacementService;
        [Inject] private InventoryItemUseService _itemUseService;
        [Inject] private InventorySelectionState _selectionState;
        [Inject] private DiContainer _container;
        [Inject] private TooltipUI _tooltipUI;

        private readonly List<InventorySlotUI> _slotViews = new();
        private readonly List<ItemGroup> _allGroups = new();
        private readonly List<ItemGroup> _displayedGroups = new();
        private InventoryFilter _filter;
        private bool _started;
        private bool _localeSubscribed;
        private bool _markingGroupSeen;

        private enum InventoryFilter { All, Gems, Items }

        private sealed class ItemGroup
        {
            public InventoryItemType ItemType;
            public readonly List<int> SlotIndices = new();
            public int RepresentativeSlot;
            public long Quantity;
            public bool IsSelected;
            public bool IsReserved;
        }

        private void OnEnable()
        {
            if (LocalizationSettings.HasSettings)
            {
                LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
                _localeSubscribed = true;
            }
            if (_started) RefreshAll();
        }

        private void OnDisable()
        {
            if (_localeSubscribed)
            {
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
                _localeSubscribed = false;
            }
        }

        private void Start()
        {
            _started = true;
            if (allFilterButton != null) allFilterButton.onClick.AddListener(ShowAll);
            if (gemsFilterButton != null) gemsFilterButton.onClick.AddListener(ShowGems);
            if (itemsFilterButton != null) itemsFilterButton.onClick.AddListener(ShowItems);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (_gemPlacementService != null) _gemPlacementService.OnPlacementChanged += RefreshAll;
            RebuildSlots();

            if (_playerInventory != null)
            {
                _playerInventory.OnInventoryChanged += RefreshAll;
                _playerInventory.OnNewItemsChanged += RefreshNewItemIndicators;
            }

            if (_selectionState != null)
                _selectionState.OnSelectionChanged += RefreshAll;
        }

        private void OnDestroy()
        {
            if (allFilterButton != null) allFilterButton.onClick.RemoveListener(ShowAll);
            if (gemsFilterButton != null) gemsFilterButton.onClick.RemoveListener(ShowGems);
            if (itemsFilterButton != null) itemsFilterButton.onClick.RemoveListener(ShowItems);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (_gemPlacementService != null) _gemPlacementService.OnPlacementChanged -= RefreshAll;
            if (_playerInventory != null)
            {
                _playerInventory.OnInventoryChanged -= RefreshAll;
                _playerInventory.OnNewItemsChanged -= RefreshNewItemIndicators;
            }

            if (_selectionState != null)
                _selectionState.OnSelectionChanged -= RefreshAll;
        }

        public void HandleSlotHovered(int slotIndex)
        {
            ItemGroup group = FindDisplayedGroup(slotIndex);
            if (_playerInventory == null || group == null) return;
            _markingGroupSeen = true;
            try
            {
                for (int i = 0; i < group.SlotIndices.Count; i++)
                    _playerInventory.MarkItemSeen(group.SlotIndices[i]);
            }
            finally
            {
                _markingGroupSeen = false;
                RefreshNewItemIndicators();
            }
        }

        private void RefreshNewItemIndicators()
        {
            if (_markingGroupSeen) return;
            for (int i = 0; i < _slotViews.Count && i < _displayedGroups.Count; i++)
                _slotViews[i].RefreshNewItemIndicator(HasNewItems(_displayedGroups[i]));
        }

        private void ShowAll() => SetFilter(InventoryFilter.All);
        private void ShowGems() => SetFilter(InventoryFilter.Gems);
        private void ShowItems() => SetFilter(InventoryFilter.Items);
        public void Close()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            UiAudio.Play(UiAudio.Close);
        }
        private void HandleLocaleChanged(Locale _) => RefreshLabels();

        private void SetFilter(InventoryFilter filter)
        {
            if (_filter == filter) return;
            _filter = filter;
            UiAudio.Play(UiAudio.Click);
            RefreshAll();
            if (scrollRect != null)
            {
                scrollRect.StopMovement();
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        public void HandleSlotClicked(int slotIndex)
        {
            InventoryItem item = _playerInventory != null ? _playerInventory.PeekItem(slotIndex) : null;
            if (item == null || item.IsEmpty)
                return;

            if (item.ItemType == InventoryItemType.Gem || item.CanBeUsedOnNode)
            {
                if (_gemPlacementService == null) return;
                bool wasSelected = _gemPlacementService.SelectionState.IsSelected(slotIndex);
                _gemPlacementService.ToggleSlotSelection(slotIndex);
                if (wasSelected)
                    UiAudio.Play(UiAudio.Close);
                else if (_gemPlacementService.SelectionState.IsSelected(slotIndex))
                    UiAudio.Play(UiAudio.Select);
                return;
            }

            _gemPlacementService?.CancelPendingBridge();
            if (_itemUseService == null || !item.CanBeUsed) return;
            ItemDefinition itemDefinition = item.ItemDefinition;
            if (_itemUseService.TryUseItem(slotIndex))
            {
                UiAudio.PlayItemUse(itemDefinition);
                _tooltipUI?.RefreshCurrentTooltip();
            }
            else
                UiAudio.Play(UiAudio.Reject);
        }

        public void HandleSlotRightClicked(int slotIndex)
        {
            if (_gemPlacementService != null && _gemPlacementService.TryCancelPlacementInput()) return;
            if (_selectionState == null || !_selectionState.HasSelectedItem)
                return;

            _gemPlacementService?.CancelSelectionFromInput();
        }

        public void RefreshAll()
        {
            if (_playerInventory == null)
                return;

            BuildItemGroups();
            EnsureSlotCount(_displayedGroups.Count);

            for (int i = 0; i < _displayedGroups.Count && i < _slotViews.Count; i++)
            {
                ItemGroup group = _displayedGroups[i];
                int slotIndex = group.RepresentativeSlot;
                InventoryItem item = _playerInventory.PeekItem(slotIndex);
                _slotViews[i].Initialize(slotIndex, this);
                _slotViews[i].Refresh(item, group.IsSelected, group.Quantity, HasNewItems(group), group.IsReserved);
            }

            RefreshLabels();
            RefreshLayout();
            _tooltipUI?.RefreshCurrentTooltip();
        }

        private void RefreshLabels()
        {
            int gems = 0;
            for (int i = 0; i < _allGroups.Count; i++)
                if (_allGroups[i].ItemType == InventoryItemType.Gem) gems++;

            if (allFilterText != null)
                allFilterText.text = $"{GameLocalization.GetGameUI("inventory.filter.all", "All")} {_allGroups.Count}";
            if (gemsFilterText != null)
                gemsFilterText.text = $"{GameLocalization.GetGameUI("inventory.filter.gems", "Gems")} {gems}";
            if (itemsFilterText != null)
                itemsFilterText.text = $"{GameLocalization.GetGameUI("inventory.filter.items", "Items")} {_allGroups.Count - gems}";
            if (itemCountText != null) itemCountText.text = _displayedGroups.Count.ToString();
            if (allFilterHighlight != null) allFilterHighlight.SetActive(_filter == InventoryFilter.All);
            if (gemsFilterHighlight != null) gemsFilterHighlight.SetActive(_filter == InventoryFilter.Gems);
            if (itemsFilterHighlight != null) itemsFilterHighlight.SetActive(_filter == InventoryFilter.Items);
            if (emptyState != null) emptyState.SetActive(_displayedGroups.Count == 0);
            if (emptyStateText != null)
                emptyStateText.text = _allGroups.Count == 0
                    ? GameLocalization.GetGameUI("inventory.empty", "No items")
                    : GameLocalization.GetGameUI("inventory.filter.empty", "No items of this type");
        }

        private void RefreshLayout()
        {
            if (gridLayout == null || windowRect == null) return;
            int columns = Mathf.Max(1, gridLayout.constraintCount);
            int rows = Mathf.CeilToInt(_displayedGroups.Count / (float)columns);
            float contentHeight = gridLayout.padding.vertical + rows * gridLayout.cellSize.y
                + Mathf.Max(0, rows - 1) * gridLayout.spacing.y;
            int visibleRows = Mathf.Max(1, maxVisibleRows);
            float maxHeight = gridLayout.padding.vertical + visibleRows * gridLayout.cellSize.y
                + (visibleRows - 1) * gridLayout.spacing.y;
            float viewportHeight = rows == 0 ? emptyViewportHeight : Mathf.Min(contentHeight, maxHeight);
            windowRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, verticalChromeHeight + viewportHeight);
            if (slotsRoot is RectTransform content)
            {
                content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            }
            if (viewportRect != null)
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(viewportRect);
            if (scrollRect != null)
            {
                bool canScroll = contentHeight > viewportHeight;
                scrollRect.vertical = canScroll;
                if (scrollRect.verticalScrollbar != null)
                    scrollRect.verticalScrollbar.gameObject.SetActive(canScroll);
                if (!canScroll)
                {
                    scrollRect.StopMovement();
                    scrollRect.verticalNormalizedPosition = 1f;
                }
            }
        }

        public void RebuildSlots()
        {
            ClearSlotViews();
            RefreshAll();
        }

        private void EnsureSlotCount(int targetCount)
        {
            if (_playerInventory == null || slotPrefab == null || slotsRoot == null)
                return;

            while (_slotViews.Count < targetCount)
            {
                InventorySlotUI slotView = _container.InstantiatePrefabForComponent<InventorySlotUI>(slotPrefab, slotsRoot);
                slotView.Initialize(_slotViews.Count, this);
                _slotViews.Add(slotView);
            }

            for (int i = _slotViews.Count - 1; i >= targetCount; i--)
            {
                if (_slotViews[i] != null)
                {
                    _slotViews[i].gameObject.SetActive(false);
                    Destroy(_slotViews[i].gameObject);
                }

                _slotViews.RemoveAt(i);
            }
        }

        private void BuildItemGroups()
        {
            _allGroups.Clear();
            _displayedGroups.Clear();
            Dictionary<(InventoryItemType, ItemDefinition), ItemGroup> byDefinition = new();

            for (int i = 0; i < _playerInventory.Slots.Count; i++)
            {
                InventoryItem item = _playerInventory.PeekItem(i);
                if (item == null || item.IsEmpty) continue;
                var key = (item.ItemType, item.ItemDefinition);
                ItemGroup group = null;
                if (item.ItemDefinition != null) byDefinition.TryGetValue(key, out group);
                if (group == null)
                {
                    group = new ItemGroup { ItemType = item.ItemType, RepresentativeSlot = i };
                    if (item.ItemDefinition != null) byDefinition.Add(key, group);
                    _allGroups.Add(group);
                }

                group.SlotIndices.Add(i);
                group.Quantity += item.StackCount;
                bool selected = _selectionState != null && _selectionState.IsSelected(i);
                bool reserved = _gemPlacementService != null && _gemPlacementService.IsReserved(item);
                if (selected || (reserved && !group.IsSelected)) group.RepresentativeSlot = i;
                group.IsSelected |= selected;
                group.IsReserved |= reserved;
            }

            for (int i = 0; i < _allGroups.Count; i++)
            {
                ItemGroup group = _allGroups[i];
                if (_filter == InventoryFilter.All
                    || (_filter == InventoryFilter.Gems && group.ItemType == InventoryItemType.Gem)
                    || (_filter == InventoryFilter.Items && group.ItemType != InventoryItemType.Gem))
                    _displayedGroups.Add(group);
            }
        }

        private ItemGroup FindDisplayedGroup(int representativeSlot)
        {
            for (int i = 0; i < _displayedGroups.Count; i++)
                if (_displayedGroups[i].RepresentativeSlot == representativeSlot) return _displayedGroups[i];
            return null;
        }

        private bool HasNewItems(ItemGroup group)
        {
            for (int i = 0; i < group.SlotIndices.Count; i++)
                if (_playerInventory.PeekItem(group.SlotIndices[i])?.IsNew == true) return true;
            return false;
        }

        private void ClearSlotViews()
        {
            for (int i = _slotViews.Count - 1; i >= 0; i--)
            {
                if (_slotViews[i] != null)
                {
                    _slotViews[i].gameObject.SetActive(false);
                    Destroy(_slotViews[i].gameObject);
                }
            }

            _slotViews.Clear();
        }
    }
}
