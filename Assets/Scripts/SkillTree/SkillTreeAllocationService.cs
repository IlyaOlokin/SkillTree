using System;
using System.Collections.Generic;
using CurrencySystem;
using SaveSystem;
using Unity.Profiling;

namespace SkillTree
{
    internal sealed class SkillTreeAllocationService
    {
        private const float NodeOperationIntervalSeconds = 0.01f;
        private static readonly ProfilerMarker OperationMarker = new("SkillTree.ExecuteQueuedOperation");
        private static readonly ProfilerMarker EnqueueMarker = new("SkillTree.EnqueuePath");
        private static readonly ProfilerMarker PruneMarker = new("SkillTree.PruneQueue");
        private readonly Dictionary<Node, int> _queueDisplayOrder = new();
        private int _lastQueueDisplayOrder;

        private readonly Action _raiseAllocationQueueChanged;
        private readonly Action _raiseSkillTreeChanged;
        private readonly SkillTreeAllocationGraphService _graphService;
        private readonly PlayerWallet _wallet;
        private readonly List<Node> _allocationQueue = new();
        private readonly Dictionary<Node, int> _queueOrderByNode = new();
        private bool _queueOrderDirty = true;
        private bool _queueValidationRequired = true;
        // Funded path steps at the front still run on Tick but have no queue visuals.
        private int _fundedPathCount;
        private bool _fundedPathIsMultiStep;
        private readonly Dictionary<Node, Node> _fundedPathSources = new();
        private (Node Node, Node Source) _allocatingFundedStep;
        private readonly List<(Node Node, int GoldCost)> _deallocationQueue = new();
        private bool _isProcessingAllocationQueue;
        private float _timeUntilNextNodeOperation;

        public SkillTreeAllocationService(
            Func<IEnumerable<Node>> enumerateNodes,
            Action raiseAllocationQueueChanged,
            Action raiseSkillTreeChanged,
            PlayerWallet wallet = null)
        {
            _raiseAllocationQueueChanged = raiseAllocationQueueChanged;
            _raiseSkillTreeChanged = raiseSkillTreeChanged;
            _graphService = new SkillTreeAllocationGraphService(enumerateNodes);
            _wallet = wallet;
        }

        public IReadOnlyList<Node> QueuedNodes => _allocationQueue;
        public bool HasPendingDeallocation => _deallocationQueue.Count > 0;

        public void InvalidateAllocationQueue() => _queueValidationRequired = true;

        public void Tick(float deltaTime)
        {
            if (!HasPendingNodeOperation())
            {
                _timeUntilNextNodeOperation = 0f;
                return;
            }

            _timeUntilNextNodeOperation -= Math.Max(0f, deltaTime);
            if (_timeUntilNextNodeOperation > 0f)
                return;

            _timeUntilNextNodeOperation = NodeOperationIntervalSeconds;
            using (OperationMarker.Auto())
                ProcessOnePendingNodeOperation();
        }

        public void HandleNodeAllocationChanged(
            Node node,
            out bool allocationQueueChanged,
            out bool prunedAllocationQueue)
        {
            allocationQueueChanged = false;
            prunedAllocationQueue = false;

            if (node == null)
                return;

            if (node.IsAllocated && RemoveQueuedNode(node))
                allocationQueueChanged = true;

            if (!node.IsActive)
            {
                _queueValidationRequired = true;
                if (PruneInvalidAllocationQueue())
                {
                    allocationQueueChanged = true;
                    prunedAllocationQueue = true;
                }
            }
        }

        public bool TryAllocateOrQueue(Node node)
        {
            if (node == null)
                return false;

            if (node.ExcludeFromAllocationQueue || (node.IsInfinite && node.IsAllocated))
                return !_deallocationQueue.Exists(entry => entry.Node == node) && node.Allocate();

            if (node.IsAllocated || _allocationQueue.Contains(node))
                return false;

            var sources = new Dictionary<Node, Node>();
            List<Node> allocationPath = _graphService.FindShortestAllocationPath(node, _allocationQueue, sources);
            if (allocationPath.Count == 0)
                return false;

            return AllocateOrQueuePath(allocationPath, sources);
        }

        public Node GetFundedAllocationSource(Node node)
            => _allocatingFundedStep.Node == node ? _allocatingFundedStep.Source : null;

