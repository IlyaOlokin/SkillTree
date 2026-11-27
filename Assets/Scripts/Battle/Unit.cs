using System;
using System.Collections.Generic;
using SkillTree;
using UnityEngine;
using Unity.Profiling;
using Zenject;

namespace Battle
{
    public class Unit : MonoBehaviour, ITarget, ICombatTickable
    {
        private const float DefaultLowLifeThreshold01 = 0.25f;

        [SerializeField] public Health health;
        [SerializeField] public MysticHealth mysticHealth;
        [SerializeField] public Barrier barrier;
        [SerializeField] public Attacker attacker;
        [SerializeField] public Attributes attributes;
        [SerializeField] public EffectController effectController;
        [SerializeField] protected BaseInnateModifiers baseInnateModifiers;
        [SerializeField] protected BaseInnateModifiers innateModifiers;
        [SerializeField] private WeaponType weaponType = WeaponType.Unarmed;

        public BaseUnitModifiers BaseUnitModifiers;
        public FortificationController Fortification { get; private set; }

        private List<Modifier> _outerModifiers = new List<Modifier>();
        private readonly List<IModifierRuntimeBinding> _modifierRuntimeBindings = new List<IModifierRuntimeBinding>();
        private bool _modsChangedPending;
        internal int StatRevision { get; private set; }
        internal long CombatLogActorId;
        private CombatLog.CombatLogEntryBuilder _activeCombatLogReceipt;
        private BattleTickSystem _battleTickSystem;
        private bool _isRegisteredInBattleTickSystem;
        private bool _combatActive = true;
        private float _lowLifeThreshold01 = DefaultLowLifeThreshold01;

        internal bool IsCombatActive => _combatActive && isActiveAndEnabled;

        internal void SetCombatActive(bool active) => _combatActive = active;

        public event Action OnModsChanged;
        public event Action OnOuterModsChanged;
        public event Action OnStatsRecalculated;
        public event Action OnCombatStateReset;

        internal event Action<DamageInfo> OnHitPresentation;
        internal event Action<AttackPresentationHand, CombatLog.CombatLogDamage> OnAttackDamagePresentation;
        public event Action<DamageInfo> OnGettingHit;
        public event Action<DamageInfo, float> OnHealthDamageTaken;
        // Mutable HP-bound damage after all attack defences and mystic absorption.
        // DoT and direct debt payments do not enter this stage.
        public event Action<DamageInstance> OnBeforeAttackHealthDamage;
        public event Action<ITarget> OnAttack;
        public event Action<ITarget> OnAttackCompleted;
        public event Action<DamageInfo> OnAttackPrepared;
        public event Action<ITarget> OnHit;
        public event Action<ITarget> OnMiss;
        public event Action<ITarget> OnCrit;
        public event Action<ITarget> OnNonCrit;
        public event Action<WeaponType> OnWeaponTypeChanged;
        public event Action<float> OnPainConsumed;
        public event Action<Unit> OnBleedApplied;
        public event Action<Unit> OnAilmentApplied;
        // Source-side notification for accepted, non-repeated effects.
        public event Action<Unit, Type, Func<BaseEffect>> OnEffectApplied;
        
        public event Action OnEvade;
        internal event Action<DamageInfo> OnEvadePresentation;
        public event Action OnBlock;
        public event Action<AttackContext> OnBlockResolved;

        internal void NotifyBlockResolved(AttackContext context)
        {
            OnBlockResolved?.Invoke(context);
        }
        public event Action OnParry;
        public event Action<AttackContext> OnParryResolved;
        public event Action<AttackContext> OnAttackParried;
        public event Action<Unit> OnDeath;
        public event Action<Unit> OnEnemyKilled;
        public event Action<Sprite> OnModifierProc;

        public void NotifyModifierProc(Sprite icon)
        {
            if (icon != null)
                OnModifierProc?.Invoke(icon);
        }

        internal void NotifyEnemyKilled(Unit enemy, int? attackCooldownVersionBeforeDeath)
        {
            if (IsCombatActive && health != null && health.CurrentHealth > 0f && BaseUnitModifiers != null)
            {
                float restoredFraction = Mathf.Max(0f, BaseUnitModifiers.GetStatValue(StatType.HealthRestoredOnKill));
                if (restoredFraction > 0f)
                    ReceiveHeal(health.MaxHealth * restoredFraction);

                if (attacker != null && attacker.AttackCooldownResetVersion == attackCooldownVersionBeforeDeath)
                    attacker.ModifyAttackProgress(BaseUnitModifiers.GetStatValue(StatType.AttackProgressOnKill));
            }

            OnEnemyKilled?.Invoke(enemy);
        }

