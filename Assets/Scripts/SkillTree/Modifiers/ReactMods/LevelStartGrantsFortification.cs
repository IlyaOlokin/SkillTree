using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Reactive/Level Start Grants Fortification", fileName = "New LevelStartGrantsFortification")]
    public sealed class LevelStartGrantsFortification : Modifier
    {
        public const string Description = "At the start of a level, gain [[0]] stacks of {fortification|Fortification}.";

        [SerializeField, Min(0)] private int stacks = 5;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
            => CreateRuntimeBinding(unit, ModifierPowerContext.None);

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            EffectController controller = unit?.effectController;
            FortificationController fortification = unit?.Fortification;
            EnemySpawner spawner = EnemySpawner.For(unit);
            int count = GetStackCount(powerContext);
            if (controller == null || fortification == null || spawner == null || count <= 0)
                return null;

            void GrantFortification()
            {
                int stacksToGrant = Mathf.Min(count, Mathf.Max(0, fortification.Maximum - fortification.Count));
                // Direct independent self-buffs, shared with the other Fortification producers.
                for (int i = 0; i < stacksToGrant; i++)
                    controller.AddEffect(new FortificationEffect());
            }

            // Rebinding must not grant stacks; only the actual first-wave start does.
            return new DelegateModifierRuntimeBinding(
                () => spawner.OnBattleAttemptStarted += GrantFortification,
                () => spawner.OnBattleAttemptStarted -= GrantFortification);
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
            => GameLocalization.FormatModifier(
                "modifier.levelStartGrantsFortification.description", Description,
                powerContext.HighlightValue(GetStackCount(powerContext)));

        private int GetStackCount(ModifierPowerContext powerContext)
            => Mathf.Max(0, Mathf.FloorToInt(powerContext.Scale(Mathf.Max(0, stacks))));
    }
}
