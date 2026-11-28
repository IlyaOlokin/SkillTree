using System.Collections.Generic;
using Gems;

namespace SkillTree
{
    public sealed class GemPowerInfluenceService
    {
        private readonly Dictionary<Node, float> _powerByNode = new();
        private readonly Dictionary<Node, float> _hoverPowerByNode = new();
        private readonly Dictionary<Node, int> _distancesByNode = new();
        private readonly Queue<Node> _frontier = new();
        private bool _hasCalculated;
        private bool _hasCustomRules;

        public bool RequiresFullRecalculation(Node changedNode)
        {
            return !_hasCalculated || _hasCustomRules || changedNode is SocketNode;
        }

        public void RefreshNodePower(Node node)
        {
            if (node != null && node.CanChangePower)
                node.SetRuntimePower(_powerByNode.TryGetValue(node, out float power) ? power : 0f);
        }

        public void Recalculate(IEnumerable<Node> nodes)
        {
            List<Node> nodeList = CollectNodes(nodes);
            _powerByNode.Clear();
            _hasCustomRules = false;

            for (int i = 0; i < nodeList.Count; i++)
            {
                if (nodeList[i] is SocketNode socketNode)
                    _hasCustomRules |= ApplySocketInfluence(socketNode, _powerByNode);
            }

            for (int i = 0; i < nodeList.Count; i++)
            {
                Node node = nodeList[i];
                if (node == null || !node.CanChangePower)
                    continue;

                node.SetRuntimePower(_powerByNode.TryGetValue(node, out float power) ? power : 0f);
            }
            _hasCalculated = true;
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

        private void BuildDistances(Node sourceNode)
        {
            _distancesByNode.Clear();
            _frontier.Clear();

            if (sourceNode == null)
                return;

            _distancesByNode[sourceNode] = 0;
            _frontier.Enqueue(sourceNode);

            while (_frontier.Count > 0)
            {
                Node current = _frontier.Dequeue();
                int currentDistance = _distancesByNode[current];
                IReadOnlyList<Node> connectedNodes = current.ConnectedNodes;

                for (int i = 0; i < connectedNodes.Count; i++)
                {
                    Node next = connectedNodes[i];
                    if (next == null || _distancesByNode.ContainsKey(next))
                        continue;

                    _distancesByNode[next] = currentDistance + 1;
                    _frontier.Enqueue(next);
                }
            }
        }

        private static List<Node> CollectNodes(IEnumerable<Node> nodes)
        {
            List<Node> nodeList = new();
            if (nodes == null)
                return nodeList;

            foreach (Node node in nodes)
            {
                if (node != null)
                    nodeList.Add(node);
            }

            return nodeList;
        }
    }
}
