using SkillTree;
using UnityEngine;

namespace Visual
{
    /// <summary>Previews this Big node's own passive Wisp grants, even before allocation.</summary>
    [DisallowMultipleComponent]
    public sealed class NodeWispVisual : MonoBehaviour
    {
        [SerializeField] private Node node;
        [SerializeField] private WispOrbitVisual wispVisual;

        private void OnEnable()
        {
            if (node != null) node.OnNodeChanged += Refresh;
            Refresh(node);
        }

        private void OnDisable()
        {
            if (node != null) node.OnNodeChanged -= Refresh;
            if (wispVisual != null) wispVisual.Clear();
        }

        private void Refresh(Node changedNode)
        {
            if (wispVisual == null || !Application.isPlaying) return;
            foreach (StatType type in WispOrbitVisual.Types)
            {
                float added = 0f, increased = 0f, more = 1f;
                if (node != null && node.NodeType == NodeType.Big && node.Modifiers != null)
                {
                    foreach (Modifier modifier in node.Modifiers)
                    {
                        if (!(modifier is BaseModifier baseModifier)
                            || baseModifier.modifierContainer == null
                            || baseModifier.modifierContainer.statType != type) continue;
                        ModifierContainer grant = baseModifier.modifierContainer;
                        switch (grant.modifierType)
                        {
                            case ModifierType.Added: added += grant.value; break;
                            case ModifierType.Increased: increased += grant.value; break;
                            case ModifierType.More: more *= 1f + grant.value; break;
                        }
                    }
                }
                // Normalize only after all contributions of this type have combined.
                wispVisual.SetCount(type, added * (1f + increased) * more);
            }
        }
    }
}
