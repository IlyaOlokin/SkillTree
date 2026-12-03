using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Skill Tree/Node Power", fileName = "NewNodePowerModifier")]
    public sealed class NodePowerModifier : Modifier
    {
        internal enum Rule
        {
            NearbyAllocations = 0,
            TotalAllocations = 1,
            FartherFromRoot = 2,
            CloserToRoot = 3
        }

        [SerializeField] private Rule rule;
        [SerializeField, Min(0f), Tooltip("Starting Power for Total Allocations. Power per node or link for the other rules.")]
        private float power = 0.02f;
        [SerializeField, Min(1)] private int linkRadius = 3;
        [SerializeField, Min(0f)] private float powerLostPerAllocation = 0.0025f;

        internal Rule PowerRule => rule;
        internal float Power => Mathf.Max(0f, power);
        internal int LinkRadius => Mathf.Max(1, linkRadius);
        internal float PowerLostPerAllocation => Mathf.Max(0f, powerLostPerAllocation);

        public override string GetDescription()
        {
            string percent = (Power * 100f).ToString("0.##");
            switch (rule)
            {
                case Rule.NearbyAllocations:
                    return GameLocalization.FormatModifier(
                        "modifier.nodePower.nearbyAllocations",
                        "Nodes gain +[[0]]% {power|Power} per other allocated node within [[1]] links.",
                        percent, LinkRadius);
                case Rule.TotalAllocations:
                    return GameLocalization.FormatModifier(
                        "modifier.nodePower.totalAllocations",
                        "Nodes gain +[[0]]% {power|Power} and lose [[1]]% {power|Power} per allocated node in the tree.",
                        percent, (PowerLostPerAllocation * 100f).ToString("0.##"));
                case Rule.FartherFromRoot:
                    return GameLocalization.FormatModifier(
                        "modifier.nodePower.fartherFromRoot",
                        "Nodes gain +[[0]]% {power|Power} per link away from the root on their shortest base path.",
                        percent);
                case Rule.CloserToRoot:
                    return GameLocalization.FormatModifier(
                        "modifier.nodePower.closerToRoot",
                        "Nodes gain +[[0]]% {power|Power} per link closer to the root than the farthest node, using base paths.",
                        percent);
                default:
                    return string.Empty;
            }
        }
    }
}