        public bool TryQueueNodeForAllocation(Node node)
        {
            if (!CanQueueNodeForAllocation(node))
                return false;

            AddQueuedNode(node);
            RaiseAllocationQueueChanged();
            RaiseSkillTreeChanged();
            ProcessQueuedAllocations();
            return true;
        }

        public bool CancelQueuedAllocation(Node node)
        {
            int queuedIndex = _allocationQueue.IndexOf(node);
            if (queuedIndex < 0)
                return false;

            RemoveQueuedNodeAt(queuedIndex);
            _queueValidationRequired = true;
            PruneInvalidAllocationQueue();
            RaiseAllocationQueueChanged();
            RaiseSkillTreeChanged();
            return true;
        }

        public bool TryDeallocateWithDependents(Node node)
            => TryDeallocateWithDependents(node, int.MaxValue, out _);

        public bool TryDeallocateWithDependents(Node node, int maximumNodeCount, out int nodeCount,
            int? confirmedNodeCount = null)
        {
            HashSet<Node> nodesToDeallocate = PlanDeallocation(node);
            nodeCount = nodesToDeallocate?.Count ?? 0;
            if (nodesToDeallocate == null)
                return false;
            if (confirmedNodeCount.HasValue ? nodeCount != confirmedNodeCount.Value : nodeCount > maximumNodeCount)
                return false;

            return QueueDeallocation(node, nodesToDeallocate, 0);
        }

        public HashSet<Node> PlanDeallocation(Node node)
        {
            if (!CanDeallocate(node))
                return null;

            HashSet<Node> pendingNodes = GetPendingDeallocations();
            if (pendingNodes.Contains(node))
                return null;

            // A partial refund leaves the infinite node allocated.
            if (node.IsInfinite && node.InvestedSkillPoints > 1)
                return new HashSet<Node>();

            HashSet<Node> nodesToDeallocate = _graphService.FindAllocatedNodesDependentOn(node, pendingNodes);
            nodesToDeallocate.ExceptWith(pendingNodes);
            foreach (Node plannedNode in nodesToDeallocate)
                if (plannedNode.PreventDeallocation)
                    return null;
            return nodesToDeallocate;
        }

        public static long GetDeallocationGoldCost(IEnumerable<Node> nodes)
        {
            long total = 0;
            foreach (Node node in nodes)
                total += node.DeallocationGoldCost;
            return total;
        }

        public bool QueueDeallocation(Node node, HashSet<Node> nodesToDeallocate, long confirmedGoldCost)
        {
            if (!CanDeallocate(node))
                return false;
            foreach (Node plannedNode in nodesToDeallocate)
                if (!CanDeallocate(plannedNode))
                    return false;

            if (nodesToDeallocate.Count == 0)
                return node.TryDeallocate();

            long goldCost = GetDeallocationGoldCost(nodesToDeallocate);
            if (goldCost != confirmedGoldCost || (goldCost > 0 && _wallet?.TryReserveGold(goldCost) != true))
                return false;

            HashSet<Node> allRemovals = GetPendingDeallocations();
            allRemovals.UnionWith(nodesToDeallocate);
            bool queueChanged = RemoveQueuedNodesBrokenByRemoval(allRemovals);
            foreach (Node plannedNode in BuildDeallocationOrder(node, nodesToDeallocate))
                _deallocationQueue.Add((plannedNode, plannedNode.DeallocationGoldCost));

            if (queueChanged)
                RaiseAllocationQueueChanged();

            RaiseSkillTreeChanged();
            return true;
        }

        private HashSet<Node> GetPendingDeallocations()
        {
            HashSet<Node> pendingNodes = new();
            foreach (var entry in _deallocationQueue)
                if (CanDeallocate(entry.Node))
                    pendingNodes.Add(entry.Node);
            return pendingNodes;
        }

        public void ClearPendingDeallocations()
        {
            foreach (var entry in _deallocationQueue)
                if (entry.GoldCost > 0)
                    _wallet.CompleteGoldReservation(entry.GoldCost, spend: false);

            _deallocationQueue.Clear();
        }

        public int GetQueuedAllocationOrder(Node node)
        {
            if (node == null)
                return 0;
            if (_queueOrderDirty)
            {
                _queueOrderByNode.Clear();
                for (int i = 0; i < _allocationQueue.Count; i++)
                    if (_allocationQueue[i] != null)
                        _queueOrderByNode[_allocationQueue[i]] = i + 1;
                _queueOrderDirty = false;
            }
            return _queueOrderByNode.TryGetValue(node, out int order) ? order : 0;
        }

