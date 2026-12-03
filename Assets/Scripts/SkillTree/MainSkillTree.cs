using System;
using System.Collections.Generic;
using AudioSystem;
using Battle;
using CurrencySystem;
using Gems;
using SaveSystem;
using UI;
using UnityEngine;
using Unity.Profiling;
using Zenject;


namespace SkillTree
{
    public class MainSkillTree : MonoBehaviour
    {
        // Broad persistent-state notification, including queue-only edits.
        public event Action OnSkillTreeChanged;
        public event Action OnActiveModifiersChanged;
        private int _treeChangeDepth;
        private bool _treeChangePending;
        private bool _modifiersChangedPending;
        private bool _collectedModifiersDirty = true;
        private readonly List<CollectedModifier> _collectedNodeModifiers = new();
        private readonly Dictionary<Node, Action> _queueVisualListeners = new();
        private static readonly ProfilerMarker AvailabilityMarker = new("SkillTree.RefreshAvailability");
        private static readonly ProfilerMarker QueueVisualMarker = new("SkillTree.PublishQueuePresentation");
        public event Action<Node> OnAnyNodeChanged;
        public event Action OnAllocationQueueChanged;
        public event Action OnNodeVisibilityChanged;
        public event Action OnTreeUnavailable;
        public event Action OnTopologyChanged;
        public event Action OnAllocationAvailabilityChanged;
        private bool _availabilityDirty = true;
        private bool _queueVisualsDirty;
        private bool _visualTopologyDirty = true;
        private readonly List<Node> _visualNodes = new();
        private readonly Dictionary<Node, List<Node>> _allocationPredecessors = new();
        private readonly HashSet<Node> _rootReachable = new();
        private readonly Stack<Node> _reachabilityWork = new();
        private readonly Dictionary<Node, int> _publishedQueueOrders = new();
        private readonly List<Node> _changedQueueNodes = new();
        private bool _isRestoring;

        private void OnDisable()
        {
            SetHoveredGemSocket(null);
            OnTreeUnavailable?.Invoke();
        }

        [Inject(Optional = true)] private UnitLevel _unitLevel;
        [Inject(Optional = true)] private PlayerWallet _wallet;
        [Inject(Optional = true)] private SkillTreeNodeHighlightService _nodeHighlightService;
        [SerializeField] private Node root;
        [SerializeField] private List<BonusZone> bonusZones;
        [SerializeField] private SkillTreeFogOfWarController fogOfWarController;
        [SerializeField] private NodeRefundConfirmation refundConfirmation;
        private List<Node> _allocatedNodes = new List<Node>();
        private readonly NodePowerInfluenceService _nodePowerInfluenceService = new();
        private readonly List<Node> _hoveredGemTargets = new();
        private SocketNode _hoveredGemSocket;
        private bool _gemHoverHighlightsDirty;
        private readonly SkillTreeSaveService _saveService = new();
        private readonly Dictionary<string, LimitedZone> _expandableZones = new(StringComparer.Ordinal);
        private bool _isRecalculatingNodePower;
        private SkillTreeAllocationService _allocationService;
        public bool HasPendingDeallocation => AllocationService.HasPendingDeallocation;
        internal bool IsRefundConfirmationOpen => refundConfirmation != null && refundConfirmation.IsOpen;
        public void NotifyTopologyChanged()
        {
            BeginTreeChange();
            try
            {
                _visualTopologyDirty = _availabilityDirty = true;
                AllocationService.InvalidateAllocationQueue();
                AllocationService.ProcessQueuedAllocations();
                RecalculateNodePower();
                OnTopologyChanged?.Invoke();
            }
            finally { EndTreeChange(); }
        }

        private SkillTreeAllocationService AllocationService
        {
            get
            {
                if (_allocationService == null)
                {
                    _allocationService = new SkillTreeAllocationService(
                        EnumerateNodes,
                        RaiseAllocationQueueChanged,
                        RaiseOnSkillTreeChanged,
                        _wallet);
                }

                return _allocationService;
            }
        }

