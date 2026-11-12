using Battle;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Reactive/Combat Start Grants Temporary Barriers",
        fileName = "New CombatStartGrantsTemporaryBarriers")]
    public sealed class CombatStartGrantsTemporaryBarriers : Modifier
    {
        [SerializeField, Min(0)] private int barrierCount = 1;

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit)
            => CreateRuntimeBinding(unit, ModifierPowerContext.None);

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            Barrier barrier = unit?.barrier;
            EnemySpawner spawner = EnemySpawner.For(unit);
            int count = GetBarrierCount(powerContext);
            if (barrier == null || spawner == null || count <= 0)
                return null;

            void GrantBarriers() => barrier.GrantTemporary(count);

            return new DelegateModifierRuntimeBinding(
                () => spawner.OnBattleAttemptStarted += GrantBarriers,
                () => spawner.OnBattleAttemptStarted -= GrantBarriers);
        }

        public override string GetDescription() => GetDescription(ModifierPowerContext.None);

        public override string GetDescription(ModifierPowerContext powerContext)
        {
            int count = GetBarrierCount(powerContext);
            object displayedCount = powerContext.HighlightValue(count);
            return count == 1
                ? GameLocalization.FormatModifier(
                    "modifier.combatStartGrantsTemporaryBarriers.single",
                    "At the start of combat, gain [[0]] temporary {barrier|barrier}.", displayedCount)
                : GameLocalization.FormatModifier(
                    "modifier.combatStartGrantsTemporaryBarriers.description",
                    "At the start of combat, gain [[0]] temporary {barrier|barriers}.", displayedCount);
        }

        private int GetBarrierCount(ModifierPowerContext powerContext)
            => Mathf.Max(0, Mathf.FloorToInt(powerContext.Scale(Mathf.Max(0, barrierCount))));
    }
}
