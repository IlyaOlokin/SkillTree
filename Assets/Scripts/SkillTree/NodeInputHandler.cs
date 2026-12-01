using AudioSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using InventorySystem;
using TooltipSystem;
using Visual;
using Zenject;

namespace SkillTree
{
    [RequireComponent(typeof(Node))]
    public class NodeInputHandler : MonoBehaviour
    {
        [Inject] private GemPlacementService _gemPlacementService;
        [Inject] private NodeItemUseService _nodeItemUseService;
        [Inject] private TooltipUI _tooltipUI;
        [Inject(Optional = true)] private MainSkillTree _skillTree;
        private Node _node;
        private SkillTreeFogOfWarController _fogOfWarController;

        private void Awake()
        {
            _node = GetComponent<Node>();
            _fogOfWarController = FindAnyObjectByType<SkillTreeFogOfWarController>(FindObjectsInactive.Include);
        }

        private void OnMouseOver()
        {
            if (IsPointerOverUI() || (_skillTree != null && _skillTree.IsRefundConfirmationOpen))
            {
                ClearGemHover();
                return;
            }
            if (_gemPlacementService != null && _gemPlacementService.TryCancelPlacementInput()) return;
            if (_fogOfWarController != null && !_fogOfWarController.IsNodeDiscovered(_node))
            {
                ClearGemHover();
                return;
            }

            if (_node is SocketNode hoveredSocket)
                _skillTree?.SetHoveredGemSocket(hoveredSocket);

            if (Input.GetMouseButtonDown(0))
            {
                if (_gemPlacementService != null
                    && _gemPlacementService.SelectionState.HasSelectedNodeItem)
                {
                    if (_nodeItemUseService == null) return;
                    var itemDefinition = _gemPlacementService.SelectionState.SelectedItem.ItemDefinition;
                    if (_nodeItemUseService.TryUseSelectedItemOnNode(_node))
                    {
                        UiAudio.PlayItemUse(itemDefinition);
                        _tooltipUI?.RefreshCurrentTooltip();
                    }
                    else
                        UiAudio.Play(UiAudio.Reject);

                    return;
                }

                if (_node is SocketNode socketNode
                    && _gemPlacementService != null
                    && _gemPlacementService.SelectionState.HasSelectedGem)
                {
                    if (_gemPlacementService.TryPlaceSelectedGem(socketNode))
                    {
                        UiAudio.Play(_gemPlacementService.IsPlacingBridge ? UiAudio.Select : UiAudio.Socket);
                        _tooltipUI?.RefreshCurrentTooltip();
                    }
                    else
                        UiAudio.Play(UiAudio.Reject);

                    return;
                }

                if (_gemPlacementService != null && _gemPlacementService.IsPlacingBridge) return;
                RequestAllocation();
            }
            else if (Input.GetMouseButtonDown(1))
            {
                if (_node is SocketNode socketNode && socketNode.HasGem && _gemPlacementService != null)
                {
                    if (_gemPlacementService.TryExtractGemAndSelect(socketNode))
                    {
                        UiAudio.Play(UiAudio.Unsocket);
                        _tooltipUI?.RefreshCurrentTooltip();
                    }
                    else
                        UiAudio.Play(UiAudio.Reject);

                    return;
                }

                if (_skillTree != null && _skillTree.CancelQueuedAllocation(_node))
                {
                    UiAudio.PlayAtNode(UiAudio.NodeDeallocation, _node.transform.position);
                    _tooltipUI?.RefreshCurrentTooltip();
                    return;
                }

                if (_skillTree != null && _skillTree.IsNodeQueuedForAllocation(_node))
                    return;

                if (_gemPlacementService != null && _gemPlacementService.SelectionState.HasSelectedItem)
                {
                    _gemPlacementService.CancelSelectionFromInput();
                    return;
                }

                if (_skillTree != null)
                    _skillTree.RequestNodeDeallocation(_node);
                else if (_node.TryDeallocate())
                    UiAudio.PlayAtNode(UiAudio.NodeDeallocation, _node.transform.position);

                _tooltipUI?.RefreshCurrentTooltip();
            }
        }

        private void RequestAllocation()
        {
            if (_node.IsLocked)
            {
                UiAudio.Play(UiAudio.Reject);
                GetComponent<NodeVisual>()?.PlayLockAttention();
                return;
            }

            UiAudio.PlayAtNode(UiAudio.NodeClick, _node.transform.position);
            if (_skillTree != null)
                _skillTree.TryAllocateOrQueue(_node);
            else
                _node.Allocate();

            _tooltipUI?.RefreshCurrentTooltip();
        }

        private void OnMouseExit()
        {
            ClearGemHover();
        }

        private void OnDisable()
        {
            ClearGemHover();
        }

        private void ClearGemHover()
        {
            if (_node is SocketNode socket)
                _skillTree?.ClearHoveredGemSocket(socket);
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