        private void Awake()
        {
            foreach (LimitedZone zone in GetComponentsInChildren<LimitedZone>(true))
            {
                string expansionId = zone.ExpansionId;
                if (!string.IsNullOrEmpty(expansionId) && !_expandableZones.TryAdd(expansionId, zone))
                    _expandableZones[expansionId] = null; // Reject ambiguous targets.
            }

            SubscribeAllFromRoot(root, RaiseAnyNodeChanged);
            OnAnyNodeChanged += ProcessNodeAllocation;
            Node.OnAnyNodeAllocatedChanged += InvalidateAllocationAvailability;
            if (_unitLevel != null)
                _unitLevel.OnSkillPointsChanged += ProcessQueuedAllocations;

            RebuildAllocatedNodes();
            RecalculateNodePower();
            fogOfWarController?.Bind(this, root);
            if (fogOfWarController != null)
                fogOfWarController.OnNodeVisibilityChanged += RaiseNodeVisibilityChanged;
            fogOfWarController?.SetDiscoveredNodes(_allocatedNodes);
            ProcessQueuedAllocations();
        }

        private void OnDestroy()
        {
            _allocationService?.ClearPendingDeallocations();
            UnsubscribeAllFromRoot(root, RaiseAnyNodeChanged);
            OnAnyNodeChanged -= ProcessNodeAllocation;
            Node.OnAnyNodeAllocatedChanged -= InvalidateAllocationAvailability;
            if (_unitLevel != null)
                _unitLevel.OnSkillPointsChanged -= ProcessQueuedAllocations;
            if (fogOfWarController != null)
                fogOfWarController.OnNodeVisibilityChanged -= RaiseNodeVisibilityChanged;
        }

        private void Update()
        {
            BeginTreeChange();
            try
            {
                AllocationService.Tick(Time.deltaTime);
            }
            finally { EndTreeChange(); }
        }

        private void UpdateTree()
        {
            InvalidateModifierCollection();
            _modifiersChangedPending = true;
            RaiseOnSkillTreeChanged();
        }

        private void InvalidateAllocationAvailability(Node _) => _availabilityDirty = true;

        private void LateUpdate()
        {
            if (_availabilityDirty)
            {
                using var sample = AvailabilityMarker.Auto();
                _availabilityDirty = false;
                RebuildVisualReachability();
                OnAllocationAvailabilityChanged?.Invoke();
            }

            if (_gemHoverHighlightsDirty)
                RefreshGemHoverHighlights();

            if (!_queueVisualsDirty) return;
            using var queueSample = QueueVisualMarker.Auto();
            _queueVisualsDirty = false;
            _changedQueueNodes.Clear();
            foreach (var previous in _publishedQueueOrders)
                if (GetQueuedDisplayOrder(previous.Key) != previous.Value)
                    _changedQueueNodes.Add(previous.Key);
            foreach (Node queued in AllocationService.QueuedNodes)
                if (GetQueuedDisplayOrder(queued) > 0 && !_publishedQueueOrders.ContainsKey(queued))
                    _changedQueueNodes.Add(queued);
            _publishedQueueOrders.Clear();
            foreach (Node queued in AllocationService.QueuedNodes)
            {
                int order = GetQueuedDisplayOrder(queued);
                if (order > 0)
                    _publishedQueueOrders[queued] = order;
            }
            foreach (Node changed in _changedQueueNodes)
                if (_queueVisualListeners.TryGetValue(changed, out Action listener))
                    listener?.Invoke();
        }

        private void RebuildVisualReachability()
        {
            if (_visualTopologyDirty)
            {
                _visualTopologyDirty = false;
                _visualNodes.Clear();
                _visualNodes.AddRange(EnumerateNodes());
                _allocationPredecessors.Clear();
                foreach (Node candidate in _visualNodes)
                    foreach (Node neighbor in candidate.AllocationNeighbors)
                    {
                        if (neighbor == null) continue;
                        if (!_allocationPredecessors.TryGetValue(neighbor, out var predecessors))
                            _allocationPredecessors[neighbor] = predecessors = new List<Node>();
                        predecessors.Add(candidate);
                    }
            }

            _rootReachable.Clear();
            _reachabilityWork.Clear();
            foreach (Node candidate in _visualNodes)
                if (candidate is RootNode && _rootReachable.Add(candidate))
                    _reachabilityWork.Push(candidate);
            while (_reachabilityWork.Count > 0)
            {
                Node current = _reachabilityWork.Pop();
                // The candidate need not be active, but every subsequent path node must be.
                if (!current.IsActive || !_allocationPredecessors.TryGetValue(current, out var predecessors))
                    continue;
                foreach (Node predecessor in predecessors)
                    if (_rootReachable.Add(predecessor))
                        _reachabilityWork.Push(predecessor);
            }
        }

