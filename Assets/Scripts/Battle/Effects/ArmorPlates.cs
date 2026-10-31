using System.Collections.Generic;
using System.Globalization;
using LocalizationSupport;
using SkillTree;
using UnityEngine;

namespace Battle
{
    public sealed class ArmorPlates : BaseEffect
    {
        public const float ArmorPerPlate = 6f;
        public const string Description = "Each plate grants +6 {armor|Armor}. Receiving a hit removes 1 plate after damage is dealt.";

        private Unit _owner;
        private BaseModifier _armorModifier;

        public long Stacks { get; private set; }
        public override bool IsStackable { get; set; } = true;
        public override EffectVisualType VisualType => EffectVisualType.ArmorPlates;

        public ArmorPlates(int stacks = 1)
        {
            Stacks = Mathf.Max(0, stacks);
            Duration = -1f;
        }

        public override bool CanApply(Unit owner)
            => owner?.effectController != null && Stacks > 0;

        public override void OnApply(Unit unit)
        {
            _owner = unit;
            _armorModifier = CreateRuntimeModifier<BaseModifier>();
            _armorModifier.modifierContainer = new ModifierContainer(
                ModifierType.Added, StatType.Armor, ArmorPerPlate * Stacks);
            unit.AddOuterModifier(_armorModifier);
            unit.OnGettingHit += ConsumePlate;
        }

        public override void OnStack(Unit unit, BaseEffect newEffect, ActiveEffect existing)
        {
            if (!(newEffect is ArmorPlates plates)) return;

            Stacks += plates.Stacks;
            UpdateArmor();
        }

        private void ConsumePlate(DamageInfo damageInfo)
        {
            if (_owner == null || damageInfo == null) return;

            // OnGettingHit runs after damage receipt, including fully blocked or
            // absorbed attacks. Evaded attacks and DoT do not raise this event.
            Stacks--;
            if (Stacks <= 0)
            {
                _owner.effectController.RemoveEffectsOfType<ArmorPlates>();
                return;
            }

            UpdateArmor();
        }

        private void UpdateArmor()
        {
            _armorModifier.modifierContainer.value = ArmorPerPlate * Stacks;
            _owner.RequestModRecalculation();
        }

        public override void OnRemove(Unit unit)
        {
            unit.OnGettingHit -= ConsumePlate;
            unit.RemoveOuterModifier(_armorModifier);
            _armorModifier = null;
            _owner = null;
        }

        public override string GetIconText(IReadOnlyList<ActiveEffect> activeEffects)
            => Stacks.ToString(CultureInfo.InvariantCulture);

        protected override string GetDescriptionId() => "armorPlates";
        protected override string GetDisplayName()
            => GameLocalization.GetContent("effect.armorPlates.name", "Armor Plates");
        protected override string GetDescriptionFallback() => Description;
    }
}
