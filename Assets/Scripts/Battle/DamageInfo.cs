using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

namespace Battle
{
    [Serializable]
    public class DamageInfo
    {
        public Unit Owner { get; private set; }
        public ITarget Target { get; private set; }
        public AttackPresentationHand Hand { get; private set; }
        public BaseUnitModifiers BaseUnitModifiers { get; private set; }
        public AttackEffectPayload AttackEffectPayload { get; } = new AttackEffectPayload();
        public DamageInstance DamageInstance { get; } = new DamageInstance();
        internal CombatLog.CombatLogDamage? DamageBeforeDefence { get; set; }
        internal CombatLog.CombatLogEntryBuilder CombatLogCapture { get; set; }
        [HideInInspector] public bool IsCritical { get; set; }
        [HideInInspector] public bool IsBlocked { get; set; }
        [HideInInspector] public bool AllowsMultiCrit { get; set; }
        [HideInInspector] public bool DealsDoubleDamageToBarrier { get; set; }
        [HideInInspector] public int MaxBarriersLostPerAttack { get; set; } = int.MaxValue;
        [HideInInspector] public int CriticalLayerCount { get; set; }
        [HideInInspector] public float HealthDamageTaken { get; private set; }
        [HideInInspector] public Unit FreezeCandidateTarget { get; private set; }
        [HideInInspector] public Func<BaseEffect> ChillAfterFreezeFactory { get; private set; }

        public DamageInfo(Unit owner, BaseUnitModifiers baseUnitModifiersSnapshot)
        {
            Reset(owner, baseUnitModifiersSnapshot);
        }

        public void Reset(Unit owner, BaseUnitModifiers baseUnitModifiersSnapshot,
            AttackPresentationHand hand = AttackPresentationHand.Main)
        {
            Owner = owner ?? throw new ArgumentNullException(nameof(owner));
            Target = owner.attacker.Target;
            Hand = hand;
            BaseUnitModifiers = baseUnitModifiersSnapshot ?? throw new ArgumentNullException(nameof(baseUnitModifiersSnapshot));
            AttackEffectPayload.Reset();
            DamageInstance.ResetValues();
            DamageBeforeDefence = null;
            IsCritical = false;
            IsBlocked = false;
            AllowsMultiCrit = false;
            DealsDoubleDamageToBarrier = false;
            MaxBarriersLostPerAttack = int.MaxValue;
            CriticalLayerCount = 0;
            HealthDamageTaken = 0f;
            ClearFreezeCandidate();
        }

        public void SetHealthDamageTaken(float healthDamageTaken)
        {
            HealthDamageTaken = Mathf.Max(0f, healthDamageTaken);
        }

        public void RegisterFreezeCandidate(Unit target, Func<BaseEffect> chillAfterFreezeFactory)
        {
            FreezeCandidateTarget = target;
            ChillAfterFreezeFactory = chillAfterFreezeFactory;
        }

        public void ClearFreezeCandidate()
        {
            FreezeCandidateTarget = null;
            ChillAfterFreezeFactory = null;
        }
    }

    public class DamageInstance
    {
        public Dictionary<DamageType, float> Damage = new Dictionary<DamageType, float>();

        public DamageInstance()
        {
            foreach (DamageType damageType in Enum.GetValues(typeof(DamageType)))
            {
                Damage[damageType] = 0f;
            }
        }

        public void ResetValues()
        {
            var keys = Damage.Keys.ToList();
            foreach (var key in keys)
            {
                Damage[key] = 0f;
            }
        }
    }
}