        public int GetQueuedDisplayOrder(Node node)
        {
            return Math.Max(0, GetQueuedAllocationOrder(node) - _fundedPathCount);
        }

        public bool IsNodeQueuedForAllocation(Node node)
        {
            return _allocationQueue.Contains(node);
        }

        public void ProcessQueuedAllocations()
        {
            if (_isProcessingAllocationQueue)
                return;

            _isProcessingAllocationQueue = true;
            bool queueChanged = false;

            try
            {
                if (PruneInvalidAllocationQueue())
                    queueChanged = true;
            }
            finally
            {
                _isProcessingAllocationQueue = false;
            }

            if (!queueChanged)
                return;

            RaiseAllocationQueueChanged();
            RaiseSkillTreeChanged();
        }

        public void RestoreAllocationQueue(SkillTreeSaveData saveData, Dictionary<string, Node> nodesById)
        {
            ClearQueuedNodes();
            _graphService.BeginSimulation(candidates: nodesById.Values);
            if (saveData?.allocationQueueNodeIds == null)
                return;

            for (int i = 0; i < saveData.allocationQueueNodeIds.Count; i++)
            {
                string nodeId = saveData.allocationQueueNodeIds[i];
                if (string.IsNullOrWhiteSpace(nodeId) || !nodesById.TryGetValue(nodeId, out Node node))
                    continue;

                if (!_queueDisplayOrder.ContainsKey(node) && _graphService.CanQueueInSimulation(node))
                {
                    AddQueuedNode(node);
                    _graphService.AddSimulatedNode(node);
                }
            }
        }

        private bool AllocateOrQueuePath(List<Node> allocationPath, Dictionary<Node, Node> sources)
        {
            using var sample = EnqueueMarker.Auto();
            bool wasProcessingAllocationQueue = _isProcessingAllocationQueue;
            _isProcessingAllocationQueue = true;
            bool queueChanged = false;
            bool canExtendFundedPath = _allocationQueue.Count == _fundedPathCount && !HasPendingDeallocation;

            try
            {
                for (int i = 0; i < allocationPath.Count; i++)
                {
                    Node pathNode = allocationPath[i];
                    if (pathNode == null || pathNode.IsAllocated || _allocationQueue.Contains(pathNode))
                        continue;

                    if (!_graphService.CanQueueInSimulation(pathNode))
                        break;

                    AddQueuedNode(pathNode);
                    _graphService.AddSimulatedNode(pathNode);
                    queueChanged = true;
                }

                if (queueChanged && canExtendFundedPath && CanFundEntireAllocationQueue())
                {
                    for (int i = _fundedPathCount; i < _allocationQueue.Count; i++)
                    {
                        Node pathNode = _allocationQueue[i];
                        _fundedPathSources[pathNode] = sources[pathNode];
                    }

                    _fundedPathCount = _allocationQueue.Count;
                    _fundedPathIsMultiStep |= _fundedPathCount > 1;
                }
            }
            finally
            {
                _isProcessingAllocationQueue = wasProcessingAllocationQueue;
            }

            if (queueChanged)
                RaiseAllocationQueueChanged();

            if (queueChanged)
                RaiseSkillTreeChanged();

            if (!wasProcessingAllocationQueue)
                ProcessQueuedAllocations();

            return queueChanged;
        }

        private bool CanFundEntireAllocationQueue()
        {
            float remainingPoints = _allocationQueue[0].AvailableSkillPoints;
            foreach (Node node in _allocationQueue)
            {
                float cost = node.AllocationCost;
                if (cost <= 0f || remainingPoints < cost)
                    return false;

                remainingPoints -= cost;
            }

            return true;
        }

        private void ProcessOnePendingNodeOperation()
        {
            if (ProcessOnePendingDeallocation())
                return;

            ProcessOneQueuedAllocation();
        }

