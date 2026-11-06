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
    public class InventorySlotUI : MonoBehaviour, ITooltipDescriptionProvider, IPointerClickHandler,
        IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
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
        private bool _isReserved;
        private bool _pointerInside;
        private bool _needsPointerMotion;
        private Vector2 _lastPointerPosition;

        public int SlotIndex => _slotIndex;

        private void OnDestroy()
        {
            _tooltipUI?.HideTooltip(this);
        }

        private void OnDisable()
        {
            _pointerInside = false;
            _needsPointerMotion = false;
            _tooltipUI?.HideTooltip(this);
        }

        public void Initialize(int slotIndex, InventoryWindowPresenter owner)
        {
            _slotIndex = slotIndex;
            _owner = owner;
        }

        public void Refresh(InventoryItem item, bool isSelected, long? totalStackCount = null,
            bool? hasNewItems = null, bool? isReserved = null)
        {
            if (_pointerInside && (_item?.ItemDefinition != item?.ItemDefinition || _item?.ItemType != item?.ItemType))
                _needsPointerMotion = true;
            _item = item;
            _isReserved = isReserved ?? (_placement != null && _placement.IsReserved(item));

            if (iconImage != null)
            {
                iconImage.enabled = item?.Icon != null;
                iconImage.sprite = item?.Icon;
            }

            if (stackCountText != null)
            {
                long stackCount = totalStackCount ?? item?.StackCount ?? 0;
                bool shouldShowStackCount = _isReserved || stackCount > 1;
                stackCountText.gameObject.SetActive(shouldShowStackCount);
                stackCountText.text = _isReserved ? "…" : shouldShowStackCount ? stackCount.ToString() : string.Empty;
            }

            if (selectionHighlight != null)
                selectionHighlight.SetActive(isSelected);

            if (emptyState != null)
                emptyState.SetActive(item == null || item.IsEmpty);

            RefreshNewItemIndicator(hasNewItems);
        }

        public void RefreshNewItemIndicator(bool? hasNewItems = null)
        {
            if (newItemIndicator != null)
                newItemIndicator.SetActive(hasNewItems ?? (_item?.IsNew == true));
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _pointerInside = true;
            _lastPointerPosition = eventData?.position ?? Vector2.zero;
            _needsPointerMotion = eventData != null && eventData.delta.sqrMagnitude <= 0f;
            if (!_needsPointerMotion) _owner?.HandleSlotHovered(_slotIndex);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pointerInside = false;
            _needsPointerMotion = false;
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (!_pointerInside || !_needsPointerMotion || eventData == null) return;
            bool moved = (eventData.position - _lastPointerPosition).sqrMagnitude > 0f;
            _lastPointerPosition = eventData.position;
            if (!moved) return;
            _needsPointerMotion = false;
            _owner?.HandleSlotHovered(_slotIndex);
        }

        public IReadOnlyList<string> GetTooltipDescriptions()
        {
            if (_isReserved && _item != null)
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
