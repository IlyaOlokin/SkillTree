using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Reactive/Enemy Kill Grants Armor Plates", fileName = "New EnemyKillGrantsArmorPlates")]
    public sealed class EnemyKillGrantsArmorPlates : Modifier
    {
        public const string Description = "On Kill: gain [[0]] {armorPlates|Armor Plates}.";

        [SerializeField, Min(0)] private int stacks = 1;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
            => CreateRuntimeBinding(unit, ModifierPowerContext.None);

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            EffectController controller = unit?.effectController;
            int count = GetStackCount(powerContext);
            if (controller == null || count <= 0) return null;

            void HandleEnemyKilled(Unit enemy)
            {
                if (!unit.isActiveAndEnabled) return;

                // Direct self-buff, without generic received-effect repeats or attribution.
                controller.AddEffect(new ArmorPlates(count));
            }

            return new DelegateModifierRuntimeBinding(
                () => unit.OnEnemyKilled += HandleEnemyKilled,
                () => unit.OnEnemyKilled -= HandleEnemyKilled);
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
            => GameLocalization.FormatModifier(
                "modifier.enemyKillGrantsArmorPlates.description", Description,
                powerContext.HighlightValue(GetStackCount(powerContext)));

        private int GetStackCount(ModifierPowerContext powerContext)
            => Mathf.Max(0, Mathf.FloorToInt(powerContext.Scale(Mathf.Max(0, stacks))));
    }
}
