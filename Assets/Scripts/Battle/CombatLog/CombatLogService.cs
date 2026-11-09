using System;
using System.Collections.Generic;
using UnityEngine;

namespace Battle.CombatLog
{
    /// <summary>Scene-owned, nonpersistent history of the ten most recent resolved player attacks.</summary>
    public sealed class CombatLogService : IDisposable, ICombatTickable
    {
        public const int Capacity = 10;
        private readonly PlayerUnit _player;
        private readonly EnemySpawner _enemySpawner;
        private readonly BattleTickSystem _battleTicks;
        private bool _attemptResetQueued;
        private readonly List<CombatLogEntry> _entries = new List<CombatLogEntry>(Capacity);
        private readonly IReadOnlyList<CombatLogEntry> _view;
        public IReadOnlyList<CombatLogEntry> Entries => _view;
        public long LatestId { get; private set; }
        public CombatLogSummary Summary { get; } = new CombatLogSummary();
        public event Action Changed;
        public event Action SummaryChanged;

        public CombatLogService(PlayerUnit player, EnemySpawner enemySpawner, BattleTickSystem battleTicks)
        {
            _player = player;
            _enemySpawner = enemySpawner;
            _battleTicks = battleTicks;
            _view = _entries.AsReadOnly();
            AttackProcessor.OnAttackResolved += HandleAttackResolved;
            CombatLogDamageEvents.UnlistedDamageApplied += HandleUnlistedDamage;
            if (_enemySpawner != null)
                _enemySpawner.OnBattleAttemptStarted += RequestAttemptReset;
            _battleTicks?.Register(this);
        }

        private void HandleAttackResolved(CombatLogEntry entry)
        {
            if (_player == null) return;
            int playerId = _player.GetInstanceID();
            if (entry.AttackerInstanceId != playerId && entry.DefenderInstanceId != playerId) return;

            // Completion/death callbacks may already have changed battle activity.
            // The captured attack still belongs to the attempt that just resolved.
            Summary.RecordAttack(entry, entry.DefenderInstanceId == playerId);
            NotifySummaryChanged();

            // Nested attacks can complete before the earlier attack that caused them.
            int index = _entries.Count;
            while (index > 0 && _entries[index - 1].Id > entry.Id) index--;
            _entries.Insert(index, entry);
            if (_entries.Count > Capacity) _entries.RemoveAt(0);
            LatestId = Math.Max(LatestId, entry.Id);
            NotifyChanged();
        }

        public void CombatTick(float deltaTime, CombatTickPhase phase)
        {
            if (phase != CombatTickPhase.Mods || _player == null || !_player.isActiveAndEnabled
                || _enemySpawner == null || !_enemySpawner.IsBattleActive || !_enemySpawner.HasActiveEnemies) return;
            Summary.AdvanceTime(deltaTime);
            NotifySummaryChanged();
        }

        private void HandleUnlistedDamage(Unit target, CombatLogDamage damage, float playerCreditFraction)
        {
            if (_player == null || (_enemySpawner != null && !_enemySpawner.IsBattleActive)) return;
            bool incoming = target == _player;
            if (!incoming && (!(target is EnemyUnit) || playerCreditFraction <= 0f)) return;
            Summary.RecordUnlistedDamage(damage, incoming, playerCreditFraction);
            NotifySummaryChanged();
        }

        private void RequestAttemptReset()
        {
            if (_attemptResetQueued) return;
            _attemptResetQueued = true;
            // A first-wave spawn can happen inside a lethal/nested attack callback.
            // Clear after the finishing receipt, so it cannot leak into the new level.
            AttackProcessor.RunAfterCurrentAttack(() =>
            {
                _attemptResetQueued = false;
                _entries.Clear();
                LatestId = 0;
                Summary.Reset();
                NotifyChanged();
                NotifySummaryChanged();
            });
        }

        private void NotifyChanged()
        {
            if (Changed == null) return;
            foreach (Action listener in Changed.GetInvocationList())
            {
                try { listener(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        private void NotifySummaryChanged()
        {
            if (SummaryChanged == null) return;
            foreach (Action listener in SummaryChanged.GetInvocationList())
            {
                try { listener(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        public void Dispose()
        {
            AttackProcessor.OnAttackResolved -= HandleAttackResolved;
            CombatLogDamageEvents.UnlistedDamageApplied -= HandleUnlistedDamage;
            if (_enemySpawner != null)
                _enemySpawner.OnBattleAttemptStarted -= RequestAttemptReset;
            _battleTicks?.Unregister(this);
            Changed = null;
            SummaryChanged = null;
        }
    }
}
