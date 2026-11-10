using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Modifier Container Against Critical Hits", fileName = "New ModifierContainerAgainstCriticalHits")]
    public class ModifierContainerAgainstCriticalHits : Modifier
    {
        [Tooltip("Applies only to this incoming Crit. Supports Armor, resistances and caps, Mystic Negation, damage mitigation, elemental-to-physical damage conversion, Block and Parry stats.")]
        [SerializeField] private ModifierContainer modifierContainer =
            new ModifierContainer(ModifierType.Added, StatType.Armor, 0f);

        public override bool IsInPriority(ModifierPriority priority) => priority == ModifierPriority.IncomingPreMitigation;

        private bool HasValidConfiguration => modifierContainer != null && IsSupportedStat(modifierContainer.statType);

        public override void ApplyEffect(AttackContext context) => ApplyEffect(context, ModifierPowerContext.None);

        public override void ApplyEffect(AttackContext context, ModifierPowerContext powerContext)
        {
            if (!HasValidConfiguration || context?.DamageInfo == null || !context.DamageInfo.IsCritical)
            {
                return;
            }

            context.AddDefenderModifier(powerContext.Scale(modifierContainer));
        }

        private static bool IsSupportedStat(StatType statType)
        {
            switch (statType)
            {
                case StatType.Armor:
                case StatType.ElementalResistance:
                case StatType.FireResistance:
                case StatType.ColdResistance:
                case StatType.LightningResistance:
                case StatType.MaxElementalResistance:
                case StatType.MaxFireResistance:
                case StatType.MaxColdResistance:
                case StatType.MaxLightningResistance:
                case StatType.MysticNegation:
                case StatType.ArmorAsMysticNegation:
                case StatType.DamageMitigation:
                case StatType.ElementalDamageMitigation:
                case StatType.MysticDamageMitigation:
                case StatType.PhysicalDamageMitigation:
                case StatType.FireDamageMitigation:
                case StatType.ColdDamageMitigation:
                case StatType.LightningDamageMitigation:
                case StatType.LightDamageMitigation:
                case StatType.DarknessDamageMitigation:
                case StatType.ElementalDamageTakenAsPhysicalChance:
                case StatType.BlockChance:
                case StatType.BlockPower:
                case StatType.ParryChance:
                case StatType.ParryPower:
                    return true;
                default:
                    return false;
            }
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (!HasValidConfiguration)
            {
                return GameLocalization.GetModifier(
                    "modifier.modifierContainerAgainstCriticalHits.unconfigured",
                    "Requires a supported defensive stat modifier");
            }

            return GameLocalization.FormatModifier(
                "modifier.modifierContainerAgainstCriticalHits.description",
                "Against incoming {crit|Crits}, gain [[0]]",
                powerContext.Scale(modifierContainer).GetDescription());
        }
    }
}