        public MysticHealth MysticHealth => mysticHealth;
        public WeaponType WeaponType => weaponType;

        public Unit UnitObject
        {
            get => this;
            set { }
        }

        [Inject]
        private void Construct(BattleTickSystem battleTickSystem)
        {
            _battleTickSystem = battleTickSystem;
            RegisterToBattleTickSystem();
        }

        protected virtual void Awake()
        {
            health.OnHealthZero += Death;
            OnModsChanged += RecalculateMods;
            OnOuterModsChanged += RaiseOnModsChanged;
            // on buffed/debuffed
            // on status changed
            // on lowlife changed
            // ...

            BaseUnitModifiers = new BaseUnitModifiers();
            health.Init(this);
            effectController.Init(this);
            Fortification = new FortificationController(this);
            mysticHealth.Init(this);
            barrier.Init(this);
            attacker.Init(this);
        }

        protected virtual void Start()
        {
            RecalculateMods();
            RegisterToBattleTickSystem();
        }

        protected virtual void OnEnable()
        {
            CombatLogActorId = 0;
            RegisterToBattleTickSystem();
        }

        public DamageInstance ReceiveDamage(DamageInfo damageInfo)
        {
            if (!_combatActive)
                return damageInfo.DamageInstance;

            var previousReceipt = _activeCombatLogReceipt;
            var capture = damageInfo.CombatLogCapture;
            _activeCombatLogReceipt = capture;
            try
            {
                damageInfo.DamageBeforeDefence ??= CombatLog.CombatLogDamage.Capture(damageInfo.DamageInstance);
                FortificationEffect.ConsumeOnDamage(this, damageInfo.DamageInstance);
                barrier.TakeDamage(damageInfo.DamageInstance, damageInfo.DealsDoubleDamageToBarrier ? 2f : 1f,
                    damageInfo.MaxBarriersLostPerAttack, capture);
                // Spawn the impact at the defender's current pose before absorption or HP loss can trigger death.
                OnHitPresentation?.Invoke(damageInfo);
                mysticHealth.ApplyMysticDamageAsAbsorption(damageInfo.DamageInstance, capture);
                DamageInstance healthDamage = damageInfo.DamageInstance;
                capture?.AddStage(CombatLog.CombatLogStageKind.BeforeDeferral, healthDamage);
                var beforeDeferral = capture != null ? CombatLog.CombatLogDamage.Capture(healthDamage) : default;
                if (OnBeforeAttackHealthDamage != null)
                {
                    // Preserve the attack payload used by source-side hit reactions.
                    healthDamage = new DamageInstance();
                    foreach (var pair in damageInfo.DamageInstance.Damage)
                        healthDamage.Damage[pair.Key] = pair.Value;
                    OnBeforeAttackHealthDamage.Invoke(healthDamage);
                }
                capture?.RecordDeferral(beforeDeferral, healthDamage);
                float healthBeforeDamage = health.CurrentHealth;
                DamageInstance receivedDamage = health.TakeDamage(healthDamage, true, damageInfo.IsCritical, capture);
                float healthLost = Mathf.Max(0f, healthBeforeDamage - health.CurrentHealth);
                damageInfo.SetHealthDamageTaken(healthLost);
                // Apply the net gain/loss once, before the progress floor or extra attacks.
                attacker?.ModifyAttackProgress(BaseUnitModifiers.GetStatValue(StatType.AttackProgressOnHitTaken));
                OnGettingHit?.Invoke(damageInfo);
                if (healthLost > 0f)
                {
                    float painAmount = Pain.CalculateGainFromHealthLost(
                        this, healthLost, BaseUnitModifiers.GetStatValue(StatType.PainReceived));
                    if (painAmount > 0f && effectController != null)
                        effectController.AddEffect(() => new Pain(painAmount));

                    OnHealthDamageTaken?.Invoke(damageInfo, healthLost);
                }
                return receivedDamage;
            }
            finally
            {
                _activeCombatLogReceipt = previousReceipt;
            }
        }

        public void OnAttackStarted(ITarget target)
        {
            OnAttack?.Invoke(target);
        }

        public void OnAttackFinished(ITarget target)
        {
            OnAttackCompleted?.Invoke(target);
        }

        public void PrepareAttack(DamageInfo damageInfo)
        {
            OnAttackPrepared?.Invoke(damageInfo);
        }

        internal void NotifyAttackDamagePresentation(AttackPresentationHand hand, CombatLog.CombatLogDamage damage)
        {
            OnAttackDamagePresentation?.Invoke(hand, damage);
        }

        public void OnHitLanded(ITarget target)
        {
            OnHit?.Invoke(target);
        }

