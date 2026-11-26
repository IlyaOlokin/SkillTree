using Battle;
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

        internal static void ReadStats(BaseUnitModifiers stats, DamageInstance destination)
        {
            foreach (var entry in Entries)
                destination.Damage[entry.type] = stats?.GetStatValue(StatCalculator.GetCorespondingDamageStat(entry.type)) ?? 0f;
        }

        internal static int GetDominant(DamageInstance damage, bool includePhysical = true)
        {
            if (damage?.Damage == null) return 0;
            float largest = 0f;
            int index = 0;
            for (int i = includePhysical ? 0 : 1; i < Entries.Length; i++)
            {
                if (damage.Damage.TryGetValue(Entries[i].type, out float amount) && amount > largest)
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
