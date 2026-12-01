using System;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;
using Visual;

namespace Battle
{
    public class EnemyUnit : Unit
    {
        [SerializeField] private GameObject hud;
        [Inject(Id = TargetIds.Player)] private ITarget _playerTarget;
        [Inject] private UnitLevel _playerLevel;
        [Inject] private AttackResolver _attackResolver;
        public EnemySpawnData SpawnData { get; private set; }
        public int BattleSlotNumber { get; internal set; } = 1;

        public event Action OnInitialized; 

        internal void SetHudVisible(bool visible)
        {
            if (hud != null)
                hud.SetActive(visible);
        }
        
        protected override void Start()
        {
            base.Start();
            attacker.SetTarget(_playerTarget);
        }
        
        public void Initialize(EnemySpawnData data, float immortalMaxHealth = 0f)
        {
            if (!ReferenceEquals(SpawnData, data)) SpawnData?.Dispose();
            SpawnData = data;
            health.ImmortalMaxHealth = immortalMaxHealth;
            innateModifiers = data.Modifiers;
            SetWeaponType(data.Definition != null ? data.Definition.WeaponType : WeaponType.Sword);
            var shapeView = GetComponentInChildren<UnitShapeView>(true);
            if (shapeView != null)
                shapeView.SetShape(data.Definition?.CoreProfile != null
                    ? data.Definition.CoreProfile.VisualShape
                    : UnitShapeType.Circle);
           
            RaiseOnModsChanged();
            ResetCombatState();
            
            OnInitialized?.Invoke();
        }

        private void OnMouseDown()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (!IsCombatActive)
            {
                return;
            }

            _attackResolver?.TrySelectTarget(this);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            SpawnData?.Dispose();
        }

        protected override void Death()
        {
            Unit player = _playerTarget?.UnitObject;
            // Death listeners can reset the player's cooldown during stage progression.
            int? attackCooldownVersionBeforeDeath = player?.attacker?.AttackCooldownResetVersion;
            base.Death();
            player?.NotifyEnemyKilled(this, attackCooldownVersionBeforeDeath);
            AwardExperienceAfterCurrentAttack();
        }

        private void AwardExperienceAfterCurrentAttack()
        {
            if (_playerLevel == null || SpawnData == null || SpawnData.ExperienceReward <= 0f)
            {
                return;
            }

            float experienceReward = SpawnData.ExperienceReward;
            AttackProcessor.RunAfterCurrentAttack(() => _playerLevel.AddExperience(experienceReward));
        }
    }
}