        private bool ProcessOnePendingDeallocation()
        {
            while (_deallocationQueue.Count > 0)
            {
                (Node node, int goldCost) = _deallocationQueue[0];
                _deallocationQueue.RemoveAt(0);

                if (!CanDeallocate(node))
                {
                    if (goldCost > 0)
                        _wallet.CompleteGoldReservation(goldCost, spend: false);
                    continue;
                }

                bool wasProcessingAllocationQueue = _isProcessingAllocationQueue;
                _isProcessingAllocationQueue = true;
                bool changed = false;

                try
                {
                    changed = node.DeallocateFromQueue();
                }
                finally
                {
                    _isProcessingAllocationQueue = wasProcessingAllocationQueue;
                    if (goldCost > 0)
                        _wallet.CompleteGoldReservation(goldCost, spend: changed);
                }

                if (changed)
                    RaiseSkillTreeChanged();

                return true;
            }

            return false;
        }

        private static bool CanDeallocate(Node node)
            => node != null && node is not RootNode && node.IsAllocated
                && !node.IsIndependentlyAllocated && !node.PreventDeallocation;

        private void ProcessOneQueuedAllocation()
        {
            if (_isProcessingAllocationQueue)
                return;

            _isProcessingAllocationQueue = true;
            bool queueChanged = false;
            bool changed = false;

            try
            {
                if (PruneInvalidAllocationQueue())
                    queueChanged = true;

                while (_allocationQueue.Count > 0)
                {
                    Node node = _allocationQueue[0];
                    if (node == null || node.IsAllocated)
                    {
                        RemoveQueuedNodeAt(0);
                        queueChanged = true;
                        continue;
                    }

                    if (!node.CanBeAllocated() || !node.HasEnoughSkillPoints())
                    {
                        if (_fundedPathCount > 0)
                        {
                            ClearFundedPath();
                            queueChanged = true;
                        }

                        break;
                    }

                    int order = GetQueuedAllocationOrder(node);
                    if (_fundedPathIsMultiStep && _fundedPathSources.TryGetValue(node, out Node source))
                        _allocatingFundedStep = (node, source);
                    RemoveQueuedNodeAt(0);
                    queueChanged = true;

                    if (node.Allocate() || node.IsAllocated)
                        changed = true;
                    else
                    {
                        InsertQueuedNode(0, node, order);
                        ClearFundedPath();
                    }

                    break;
                }
            }
            finally
            {
                _allocatingFundedStep = default;
                _isProcessingAllocationQueue = false;
            }

            if (queueChanged)
                RaiseAllocationQueueChanged();

            if (changed || queueChanged)
                RaiseSkillTreeChanged();
        }

        private bool HasPendingNodeOperation()
        {
            return _deallocationQueue.Count > 0 || _allocationQueue.Count > 0;
        }

        private static List<Node> BuildDeallocationOrder(Node sourceNode, HashSet<Node> nodesToDeallocate)
        {
            Dictionary<Node, int> distanceByNode = new();
            Queue<Node> queue = new();
            if (sourceNode != null && nodesToDeallocate.Contains(sourceNode))
            {
                distanceByNode[sourceNode] = 0;
                queue.Enqueue(sourceNode);
            }

            while (queue.Count > 0)
            {
                Node node = queue.Dequeue();
                int nextDistance = distanceByNode[node] + 1;

                foreach (Node connectedNode in node.AllocationNeighbors)
                {
                    if (connectedNode == null
                        || !nodesToDeallocate.Contains(connectedNode)
                        || distanceByNode.ContainsKey(connectedNode))
                    {
                        continue;
                    }

                    distanceByNode[connectedNode] = nextDistance;
                    queue.Enqueue(connectedNode);
                }
            }

            List<Node> orderedNodes = new(nodesToDeallocate);
            orderedNodes.Sort((left, right) => GetDeallocationDistance(right, distanceByNode)
                .CompareTo(GetDeallocationDistance(left, distanceByNode)));
            return orderedNodes;
        }

        private static int GetDeallocationDistance(Node node, Dictionary<Node, int> distanceByNode)
        {
            return node != null && distanceByNode.TryGetValue(node, out int distance)
                ? distance
                : int.MaxValue;
        }

        private bool RemoveQueuedNodesBrokenByRemoval(HashSet<Node> removedNodes)
        {
            if (_allocationQueue.Count == 0)
                return false;

            bool changed = false;
            _graphService.BeginSimulation(excluded: removedNodes, includeExternalActiveNodes: false, candidates: _allocationQueue);

            for (int i = 0; i < _allocationQueue.Count;)
            {
                Node queuedNode = _allocationQueue[i];
                if (queuedNode == null
                    || queuedNode.IsAllocated
                    || removedNodes.Contains(queuedNode)
                    || !_graphService.CanQueuedNodeEventuallyAllocate(queuedNode))
                {
                    RemoveQueuedNodeAt(i);
                    changed = true;
                    continue;
                }

                _graphService.AddSimulatedNode(queuedNode);
                i++;
            }

            return changed;
        }

