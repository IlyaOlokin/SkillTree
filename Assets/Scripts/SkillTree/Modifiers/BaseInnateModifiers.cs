using System.Collections.Generic;
using Battle;
using SkillTree;
using UnityEngine;
using UnityEngine.Serialization;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Base Innate Modifiers", fileName = "New BaseInnateModifiers")]

    public class BaseInnateModifiers : Modifier
    {
        [SerializeField] public List<ModifierContainer> baseModifiers = new List<ModifierContainer>();
        [SerializeField] private List<Modifier> runtimeModifiers = new List<Modifier>();
        private List<CollectedModifier> generatedRuntimeModifiers;

        public override void ApplyEffect(Unit unit)
        {
            foreach (var modifier in baseModifiers)
            {
                unit.BaseUnitModifiers.ChangeModifierValue(modifier);
            }
        }

        public override void ApplyEffect(Unit unit, ModifierPowerContext powerContext)
        {
            foreach (var modifier in baseModifiers)
            {
                unit.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifier));
            }
        }

        public IReadOnlyList<Modifier> GetRuntimeModifiers()
        {
            return runtimeModifiers;
        }

        internal void CollectRuntimeModifiers(List<CollectedModifier> into)
        {
            foreach (var modifier in runtimeModifiers)
                into.Add(CollectedModifier.WithoutPower(modifier));
            if (generatedRuntimeModifiers != null)
                into.AddRange(generatedRuntimeModifiers);
        }

        internal void AddGeneratedBaseModifier(CollectedModifier granted)
        {
            var modifier = (BaseModifier)granted.Modifier;
            // Ordinary base stats belong in the spawn package, also used by enemy intel.
            if (modifier.Priorities.Count == 1 && modifier.IsInPriority(ModifierPriority.PreAttribute))
            {
                AddModifier(granted.PowerContext.Scale(modifier.modifierContainer));
                return;
            }

            // Attack and other phased modifiers must run at their authored priorities.
            generatedRuntimeModifiers ??= new List<CollectedModifier>();
            generatedRuntimeModifiers.Add(granted);
        }
        
        public void Clear()
        {
            baseModifiers.Clear();
            runtimeModifiers.Clear();
            generatedRuntimeModifiers?.Clear();
        }

        public void AddModifier(ModifierContainer modifier)
        {
            baseModifiers.Add(new ModifierContainer(
                modifier.modifierType,
                modifier.statType,
                modifier.value));
        }

        public void AddRange(IEnumerable<ModifierContainer> modifiers)
        {
            foreach (var mod in modifiers)
                AddModifier(mod);
        }

        public void AddRuntimeModifier(Modifier modifier)
        {
            if (modifier == null)
            {
                return;
            }

            runtimeModifiers.Add(modifier);
        }
    }
}
