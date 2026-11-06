using System.Collections.Generic;
using InventorySystem;
using TooltipSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

namespace UI
{
    public class InventorySlotUI : MonoBehaviour, ITooltipDescriptionProvider, IPointerClickHandler, IPointerEnterHandler
    {
        [Header("View")]
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text stackCountText;
        [SerializeField] private GameObject selectionHighlight;
        [SerializeField] private GameObject emptyState;
        [SerializeField] private GameObject newItemIndicator;

        [Inject] private TooltipUI _tooltipUI;
        [Inject] private GemPlacementService _placement;

        private int _slotIndex = -1;
        private InventoryItem _item;
        private InventoryWindowPresenter _owner;

        public int SlotIndex => _slotIndex;

        private void OnDestroy()
        {
            _tooltipUI?.HideTooltip(this);
        }

        public void Initialize(int slotIndex, InventoryWindowPresenter owner)
        {
            _slotIndex = slotIndex;
            _owner = owner;
        }

        public void Refresh(InventoryItem item, bool isSelected)
        {
            _item = item;

            if (iconImage != null)
            {
                iconImage.enabled = item?.Icon != null;
                iconImage.sprite = item?.Icon;
            }

            if (stackCountText != null)
            {
                int stackCount = item?.StackCount ?? 0;
                bool reserved = _placement != null && _placement.IsReserved(item);
                bool shouldShowStackCount = reserved || stackCount > 1;
                stackCountText.gameObject.SetActive(shouldShowStackCount);
                stackCountText.text = reserved ? "…" : shouldShowStackCount ? stackCount.ToString() : string.Empty;
            }

            if (selectionHighlight != null)
                selectionHighlight.SetActive(isSelected);

            if (emptyState != null)
                emptyState.SetActive(item == null || item.IsEmpty);

            RefreshNewItemIndicator();
        }

        public void RefreshNewItemIndicator()
        {
            if (newItemIndicator != null)
                newItemIndicator.SetActive(_item != null && _item.IsNew);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _owner?.HandleSlotHovered(_slotIndex);
        }

        public IReadOnlyList<string> GetTooltipDescriptions()
        {
            if (_placement != null && _placement.IsReserved(_item))
            {
                List<string> descriptions = new(_item.GetTooltipDescriptions());
                descriptions.Add(LocalizationSupport.GameLocalization.Get("gem.bridge.reserved", "This gem is being placed. Choose the second socket or right-click to cancel."));
                return descriptions;
            }
            return _item?.GetTooltipDescriptions() ?? System.Array.Empty<string>();
        }

        public string GetTooltipTitle()
        {
            return _item?.DisplayName ?? string.Empty;
        }

        public bool ShouldShowTooltipTitle()
        {
            return !string.IsNullOrWhiteSpace(_item?.DisplayName);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _owner?.HandleSlotClicked(_slotIndex);
                return;
            }

            if (eventData.button == PointerEventData.InputButton.Right)
                _owner?.HandleSlotRightClicked(_slotIndex);
        }
    }
}