        private bool CanQueueNodeForAllocation(Node node)
        {
            if (node == null || _queueDisplayOrder.ContainsKey(node)) return false;
            _graphService.BeginSimulation(_allocationQueue, candidates: new[] { node });
            return _graphService.CanQueueInSimulation(node);
        }

        private bool PruneInvalidAllocationQueue()
        {
            using var sample = PruneMarker.Auto();
            if (_allocationQueue.Count == 0)
                return false;

            if (!_queueValidationRequired)
            {
                // Successful active allocations replace simulated path nodes with
                // real active nodes. Still evaluate live predicates every step:
                // zone limits and custom conditions may change independently.
                for (int i = 0; i < _allocationQueue.Count; i++)
                {
                    Node candidate = _allocationQueue[i];
                    if (candidate == null || candidate.IsAllocated || candidate.IsLocked
                        || candidate.ExcludeFromAllocationQueue
                        || (candidate.AdditionalAllocatedCondition != null
                            && !candidate.AdditionalAllocatedCondition()))
                    {
                        _queueValidationRequired = true;
                        break;
                    }
                }
                if (!_queueValidationRequired)
                    return false;
            }

            bool changed = false;
            _graphService.BeginSimulation(includeExternalActiveNodes: false, candidates: _allocationQueue);

            for (int i = 0; i < _allocationQueue.Count;)
            {
                Node queuedNode = _allocationQueue[i];
                if (queuedNode == null || queuedNode.IsAllocated)
                {
                    RemoveQueuedNodeAt(i);
                    changed = true;
                    continue;
                }

                if (!_graphService.CanQueuedNodeEventuallyAllocate(queuedNode))
                {
                    RemoveQueuedNodeAt(i);
                    changed = true;
                    continue;
                }

                _graphService.AddSimulatedNode(queuedNode);
                i++;
            }

            _queueValidationRequired = false;
            return changed;
        }

        private bool RemoveQueuedNode(Node node)
        {
            int index = _allocationQueue.IndexOf(node);
            if (index < 0)
                return false;

            RemoveQueuedNodeAt(index);
            return true;
        }

        private void AddQueuedNode(Node node)
        {
            _queueValidationRequired = true;
            _queueOrderDirty = true;
            if (_allocationQueue.Count == 0) _lastQueueDisplayOrder = 0;
            _queueDisplayOrder[node] = ++_lastQueueDisplayOrder;
            _allocationQueue.Add(node);
        }

        private void RemoveQueuedNodeAt(int index)
        {
            _queueOrderDirty = true;
            Node removed = _allocationQueue[index];
            if (!ReferenceEquals(removed, null)) _queueDisplayOrder.Remove(removed);
            _allocationQueue.RemoveAt(index);
            if (index < _fundedPathCount)
            {
                _fundedPathCount--;
                if (_fundedPathCount == 0) _fundedPathIsMultiStep = false;
                if (!ReferenceEquals(removed, null)) _fundedPathSources.Remove(removed);
            }
        }

        private void InsertQueuedNode(int index, Node node, int displayOrder)
        {
            _queueValidationRequired = true;
            _queueOrderDirty = true;
            _queueDisplayOrder[node] = displayOrder;
            _allocationQueue.Insert(index, node);
        }

        private void ClearQueuedNodes()
        {
            _queueValidationRequired = true;
            _queueOrderDirty = true;
            _allocationQueue.Clear();
            _queueDisplayOrder.Clear();
            _lastQueueDisplayOrder = 0;
            ClearFundedPath();
        }

        private void ClearFundedPath()
        {
            _fundedPathCount = 0;
            _fundedPathIsMultiStep = false;
            _fundedPathSources.Clear();
        }

        private void RaiseAllocationQueueChanged()
        {
            _raiseAllocationQueueChanged?.Invoke();
        }

        private void RaiseSkillTreeChanged()
        {
            _raiseSkillTreeChanged?.Invoke();
        }
    }
}
