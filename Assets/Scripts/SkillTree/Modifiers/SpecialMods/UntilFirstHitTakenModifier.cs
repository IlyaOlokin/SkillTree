using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Until First Hit Taken", fileName = "UntilFirstHitTakenModifier")]
    public sealed class UntilFirstHitTakenModifier : Modifier
    {
        [SerializeField] private ModifierContainer modifierContainer = new(ModifierType.Added, StatType.Damage, 0f);

        public override bool IsApplicable(Unit unit)
            => unit is PlayerUnit player && player.BeforeFirstHitOfLevel;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
        {
            if (modifierContainer == null || unit is not PlayerUnit player)
                return null;

            return new DelegateModifierRuntimeBinding(
                () => player.OnBeforeFirstHitOfLevelChanged += player.RequestModRecalculation,
                () => player.OnBeforeFirstHitOfLevelChanged -= player.RequestModRecalculation);
        }

        public override void ApplyEffect(Unit unit) => ApplyEffect(unit, ModifierPowerContext.None);

        public override void ApplyEffect(Unit unit, ModifierPowerContext powerContext)
        {
            if (modifierContainer != null)
                unit.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer));
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (modifierContainer == null)
                return GameLocalization.GetModifier("modifier.untilFirstHitTaken.noModifier", "Requires a stat modifier");

            return GameLocalization.FormatModifier(
                "modifier.untilFirstHitTaken.withModifier",
                "From the start of each level until you take a hit, [[0]]",
                powerContext.Scale(modifierContainer).GetDescription());
        }
    }
}
