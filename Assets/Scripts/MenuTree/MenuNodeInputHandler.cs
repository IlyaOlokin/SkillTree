using AudioSystem;
using TooltipSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace MenuTree
{
    [RequireComponent(typeof(MenuNode))]
    public class MenuNodeInputHandler : MonoBehaviour
    {
        [SerializeField] private MenuNode node;
        [SerializeField] private MenuTreeController treeController;
        [SerializeField] private MenuTreeCameraController cameraController;
        [SerializeField] private TooltipUI tooltipUI;
        private bool pendingHoverDisplay;

        private void Awake()
        {
            if (node == null)
                node = GetComponent<MenuNode>();

            if (cameraController == null)
                ResolveCameraController();

            if (tooltipUI == null)
                tooltipUI = FindAnyObjectByType<TooltipUI>(FindObjectsInactive.Include);
        }

        private void OnMouseOver()
        {
            ResolveTreeController();
            if (pendingHoverDisplay)
            {
                TryDisplayTooltip();
            }

            if (IsPointerOverUI() || node == null || treeController == null)
                return;

            if (Input.GetMouseButtonDown(0))
            {
                TryAllocate();
            }
            else if (Input.GetMouseButtonDown(1))
            {
                TryDeallocate();
            }
        }

        private void TryDeallocate()
        {
            if (IsInteractionLocked())
                return;

            if (treeController.TryDeallocateNode(node))
            {
                UiAudio.PlayAtNode(UiAudio.NodeDeallocation, node.transform.position);
                if (HasVisibleTooltip())
                    tooltipUI?.RefreshCurrentTooltip();
                else
                    tooltipUI?.HideTooltip(this);
            }
        }

        private void TryAllocate()
        {
            if (IsInteractionLocked())
                return;

            if (treeController.TryAllocateNode(node))
            {
                UiAudio.PlayAtNode(UiAudio.NodeClick, node.transform.position);
                if (HasVisibleTooltip())
                    tooltipUI?.RefreshCurrentTooltip();
                else
                    tooltipUI?.HideTooltip(this);
            }
        }

        private void OnMouseEnter()
        {
            ResolveTreeController();
            pendingHoverDisplay = true;
            TryDisplayTooltip();
        }

        private void TryDisplayTooltip()
        {
            if (node == null || tooltipUI == null)
                return;

            if (tooltipUI.IsTooltipOwner(this))
            {
                pendingHoverDisplay = false;
                return;
            }

            if (IsPointerOverUI())
                return;

            pendingHoverDisplay = false;
            if (!HasVisibleTooltip())
                return;

            tooltipUI.DisplayTooltip(this, node, transform.position);
        }

        private void OnMouseExit()
        {
            pendingHoverDisplay = false;
            tooltipUI?.RequestHideTooltip(this);
        }

        private void OnDisable()
        {
            pendingHoverDisplay = false;
            tooltipUI?.HideTooltip(this);
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private bool IsInteractionLocked()
        {
            return cameraController != null && cameraController.IsFocusing;
        }

        private void ResolveCameraController()
        {
            MenuTreeCameraController[] controllers =
                FindObjectsByType<MenuTreeCameraController>(FindObjectsInactive.Include);
            if (controllers.Length == 1)
                cameraController = controllers[0];
        }

        private void ResolveTreeController()
        {
            if (node == null)
                return;

            if (treeController != null)
            {
                if (treeController.ContainsNode(node))
                    return;

                treeController = null;
            }

            if (node.TreeController != null)
            {
                treeController = node.TreeController;
                return;
            }

            MenuTreeController[] controllers =
                FindObjectsByType<MenuTreeController>(FindObjectsInactive.Include);
            if (controllers.Length == 1)
                treeController = controllers[0];
        }

        private bool HasVisibleTooltip()
        {
            return HasVisibleDescriptions(node?.GetTooltipDescriptions());
        }

        private static bool HasVisibleDescriptions(IReadOnlyList<string> descriptions)
        {
            if (descriptions == null || descriptions.Count == 0)
                return false;

            for (int i = 0; i < descriptions.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(descriptions[i]))
                    return true;
            }

            return false;
        }
    }
}
