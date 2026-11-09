using System;
using UnityEngine;

namespace Battle.CombatLog
{
    public enum CombatLogPreventionKind
    {
        Armor,
        Resistance,
        Block,
        Parry,
        Barrier,
        HallowedHealth,
        MysticNegation,
        DamageMitigation,
        OtherModifiers
    }

    /// <summary>Current level-attempt totals, independent of the bounded attack history.</summary>
    public sealed class CombatLogSummary
    {
        private readonly float[] _prevented = new float[9];

        public CombatLogDamage DamageDealt { get; private set; }
        public CombatLogDamage DamageTaken { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public double AverageDps => ElapsedSeconds > 0d ? DamageDealt.Total / ElapsedSeconds : 0d;
        public float PreventedDamage { get; private set; }
        // A settled balance: amplification is included, unpaid debt is neither taken nor prevented.
        public float IncomingDamage => DamageTaken.Total + PreventedDamage;
        public float OthersPrevented => GetPrevented(CombatLogPreventionKind.HallowedHealth)
            + GetPrevented(CombatLogPreventionKind.MysticNegation)
            + GetPrevented(CombatLogPreventionKind.DamageMitigation)
            + GetPrevented(CombatLogPreventionKind.OtherModifiers);

        public float GetPrevented(CombatLogPreventionKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < _prevented.Length ? _prevented[index] : 0f;
        }

        internal void Reset()
        {
            DamageDealt = default;
            DamageTaken = default;
            ElapsedSeconds = 0d;
            PreventedDamage = 0f;
            Array.Clear(_prevented, 0, _prevented.Length);
        }

        internal void AdvanceTime(float deltaTime)
        {
            if (deltaTime > 0f && !float.IsNaN(deltaTime) && !float.IsInfinity(deltaTime))
                ElapsedSeconds += deltaTime;
        }

        internal void RecordAttack(CombatLogEntry entry, bool incoming)
        {
            if (entry.IsEvaded) return;
            if (!incoming)
            {
                DamageDealt = Add(DamageDealt, entry.HealthDamage);
                return;
            }

            DamageTaken = Add(DamageTaken, entry.HealthDamage);
            AddPrevention(CombatLogPreventionKind.Block, entry.BlockAbsorbed.Total);
            AddPrevention(CombatLogPreventionKind.Parry, entry.ParryAbsorbed.Total);
            AddPrevention(CombatLogPreventionKind.Barrier, entry.BarrierAbsorbed.Total);
            AddPrevention(CombatLogPreventionKind.HallowedHealth, entry.HallowedPrevented);
            AddPrevention(CombatLogPreventionKind.OtherModifiers, entry.OtherModifiersPrevented);

            float previousTotal = entry.IncomingDamage.Total;
            foreach (CombatLogStage stage in entry.Stages)
            {
                float removed = Mathf.Max(0f, previousTotal - stage.Damage.Total);
                switch (stage.Kind)
                {
                    case CombatLogStageKind.Armor:
                        AddPrevention(CombatLogPreventionKind.Armor, removed);
                        break;
                    case CombatLogStageKind.Resistance:
                        AddPrevention(CombatLogPreventionKind.Resistance, removed);
                        break;
                    case CombatLogStageKind.MysticNegation:
                        AddPrevention(CombatLogPreventionKind.MysticNegation, removed);
                        break;
                    case CombatLogStageKind.DamageMitigation:
                        AddPrevention(CombatLogPreventionKind.DamageMitigation, removed);
                        break;
                }
                // Conversion, damage deferral and mystic-resource changes are not prevention.
                previousTotal = stage.Damage.Total;
            }
        }

        internal void RecordUnlistedDamage(CombatLogDamage damage, bool incoming, float playerCreditFraction)
        {
            if (incoming) DamageTaken = Add(DamageTaken, damage);
            else if (playerCreditFraction > 0f)
                DamageDealt = Add(DamageDealt, Scale(damage, Mathf.Clamp01(playerCreditFraction)));
        }

        private void AddPrevention(CombatLogPreventionKind kind, float amount)
        {
            amount = Positive(amount);
            _prevented[(int)kind] += amount;
            PreventedDamage += amount;
        }

        private static CombatLogDamage Add(CombatLogDamage left, CombatLogDamage right)
            => new CombatLogDamage(left.Physical + Positive(right.Physical), left.Fire + Positive(right.Fire),
                left.Cold + Positive(right.Cold), left.Lightning + Positive(right.Lightning),
                left.Light + Positive(right.Light), left.Darkness + Positive(right.Darkness));

        private static CombatLogDamage Scale(CombatLogDamage damage, float fraction)
            => new CombatLogDamage(damage.Physical * fraction, damage.Fire * fraction,
                damage.Cold * fraction, damage.Lightning * fraction, damage.Light * fraction, damage.Darkness * fraction);

        private static float Positive(float amount)
            => float.IsNaN(amount) || float.IsInfinity(amount) ? 0f : Mathf.Max(0f, amount);
    }

    /// <summary>Observes direct HP damage without adding it to the attack list.</summary>
    internal static class CombatLogDamageEvents
    {
        internal static event Action<Unit, CombatLogDamage, float> UnlistedDamageApplied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => UnlistedDamageApplied = null;

        internal static void Record(Unit target, DamageInstance damage, float playerCreditFraction)
        {
            if (UnlistedDamageApplied == null || target == null || damage == null) return;
            // These paths call Health directly, which does not apply Light/Darkness.
            CombatLogDamage applied = CombatLogDamage.Capture(damage).WithoutMystic();
            foreach (Action<Unit, CombatLogDamage, float> listener in UnlistedDamageApplied.GetInvocationList())
            {
                try { listener(target, applied, playerCreditFraction); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }
    }
}
