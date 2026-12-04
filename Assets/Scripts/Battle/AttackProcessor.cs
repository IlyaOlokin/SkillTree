using System.Collections.Generic;
using System;
using SkillTree;
using UnityEngine;

namespace Battle
{
    public static class AttackProcessor
    {
        private static readonly Queue<Action> _postAttackActions = new Queue<Action>();
        private static readonly Stack<List<CollectedModifier>> _modifierBuffers = new Stack<List<CollectedModifier>>();
        private static readonly DamageType[] DamageTypes = (DamageType[])Enum.GetValues(typeof(DamageType));
        private static int _attackDepth;
        private static long _attackSequence;
        private static CombatLog.CombatLogEntryBuilder _activeCombatLogCapture;
        public static event Action<CombatLog.CombatLogEntry> OnAttackResolved;
        internal static float CurrentPlayerDamageCredit => _activeCombatLogCapture != null
            && _activeCombatLogCapture.IsPlayerAttack ? 1f : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _postAttackActions.Clear();
            _modifierBuffers.Clear();
            _attackDepth = 0;
            _attackSequence = 0;
            _activeCombatLogCapture = null;
            OnAttackResolved = null;
            CombatLog.CombatLogEntryBuilder.ResetIdentitySequence();
        }

        public static void HandleAttack(Unit attackerUnit, DamageInfo damageInfo, ITarget defender)
        {
            // Pin dynamic target providers once, including callers outside Attacker.
            Unit defenderUnit = defender?.UnitObject;
            if (defenderUnit == null)
            {
                return;
            }

            defender = defenderUnit;
            var previousCapture = damageInfo.CombatLogCapture;
            var previousActiveCapture = _activeCombatLogCapture;
            var capture = OnAttackResolved != null
                ? new CombatLog.CombatLogEntryBuilder(++_attackSequence, attackerUnit, defenderUnit) : null;
            damageInfo.CombatLogCapture = capture;
            _activeCombatLogCapture = capture;
            _attackDepth++;
            try
            {
                // All Modifiers are applied on unit update
#if UNITY_EDITOR
                int attackerStateHashBefore = attackerUnit.BaseUnitModifiers.ComputeDeterministicHash();
                int attackerStatRevisionBefore = attackerUnit.StatRevision;
#endif
                AttackContext context = new AttackContext(attackerUnit, defender, damageInfo);

                RunModifiers(ModifierPriority.OnAttack, attackerUnit, context, beforeEvasion: true);
                StatCalculator.RecalculateAttackStat(damageInfo.BaseUnitModifiers, StatType.Accuracy);
                
                //Evasion
                if (Evasion.ApplyEvasion(defender.UnitObject,
                    damageInfo.BaseUnitModifiers.GetStatValue(StatType.Accuracy)))
                {
                    context.IsEvaded = true;
                    StatCalculator.LightRecalculateAttackStats(damageInfo.BaseUnitModifiers);
                    var evadedDamage = CombatLog.CombatLogDamage.CaptureStats(damageInfo.BaseUnitModifiers);
                    damageInfo.DamageBeforeDefence = evadedDamage;
                    Pain.ApplyPainEffect(context);
                    Vengeance.ApplyVengeanceEffect(context);
                    context.ConsumeQueuedEffects();
                    attackerUnit.NotifyAttackDamagePresentation(damageInfo.Hand, evadedDamage);
                    defender.OnHitEvaded(damageInfo);
                    attackerUnit.OnAttackMissed(defender);
                    PublishReceipt(capture, context);
#if UNITY_EDITOR
                    AssertAttackerSnapshotIntegrity(attackerUnit, attackerStateHashBefore, attackerStatRevisionBefore);
#endif
                    return;
                }

                attackerUnit.OnHitLanded(defender);
                
                Overcharge.ApplyOverchargeEffect(context);
                Pain.ApplyPainEffect(context);
                Vengeance.ApplyVengeanceEffect(context);
                RunModifiers(ModifierPriority.OnAttack, attackerUnit, context);

                StatCalculator.RecalculateAttackStat(damageInfo.BaseUnitModifiers, StatType.CritChance);
                DamageCalculator.RollCriticalHit(damageInfo);
                CriticalCharge.ApplyCriticalCharge(context);
                RunModifiers(ModifierPriority.AfterCriticalHit, attackerUnit, context);

                DamageCalculator.CalculateAttackDamage(damageInfo);
                var damageBeforeDefence = CombatLog.CombatLogDamage.Capture(damageInfo.DamageInstance);
                damageInfo.DamageBeforeDefence = damageBeforeDefence;
                attackerUnit.NotifyAttackDamagePresentation(damageInfo.Hand, damageBeforeDefence);
                if (capture != null)
                {
                    capture.IsCritical = damageInfo.IsCritical;
                    capture.CriticalLayerCount = damageInfo.CriticalLayerCount;
                    capture.IncomingDamage = damageBeforeDefence;
                    capture.AddStage(CombatLog.CombatLogStageKind.Calculated, damageInfo.DamageInstance);
                }

                RunModifiers(ModifierPriority.IncomingPreMitigation, defender.UnitObject, context);
                context.RecalculateDefenderStats();
                capture?.AddStage(CombatLog.CombatLogStageKind.IncomingModifiers, damageInfo.DamageInstance);
                ApplyElementalDamageTakenAsPhysical(damageInfo.DamageInstance, context.DefenderModifiers);
                capture?.AddStage(CombatLog.CombatLogStageKind.DamageConversion, damageInfo.DamageInstance);
                
                //Mitigation
                Armor.ApplyArmorMitigation(damageInfo.DamageInstance, defender.UnitObject, attackerUnit, context.DefenderModifiers);
                capture?.AddStage(CombatLog.CombatLogStageKind.Armor, damageInfo.DamageInstance);
                Resistance.ApplyResistanceMitigation(damageInfo, defender.UnitObject, context.DefenderModifiers);
                capture?.AddStage(CombatLog.CombatLogStageKind.Resistance, damageInfo.DamageInstance);
                MysticNegation.ApplyMysticNegationMitigation(damageInfo.DamageInstance, defender.UnitObject,
                    context.AdditionalMysticNegation, context.DefenderModifiers);
                capture?.AddStage(CombatLog.CombatLogStageKind.MysticNegation, damageInfo.DamageInstance);
                ApplyDamageMitigation(damageInfo.DamageInstance, context.DefenderModifiers);
                capture?.AddStage(CombatLog.CombatLogStageKind.DamageMitigation, damageInfo.DamageInstance);
                
                RunModifiers(ModifierPriority.OnGettingHit, defender.UnitObject, context);
                capture?.AddStage(CombatLog.CombatLogStageKind.DefenderModifiers, damageInfo.DamageInstance);
                
                // Ailments
                Bleed.Apply(attackerUnit, damageInfo, defender.UnitObject);
                Ignite.Apply(attackerUnit, damageInfo, defender.UnitObject);
                Chill.Apply(attackerUnit, damageInfo, defender.UnitObject);
                Overcharge.Apply(attackerUnit, damageInfo, defender.UnitObject);
                Sunder.Apply(attackerUnit, damageInfo, defender.UnitObject);
                Distract.Apply(attackerUnit, damageInfo, defender.UnitObject);
                Expose.Apply(attackerUnit, damageInfo, defender.UnitObject);

                //Block
                var beforeBlock = capture != null ? CombatLog.CombatLogDamage.Capture(damageInfo.DamageInstance) : default;
                if (Block.ApplyBlock(damageInfo.DamageInstance, defender.UnitObject, out float blockPower, context.DefenderModifiers))
                {
                    capture?.RecordBlock(beforeBlock, damageInfo.DamageInstance);
                    context.IsBlocked = true;
                    damageInfo.IsBlocked = true;
                    defender.OnHitBlock(damageInfo.DamageInstance);
                    Parry.Apply(context, blockPower);
                    defender.UnitObject.NotifyBlockResolved(context);
                }
                
                //Damage
                DamageInstance damageDealt = defender.ReceiveDamage(damageInfo);
                Chill.TryApplyFreeze(damageInfo, defender.UnitObject);
                context.ResolveSuccessfulHitSideEffects();
                LifeSteal.Apply(attackerUnit, damageInfo, damageDealt);
                if (damageInfo.IsCritical)
                {
                    attackerUnit.OnCritLanded(defender);
                }
                else
                {
                    attackerUnit.OnNonCritLanded(defender);
                }
                attackerUnit.DamageDealt(damageDealt);
                context.ConsumeQueuedEffects();
                PublishReceipt(capture, context);
#if UNITY_EDITOR
                AssertAttackerSnapshotIntegrity(attackerUnit, attackerStateHashBefore, attackerStatRevisionBefore);
#endif
            }
            finally
            {
                damageInfo.CombatLogCapture = previousCapture;
                _activeCombatLogCapture = previousActiveCapture;
                _attackDepth--;
                if (_attackDepth == 0)
                {
                    FlushPostAttackActions();
                }
            }
        }

