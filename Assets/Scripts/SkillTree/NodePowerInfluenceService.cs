using System;
using System.Collections.Generic;
using Gems;

namespace SkillTree
{
    internal sealed class NodePowerInfluenceService
    {
        private readonly Dictionary<Node, float> _powerByNode = new();
        private readonly Dictionary<Node, float> _hoverPowerByNode = new();
        private readonly Dictionary<Node, int> _distancesByNode = new();
        private readonly Queue<Node> _frontier = new();
        private readonly List<NodePowerModifier> _treeModifiers = new();
        private readonly List<Node> _allocatedNodes = new();
        private readonly Dictionary<int, float> _nearbyPowerByRadius = new();
        private bool _hasCalculated;
        private bool _hasCustomGemRules;

        public bool RequiresFullRecalculation(Node changedNode)
        {
            return !_hasCalculated || _hasCustomGemRules || _treeModifiers.Count > 0
                || changedNode is SocketNode || HasActiveNodePowerModifier(changedNode);
        }

        public void RefreshNodePower(Node node)
        {
            if (node != null && node.CanChangePower)
                node.SetRuntimePower(_powerByNode.TryGetValue(node, out float power) ? power : 0f);
        }

        public void Recalculate(Node root)
        {
            List<Node> nodeList = new();
            NodeGraphTraversalService.Traverse(root, nodeList.Add);
            _powerByNode.Clear();
            _hasCustomGemRules = false;
            _treeModifiers.Clear();
            _allocatedNodes.Clear();

            foreach (Node node in nodeList)
            {
                if (node.IsAllocated)
                    _allocatedNodes.Add(node);
                if (!node.IsActive || node.IsInfinite)
                    continue;

                CollectTreeModifiers(node.Modifiers);
                if (node is SocketNode socket)
                {
                    _hasCustomGemRules |= ApplySocketInfluence(socket, _powerByNode);
                    if (socket.IsGemActive && socket.SocketedGem.Kind == GemKind.LocalModifiers)
                        CollectTreeModifiers(socket.SocketedGem.Definition.ModifierTemplates);
                }
            }

            ApplyTreeModifiers(root, nodeList);

            foreach (Node node in nodeList)
                RefreshNodePower(node);
            _hasCalculated = true;
        }

        private static bool HasActiveNodePowerModifier(Node node)
        {
            if (node == null || !node.IsActive || node.IsInfinite || node.Modifiers == null)
                return false;

            foreach (Modifier modifier in node.Modifiers)
            {
                if (modifier is NodePowerModifier && modifier != null)
                    return true;
            }
            return false;
        }

        private void CollectTreeModifiers(IReadOnlyList<Modifier> modifiers)
        {
            if (modifiers == null)
                return;

            foreach (Modifier modifier in modifiers)
            {
                if (modifier is NodePowerModifier treeModifier && treeModifier != null)
                    _treeModifiers.Add(treeModifier);
            }
        }

        private void ApplyTreeModifiers(Node root, List<Node> nodes)
        {
            if (_treeModifiers.Count == 0)
                return;

            _nearbyPowerByRadius.Clear();
            int maxRadius = 0;
            float flatPower = 0f;
            float outwardPowerPerLink = 0f;
            float inwardPowerPerLink = 0f;

            foreach (NodePowerModifier modifier in _treeModifiers)
            {
                switch (modifier.PowerRule)
                {
                    case NodePowerModifier.Rule.NearbyAllocations:
                        int radius = modifier.LinkRadius;
                        _nearbyPowerByRadius.TryGetValue(radius, out float powerPerNode);
                        _nearbyPowerByRadius[radius] = powerPerNode + modifier.Power;
                        maxRadius = Math.Max(maxRadius, radius);
                        break;
                    case NodePowerModifier.Rule.TotalAllocations:
                        flatPower += modifier.Power - modifier.PowerLostPerAllocation * _allocatedNodes.Count;
                        break;
                    case NodePowerModifier.Rule.FartherFromRoot:
                        outwardPowerPerLink += modifier.Power;
                        break;
                    case NodePowerModifier.Rule.CloserToRoot:
                        inwardPowerPerLink += modifier.Power;
                        break;
                }
            }

            if (flatPower != 0f || outwardPowerPerLink != 0f || inwardPowerPerLink != 0f)
            {
                int maxDepth = 0;
                if (outwardPowerPerLink != 0f || inwardPowerPerLink != 0f)
                    maxDepth = BuildDistances(root);

                foreach (Node node in nodes)
                {
                    if (!node.CanChangePower)
                        continue;

                    float power = flatPower;
                    if (maxDepth > 0 && _distancesByNode.TryGetValue(node, out int depth))
                        power += outwardPowerPerLink * depth + inwardPowerPerLink * (maxDepth - depth);
                    AddPower(node, power);
                }
            }

            if (maxRadius > 0)
                ApplyNearbyAllocationPower(maxRadius);
        }

