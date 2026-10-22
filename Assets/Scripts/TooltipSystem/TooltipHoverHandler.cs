using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

namespace TooltipSystem
{
    public class TooltipHoverHandler : MonoBehaviour
    {
        [Inject(Optional = true)] [SerializeField] private TooltipUI tooltipUI;
        [SerializeField] private MonoBehaviour tooltipSource;

        private ITooltipDescriptionProvider tooltipDescriptionProvider;
        private bool pendingHoverDisplay;

        private void Awake()
        {
            ResolveTooltipUI();
            tooltipDescriptionProvider = ResolveTooltipDescriptionProvider();
        }

        private void OnMouseEnter()
        {
            pendingHoverDisplay = true;
            TryDisplayTooltip();
        }

        private void OnMouseOver()
        {
            if (pendingHoverDisplay)
            {
                TryDisplayTooltip();
            }
        }

        private void TryDisplayTooltip()
        {
            ResolveTooltipUI();
            if (tooltipUI == null || tooltipDescriptionProvider == null)
            {
                return;
            }

            if (tooltipUI.IsTooltipOwner(this))
            {
                pendingHoverDisplay = false;
                return;
            }

            if (IsPointerOverUI())
            {
                return;
            }

            tooltipUI.DisplayTooltip(this, tooltipDescriptionProvider, transform.position);
            pendingHoverDisplay = false;
        }

        private void OnMouseExit()
        {
            pendingHoverDisplay = false;
            ResolveTooltipUI();
            tooltipUI?.RequestHideTooltip(this);
        }

        private void OnDisable()
        {
            pendingHoverDisplay = false;
            ResolveTooltipUI();
            tooltipUI?.HideTooltip(this);
        }

        private ITooltipDescriptionProvider ResolveTooltipDescriptionProvider()
        {
            return TooltipDescriptionProviderResolver.Resolve(gameObject, tooltipSource);
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private void ResolveTooltipUI()
        {
            if (tooltipUI != null)
                return;

            tooltipUI = FindAnyObjectByType<TooltipUI>(FindObjectsInactive.Include);
        }
    }
}
