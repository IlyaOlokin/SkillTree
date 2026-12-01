using UnityEngine;
using System.Collections.Generic;

namespace Battle.MiniGames
{
    public sealed class RandomBattleMiniGameSpawner : MonoBehaviour
    {
        [SerializeField] private BattleMiniGameController controller;

        private readonly Dictionary<BattleMiniGameEventDefinition, float> _timeLeftByEvent =
            new Dictionary<BattleMiniGameEventDefinition, float>();
        private double _lastSimulationTime;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<BattleMiniGameController>();
            }
        }

        private void OnEnable()
        {
            _timeLeftByEvent.Clear();
            _lastSimulationTime = controller != null && controller.BattleClock != null
                ? controller.BattleClock.SimulationTime
                : 0d;
        }

        private void LateUpdate()
        {
            if (controller == null || controller.BattleClock == null)
            {
                return;
            }

            // Read the ticks after combat and result callbacks have run for this frame.
            double simulationTime = controller.BattleClock.SimulationTime;
            float elapsed = (float)(simulationTime - _lastSimulationTime);
            _lastSimulationTime = simulationTime;
            if (elapsed <= 0f || !controller.CanSpawnActivators)
            {
                return;
            }

            List<BattleMiniGameEventDefinition> events = controller.GetAvailableEvents();
            PruneInvalidTimers();

            for (int i = 0; i < events.Count; i++)
            {
                if (!controller.CanSpawnActivators) break;
                BattleMiniGameEventDefinition definition = events[i];
                if (definition == null || !definition.RandomSpawnEnabled)
                {
                    continue;
                }

                if (!_timeLeftByEvent.ContainsKey(definition))
                {
                    ResetTimer(definition);
                    continue;
                }

                // Keep the sampled base interval so changing frequency also affects a pending spawn.
                _timeLeftByEvent[definition] -= elapsed * controller.Rules.GetSpawnFrequencyMultiplier(definition);
                if (_timeLeftByEvent[definition] > 0f)
                {
                    continue;
                }

                controller.TrySpawnRandom(definition);
                ResetTimer(definition);
            }
        }

        private void PruneInvalidTimers()
        {
            List<BattleMiniGameEventDefinition> keysToRemove = null;
            foreach (BattleMiniGameEventDefinition definition in _timeLeftByEvent.Keys)
            {
                if (definition != null && definition.RandomSpawnEnabled)
                {
                    continue;
                }

                keysToRemove ??= new List<BattleMiniGameEventDefinition>();
                keysToRemove.Add(definition);
            }

            if (keysToRemove == null)
            {
                return;
            }

            for (int i = 0; i < keysToRemove.Count; i++)
            {
                _timeLeftByEvent.Remove(keysToRemove[i]);
            }
        }

        private void ResetTimer(BattleMiniGameEventDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            _timeLeftByEvent[definition] = Random.Range(
                definition.RandomMinInterval,
                definition.RandomMaxInterval);
        }
    }
}
