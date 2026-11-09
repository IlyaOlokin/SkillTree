using System.Collections.Generic;

namespace Battle.CombatLog
{
    public enum CombatLogStageKind
    {
        Calculated,
        IncomingModifiers,
        DamageConversion,
        Armor,
        Resistance,
        MysticNegation,
        DamageMitigation,
        DefenderModifiers,
        Block,
        Parry,
        Barrier,
        BeforeDeferral,
        HealthApplied
    }

    public readonly struct CombatLogStage
    {
        public CombatLogStageKind Kind { get; }
        public CombatLogDamage Damage { get; }

        internal CombatLogStage(CombatLogStageKind kind, CombatLogDamage damage)
        {
            Kind = kind;
            Damage = damage;
        }
    }

    public readonly struct CombatLogEffect
    {
        public string TargetName { get; }
        public string Name { get; }
        public int Count { get; }
        internal long TargetId { get; }
        internal System.Type EffectType { get; }

        internal CombatLogEffect(long targetId, string targetName, System.Type effectType, string name, int count)
        {
            TargetId = targetId;
            TargetName = targetName;
            EffectType = effectType;
            Name = name;
            Count = count;
        }
    }

    /// <summary>Immutable completed attack, independent of actor pooling, resets and later attacks.</summary>
    public sealed class CombatLogEntry
    {
        public long Id { get; }
        public long AttackerId { get; }
        public long DefenderId { get; }
        public bool IsPlayerAttack { get; }
        public string AttackerName { get; }
        public string DefenderName { get; }
        public bool IsEvaded { get; }
        public bool IsCritical { get; }
        public int CriticalLayerCount { get; }
        public bool IsBlocked { get; }
        public bool IsParried { get; }
        public bool IsFatal { get; }
        public CombatLogDamage IncomingDamage { get; }
        public CombatLogDamage HealthDamage { get; }
        public CombatLogDamage DeferredDamage { get; }
        public CombatLogDamage BlockAbsorbed { get; }
        public CombatLogDamage ParryAbsorbed { get; }
        public CombatLogDamage BarrierAbsorbed { get; }
        public int BarriersSpent { get; }
        public float HealthBefore { get; }
        public float HealthAfter { get; }
        public float HealthLost { get; }
        public float Overkill { get; }
        public float HallowedPrevented { get; }
        public float OtherModifiersPrevented { get; }
        public float MysticBefore { get; }
        public float MysticAfter { get; }
        public IReadOnlyList<CombatLogStage> Stages { get; }
        public IReadOnlyList<CombatLogEffect> Effects { get; }
        internal int AttackerInstanceId { get; }
        internal int DefenderInstanceId { get; }

        internal CombatLogEntry(CombatLogEntryBuilder capture)
        {
            Id = capture.Id;
            AttackerId = capture.AttackerId;
            DefenderId = capture.DefenderId;
            AttackerInstanceId = capture.AttackerInstanceId;
            DefenderInstanceId = capture.DefenderInstanceId;
            IsPlayerAttack = capture.IsPlayerAttack;
            AttackerName = capture.AttackerName;
            DefenderName = capture.DefenderName;
            IsEvaded = capture.IsEvaded;
            IsCritical = capture.IsCritical;
            CriticalLayerCount = capture.CriticalLayerCount;
            IsBlocked = capture.IsBlocked;
            IsParried = capture.IsParried;
            IsFatal = capture.IsFatal;
            IncomingDamage = capture.IncomingDamage;
            HealthDamage = capture.HealthDamage;
            DeferredDamage = capture.DeferredDamage;
            BlockAbsorbed = capture.BlockAbsorbed;
            ParryAbsorbed = capture.ParryAbsorbed;
            BarrierAbsorbed = capture.BarrierAbsorbed;
            BarriersSpent = capture.BarriersSpent;
            HealthBefore = capture.HealthBefore;
            HealthAfter = capture.HealthAfter;
            HealthLost = capture.HealthLost;
            Overkill = capture.Overkill;
            HallowedPrevented = capture.HallowedPrevented;
            OtherModifiersPrevented = capture.OtherModifiersPrevented;
            MysticBefore = capture.MysticBefore;
            MysticAfter = capture.MysticAfter;
            Stages = System.Array.AsReadOnly(capture.Stages.ToArray());
            Effects = System.Array.AsReadOnly(capture.Effects.ToArray());
        }
    }
}
