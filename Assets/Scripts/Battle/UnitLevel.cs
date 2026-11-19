using UnityEngine;
using System;
using SaveSystem;

namespace Battle
{
    public class UnitLevel : MonoBehaviour, IUnitComponent
    { 
        private Unit _owner;
        private bool _defaultsCaptured;
        private int _defaultLevel;
        private double _defaultCurrentExp;
        private double _defaultExpToNextLevel;
        private float _defaultSkillPoints;
    
        [Header("Level")]
        [SerializeField] private int level = 1;
        [SerializeField] private double currentExp = 0d;
        [SerializeField] private double expToNextLevel = 100d;
        [SerializeField] private double baseExpToNextLevel = 100d;
        [SerializeField] private double expIncreasePerLevel = 10d;
        [SerializeField] private float expGrowthMultiplier = 1f;

        [Header("Skill Points")]
        [SerializeField] private float skillPoints = 1f;
        
        public int Level => level;
        public double CurrentExp => currentExp;
        public double ExpToNextLevel => expToNextLevel;
        public float SkillPoints => skillPoints;

        public event Action OnExpChanged;
        public event Action<int> OnLevelUp;
        public event Action<float> OnSkillPointsChanged;

        private void Awake()
        {
            CaptureDefaultsIfNeeded();
        }

        public void Init(Unit owner)
        {
            _owner = owner;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.T))
            {
                AddExperience(expToNextLevel);
            }
        }

        public void AddExperience(double amount)
        {
            if (amount <= 0d)
                return;

            if (expToNextLevel <= 0d)
            {
                expToNextLevel = 100d;
            }

            currentExp += _owner is PlayerUnit player ? amount * (1d + player.IncreasedExperienceGain) : amount;

            int safetyCounter = 0;
            while (currentExp >= expToNextLevel)
            {
                currentExp -= expToNextLevel;
                LevelUp();
                
                if (++safetyCounter > 1000)
                {
                    break;
                }
            }
            OnExpChanged?.Invoke();
        }

        private void LevelUp()
        {
            level++;
            skillPoints += 1;

            RecalculateExpToNextLevel();

            OnLevelUp?.Invoke(level);
            OnSkillPointsChanged?.Invoke(skillPoints);
        }

        private void RecalculateExpToNextLevel()
        {
            expToNextLevel = CalculateExpToNextLevel(level);
        }

        private double CalculateExpToNextLevel(int targetLevel)
        {
            double amount = Math.Max(1d, baseExpToNextLevel);
            double increase = Math.Max(0d, expIncreasePerLevel);
            double multiplier = Math.Max(0.001d, expGrowthMultiplier);

            for (int i = 1; i < targetLevel; i++)
            {
                amount = (amount + increase) * multiplier;
            }

            return Math.Max(1d, Math.Round(amount, MidpointRounding.AwayFromZero));
        }
        
        public bool TrySpendSkillPoints(float cost)
        {
            if (cost <= 0)
                return false;

            if (skillPoints < cost)
                return false;

            skillPoints -= cost;
            OnSkillPointsChanged?.Invoke(skillPoints);
            return true;
        }
        
        public void RefundSkillPoints(float amount)
        {
            if (amount <= 0)
                return;

            skillPoints += amount;
            OnSkillPointsChanged?.Invoke(skillPoints);
        }

        public PlayerSaveData CaptureSaveData()
        {
            return new PlayerSaveData
            {
                level = level,
                currentExp = currentExp,
                skillPoints = skillPoints
            };
        }

        public void ApplySaveData(PlayerSaveData saveData)
        {
            if (saveData == null)
                return;

            level = Math.Max(1, saveData.level);
            currentExp = Math.Max(0d, saveData.currentExp);
            skillPoints = Math.Max(0, saveData.skillPoints);
            RecalculateExpToNextLevel();
            currentExp = Math.Min(currentExp, expToNextLevel);

            OnExpChanged?.Invoke();
            OnSkillPointsChanged?.Invoke(skillPoints);
        }

        public void ResetToDefaults()
        {
            CaptureDefaultsIfNeeded();

            level = _defaultLevel;
            currentExp = _defaultCurrentExp;
            expToNextLevel = _defaultExpToNextLevel;
            skillPoints = _defaultSkillPoints;

            OnExpChanged?.Invoke();
            OnSkillPointsChanged?.Invoke(skillPoints);
        }

        private void CaptureDefaultsIfNeeded()
        {
            if (_defaultsCaptured)
                return;

            _defaultLevel = Math.Max(1, level);
            _defaultCurrentExp = Math.Max(0d, currentExp);
            _defaultExpToNextLevel = Math.Max(1d, expToNextLevel);
            _defaultSkillPoints = Math.Max(0, skillPoints);
            _defaultsCaptured = true;
        }
    }
}

