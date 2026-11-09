using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Special/Modifier Container Against Enemy Rarity", fileName = "New ModifierContainerAgainstEnemyRarity")]
    public class ModifierContainerAgainstEnemyRarity : Modifier
    {
        [SerializeField] private EnemyRarity enemyRarity = EnemyRarity.Normal;
        [SerializeField] private ModifierContainer modifierContainer =
            new ModifierContainer(ModifierType.Added, StatType.Damage, 0f);

        public override bool IsInPriority(ModifierPriority priority) => priority == ModifierPriority.OnAttack;
        public override bool RunsBeforeEvasion => modifierContainer?.statType == StatType.Accuracy;

        private bool HasValidConfiguration => modifierContainer != null
            && modifierContainer.statType != StatType.Empty;

        public override void ApplyEffect(DamageInfo damageInfo) => ApplyEffect(damageInfo, ModifierPowerContext.None);

        public override void ApplyEffect(DamageInfo damageInfo, ModifierPowerContext powerContext)
        {
            ApplyEffect(damageInfo, damageInfo?.Target?.UnitObject, powerContext);
        }

        public override void ApplyEffect(AttackContext context) => ApplyEffect(context, ModifierPowerContext.None);

        public override void ApplyEffect(AttackContext context, ModifierPowerContext powerContext)
        {
            ApplyEffect(context?.DamageInfo, context?.Defender?.UnitObject, powerContext);
        }

        private void ApplyEffect(DamageInfo damageInfo, Unit targetUnit, ModifierPowerContext powerContext)
        {
            if (!HasValidConfiguration || damageInfo?.BaseUnitModifiers == null
                || !(targetUnit is EnemyUnit enemy) || enemy.SpawnData == null
                || enemy.SpawnData.Rarity != enemyRarity)
            {
                return;
            }

            damageInfo.BaseUnitModifiers.ChangeModifierValue(powerContext.Scale(modifierContainer));
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            if (!HasValidConfiguration)
            {
                return GameLocalization.GetModifier(
                    "modifier.modifierContainerAgainstEnemyRarity.unconfigured",
                    "Requires a stat modifier");
            }

            return GameLocalization.FormatModifier(
                "modifier.modifierContainerAgainstEnemyRarity.description",
                "Attacks against [[0]] enemies have [[1]]",
                GameLocalization.LocalizeEnum(enemyRarity),
                powerContext.Scale(modifierContainer).GetDescription());
        }
    }
}
