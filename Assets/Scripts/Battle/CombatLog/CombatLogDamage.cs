using UnityEngine;

namespace Battle.CombatLog
{
    /// <summary>A value snapshot; never retains the mutable attack damage dictionary.</summary>
    public readonly struct CombatLogDamage
    {
        public float Physical { get; }
        public float Fire { get; }
        public float Cold { get; }
        public float Lightning { get; }
        public float Light { get; }
        public float Darkness { get; }
        public float HealthTotal => Physical + Fire + Cold + Lightning;
        public float Total => HealthTotal + Light + Darkness;

        public CombatLogDamage(float physical, float fire, float cold, float lightning, float light, float darkness)
        {
            Physical = physical;
            Fire = fire;
            Cold = cold;
            Lightning = lightning;
            Light = light;
            Darkness = darkness;
        }

        public float this[DamageType type] => type switch
        {
            DamageType.Physical => Physical,
            DamageType.Fire => Fire,
            DamageType.Cold => Cold,
            DamageType.Lightning => Lightning,
            DamageType.Light => Light,
            DamageType.Darkness => Darkness,
            _ => 0f
        };

        internal static CombatLogDamage Capture(DamageInstance damage)
        {
            if (damage == null) return default;
            return new CombatLogDamage(Read(damage, DamageType.Physical), Read(damage, DamageType.Fire),
                Read(damage, DamageType.Cold), Read(damage, DamageType.Lightning),
                Read(damage, DamageType.Light), Read(damage, DamageType.Darkness));
        }

        internal static CombatLogDamage CaptureStats(BaseUnitModifiers stats)
        {
            if (stats == null) return default;
            return new CombatLogDamage(
                stats.GetStatValue(StatType.PhysicalDamage), stats.GetStatValue(StatType.FireDamage),
                stats.GetStatValue(StatType.ColdDamage), stats.GetStatValue(StatType.LightningDamage),
                stats.GetStatValue(StatType.LightDamage), stats.GetStatValue(StatType.DarknessDamage));
        }

        internal static CombatLogDamage Removed(CombatLogDamage before, CombatLogDamage after)
            => new CombatLogDamage(Mathf.Max(0f, before.Physical - after.Physical),
                Mathf.Max(0f, before.Fire - after.Fire), Mathf.Max(0f, before.Cold - after.Cold),
                Mathf.Max(0f, before.Lightning - after.Lightning), Mathf.Max(0f, before.Light - after.Light),
                Mathf.Max(0f, before.Darkness - after.Darkness));

        internal CombatLogDamage WithoutMystic()
            => new CombatLogDamage(Physical, Fire, Cold, Lightning, 0f, 0f);

        private static float Read(DamageInstance damage, DamageType type)
            => damage.Damage != null && damage.Damage.TryGetValue(type, out float value) ? value : 0f;
    }
}
