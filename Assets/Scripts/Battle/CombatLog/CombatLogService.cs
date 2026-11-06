using System;
using System.Collections.Generic;
using UnityEngine;

namespace Battle.CombatLog
{
    /// <summary>Scene-owned, nonpersistent history of the ten most recent resolved player attacks.</summary>
    public sealed class CombatLogService : IDisposable
    {
        public const int Capacity = 10;
        private readonly PlayerUnit _player;
        private readonly List<CombatLogEntry> _entries = new List<CombatLogEntry>(Capacity);
        private readonly IReadOnlyList<CombatLogEntry> _view;
        public IReadOnlyList<CombatLogEntry> Entries => _view;
        public long LatestId { get; private set; }
        public event Action Changed;

        public CombatLogService(PlayerUnit player)
        {
            _player = player;
            _view = _entries.AsReadOnly();
            AttackProcessor.OnAttackResolved += HandleAttackResolved;
        }

        private void HandleAttackResolved(CombatLogEntry entry)
        {
            if (_player == null) return;
            int playerId = _player.GetInstanceID();
            if (entry.AttackerInstanceId != playerId && entry.DefenderInstanceId != playerId) return;

            // Nested attacks can complete before the earlier attack that caused them.
            int index = _entries.Count;
            while (index > 0 && _entries[index - 1].Id > entry.Id) index--;
            _entries.Insert(index, entry);
            if (_entries.Count > Capacity) _entries.RemoveAt(0);
            LatestId = Math.Max(LatestId, entry.Id);
            if (Changed == null) return;
            foreach (Action listener in Changed.GetInvocationList())
            {
                try { listener(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        public void Dispose()
        {
            AttackProcessor.OnAttackResolved -= HandleAttackResolved;
            Changed = null;
        }
    }
}