        public void OnAttackMissed(ITarget target)
        {
            attacker?.ModifyAttackProgress(BaseUnitModifiers.GetStatValue(StatType.AttackProgressOnMiss));
            OnMiss?.Invoke(target);
        }

        public void DamageDealt(DamageInstance damageInstance)
        {
        }

        public void SetWeaponType(WeaponType newWeaponType)
        {
            if (weaponType == newWeaponType)
                return;

            weaponType = newWeaponType;
            OnWeaponTypeChanged?.Invoke(weaponType);
        }

        public void OnCritLanded(ITarget target)
        {
            attacker?.ModifyAttackProgress(BaseUnitModifiers.GetStatValue(StatType.AttackProgressOnCrit));
            OnCrit?.Invoke(target);
        }

        public void OnNonCritLanded(ITarget target)
        {
            OnNonCrit?.Invoke(target);
        }

        public void PainConsumed(float amount)
        {
            OnPainConsumed?.Invoke(Mathf.Max(0f, amount));
        }

        public void BleedApplied(Unit target)
        {
            if (target == null)
            {
                return;
            }

            OnBleedApplied?.Invoke(target);
            AilmentApplied(target);
        }

        public void AilmentApplied(Unit target)
        {
            if (target == null)
            {
                return;
            }

            attacker?.ModifyAttackProgress(BaseUnitModifiers.GetStatValue(StatType.AttackProgressOnAilmentApplied));
            OnAilmentApplied?.Invoke(target);
        }

        internal void EffectApplied(Unit target, Type effectType, Func<BaseEffect> effectFactory)
        {
            OnEffectApplied?.Invoke(target, effectType, effectFactory);
        }

        public void ReceiveDoT(DamageInstance damageInstance)
        {
            ReceiveUnlistedHealthDamage(damageInstance, 0f);
        }

        internal void ReceiveUnlistedHealthDamage(DamageInstance damageInstance, float playerCreditFraction)
        {
            if (!_combatActive)
                return;

            // Snapshot before Health callbacks can finish a wave or reset pooled actors.
            CombatLog.CombatLogDamageEvents.Record(this, damageInstance, playerCreditFraction);
            health.TakeDamage(damageInstance, false);
        }

        public void ReceiveHeal(float amount)
        {
            health.TakeHeal(amount);
        }

        public virtual void ResetCombatState()
        {
            health.RestoreToFull();
            barrier.ResetCombatState();
            mysticHealth.Reset();
            effectController.ClearAllEffects();
            attacker.ResetAttackCooldownHard();
            OnCombatStateReset?.Invoke();
        }

        public void OnHitEvaded(DamageInfo attack)
        {
            OnEvadePresentation?.Invoke(attack);
            attacker?.ModifyAttackProgress(BaseUnitModifiers.GetStatValue(StatType.AttackProgressOnEvade));
            OnEvade?.Invoke();
        }

        public void OnHitBlock(DamageInstance damageInstance)
        {
            OnBlock?.Invoke();
        }

        public void OnHitParried(AttackContext context)
        {
            OnParry?.Invoke();
            OnParryResolved?.Invoke(context);
        }

        public void OnAttackWasParried(AttackContext context)
        {
            OnAttackParried?.Invoke(context);
        }

        protected void RaiseOnModsChanged()
        {
            if (!_isRegisteredInBattleTickSystem)
            {
                OnModsChanged?.Invoke();
                return;
            }

            _modsChangedPending = true;
        }

        protected void RaiseOnStatsRecalculated()
        {
            OnStatsRecalculated?.Invoke();
        }

        public void RequestModRecalculation()
        {
            if (this is PlayerUnit player) player.SkillTree?.InvalidateModifierCollection();
            if (!_isRegisteredInBattleTickSystem || _battleTickSystem == null || _battleTickSystem.IsPaused)
            {
                OnModsChanged?.Invoke();
                return;
            }

            RaiseOnModsChanged();
        }

        public void CombatTick(float deltaTime, CombatTickPhase phase)
        {
            if (!_combatActive && phase != CombatTickPhase.Mods)
                return;

            switch (phase)
            {
                case CombatTickPhase.Mods:
                    ProcessPendingModRecalculation();
                    break;
                case CombatTickPhase.Resources:
                    health?.CombatTick(deltaTime);
                    barrier?.CombatTick(deltaTime);
                    mysticHealth?.CombatTick(deltaTime);
                    break;
                case CombatTickPhase.Effects:
                    effectController?.CombatTick(deltaTime);
                    break;
                case CombatTickPhase.Actions:
                    attacker?.CombatTick(deltaTime);
                    break;
            }
        }

        private static readonly ProfilerMarker RecalculateModsMarker = new("Battle.RecalculateUnitModifiers");

