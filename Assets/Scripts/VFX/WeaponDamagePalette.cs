using Battle;
using Battle.CombatLog;
using UnityEngine;
using UnityEngine.VFX;

namespace VFX
{
    internal static class WeaponDamagePalette
    {
        // VFX code zero means no damage. The graph indices and tie order start at one.
        private static readonly (DamageType type, int colorId)[] Entries =
        {
            (DamageType.Physical, Shader.PropertyToID("PhysicalColor")),
            (DamageType.Fire, Shader.PropertyToID("FireColor")),
            (DamageType.Cold, Shader.PropertyToID("ColdColor")),
            (DamageType.Lightning, Shader.PropertyToID("LightningColor")),
            (DamageType.Light, Shader.PropertyToID("LightColor")),
            (DamageType.Darkness, Shader.PropertyToID("DarknessColor"))
        };

        internal static int GetDominant(CombatLogDamage damage, bool includePhysical = true)
        {
            float largest = 0f;
            int index = 0;
            for (int i = includePhysical ? 0 : 1; i < Entries.Length; i++)
            {
                float amount = damage[Entries[i].type];
                if (amount > largest)
                {
                    largest = amount;
                    index = i + 1;
                }
            }
            return index;
        }

        internal static Vector4 GetColor(VisualEffect effect, int index)
        {
            if (index <= 0 || index > Entries.Length || effect == null) return Vector4.one;
            int property = Entries[index - 1].colorId;
            return effect.HasVector4(property) ? effect.GetVector4(property) : Vector4.one;
        }
    }
}
