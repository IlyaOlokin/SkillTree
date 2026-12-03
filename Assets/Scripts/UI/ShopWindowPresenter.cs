using System.Collections.Generic;
using AudioSystem;
using Battle;
using CurrencySystem;
using LocalizationSupport;
using ShopSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Zenject;

namespace UI
{
    public sealed class ShopWindowPresenter : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] private LocationFlowController locationFlowController;

        [Header("View")]
        [SerializeField] private Transform slotsRoot;
        [SerializeField] private ShopSlotUI slotPrefab;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text purchaseStatusText;

        [Inject] private ShopService _shopService;
        [Inject] private PlayerWallet _wallet;
        [Inject] private DiContainer _container;

        private readonly List<ShopSlotUI> _slotViews = new();
        private ShopDefinition _currentShop;
        private ShopSlotUI _lastPurchasedSlot;
        private bool _localeSubscribed;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            Subscribe();
            RefreshLabels();
        }

        private void OnDisable()
        {
            Unsubscribe();
            for (int i = 0; i < _slotViews.Count; i++)
                if (_slotViews[i] != null)
                    _slotViews[i].StopPurchaseFeedback();
        }

        private void OnDestroy()
        {
            ClearSlots();
        }

        public void HandleBuyClicked(ShopSlotUI slot)
        {
            if (slot == null)
                return;

            HandleBuyClicked(slot.Entry, slot);
        }

        public void HandleBuyClicked(ShopEntry entry)
        {
            ShopSlotUI slot = _slotViews.Find(view => view != null && view.Entry == entry);
            HandleBuyClicked(entry, slot);
        }

        private void HandleBuyClicked(ShopEntry entry, ShopSlotUI slot)
        {
            if (_currentShop == null || entry == null)
                return;

            if (_shopService == null)
                return;

            if (_shopService.TryBuy(_currentShop, entry, out ShopTransactionResult result))
            {
                UiAudio.Play(UiAudio.Purchase);
                slot?.StopPurchaseFeedback();
                _lastPurchasedSlot = slot;
                RefreshPurchaseStatus();
                RefreshAll();
                return;
            }

            UiAudio.Play(UiAudio.Reject);
            RefreshAll();
            slot?.PlayPurchaseFailure(result);
        }

        private void HandleShopEntered(LocationDefinition location)
        {
            _currentShop = location != null && location.IsShop ? location.ShopDefinition : null;
            _lastPurchasedSlot = null;
            RefreshLabels();
            RebuildSlots();
            RefreshAll();

            var scroll = slotsRoot != null ? slotsRoot.GetComponentInParent<ScrollRect>() : null;
            if (scroll != null)
            {
                scroll.StopMovement();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)slotsRoot);
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        private void RebuildSlots()
        {
            ClearSlots();

            if (_currentShop == null || _currentShop.Entries == null || slotPrefab == null || slotsRoot == null)
                return;

            IReadOnlyList<ShopEntry> entries = _currentShop.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                ShopEntry entry = entries[i];
                if (entry == null)
                    continue;

                ShopSlotUI slotView = _container != null
                    ? _container.InstantiatePrefabForComponent<ShopSlotUI>(slotPrefab, slotsRoot)
                    : Instantiate(slotPrefab, slotsRoot);

                slotView.Initialize(_currentShop, entry, this, _shopService, _wallet);
                _slotViews.Add(slotView);
            }
        }

        private void RefreshAll()
        {
            for (int i = 0; i < _slotViews.Count; i++)
            {
                if (_slotViews[i] != null)
                    _slotViews[i].Refresh();
            }

            int siblingIndex = 0;
            PlaceSlots(soldOut: false, ref siblingIndex);
            PlaceSlots(soldOut: true, ref siblingIndex);
        }

        private void PlaceSlots(bool soldOut, ref int siblingIndex)
        {
            foreach (ShopSlotUI slot in _slotViews)
            {
                if (slot == null || slot.IsSoldOut != soldOut)
                    continue;

                if (slot.transform.GetSiblingIndex() != siblingIndex)
                    slot.transform.SetSiblingIndex(siblingIndex);
                siblingIndex++;
            }
        }

        private void ClearSlots()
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

        private void ResolveReferences()
        {
            if (locationFlowController == null)
                locationFlowController = FindAnyObjectByType<LocationFlowController>(FindObjectsInactive.Include);
        }

        private void Subscribe()
        {
            if (locationFlowController != null)
                locationFlowController.OnShopEntered += HandleShopEntered;

            if (_shopService != null)
                _shopService.OnShopPurchasesChanged += RefreshAll;

            if (_wallet != null)
                _wallet.OnGoldChanged += HandleGoldChanged;

            if (LocalizationSettings.HasSettings)
            {
                LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
                _localeSubscribed = true;
            }
        }

        private void Unsubscribe()
        {
            if (locationFlowController != null)
                locationFlowController.OnShopEntered -= HandleShopEntered;

            if (_shopService != null)
                _shopService.OnShopPurchasesChanged -= RefreshAll;

            if (_wallet != null)
                _wallet.OnGoldChanged -= HandleGoldChanged;

            if (_localeSubscribed)
            {
                LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
                _localeSubscribed = false;
            }
        }

        private void HandleGoldChanged(int _)
        {
            RefreshAll();
        }

        private void HandleLocaleChanged(Locale _)
        {
            RefreshLabels();
            foreach (ShopSlotUI slot in _slotViews)
                if (slot != null)
                    slot.RefreshItemText();
            RefreshAll();
        }

        private void RefreshLabels()
        {
            if (titleText != null)
                titleText.text = GameLocalization.GetGameUI("ui.shop.title", "Shop");
            RefreshPurchaseStatus();
        }

        private void RefreshPurchaseStatus()
        {
            if (purchaseStatusText != null)
                purchaseStatusText.text = _lastPurchasedSlot != null
                    ? GameLocalization.FormatGameUI("ui.shop.purchased", "Purchased · [[0]]",
                        _lastPurchasedSlot.GetTooltipTitle())
                    : string.Empty;
        }
    }
}
