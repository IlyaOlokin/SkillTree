using System;
using System.Collections.Generic;
using SkillTree;
using UnityEngine;

namespace Visual
{
    [Flags]
    public enum NodeDamageAuraKind
    {
        None = 0,
        Light = 1,
        Darkness = 2,
        Both = Light | Darkness
    }

    public enum NodeDamageAuraMode
    {
        Auto,
        None,
        Light,
        Darkness,
        Both
    }

    /// <summary>Visual identity from authored numeric modifiers, independent of collected unit stats.</summary>
    public static class NodeDamageAuraClassifier
    {
        private static readonly Dictionary<Modifier, NodeDamageAuraKind> ModifierKinds = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void InvalidateCache()
        {
            ModifierKinds.Clear();
        }

        public static NodeDamageAuraKind Classify(Node node, NodeDamageAuraMode mode)
        {
            switch (mode)
            {
                case NodeDamageAuraMode.None: return NodeDamageAuraKind.None;
                case NodeDamageAuraMode.Light: return NodeDamageAuraKind.Light;
                case NodeDamageAuraMode.Darkness: return NodeDamageAuraKind.Darkness;
                case NodeDamageAuraMode.Both: return NodeDamageAuraKind.Both;
            }

            NodeDamageAuraKind kind = NodeDamageAuraKind.None;
            if (node == null || node.Modifiers == null)
                return kind;

            for (int i = 0; i < node.Modifiers.Count; i++)
            {
                Modifier modifier = node.Modifiers[i];
                if (modifier == null)
                    continue;

                if (!ModifierKinds.TryGetValue(modifier, out NodeDamageAuraKind modifierKind))
                {
                    modifierKind = ClassifyModifier(modifier);
                    ModifierKinds.Add(modifier, modifierKind);
                }

                kind |= modifierKind;
            }

            return kind;
        }

        private static NodeDamageAuraKind ClassifyModifier(Modifier modifier)
        {
            if (modifier is not BaseModifier baseModifier || baseModifier.modifierContainer == null)
                return NodeDamageAuraKind.None;

            var container = baseModifier.modifierContainer;
            if (!(container.value > 0f) ||
                (container.modifierType != ModifierType.Added &&
                 container.modifierType != ModifierType.Increased &&
                 container.modifierType != ModifierType.More))
                return NodeDamageAuraKind.None;

            return container.statType switch
            {
                StatType.LightDamage => NodeDamageAuraKind.Light,
                StatType.DarknessDamage => NodeDamageAuraKind.Darkness,
                _ => NodeDamageAuraKind.None
            };
        }
    }
}
