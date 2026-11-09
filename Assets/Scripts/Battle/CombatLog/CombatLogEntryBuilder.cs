using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Battle.CombatLog
{
    /// <summary>Attack-local observer. It never writes combat state or retains actors in the result.</summary>
    internal sealed class CombatLogEntryBuilder
    {
        private static long _nextActorId;
        internal long Id;
        internal long AttackerId;
        internal long DefenderId;
        internal int AttackerInstanceId;
        internal int DefenderInstanceId;
        internal bool IsPlayerAttack;
        internal string AttackerName;
        internal string DefenderName;
        internal bool IsEvaded;
        internal bool IsCritical;
        internal int CriticalLayerCount;
        internal bool IsBlocked;
        internal bool IsParried;
        internal bool IsFatal;
        internal CombatLogDamage IncomingDamage;
        internal CombatLogDamage HealthDamage;
        internal CombatLogDamage DeferredDamage;
        internal CombatLogDamage BlockAbsorbed;
        internal CombatLogDamage ParryAbsorbed;
        internal CombatLogDamage BarrierAbsorbed;
        internal int BarriersSpent;
        internal float HealthBefore;
        internal float HealthAfter;
        internal float HealthLost;
        internal float Overkill;
        internal float HallowedPrevented;
        internal float OtherModifiersPrevented;
        internal float MysticBefore;
        internal float MysticAfter;
        internal readonly List<CombatLogStage> Stages = new List<CombatLogStage>(13);
        internal readonly List<CombatLogEffect> Effects = new List<CombatLogEffect>();

        internal CombatLogEntryBuilder(long id, Unit attacker, Unit defender)
        {
            Id = id;
            AttackerId = ActorId(attacker);
            DefenderId = ActorId(defender);
            AttackerInstanceId = attacker.GetInstanceID();
            DefenderInstanceId = defender.GetInstanceID();
            IsPlayerAttack = attacker is PlayerUnit;
            AttackerName = ActorName(attacker);
            DefenderName = ActorName(defender);
            HealthBefore = HealthAfter = defender.health != null ? defender.health.CurrentHealth : 0f;
            MysticBefore = MysticAfter = defender.mysticHealth != null ? defender.mysticHealth.AbsorptionSigned : 0f;
        }

        internal static void ResetIdentitySequence() => _nextActorId = 0;

        internal void AddStage(CombatLogStageKind kind, DamageInstance damage)
            => Stages.Add(new CombatLogStage(kind, CombatLogDamage.Capture(damage)));

        internal void RecordModifierReduction(SkillTree.Modifier modifier, float beforeTotal, DamageInstance after)
        {
            float prevented = Mathf.Max(0f, beforeTotal - CombatLogDamage.Capture(after).Total);
            if (modifier is SkillTree.HallowedDamageTakenModifier) HallowedPrevented += prevented;
            else OtherModifiersPrevented += prevented;
        }

        internal void RecordEffect(Unit target, BaseEffect effect)
        {
            if (target == null || effect == null || !effect.ShowStatusIcon) return;

            int instanceId = target.GetInstanceID();
            long targetId;
            string targetName;
            if (instanceId == AttackerInstanceId && target.CombatLogActorId == AttackerId)
            {
                targetId = AttackerId;
                targetName = AttackerName;
            }
            else if (instanceId == DefenderInstanceId && target.CombatLogActorId == DefenderId)
            {
                targetId = DefenderId;
                targetName = DefenderName;
            }
            else return;

            System.Type effectType = effect.GetType();
            for (int i = 0; i < Effects.Count; i++)
            {
                CombatLogEffect recorded = Effects[i];
                if (recorded.TargetId != targetId || recorded.EffectType != effectType) continue;
                Effects[i] = new CombatLogEffect(targetId, targetName, effectType, recorded.Name, recorded.Count + 1);
                return;
            }

            Effects.Add(new CombatLogEffect(targetId, targetName, effectType, effect.GetCombatLogDisplayName(), 1));
        }

        internal void RecordBlock(CombatLogDamage before, DamageInstance damage)
        {
            BlockAbsorbed = CombatLogDamage.Removed(before, CombatLogDamage.Capture(damage));
            AddStage(CombatLogStageKind.Block, damage);
        }

        internal void RecordParry(CombatLogDamage before, DamageInstance damage)
        {
            ParryAbsorbed = CombatLogDamage.Removed(before, CombatLogDamage.Capture(damage));
            AddStage(CombatLogStageKind.Parry, damage);
        }

        internal void RecordBarrier(CombatLogDamage before, DamageInstance damage, int barriersSpent)
        {
            BarrierAbsorbed = CombatLogDamage.Removed(before, CombatLogDamage.Capture(damage));
            BarriersSpent = barriersSpent;
            AddStage(CombatLogStageKind.Barrier, damage);
        }

        internal void RecordMystic(float before, float after)
        {
            MysticBefore = before;
            MysticAfter = after;
        }

        internal void RecordDeferral(CombatLogDamage before, DamageInstance after)
            => DeferredDamage = CombatLogDamage.Removed(before, CombatLogDamage.Capture(after)).WithoutMystic();

        internal void RecordHealth(float before, float after, DamageInstance appliedDamage)
        {
            HealthBefore = before;
            HealthAfter = after;
            HealthDamage = CombatLogDamage.Capture(appliedDamage);
            float rawLoss = Mathf.Max(0f, before - after);
            HealthLost = Mathf.Min(Mathf.Max(0f, before), rawLoss);
            Overkill = Mathf.Max(0f, rawLoss - Mathf.Max(0f, before));
            AddStage(CombatLogStageKind.HealthApplied, appliedDamage);
        }

        internal void RecordDeath() => IsFatal = true;

        internal CombatLogEntry Complete(AttackContext context)
        {
            IsEvaded = context.IsEvaded;
            IsBlocked = context.IsBlocked;
            IsParried = context.IsParried;
            return new CombatLogEntry(this);
        }

        private static long ActorId(Unit unit)
        {
            if (unit.CombatLogActorId == 0) unit.CombatLogActorId = ++_nextActorId;
            return unit.CombatLogActorId;
        }

        private static string ActorName(Unit unit)
            => unit is PlayerUnit ? "You" : "Enemy " +
                (unit is EnemyUnit enemy ? enemy.BattleSlotNumber : 1).ToString(CultureInfo.InvariantCulture);
    }
}
