using UnityEngine;

namespace Items
{
    [CreateAssetMenu(menuName = "Items/Consumables/Dark Soul", fileName = "DarkSoulConsumable")]
    public sealed class DarkSoulConsumableDefinition : ConsumableItemDefinition
    {
        [SerializeField, Tooltip("The Expansion ID of the target Limited Zone.")]
        private string targetZoneId;
        [SerializeField] private string targetNodeId;

        protected override bool TryConsume(ItemUseContext context)
        {
            var tree = context.Player.SkillTree;
            return tree != null && tree.TryUseDarkSoul(targetZoneId, targetNodeId, context.TreeCamera);
        }
    }
}
