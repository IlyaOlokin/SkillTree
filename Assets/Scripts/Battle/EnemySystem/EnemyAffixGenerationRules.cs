using System.Collections.Generic;
using SkillTree;
using UnityEngine;

namespace Battle
{
    public sealed class EnemyAffixGenerationRules
    {
        private readonly EnemyGenerationBonus _allEnemies = new();
        private readonly EnemyGenerationBonus[] _bonuses =
        {
            new(), new(), new(), new(), new()
        };

        private float _experienceRewardBonus;

        public float ExperienceRewardMultiplier => Mathf.Max(0f, 1f + _experienceRewardBonus);
        public float IncreasedRarity { get; private set; }

        internal IModifierRuntimeBinding BindIncreasedRarity(float increase)
        {
            return new DelegateModifierRuntimeBinding(
                () => IncreasedRarity += increase,
                () => IncreasedRarity -= increase);
        }

        private EnemyGenerationBonus GetBonus(EnemyRarity? rarity)
        {
            return rarity.HasValue ? _bonuses[(int)rarity.Value] : _allEnemies;
        }

        internal IModifierRuntimeBinding BindBaseModifier(EnemyRarity? rarity, CollectedModifier modifier)
        {
            var modifiers = GetBonus(rarity).BaseModifiers;
            return new DelegateModifierRuntimeBinding(
                () => modifiers.Add(modifier),
                () => modifiers.Remove(modifier));
        }

        internal IModifierRuntimeBinding BindIncreasedPower(EnemyRarity? rarity, float increase)
        {
            var bonus = GetBonus(rarity);
            return new DelegateModifierRuntimeBinding(
                () => bonus.IncreasedPower += increase,
                () => bonus.IncreasedPower -= increase);
        }

        internal float GetPowerMultiplier(EnemyRarity rarity)
        {
            return Mathf.Max(0f, 1f + _allEnemies.IncreasedPower + _bonuses[(int)rarity].IncreasedPower);
        }

        internal void ApplyBaseModifiers(EnemyRarity rarity, BaseInnateModifiers package)
        {
            foreach (var modifier in _allEnemies.BaseModifiers)
                package.AddGeneratedBaseModifier(modifier);
            foreach (var modifier in _bonuses[(int)rarity].BaseModifiers)
                package.AddGeneratedBaseModifier(modifier);
        }

        public void AddMinAffixBonus(EnemyRarity rarity, int value)
        {
            _bonuses[(int)rarity].MinAffixBonus += value;
        }

        public void AddMaxAffixBonus(EnemyRarity rarity, int value)
        {
            _bonuses[(int)rarity].MaxAffixBonus += value;
        }

        public void AddExtraAffixChanceBonus(EnemyRarity rarity, float value)
        {
            _bonuses[(int)rarity].ExtraAffixChanceBonus += value;
        }

        public void AddExtraAffixChanceMultiplier(EnemyRarity rarity, float value)
        {
            _bonuses[(int)rarity].ExtraAffixChanceMultiplierBonus += value;
        }

        public void AddExperienceRewardBonus(float value)
        {
            _experienceRewardBonus += value;
        }

        public EnemyAffixRollModifier GetModifier(EnemyRarity rarity, int? maxAffixCap = null)
        {
            EnemyGenerationBonus bonus = _bonuses[(int)rarity];
            return new EnemyAffixRollModifier(
                bonus.MinAffixBonus,
                bonus.MaxAffixBonus,
                bonus.ExtraAffixChanceBonus,
                Mathf.Max(0f, 1f + bonus.ExtraAffixChanceMultiplierBonus),
                maxAffixCap);
        }

        private sealed class EnemyGenerationBonus
        {
            public readonly List<CollectedModifier> BaseModifiers = new();
            public float IncreasedPower;
            public int MinAffixBonus;
            public int MaxAffixBonus;
            public float ExtraAffixChanceBonus;
            public float ExtraAffixChanceMultiplierBonus;
        }
    }
}