        public bool CanAllocateForVisual(Node node)
        {
            return node != null && node.HasEnoughSkillPoints()
                && node.CanBeAllocated(node.IsIndependentlyAllocated || _rootReachable.Contains(node));
        }

        private void ProcessNodeAllocation(Node node)
        {
            if (_isRecalculatingNodePower)
            {
                // Applying derived Power raises node changes for tooltips and stats.
                // Those changes do not affect allocation or the queue.
                UpdateTree();
                return;
            }

            if (node.IsActive)
            {
                if (!_allocatedNodes.Contains(node))
                    _allocatedNodes.Add(node);
            }
            else
            {
                _allocatedNodes.Remove(node);
            }

            bool allocationQueueChanged = false;
            bool prunedAllocationQueue = false;

            AllocationService.HandleNodeAllocationChanged(
                node,
                out allocationQueueChanged,
                out prunedAllocationQueue);

            if (allocationQueueChanged)
                RaiseAllocationQueueChanged();

            if (_nodePowerInfluenceService.RequiresFullRecalculation(node))
                RecalculateNodePower();
            else
            {
                // Restore cached Power before tree observers run.
                _isRecalculatingNodePower = true;
                try { _nodePowerInfluenceService.RefreshNodePower(node); }
                finally { _isRecalculatingNodePower = false; }
            }

            UpdateTree();

            if (prunedAllocationQueue)
                ProcessQueuedAllocations();
        }

        public bool TryAllocateOrQueue(Node node)
        {
            BeginTreeChange();
            try
            {
                return AllocationService.TryAllocateOrQueue(node);
            }
            finally { EndTreeChange(); }
        }

        public bool TryQueueNodeForAllocation(Node node)
        {
            BeginTreeChange();
            try
            {
                return AllocationService.TryQueueNodeForAllocation(node);
            }
            finally { EndTreeChange(); }
        }

        public bool CancelQueuedAllocation(Node node)
        {
            BeginTreeChange();
            try
            {
                return AllocationService.CancelQueuedAllocation(node);
            }
            finally { EndTreeChange(); }
        }

        public bool TryDeallocateWithDependents(Node node)
            => TryDeallocateWithDependents(node, int.MaxValue, out _);

        public bool TryDeallocateWithDependents(Node node, int maximumNodeCount, out int nodeCount,
            int? confirmedNodeCount = null)
        {
            BeginTreeChange();
            try
            {
                return AllocationService.TryDeallocateWithDependents(node, maximumNodeCount, out nodeCount, confirmedNodeCount);
            }
            finally { EndTreeChange(); }
        }

        internal void RequestNodeDeallocation(Node node)
        {
            if (IsRefundConfirmationOpen) return;
            ContinueNodeDeallocation(node);
        }

        private void ContinueNodeDeallocation(Node node, HashSet<Node> confirmedNodes = null, long confirmedGoldCost = 0)
        {
            HashSet<Node> nodesToDeallocate = AllocationService.PlanDeallocation(node);
            if (nodesToDeallocate == null)
                return;

            bool sameNodes = confirmedNodes != null && nodesToDeallocate.SetEquals(confirmedNodes);
            bool needsNodeCountConfirmation = !sameNodes
                && nodesToDeallocate.Count > NodeRefundConfirmation.ImmediateRefundLimit;
            long goldCost = needsNodeCountConfirmation ? 0 : SkillTreeAllocationService.GetDeallocationGoldCost(nodesToDeallocate);
            bool canAfford = goldCost == 0 || _wallet?.CanSpendGold(goldCost) == true;
            bool needsGoldConfirmation = goldCost > 0 && (!sameNodes || confirmedGoldCost != goldCost || !canAfford);

            if (needsNodeCountConfirmation || needsGoldConfirmation)
            {
                if (refundConfirmation == null || !refundConfirmation.isActiveAndEnabled)
                {
                    Debug.LogError("The skill tree refund confirmation window is unavailable.", this);
                    return;
                }

                if (needsNodeCountConfirmation)
                    refundConfirmation.Show(this, nodesToDeallocate.Count, () => ContinueNodeDeallocation(node, nodesToDeallocate));
                else
                    refundConfirmation.ShowGoldCost(this, goldCost, canAfford,
                        () => ContinueNodeDeallocation(node, nodesToDeallocate, goldCost));

                return;
            }

            BeginTreeChange();
            try
            {
                if (AllocationService.QueueDeallocation(node, nodesToDeallocate, goldCost))
                    UiAudio.PlayAtNode(UiAudio.NodeDeallocation, node.transform.position);
                else
                    UiAudio.Play(UiAudio.Reject);
            }
            finally { EndTreeChange(); }
        }

