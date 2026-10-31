using System;
using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Reactive/Cold Forging", fileName = "New ColdForging")]
    public sealed class ColdForging : Modifier
    {
        public const string Description = "When you apply {chill|Chill}, gain [[0]] {armorPlates|Armor Plates}.";

        [SerializeField, Min(0)] private int plates = 1;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
            => CreateRuntimeBinding(unit, ModifierPowerContext.None);

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            EffectController controller = unit?.effectController;
            int count = GetPlateCount(powerContext);
            if (controller == null || count <= 0) return null;

            void HandleEffectApplied(Unit target, Type effectType, Func<BaseEffect> effectFactory)
            {
                if (effectType != typeof(Chill)) return;

                // A direct self-buff has no repeat factory or source attribution.
                controller.AddEffect(new ArmorPlates(count));
            }

            return new DelegateModifierRuntimeBinding(
                () => unit.OnEffectApplied += HandleEffectApplied,
                () => unit.OnEffectApplied -= HandleEffectApplied);
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
            => GameLocalization.FormatModifier(
                "modifier.coldForging.description", Description,
                powerContext.HighlightValue(GetPlateCount(powerContext)));

        private int GetPlateCount(ModifierPowerContext powerContext)
            => Mathf.Max(0, Mathf.FloorToInt(powerContext.Scale(Mathf.Max(0, plates))));
    }
}
