using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Shift Mystic Damage To Higher Type", fileName = "New ShiftMysticDamageToHigherType")]
    public class ShiftMysticDamageToHigherType : Modifier
    {
        private const string DescriptionKey = "modifier.shiftMysticDamageToHigherType.description";
        private const string Description = "+[[0]] Damage to your stronger {mystic|Mystic} type and -[[0]] Damage to the weaker one.";

        [SerializeField, Min(0f)] private float addedDamage = 5f;

        // The calculator applies all copies together after merging damage groups.
        public override bool IsInPriority(ModifierPriority priority) => false;

        internal float GetAddedDamage(ModifierPowerContext powerContext)
        {
            return powerContext.Scale(Mathf.Max(0f, addedDamage));
        }

        internal static void ApplyShift(BaseUnitModifiers modifiers, float amount)
        {
            float lightDamage = StatCalculator.GetStat(modifiers, StatType.LightDamage);
            float darknessDamage = StatCalculator.GetStat(modifiers, StatType.DarknessDamage);
            if (Mathf.Approximately(lightDamage, darknessDamage))
            {
                return;
            }

            bool lightIsHigher = lightDamage > darknessDamage;
            StatType higher = lightIsHigher ? StatType.LightDamage : StatType.DarknessDamage;
            StatType lower = lightIsHigher ? StatType.DarknessDamage : StatType.LightDamage;
            float availableAdded = Mathf.Max(0f, modifiers.GetModifier(lower).Added.Value);
            float penalty = Mathf.Min(amount, availableAdded);

            modifiers.ChangeModifierValue(new ModifierContainer(ModifierType.Added, higher, amount));
            modifiers.ChangeModifierValue(new ModifierContainer(ModifierType.Added, lower, -penalty));
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            return GameLocalization.FormatModifier(
                DescriptionKey,
                Description,
                powerContext.HighlightValue($"{GetAddedDamage(powerContext):0.##}"));
        }
    }
}