        public int GetQueuedAllocationOrder(Node node)
        {
            return AllocationService.GetQueuedAllocationOrder(node);
        }

        public int GetQueuedDisplayOrder(Node node) => AllocationService.GetQueuedDisplayOrder(node);

        internal Node GetFundedAllocationSource(Node node) => AllocationService.GetFundedAllocationSource(node);

        public void SubscribeQueueVisual(Node node, Action listener)
        {
            if (node == null || listener == null) return;
            _queueVisualListeners.TryGetValue(node, out Action current);
            _queueVisualListeners[node] = current + listener;
        }

        public void UnsubscribeQueueVisual(Node node, Action listener)
        {
            if (ReferenceEquals(node, null) || !_queueVisualListeners.TryGetValue(node, out Action current)) return;
            current -= listener;
            if (current == null) _queueVisualListeners.Remove(node);
            else _queueVisualListeners[node] = current;
        }

        public bool IsNodeQueuedForAllocation(Node node)
        {
            return AllocationService.IsNodeQueuedForAllocation(node);
        }

        public bool IsNodeVisible(Node node)
        {
            return node != null && (fogOfWarController == null || fogOfWarController.IsNodeDiscovered(node));
        }

        public bool TryExpandZoneLimit(string zoneId, int slots)
        {
            LimitedZone zone = FindExpansionZone(zoneId);
            if (zone == null || !zone.CanExpandLimit(slots))
                return false;

            ApplyZoneExpansion(zone, slots);
            return true;
        }

        internal bool TryUseDarkSoul(string zoneId, string nodeId, SkillTreeCameraController treeCamera)
        {
            LimitedZone zone = FindExpansionZone(zoneId);
            if (zone == null)
                return false;

            if (zone.HasUsedDarkSoul)
                return TryExpandZoneLimit(zoneId, 3);

            if (!zone.CanExpandLimit(1) || string.IsNullOrWhiteSpace(nodeId) || treeCamera == null ||
                fogOfWarController == null || !fogOfWarController.isActiveAndEnabled)
                return false;

            foreach (Node node in EnumerateNodes())
            {
                if (!string.Equals(node.ExplicitSaveId, nodeId, StringComparison.Ordinal))
                    continue;

                if (!treeCamera.TryFocusOn(node.transform.position))
                    return false;

                ApplyZoneExpansion(zone, 1, node);
                return true;
            }

            return false;
        }

        private LimitedZone FindExpansionZone(string zoneId)
        {
            return !_isRestoring && !string.IsNullOrWhiteSpace(zoneId) &&
                   _expandableZones.TryGetValue(zoneId.Trim(), out LimitedZone zone)
                ? zone
                : null;
        }

        private void ApplyZoneExpansion(LimitedZone zone, int slots, Node revealNode = null)
        {
            BeginTreeChange();
            try
            {
                zone.ExpandLimit(slots, firstDarkSoul: revealNode != null);
                if (revealNode != null)
                    fogOfWarController.RevealNode(revealNode);

                _availabilityDirty = true;
                RaiseOnSkillTreeChanged();
            }
            finally { EndTreeChange(); }
        }

        internal void SetHoveredGemSocket(SocketNode socket)
        {
            if (ReferenceEquals(_hoveredGemSocket, socket) || (socket != null && !isActiveAndEnabled))
                return;

            _hoveredGemSocket = socket;
            _gemHoverHighlightsDirty = socket != null;
            if (socket == null)
                _nodeHighlightService?.ClearHighlights(SkillTreeNodeHighlightLayer.SocketedGemInfluence);
        }

        internal void ClearHoveredGemSocket(SocketNode socket)
        {
            if (ReferenceEquals(_hoveredGemSocket, socket))
                SetHoveredGemSocket(null);
        }