        private void ApplyNearbyAllocationPower(int maxRadius)
        {
            // Authored links are bidirectional. Walk outward from each allocated
            // node so even unallocated recipients can receive the bonus.
            foreach (Node allocatedNode in _allocatedNodes)
            {
                BuildDistances(allocatedNode, maxRadius);
                foreach (var target in _distancesByNode)
                {
                    if (target.Value == 0 || !target.Key.CanChangePower)
                        continue;

                    float power = 0f;
                    foreach (var rule in _nearbyPowerByRadius)
                    {
                        if (target.Value <= rule.Key)
                            power += rule.Value;
                    }
                    AddPower(target.Key, power);
                }
            }
        }

        private void AddPower(Node node, float power)
        {
            if (power == 0f)
                return;

            _powerByNode.TryGetValue(node, out float current);
            _powerByNode[node] = current + power;
        }

        internal void CollectAffectedNodes(SocketNode socketNode, List<Node> affectedNodes)
        {
            affectedNodes.Clear();
            ApplySocketInfluence(socketNode, _hoverPowerByNode);

            foreach (KeyValuePair<Node, float> entry in _hoverPowerByNode)
            {
                if (entry.Value > 0f && entry.Key != null && entry.Key.CanChangePower)
                    affectedNodes.Add(entry.Key);
            }

            _hoverPowerByNode.Clear();
        }

        private bool ApplySocketInfluence(SocketNode socketNode, Dictionary<Node, float> powerByNode)
        {
            if (socketNode == null || !socketNode.IsGemActive || socketNode.SocketedGem.Kind != GemKind.NodeInfluence)
                return false;

            IReadOnlyList<GemPowerInfluenceRule> influenceRules = socketNode.SocketedGem.Definition.PowerInfluenceRules;
            if (influenceRules.Count == 0)
                return false;

            bool hasCustomRules = false;
            BuildDistances(socketNode);

            for (int i = 0; i < influenceRules.Count; i++)
            {
                GemPowerInfluenceRule influenceRule = influenceRules[i];
                // Only these sealed built-in rules depend solely on authored
                // distance and power eligibility. Keep full updates for extensions.
                if (influenceRule != null
                    && influenceRule is not WithinDistanceGemPowerInfluenceRule
                    && influenceRule is not ExactDistanceGemPowerInfluenceRule)
                    hasCustomRules = true;
                influenceRule?.Apply(socketNode, _distancesByNode, powerByNode);
            }

            return hasCustomRules;
        }

        private int BuildDistances(Node sourceNode, int maxDistance = int.MaxValue)
        {
            _distancesByNode.Clear();
            _frontier.Clear();

            if (sourceNode == null)
                return 0;

            _distancesByNode[sourceNode] = 0;
            _frontier.Enqueue(sourceNode);
            int farthestDistance = 0;

            while (_frontier.Count > 0)
            {
                Node current = _frontier.Dequeue();
                int currentDistance = _distancesByNode[current];
                if (currentDistance == maxDistance)
                    continue;

                IReadOnlyList<Node> connectedNodes = current.ConnectedNodes;

                for (int i = 0; i < connectedNodes.Count; i++)
                {
                    Node next = connectedNodes[i];
                    if (next == null || _distancesByNode.ContainsKey(next))
                        continue;

                    farthestDistance = currentDistance + 1;
                    _distancesByNode[next] = farthestDistance;
                    _frontier.Enqueue(next);
                }
            }

            return farthestDistance;
        }
    }
}
