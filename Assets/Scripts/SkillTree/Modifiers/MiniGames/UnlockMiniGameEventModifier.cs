using Battle;
using Battle.MiniGames;
using System.Collections.Generic;
using LocalizationSupport;
using UnityEngine;

namespace SkillTree
{
    [CreateAssetMenu(menuName = "Modifiers/Mini Games/Unlock Mini Game Event", fileName = "New UnlockMiniGameEventModifier")]
    public sealed class UnlockMiniGameEventModifier : Modifier
    {
        [SerializeField] private bool affectAllEvents;
        [SerializeField] private BattleMiniGameEventDefinition eventDefinition;
        [SerializeField] private List<BattleMiniGameEventDefinition> allEventDefinitions =
            new List<BattleMiniGameEventDefinition>();

        public override IModifierRuntimeBinding CreateRuntimeBinding(Unit unit, ModifierPowerContext powerContext)
        {
            BattleMiniGameController controller = BattleMiniGameController.For(unit);
            if (controller == null || (!affectAllEvents && eventDefinition == null))
            {
                return null;
            }

            var targets = new List<BattleMiniGameEventDefinition>();
            if (affectAllEvents)
            {
                foreach (BattleMiniGameEventDefinition definition in allEventDefinitions)
                {
                    if (definition != null && !targets.Contains(definition))
                    {
                        targets.Add(definition);
                    }
                }
            }
            else
            {
                targets.Add(eventDefinition);
            }

            return new DelegateModifierRuntimeBinding(
                () => { foreach (BattleMiniGameEventDefinition definition in targets) controller.Rules.Unlock(definition); },
                () => { foreach (BattleMiniGameEventDefinition definition in targets) controller.Rules.Lock(definition); });
        }

        public override string GetDescription()
        {
            return GameLocalization.GetModifier(
                affectAllEvents ? "modifier.unlockAllMiniGameEvents.description" : "modifier.unlockMiniGameEvent.description",
                affectAllEvents ? "Adds all reward mini-games to the pool." : "Adds a battle mini-game to the pool.");
        }
    }
}