        private void RefreshGemHoverHighlights()
        {
            _gemHoverHighlightsDirty = false;
            if (_nodeHighlightService == null)
                return;

            _nodePowerInfluenceService.CollectAffectedNodes(_hoveredGemSocket, _hoveredGemTargets);
            _hoveredGemTargets.RemoveAll(node => !IsNodeVisible(node));
            if (_hoveredGemTargets.Count > 0)
                _nodeHighlightService.SetHighlights(SkillTreeNodeHighlightLayer.SocketedGemInfluence, _hoveredGemTargets);
            else
                _nodeHighlightService.ClearHighlights(SkillTreeNodeHighlightLayer.SocketedGemInfluence);
        }

        public List<CollectedModifier> CollectAllModifiers()
        {
            List<CollectedModifier> modifiers = new List<CollectedModifier>();
            CollectAllModifiers(modifiers);
            return modifiers;
        }

        internal void InvalidateModifierCollection() => _collectedModifiersDirty = true;

        // Append to the caller's phase snapshot. Keep zone refreshes live because
        // loading can update their nodes without individual notifications.
        public void CollectAllModifiers(List<CollectedModifier> modifiers)
        {
            if (_collectedModifiersDirty || _treeChangeDepth > 0)
            {
                _collectedNodeModifiers.Clear();
                CollectNodeModifiers(_collectedNodeModifiers);
                _collectedModifiersDirty = false;
            }
            modifiers.AddRange(_collectedNodeModifiers);

            foreach (var bonusZone in bonusZones)
            {
                modifiers.Add(CollectedModifier.WithoutPower(bonusZone.CollectModifier()));
            }
        }

        private void CollectNodeModifiers(List<CollectedModifier> modifiers)
        {
            foreach (var allocatedNode in _allocatedNodes)
            {
                ModifierPowerContext powerContext = ModifierPowerContext.FromNode(allocatedNode);
                foreach (var modifier in allocatedNode.Modifiers)
                {
                    if (modifier is NodePowerModifier) continue;
                    if (allocatedNode.IsInfinite && !InfiniteNode.Supports(modifier)) continue;
                    modifiers.Add(new CollectedModifier(modifier, powerContext));
                }

                if (allocatedNode is SocketNode socketNode)
                {
                    foreach (Modifier modifier in socketNode.GetActiveModifiers())
                    {
                        if (modifier is not NodePowerModifier)
                            modifiers.Add(new CollectedModifier(modifier, powerContext));
                    }
                }
            }
        }

        private void RaiseOnSkillTreeChanged()
        {
            _treeChangePending = true;
            if (_treeChangeDepth == 0) FlushTreeChanges();
        }

        private void BeginTreeChange() => _treeChangeDepth++;

        private void EndTreeChange()
        {
            if (--_treeChangeDepth == 0) FlushTreeChanges();
        }

        private void FlushTreeChanges()
        {
            bool modifiersChanged = _modifiersChangedPending;
            bool treeChanged = _treeChangePending;
            _modifiersChangedPending = _treeChangePending = false;
            // Flush before returning to input or the frame loop. Active combat still
            // consumes recalculation in Mods; paused combat sees the final operation.
            if (modifiersChanged) OnActiveModifiersChanged?.Invoke();
            if (treeChanged) OnSkillTreeChanged?.Invoke();
        }

        private void RaiseAnyNodeChanged(Node node)
        {
            InvalidateModifierCollection();
            BeginTreeChange();
            try
            {
                if (!_isRecalculatingNodePower)
                    _availabilityDirty = true;
                if (_isRestoring) return;
                OnAnyNodeChanged?.Invoke(node);
            }
            finally { EndTreeChange(); }
        }

        private void RaiseNodeVisibilityChanged()
        {
            _gemHoverHighlightsDirty = _hoveredGemSocket != null;
            OnNodeVisibilityChanged?.Invoke();
        }

        private void SubscribeAllFromRoot(Node rootNode, Action<Node> action)
        {
            NodeGraphTraversalService.Traverse(rootNode, node =>
            {
                node.OnNodeChanged += action;
            });
        }

        private void UnsubscribeAllFromRoot(Node rootNode, Action<Node> action)
        {
            NodeGraphTraversalService.Traverse(rootNode, node =>
            {
                node.OnNodeChanged -= action;
            });
        }