        internal static void RecordEffectApplied(Unit target, BaseEffect effect)
        {
            if (_activeCombatLogCapture == null) return;
            try { _activeCombatLogCapture.RecordEffect(target, effect); }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        private static void PublishReceipt(CombatLog.CombatLogEntryBuilder capture, AttackContext context)
        {
            if (capture == null || OnAttackResolved == null) return;
            var entry = capture.Complete(context);
            foreach (Action<CombatLog.CombatLogEntry> listener in OnAttackResolved.GetInvocationList())
            {
                try { listener(entry); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        private static void ApplyElementalDamageTakenAsPhysical(DamageInstance damage, BaseUnitModifiers defenderModifiers)
        {
            float chance = Mathf.Clamp01(defenderModifiers.GetStatValue(StatType.ElementalDamageTakenAsPhysicalChance));
            var amounts = damage.Damage;
            float elemental = amounts[DamageType.Fire] + amounts[DamageType.Cold] + amounts[DamageType.Lightning];
            if (elemental <= 0f || chance <= 0f || (chance < 1f && UnityEngine.Random.Range(0f, 1f) >= chance))
                return;

            amounts[DamageType.Physical] += elemental;
            amounts[DamageType.Fire] = 0f;
            amounts[DamageType.Cold] = 0f;
            amounts[DamageType.Lightning] = 0f;
        }

        public static void ApplyDamageMitigation(DamageInstance damage, BaseUnitModifiers defenderModifiers)
        {
            foreach (DamageType damageType in DamageTypes)
            {
                if (!damage.Damage.ContainsKey(damageType))
                    continue;

                float mitigation = defenderModifiers.GetStatValue(StatCalculator.GetCorrespondingDamageMitigationStat(damageType));
                damage.Damage[damageType] *= 1f - Mathf.Clamp01(mitigation);
            }
        }

        public static void RunAfterCurrentAttack(Action action)
        {
            if (action == null)
            {
                return;
            }

            if (_attackDepth > 0)
            {
                _postAttackActions.Enqueue(action);
                return;
            }

            action();
        }

        private static void FlushPostAttackActions()
        {
            while (_postAttackActions.Count > 0)
            {
                Action action = _postAttackActions.Dequeue();
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        private static void RunModifiers(
            ModifierPriority priority,
            Unit owner,
            AttackContext context,
            bool beforeEvasion = false)
        {
            // Each phase gets its own snapshot, including during nested attacks.
            // Recollect to preserve callbacks changing modifiers between phases.
            var mods = _modifierBuffers.Count > 0 ? _modifierBuffers.Pop() : new List<CollectedModifier>();
            try
            {
                owner.GetAllModifiers(mods);
                foreach (CollectedModifier mod in mods)
                {
                    if (mod.IsInPriority(priority)
                        && (priority != ModifierPriority.OnAttack || mod.Modifier.RunsBeforeEvasion == beforeEvasion)
                        && mod.IsApplicable(owner))
                    {
                        bool captureReduction = _activeCombatLogCapture != null
                            && (priority == ModifierPriority.IncomingPreMitigation || priority == ModifierPriority.OnGettingHit);
                        float beforeTotal = captureReduction
                            ? CombatLog.CombatLogDamage.Capture(context.DamageInfo.DamageInstance).Total : 0f;
                        mod.ApplyEffect(context);
                        if (captureReduction)
                            _activeCombatLogCapture.RecordModifierReduction(mod.Modifier, beforeTotal, context.DamageInfo.DamageInstance);
                    }
                }
            }
            finally
            {
                mods.Clear();
                _modifierBuffers.Push(mods);
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void AssertAttackerSnapshotIntegrity(Unit attackerUnit, int attackerStateHashBefore, int statRevisionBefore)
        {
            // Paused/unregistered actors can legitimately rebuild during callbacks.
            if (attackerUnit.StatRevision != statRevisionBefore) return;
            int attackerStateHashAfter = attackerUnit.BaseUnitModifiers.ComputeDeterministicHash();
            Debug.Assert(
                attackerStateHashBefore == attackerStateHashAfter,
                "Attack pipeline mutated attacker BaseUnitModifiers. Mutate DamageInfo snapshot instead.");
        }
    }
}

