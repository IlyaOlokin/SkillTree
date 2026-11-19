using System;
using System.Collections.Generic;
using SkillTree;
using UnityEngine;
using Zenject;

namespace Battle
{
    public class PlayerUnit : Unit
    {
        [field: SerializeField] public MainSkillTree SkillTree {get; private set; }
        [field: SerializeField] public UnitLevel UnitLevel {get; private set; }
        
        [Inject(Id = TargetIds.Enemies)] private ITarget _enemyTarget;

        internal double IncreasedExperienceGain { get; set; }
        internal double IncreasedEnemyGoldGain { get; set; }
        internal bool BeforeFirstHitOfLevel { get; private set; }
        internal event Action OnBeforeFirstHitOfLevelChanged;
        private bool _combatInitialized;

        protected override void Awake()
        {
            base.Awake();
            UnitLevel.Init(this);

            SkillTree.OnActiveModifiersChanged += RequestModRecalculation;
            OnGettingHit += HandleGettingHit;
        }
        
        protected override void Start() => InitializeCombat();

        internal void InitializeCombat()
        {
            if (_combatInitialized)
                return;

            _combatInitialized = true;
            base.Start();
            ResetCombatState();
            attacker.SetTarget(_enemyTarget);
        }

        protected override void OnDestroy()
        {
            OnGettingHit -= HandleGettingHit;
            base.OnDestroy();
            if (SkillTree != null)
                SkillTree.OnActiveModifiersChanged -= RequestModRecalculation;
        }

        internal void SetBeforeFirstHitOfLevel(bool value)
        {
            if (BeforeFirstHitOfLevel == value)
                return;

            BeforeFirstHitOfLevel = value;
            if (OnBeforeFirstHitOfLevelChanged != null)
                AttackProcessor.RunAfterCurrentAttack(RefreshFirstHitModifiers);
        }

        private void HandleGettingHit(DamageInfo _) => SetBeforeFirstHitOfLevel(false);

        private void RefreshFirstHitModifiers()
        {
            if (this == null || OnBeforeFirstHitOfLevelChanged == null)
                return;

            // Finish resolving the current attack before rebuilding cached stats.
            OnBeforeFirstHitOfLevelChanged.Invoke();
            ProcessPendingModRecalculation();
        }
    }
}

