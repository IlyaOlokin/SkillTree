using System.Collections.Generic;
using CurrencySystem;
using DG.Tweening;
using InventorySystem;
using ShopSystem;
using TooltipSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    public sealed class ShopSlotUI : MonoBehaviour, ITooltipDescriptionProvider, IPointerClickHandler
    {
        [Header("View")]
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text stockText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private CanvasGroup dimGroup;
        [SerializeField] [Range(0f, 1f)] private float soldOutAlpha = 0.35f;
        [SerializeField] private Color affordablePriceColor = new Color(0.95f, 0.79f, 0.48f, 1f);
        [SerializeField] private Color unaffordablePriceColor = new Color(0.86f, 0.43f, 0.31f, 1f);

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

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnDisable()
        {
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

            ResolveReferences();
            Refresh();
        }

        public void Refresh()
        {
            bool hasItem = _previewItem != null && !_previewItem.IsEmpty;
            int remainingStock = _shopService != null ? _shopService.GetRemainingStock(_shop, _entry) : 0;
            bool soldOut = remainingStock == 0;

            if (iconImage != null)
            {
                iconImage.enabled = hasItem && _previewItem.Icon != null;
                iconImage.sprite = hasItem ? _previewItem.Icon : null;
            }

            if (priceText != null)
            {
                priceText.text = _entry != null ? _entry.Price.ToString() : string.Empty;
                bool canAfford = _entry == null || _wallet == null || _wallet.CanSpendGold(_entry.Price);
                priceText.color = canAfford ? affordablePriceColor : unaffordablePriceColor;
            }

            if (stockText != null)
            {
                stockText.gameObject.SetActive(_entry != null);
                stockText.text = _entry == null
                    ? string.Empty
                    : _entry.HasLimitedStock ? remainingStock.ToString() : "\u221e";
            }

            if (dimGroup != null)
                dimGroup.alpha = soldOut ? Mathf.Clamp01(soldOutAlpha) : 1f;
        }

        public void PlayPurchaseFailure(ShopTransactionResult result)
        {
            if (!isActiveAndEnabled || result == ShopTransactionResult.Success)
                return;

            RectTransform target = result switch
            {
                ShopTransactionResult.NotEnoughGold or ShopTransactionResult.InvalidPrice =>
                    priceAttentionTarget != null ? priceAttentionTarget : priceText?.rectTransform,
                ShopTransactionResult.OutOfStock =>
                    stockAttentionTarget != null ? stockAttentionTarget : stockText?.rectTransform,
                _ => itemAttentionTarget != null ? itemAttentionTarget : iconImage?.rectTransform
            };

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                StopPurchaseFeedback();
                return;
            }

            // The card root belongs to UIHoverScaleAnimation; pulse only its authored children.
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
            return _previewItem?.GetTooltipDescriptions() ?? System.Array.Empty<string>();
        }

        private void ResolveReferences()
        {
            if (iconImage == null)
                iconImage = GetComponentInChildren<Image>(true);

            if (dimGroup == null)
                dimGroup = GetComponent<CanvasGroup>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
                return;

            _owner?.HandleBuyClicked(this);
        }
    }
}