        private void RecalculateMods()
        {
            using var sample = RecalculateModsMarker.Auto();
            ResetUnit();
            List<CollectedModifier> mods = GetAllModifiers();
            StatCalculator.RecalculateStats(this, mods);
            BindModifierRuntimes(mods);

            RaiseOnStatsRecalculated();
        }

        internal void ProcessPendingModRecalculation()
        {
            if (!_modsChangedPending)
            {
                return;
            }

            _modsChangedPending = false;
            OnModsChanged?.Invoke();
        }

        protected void ResetUnit()
        {
            unchecked { StatRevision++; }
            if (this is PlayerUnit player) player.SkillTree?.InvalidateModifierCollection();
            UnbindModifierRuntimes();
            _lowLifeThreshold01 = DefaultLowLifeThreshold01;
            attributes.Reset();
            health.ResetSacredHealthSegmentsSwap();
            BaseUnitModifiers.Reset();
            BaseUnitModifiers.AddBaseAilmentMultipliers();
            BaseUnitModifiers.ChangeModifierValue(new ModifierContainer(
                ModifierType.Added, StatType.MaximumFortificationStacks, FortificationEffect.MaxStacks));
            baseInnateModifiers.ApplyEffect(this);
            innateModifiers.ApplyEffect(this);
        }

        private void BindModifierRuntimes(List<CollectedModifier> mods)
        {
            foreach (var mod in mods)
            {
                var runtimeBinding = mod.CreateRuntimeBinding(this);
                if (runtimeBinding == null) continue;

                runtimeBinding.Bind();
                _modifierRuntimeBindings.Add(runtimeBinding);
            }
        }

        private void UnbindModifierRuntimes()
        {
            for (int i = _modifierRuntimeBindings.Count - 1; i >= 0; i--)
            {
                _modifierRuntimeBindings[i].Unbind();
            }
            _modifierRuntimeBindings.Clear();
        }

        public List<CollectedModifier> GetAllModifiers()
        {
            List<CollectedModifier> mods = new List<CollectedModifier>();
            GetAllModifiers(mods);
            return mods;
        }

        // Fill a caller-owned snapshot; never expose a mutable shared cache.
        public void GetAllModifiers(List<CollectedModifier> mods)
        {
            mods.Clear();
            baseInnateModifiers.CollectRuntimeModifiers(mods);
            innateModifiers.CollectRuntimeModifiers(mods);

            if (this is PlayerUnit playerUnit)
            {
                playerUnit.SkillTree.CollectAllModifiers(mods);
            }

            AddWithoutPower(mods, _outerModifiers);
        }

        private static void AddWithoutPower(List<CollectedModifier> target, IEnumerable<Modifier> modifiers)
        {
            foreach (Modifier modifier in modifiers)
            {
                target.Add(CollectedModifier.WithoutPower(modifier));
            }
        }

        public void AddOuterModifier(Modifier mod)
        {
            _outerModifiers.Add(mod);
            OnOuterModsChanged?.Invoke();
        }

        public void RemoveOuterModifier(Modifier mod)
        {
            _outerModifiers.Remove(mod);
            OnOuterModsChanged?.Invoke();
        }

        protected virtual void Death()
        {
            _activeCombatLogReceipt?.RecordDeath();
            OnDeath?.Invoke(this);
            gameObject.SetActive(false);
        }

        public bool IsOnLowLife()
        {
            return health != null && health.CurrentHealth <= health.MaxHealth * _lowLifeThreshold01;
        }

        public void SetLowLifeThreshold(float threshold01)
        {
            _lowLifeThreshold01 = Mathf.Clamp01(threshold01);
        }

        public bool IsOnFullLife()
        {
            return health.CurrentHealth01 > 0.999f;
        }

        protected virtual void OnDestroy()
        {
            Fortification?.Dispose();
            health.OnHealthZero -= Death;
            UnbindModifierRuntimes();
            UnregisterFromBattleTickSystem();
            _modsChangedPending = false;
        }

        protected virtual void OnDisable()
        {
            UnregisterFromBattleTickSystem();
            _modsChangedPending = false;
        }

        private void RegisterToBattleTickSystem()
        {
            if (_isRegisteredInBattleTickSystem || _battleTickSystem == null || !isActiveAndEnabled)
            {
                return;
            }

            _battleTickSystem.Register(this);
            _isRegisteredInBattleTickSystem = true;
        }

        private void UnregisterFromBattleTickSystem()
        {
            if (!_isRegisteredInBattleTickSystem || _battleTickSystem == null)
            {
                return;
            }

            _battleTickSystem.Unregister(this);
            _isRegisteredInBattleTickSystem = false;
        }
    }
}