        public SkillTreeSaveData CaptureSaveData()
        {
            return _saveService.Capture(
                EnumerateNodes(),
                AllocationService.QueuedNodes,
                fogOfWarController,
                _expandableZones);
        }

        public void ApplySaveData(SkillTreeSaveData saveData, Func<GemInstanceSaveData, GemInstance> gemResolver)
        {
            BeginTreeChange();
            try
            {
                SetHoveredGemSocket(null);
                OnTreeUnavailable?.Invoke();
                _allocationService?.ClearPendingDeallocations();
                _isRestoring = true;
                Dictionary<string, Node> nodesById;
                Dictionary<Node, string> resolvedNodeIds;
                try
                {
                    _saveService.ApplyNodeState(
                        saveData,
                        EnumerateNodes(),
                        gemResolver,
                        out nodesById,
                        out resolvedNodeIds,
                        _expandableZones);
                }
                finally { _isRestoring = false; }

                RebuildAllocatedNodes();
                AllocationService.RestoreAllocationQueue(saveData, nodesById);
                ProcessQueuedAllocations();
                RecalculateNodePower();
                ApplyFogOfWarSaveData(saveData, nodesById, resolvedNodeIds);
                _visualTopologyDirty = _availabilityDirty = true;
                OnTopologyChanged?.Invoke();
                RaiseAllocationQueueChanged();
                UpdateTree();
            }
            finally { EndTreeChange(); }
        }

        public void ResetToDefaults(Func<GemInstanceSaveData, GemInstance> gemResolver)
        {
            ApplySaveData(_saveService.CreateDefault(EnumerateNodes()), gemResolver);
        }

        public IEnumerable<Node> EnumerateNodes()
        {
            List<Node> nodes = new();
            if (root == null)
                return nodes;

            NodeGraphTraversalService.Traverse(root, node => nodes.Add(node));
            return nodes;
        }

        public void RebuildAllocatedNodes()
        {
            InvalidateModifierCollection();
            _allocatedNodes.Clear();
            foreach (Node node in EnumerateNodes())
            {
                if (node.IsActive)
                    _allocatedNodes.Add(node);
            }
        }

        private void RecalculateNodePower()
        {
            if (_isRecalculatingNodePower)
                return;

            BeginTreeChange();
            _isRecalculatingNodePower = true;
            try
            {
                _nodePowerInfluenceService.Recalculate(root);
                _gemHoverHighlightsDirty = _hoveredGemSocket != null;
            }
            finally
            {
                _isRecalculatingNodePower = false;
                EndTreeChange();
            }
        }

        private void ApplyFogOfWarSaveData(
            SkillTreeSaveData saveData,
            Dictionary<string, Node> nodesById,
            Dictionary<Node, string> resolvedNodeIds)
        {
            if (fogOfWarController == null)
                return;

            fogOfWarController.Bind(this, root);

            HashSet<Node> discoveredNodes = new();
            foreach (Node allocatedNode in _allocatedNodes)
                discoveredNodes.Add(allocatedNode);

            if (saveData?.discoveredFogNodeIds != null)
            {
                for (int i = 0; i < saveData.discoveredFogNodeIds.Count; i++)
                {
                    string discoveredNodeId = saveData.discoveredFogNodeIds[i];
                    if (string.IsNullOrWhiteSpace(discoveredNodeId))
                        continue;

                    if (nodesById.TryGetValue(discoveredNodeId, out Node discoveredNode))
                    {
                        discoveredNodes.Add(discoveredNode);
                        continue;
                    }

                    foreach (KeyValuePair<Node, string> pair in resolvedNodeIds)
                    {
                        if (!string.Equals(pair.Value, discoveredNodeId, StringComparison.Ordinal))
                            continue;

                        discoveredNodes.Add(pair.Key);
                        break;
                    }
                }
            }

            fogOfWarController.SetDiscoveredNodes(discoveredNodes);
        }

        private void ProcessQueuedAllocations(float _)
        {
            _availabilityDirty = true;
            ProcessQueuedAllocations();
        }

        private void ProcessQueuedAllocations()
        {
            AllocationService.ProcessQueuedAllocations();
        }

        private void RaiseAllocationQueueChanged()
        {
            _queueVisualsDirty = true;
            OnAllocationQueueChanged?.Invoke();
        }
    }
}
