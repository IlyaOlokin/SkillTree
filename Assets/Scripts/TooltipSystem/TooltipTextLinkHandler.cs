using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TooltipSystem
{
    [RequireComponent(typeof(TMP_Text))]
    public class TooltipTextLinkHandler : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
    {
        private TMP_Text textComponent;
        private string currentHoveredLinkId;
        private TooltipUI tooltipUI;
        private int sourceWindowId;
        private bool showAsRootTooltip;
        private bool pointerInside;
        private bool wasAltHeld;
        private TooltipCanvasTarget canvasTarget = TooltipCanvasTarget.SkillTree;

        private void Awake()
        {
            textComponent = GetComponent<TMP_Text>();
            textComponent.raycastTarget = true;
        }

        public void Initialize(
            TooltipUI ownerTooltipUI,
            int level,
            bool useRootTooltip = false,
            TooltipCanvasTarget targetCanvas = TooltipCanvasTarget.SkillTree)
        {
            TooltipWindow ownerWindow = GetComponentInParent<TooltipWindow>();
            bool retainPointerInside = pointerInside && isActiveAndEnabled
                && tooltipUI == ownerTooltipUI && sourceWindowId == level
                && showAsRootTooltip == useRootTooltip
                && (ownerWindow == null || !ownerWindow.IsHiding);
            tooltipUI = ownerTooltipUI;
            sourceWindowId = level;
            showAsRootTooltip = useRootTooltip;
            canvasTarget = targetCanvas;
            currentHoveredLinkId = null;
            pointerInside = retainPointerInside;
            wasAltHeld = false;
        }

        private void Update()
        {
            if (showAsRootTooltip)
            {
                return;
            }

            bool altHeld = IsAltHeld();
            if (altHeld == wasAltHeld)
            {
                return;
            }

            wasAltHeld = altHeld;
            currentHoveredLinkId = null;
            if (altHeld && pointerInside)
            {
                TryLogHoveredLink(Input.mousePosition);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            TryLogHoveredLink(eventData.position);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            pointerInside = true;
            TryLogHoveredLink(eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            if (showAsRootTooltip)
            {
                HideCurrentTooltip();
            }

            currentHoveredLinkId = null;
        }

        private void OnDisable()
        {
            if (showAsRootTooltip)
            {
                ResolveTooltipUI();
                tooltipUI?.HideTooltip(this);
            }

            currentHoveredLinkId = null;
            pointerInside = false;
            wasAltHeld = false;
        }

        private void TryLogHoveredLink(Vector2 screenPosition)
        {
            if (!showAsRootTooltip && !IsAltHeld())
            {
                currentHoveredLinkId = null;
                return;
            }

            ResolveTooltipUI();
            Camera eventCamera = GetEventCamera();
            int linkIndex = TMP_TextUtilities.FindIntersectingLink(textComponent, screenPosition, eventCamera);
            if (linkIndex < 0)
            {
                if (showAsRootTooltip)
                {
                    HideCurrentTooltip();
                }

                currentHoveredLinkId = null;
                return;
            }

            TMP_LinkInfo linkInfo = textComponent.textInfo.linkInfo[linkIndex];
            string linkId = linkInfo.GetLinkID();
            if (string.IsNullOrEmpty(linkId) || linkId == currentHoveredLinkId)
            {
                return;
            }

            currentHoveredLinkId = linkId;
            if (showAsRootTooltip)
            {
                tooltipUI?.DisplayLinkedTooltipAsRoot(this, linkId, screenPosition, canvasTarget);
                return;
            }

            tooltipUI?.DisplayLinkedTooltip(sourceWindowId, linkId, screenPosition);
        }

        private static bool IsAltHeld()
        {
            return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        }

        private Camera GetEventCamera()
        {
            Canvas canvas = textComponent.canvas;
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return null;
            }

            return canvas.worldCamera;
        }

        private void HideCurrentTooltip()
        {
            if (!showAsRootTooltip || tooltipUI == null || string.IsNullOrEmpty(currentHoveredLinkId))
            {
                return;
            }

            tooltipUI.RequestHideTooltip(this);
        }

        private void ResolveTooltipUI()
        {
            if (tooltipUI != null)
            {
                return;
            }

            tooltipUI = FindAnyObjectByType<TooltipUI>(FindObjectsInactive.Include);
        }
    }
}
