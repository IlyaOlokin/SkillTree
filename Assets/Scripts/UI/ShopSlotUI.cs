using System;
using System.Collections.Generic;
using CurrencySystem;
using DG.Tweening;
using InventorySystem;
using LocalizationSupport;
using ShopSystem;
using TooltipSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace UI
{
    public sealed class ShopSlotUI : MonoBehaviour, ITooltipDescriptionProvider
    {
        [Header("View")]
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TooltipLinkedText descriptionText;
        [SerializeField] private TMP_Text stockText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buyText;
        [SerializeField] private Image coinImage;
        [SerializeField] private TMP_Text shortfallText;
        [SerializeField] private CanvasGroup dimGroup;
        [SerializeField, Range(0f, 1f)] private float soldOutAlpha = 0.82f;

        [Header("Purchase feedback")]
        [SerializeField] private RectTransform priceAttentionTarget;
        [SerializeField] private RectTransform stockAttentionTarget;
        [SerializeField] private RectTransform itemAttentionTarget;
        [SerializeField, Min(0f)] private float attentionDuration = 0.28f;
        [SerializeField, Min(1f)] private float attentionScaleMultiplier = 1.1f;

        private ShopDefinition _shop;
        private ShopEntry _entry;
        private ShopWindowPresenter _owner;
        private ShopService _shopService;
        private PlayerWallet _wallet;
        private InventoryItem _previewItem;
        private Tween _attentionTween;
        private RectTransform _attentionTarget;
        private Vector3 _attentionBaseScale;

        public ShopEntry Entry => _entry;
        public bool IsSoldOut { get; private set; }

        private void OnEnable()
        {
            if (buyButton != null)
                buyButton.onClick.AddListener(HandleBuyClicked);
        }

        private void OnDisable()
        {
            if (buyButton != null)
                buyButton.onClick.RemoveListener(HandleBuyClicked);
            StopPurchaseFeedback();
        }

        private void OnDestroy()
        {
            StopPurchaseFeedback();
        }

        public void Initialize(
            ShopDefinition shop,
            ShopEntry entry,
            ShopWindowPresenter owner,
            ShopService shopService,
            PlayerWallet wallet)
        {
            StopPurchaseFeedback();
            _shop = shop;
            _entry = entry;
            _owner = owner;
            _shopService = shopService;
            _wallet = wallet;
            _previewItem = _entry?.CreateItem();

            iconImage.sprite = _previewItem?.Icon;
            iconImage.enabled = iconImage.sprite != null;
            RefreshItemText();
            Refresh();
        }

        public void RefreshItemText()
        {
            titleText.text = GetTooltipTitle();
            string description = string.Join("\n", GetTooltipDescriptions());
            descriptionText.SetText(description);
            descriptionText.gameObject.SetActive(!string.IsNullOrWhiteSpace(description));

            int amount = _previewItem?.StackCount ?? 0;
            amountText.gameObject.SetActive(amount > 1);
            amountText.text = amount > 1
                ? GameLocalization.FormatGameUI("ui.shop.amount", "[[0]] per purchase", amount)
                : string.Empty;
        }

        public void Refresh()
        {
            int remainingStock = _shopService?.GetRemainingStock(_shop, _entry) ?? 0;
            IsSoldOut = remainingStock == 0;
            int price = _entry?.Price ?? 0;
            int shortfall = Mathf.Max(0, price - (_wallet?.Gold ?? 0));
            bool canBuy = !IsSoldOut && _wallet != null && _wallet.CanSpendGold(price) &&
                _previewItem != null && !_previewItem.IsEmpty;

            stockText.gameObject.SetActive(!IsSoldOut);
            stockText.text = remainingStock < 0
                ? "∞"
                : GameLocalization.FormatGameUI("ui.shop.stock", "In stock: [[0]]", remainingStock);

            buyButton.interactable = canBuy;
            coinImage.gameObject.SetActive(!IsSoldOut);
            var culture = LocalizationSettings.HasSettings ? LocalizationSettings.SelectedLocale?.Identifier.CultureInfo : null;
            string formattedPrice = price.ToString("N0", culture);
            buyText.text = IsSoldOut
                ? GameLocalization.GetGameUI("ui.shop.soldOut", "Sold out")
                : formattedPrice;

            bool showShortfall = !IsSoldOut && shortfall > 0;
            shortfallText.gameObject.SetActive(showShortfall);
            shortfallText.text = showShortfall
                ? GameLocalization.FormatGameUI("ui.shop.shortfall", "Need [[0]] more gold",
                    shortfall.ToString("N0", culture))
                : string.Empty;
            dimGroup.alpha = IsSoldOut ? soldOutAlpha : 1f;
        }

        public void PlayPurchaseFailure(ShopTransactionResult result)
        {
            if (!isActiveAndEnabled || result == ShopTransactionResult.Success)
                return;

            RectTransform target = result switch
            {
                ShopTransactionResult.NotEnoughGold or ShopTransactionResult.InvalidPrice =>
                    priceAttentionTarget != null ? priceAttentionTarget : buyText.rectTransform,
                ShopTransactionResult.OutOfStock =>
                    stockAttentionTarget != null ? stockAttentionTarget : stockText?.rectTransform,
                _ => itemAttentionTarget != null ? itemAttentionTarget : iconImage?.rectTransform
            };

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                StopPurchaseFeedback();
                return;
            }

            // Pulse the relevant field without moving the row.
            if (_attentionTarget != target)
            {
                StopPurchaseFeedback();
                _attentionTarget = target;
                _attentionBaseScale = target.localScale;
            }
            else
            {
                // Retarget from the currently displayed scale on repeated clicks.
                _attentionTween?.Kill();
                _attentionTween = null;
            }

            if (attentionDuration <= 0f)
            {
                target.localScale = _attentionBaseScale;
                return;
            }

            _attentionTween = DOTween.Sequence()
                .Append(target.DOScale(_attentionBaseScale * attentionScaleMultiplier,
                    attentionDuration * 0.45f).SetEase(Ease.OutBack))
                .Append(target.DOScale(_attentionBaseScale,
                    attentionDuration * 0.55f).SetEase(Ease.OutSine))
                .SetUpdate(true);
        }

        public void StopPurchaseFeedback()
        {
            _attentionTween?.Kill();
            _attentionTween = null;
            if (_attentionTarget != null)
                _attentionTarget.localScale = _attentionBaseScale;
            _attentionTarget = null;
        }

        public string GetTooltipTitle()
        {
            return _previewItem?.DisplayName ?? string.Empty;
        }

        public bool ShouldShowTooltipTitle()
        {
            return !string.IsNullOrWhiteSpace(_previewItem?.DisplayName);
        }

        public IReadOnlyList<string> GetTooltipDescriptions()
        {
            return _previewItem?.GetTooltipDescriptions() ?? Array.Empty<string>();
        }

        private void HandleBuyClicked() => _owner?.HandleBuyClicked(this);
    }
}
