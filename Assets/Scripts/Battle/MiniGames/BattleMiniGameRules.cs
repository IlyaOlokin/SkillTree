using System.Collections.Generic;
using UnityEngine;

namespace Battle.MiniGames
{
    public sealed class BattleMiniGameRules
    {
        private readonly Dictionary<BattleMiniGameEventDefinition, int> _unlockCounts =
            new Dictionary<BattleMiniGameEventDefinition, int>();

        private readonly Dictionary<BattleMiniGameEventDefinition, float> _powerBonusByEvent =
            new Dictionary<BattleMiniGameEventDefinition, float>();
        private readonly Dictionary<BattleMiniGameEventDefinition, float> _spawnFrequencyBonusByEvent =
            new Dictionary<BattleMiniGameEventDefinition, float>();
        private readonly Dictionary<BattleMiniGameEventDefinition, float> _ignoreRewardPercentByEvent =
            new Dictionary<BattleMiniGameEventDefinition, float>();

        private float _globalPowerBonus;
        private float _globalSpawnFrequencyBonus;
        private float _ignoreRewardPercent;

        public void Unlock(BattleMiniGameEventDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            _unlockCounts.TryGetValue(definition, out int count);
            _unlockCounts[definition] = count + 1;
        }

        public void Lock(BattleMiniGameEventDefinition definition)
        {
            if (definition == null || !_unlockCounts.TryGetValue(definition, out int count))
            {
                return;
            }

            count--;
            if (count <= 0)
            {
                _unlockCounts.Remove(definition);
                return;
            }

            _unlockCounts[definition] = count;
        }

        public bool IsUnlockedByModifier(BattleMiniGameEventDefinition definition)
        {
            return definition != null && _unlockCounts.ContainsKey(definition);
        }

        public void AppendUnlockedEventsTo(List<BattleMiniGameEventDefinition> target)
        {
            if (target == null)
            {
                return;
            }

            foreach (BattleMiniGameEventDefinition definition in _unlockCounts.Keys)
            {
                if (definition != null && !target.Contains(definition))
                {
                    target.Add(definition);
                }
            }
        }

        // A null definition represents a contribution to every mini-game.
        public void AddPowerBonus(BattleMiniGameEventDefinition definition, float value)
        {
            AddBonus(ref _globalPowerBonus, _powerBonusByEvent, definition, value);
        }

        public void AddSpawnFrequencyBonus(BattleMiniGameEventDefinition definition, float value)
        {
            AddBonus(ref _globalSpawnFrequencyBonus, _spawnFrequencyBonusByEvent, definition, value);
        }

        public void AddIgnoreRewardPercent(BattleMiniGameEventDefinition definition, float value)
        {
            AddBonus(ref _ignoreRewardPercent, _ignoreRewardPercentByEvent, definition, value);
        }

        public float GetIgnoreRewardPercent(BattleMiniGameEventDefinition definition)
        {
            return Mathf.Clamp01(_ignoreRewardPercent + GetBonus(_ignoreRewardPercentByEvent, definition));
        }

        public float GetSpawnFrequencyMultiplier(BattleMiniGameEventDefinition definition)
        {
            return 1f + Mathf.Max(0f, _globalSpawnFrequencyBonus + GetBonus(_spawnFrequencyBonusByEvent, definition));
        }

        public float GetPower(BattleMiniGameEventDefinition definition)
        {
            if (definition == null)
            {
                return 0f;
            }

            float eventBonus = GetBonus(_powerBonusByEvent, definition);
            return definition.BasePower * Mathf.Max(0f, 1f + _globalPowerBonus + eventBonus);
        }

        private static void AddBonus(ref float globalBonus,
            Dictionary<BattleMiniGameEventDefinition, float> eventBonuses,
            BattleMiniGameEventDefinition definition, float value)
        {
            if (definition == null)
            {
                globalBonus += value;
                return;
            }

            eventBonuses.TryGetValue(definition, out float current);
            float total = current + value;
            if (total == 0f)
            {
                eventBonuses.Remove(definition);
                return;
            }

            eventBonuses[definition] = total;
        }

        private static float GetBonus(Dictionary<BattleMiniGameEventDefinition, float> eventBonuses,
            BattleMiniGameEventDefinition definition)
        {
            return definition != null && eventBonuses.TryGetValue(definition, out float value) ? value : 0f;
        }
    }
}
