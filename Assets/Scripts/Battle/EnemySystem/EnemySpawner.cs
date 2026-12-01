using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using DropSystem;
using SaveSystem;
using UnityEngine;
using Visual;
using Zenject;

namespace Battle
{
    public class EnemySpawner : MonoBehaviour
    {
        private static readonly List<EnemySpawner> ActiveSpawners = new();

        private const float NormalEnemyWaveWeight = 0.33f;
        private const float DefaultEntranceDuration = 0.8f;
        private const float WaveEntranceDurationMultiplier = 1.2f;
        private const float ResetEntranceDurationMultiplier = 1.4f;
        private const float OffscreenPadding = 1.65f;

        private enum PlayerEntrance { None, Enter, Reset }

        [SerializeField] private EnemyPool pool;
        [SerializeField] private EnemyConfigDatabase database;
        [SerializeField] private LocationCatalog locationCatalog;
        [SerializeField] private Camera battleCamera;

        [Inject] private PlayerUnit _player;
        [Inject] private BattleTickSystem _battleTickSystem;

        private int _currentClearedWaves;
        
        private EnemyLocationProgressService _locationProgress;
        private WaveFactory _waveFactory;
        private GoldDropResolver _goldDropResolver;
        private readonly List<EnemyUnit> _activeEnemies = new();
        private readonly System.Random _entranceRandom = new();
        private Coroutine _wavePreparation;
        private Sequence _waveEntrance;
        private UnitVisual _playerVisual;
        private bool _hasStarted;
        private bool _battleActive = true;
        private bool _challengeRunning;
        private bool _challengeResultPauseHeld;

        private Vector3 ScreenUp => battleCamera != null ? battleCamera.transform.up : Vector3.up;
        private Vector3 ScreenRight => battleCamera != null ? battleCamera.transform.right : Vector3.right;
        private EnemyConfigDatabase ActiveDatabase => _locationProgress?.ActiveDatabase;
        private int StartingLevel => _locationProgress != null ? _locationProgress.StartingLevel : 1;
        private int WavesToUnlockNextLevelInternal => _locationProgress != null ? _locationProgress.WavesToUnlockNextLevel : 10;
        private float RespawnDelay => _locationProgress != null ? _locationProgress.RespawnDelay : 2f;

        public int SelectedLevel => _locationProgress != null ? _locationProgress.SelectedLevel : 1;
        public int MaxUnlockedLevel => _locationProgress != null ? _locationProgress.MaxUnlockedLevel : 1;
        public int WavesToUnlockNextLevel => WavesToUnlockNextLevelInternal;
        public int CurrentClearedWaves => _currentClearedWaves;
        public int CurrentLocationStartingLevel => StartingLevel;
        public int CurrentLocationStageCount => ActiveDatabase != null ? ActiveDatabase.GetLevelPowerCount() : 0;
        public string SelectedLocationId => _locationProgress?.SelectedLocationId;
        public LocationDefinition SelectedLocation => _locationProgress?.SelectedLocation;
        public IReadOnlyList<LocationDefinition> Locations => _locationProgress != null ? _locationProgress.Locations : Array.Empty<LocationDefinition>();
        public bool IsBattleActive => _battleActive;
        public double ChallengeSecondsRemaining { get; private set; }
        public bool HasActiveEnemies
        {
            get
            {
                foreach (EnemyUnit enemy in _activeEnemies)
                    if (enemy != null && enemy.IsCombatActive) return true;
                return false;
            }
        }
        public PlayerUnit Player => _player;
        public EnemyAffixGenerationRules AffixRules { get; } = new();
        
        public event Action OnLocationChanged;
        public event Action OnLevelChanged;
        public event Action OnWaveCleared;
        public event Action<int> OnWaveClearedNumber;
        public event Action<LocationDefinition, int> OnLocationCompletedFirstTime;
        public event Action<EnemyUnit, GoldDropResult> OnEnemyGoldResolved;
        public event Action<bool> OnBattleActivityChanged;
        public event Action OnBattleAttemptStarted;
        public event Action<ChallengeResult> OnChallengeFinished;

        public static EnemySpawner For(Unit unit)
        {
            if (unit == null)
                return null;

            for (int i = 0; i < ActiveSpawners.Count; i++)
            {
                EnemySpawner spawner = ActiveSpawners[i];
                if (spawner != null && spawner.Player == unit)
                    return spawner;
            }

            return null;
        }

        private void OnEnable()
        {
            if (!ActiveSpawners.Contains(this))
                ActiveSpawners.Add(this);

            if (_hasStarted && _battleActive)
                BeginWave(RespawnDelay, PlayerEntrance.Enter);
        }

        private void OnDisable()
        {
            ActiveSpawners.Remove(this);

            if (_hasStarted)
            {
                CancelWave();
                _playerVisual?.RestoreBodyPose();
                _player?.SetCombatActive(false);
            }
        }

        private void Awake()
        {
            if (locationCatalog == null && database == null)
            {
                Debug.LogError($"{nameof(EnemySpawner)} requires either {nameof(LocationCatalog)} or {nameof(EnemyConfigDatabase)} reference.", this);
                enabled = false;
                return;
            }

            _locationProgress = new EnemyLocationProgressService(database, locationCatalog);
            _locationProgress.Initialize();
            ApplyLocationProgressChanges(false);
        }

        private void Start()
        {
            _hasStarted = true;

            if (_battleActive && ActiveDatabase != null)
                BeginWave(RespawnDelay, PlayerEntrance.Enter);
        }

        public void Spawn(int level)
        {
            SetSelectedLevel(level);
            BeginWave(RespawnDelay, PlayerEntrance.Reset);
        }

        public void SelectPreviousLevel() => ChangeLevel(SelectedLevel - 1);

        public void SelectNextLevel() => ChangeLevel(SelectedLevel + 1);

        public void SelectLevel(int level)
        {
            if (level < StartingLevel || level > MaxUnlockedLevel || level == SelectedLevel)
                return;

            ChangeLevel(level);
        }

        private void ChangeLevel(int level)
        {
            SetSelectedLevel(level);

            if (_battleActive)
                BeginWave(RespawnDelay, PlayerEntrance.Reset);
            else
                ResetPlayerCombatState();
        }

        public void RestartCurrentLevel()
        {
            SetSelectedLevel(SelectedLevel);

            BeginWave(RespawnDelay, PlayerEntrance.Reset);
        }

        public bool SelectLocation(string locationId, bool restartBattle = true)
        {
            if (_locationProgress == null || _locationProgress.TrySelectLocation(locationId) == false)
                return false;

            ApplyLocationProgressChanges(restartBattle && _battleActive);
            return true;
        }

        public bool IsLocationUnlocked(LocationDefinition location)
        {
            return _locationProgress != null && _locationProgress.IsLocationUnlocked(location);
        }

        public bool IsLocationUnlocked(string locationId)
        {
            return _locationProgress != null && _locationProgress.IsLocationUnlocked(locationId);
        }

        public bool IsLocationCompleted(LocationDefinition location)
        {
            return _locationProgress != null && _locationProgress.IsLocationCompleted(location);
        }

        public bool IsLocationCompleted(string locationId)
        {
            return _locationProgress != null && _locationProgress.IsLocationCompleted(locationId);
        }

        public void EnterBattle()
        {
            SetBattleActive(true, true);
        }

        public void ExitBattle()
        {
            SetBattleActive(false);
        }

        public bool HasClaimedReward(string rewardId)
        {
            return _locationProgress != null && _locationProgress.HasClaimedReward(rewardId);
        }

        public bool HasClaimedReward(string locationId, string rewardId)
        {
            return _locationProgress != null && _locationProgress.HasClaimedReward(locationId, rewardId);
        }

        public bool TryClaimReward(string rewardId)
        {
            return _locationProgress != null && _locationProgress.TryClaimReward(rewardId);
        }

        public bool TryClaimReward(PendingLocationReward pendingReward)
        {
            return _locationProgress != null && _locationProgress.TryClaimReward(pendingReward);
        }

        public List<PendingLocationReward> GetPendingLocationRewards(int completedLevel)
        {
            return _locationProgress != null
                ? _locationProgress.GetPendingLocationRewards(completedLevel)
                : new List<PendingLocationReward>();
        }

        public bool TryGetLocationProgress(string locationId, out int selectedLevel, out int maxUnlockedLevel, out int completedLevelCount)
        {
            if (_locationProgress != null)
                return _locationProgress.TryGetLocationProgress(locationId, out selectedLevel, out maxUnlockedLevel, out completedLevelCount);

            selectedLevel = 1;
            maxUnlockedLevel = 1;
            completedLevelCount = 0;
            return false;
        }

        public bool TryGetActiveWavePower(out float totalPower)
        {
            totalPower = 0f;

            if (ActiveDatabase == null)
                return false;

            WaveContext context = BuildWaveContext();
            totalPower = ActiveDatabase.GetPowerForLevel(context.Level);

            if (ActiveDatabase.WavePowerBalance != null)
                totalPower *= ActiveDatabase.WavePowerBalance.GetMultiplier(context);

            return totalPower > 0f;
        }

        public bool TryGetActiveWaveNormalEnemyEstimates(out float accuracy, out float physicalDamage)
        {
            const float normalEnemyOffenceRatio = 0.33f;

            accuracy = 0f;
            physicalDamage = 0f;

            if (TryGetActiveWavePower(out float totalPower) == false)
                return false;

            accuracy = totalPower / 7f;

            float physicalBudget = totalPower * NormalEnemyWaveWeight * normalEnemyOffenceRatio;
            EnemyStatBudgetRule rule = ActiveDatabase.StatBudgetConfig != null
                ? ActiveDatabase.StatBudgetConfig.GetRule(StatType.PhysicalDamage)
                : EnemyStatBudgetRuleDefaults.Get(StatType.PhysicalDamage);
            physicalDamage = rule.Evaluate(physicalBudget, normalEnemyOffenceRatio);
            float enemyPower = totalPower * NormalEnemyWaveWeight;
            physicalDamage *= ActiveDatabase.StatBudgetConfig != null
                ? ActiveDatabase.StatBudgetConfig.GetDamageMultiplier(enemyPower)
                : EnemyStatBudgetConfig.CalculateDamageMultiplier(enemyPower);
            return true;
        }

        public bool TryGetActiveWaveNormalEnemyBaseEvasionEstimate(out float evasion)
        {
            evasion = 0f;

            if (TryGetActiveWavePower(out float totalPower) == false)
                return false;

            evasion = totalPower / 30f;
            return true;
        }

        private void SetSelectedLevel(int level)
        {
            _locationProgress?.SetSelectedLevel(level);
            _currentClearedWaves = 0;
            OnLevelChanged?.Invoke();
        }
        
        private void BeginWave(float delay, PlayerEntrance playerEntrance)
        {
            CancelWave();

            if (!_battleActive || !isActiveAndEnabled || ActiveDatabase == null)
                return;

            if (SelectedLocation != null && SelectedLocation.IsChallenge)
                ChallengeSecondsRemaining = SelectedLocation.ChallengeDurationSeconds;

            if (playerEntrance != PlayerEntrance.None && _player != null)
            {
                _player.SetCombatActive(false);
                _player.SetBeforeFirstHitOfLevel(false);
                _playerVisual = _player.GetComponent<UnitVisual>();
                if (!_player.gameObject.activeSelf)
                    playerEntrance = PlayerEntrance.Enter;

                if (playerEntrance == PlayerEntrance.Enter && _playerVisual != null && _playerVisual.HasBodyTransform)
                    _playerVisual.PlaceBody(GetOffscreenPosition(_playerVisual.RestingBodyPosition, false));
            }

            _wavePreparation = StartCoroutine(PrepareWave(delay, playerEntrance));
        }

        private IEnumerator PrepareWave(float delay, PlayerEntrance playerEntrance)
        {
            // Death callbacks run before the old pooled enemy is disabled and awards XP.
            yield return null;
            _wavePreparation = null;

            float duration = Mathf.Max(0f, delay);
            if (playerEntrance != PlayerEntrance.None && duration <= 0f)
                duration = DefaultEntranceDuration;

            duration *= playerEntrance == PlayerEntrance.Reset
                ? ResetEntranceDurationMultiplier
                : WaveEntranceDurationMultiplier;

            Sequence entrance = DOTween.Sequence().SetEase(Ease.Linear).Pause();
            _waveEntrance = entrance;
            if (duration > 0f)
                entrance.AppendInterval(duration);

            if (playerEntrance != PlayerEntrance.None && _player != null)
                AddPlayerEntrance(entrance, duration, playerEntrance);

            List<Unit> enemies = PrepareEnemies(entrance, duration);
            entrance.OnComplete(() =>
            {
                _waveEntrance = null;
                ActivateWave(enemies);
            });

            if (duration > 0f)
                entrance.Play();
            else
            {
                entrance.Kill();
                _waveEntrance = null;
                ActivateWave(enemies);
            }
        }

        private void AddPlayerEntrance(Sequence entrance, float duration, PlayerEntrance playerEntrance)
        {
            bool hasBody = _playerVisual != null && _playerVisual.HasBodyTransform;
            if (playerEntrance == PlayerEntrance.Enter || !hasBody)
            {
                ResetPlayerCombatState();
                _player.gameObject.SetActive(true);
            }

            if (!hasBody)
                return;

            Vector3 restingPosition = _playerVisual.RestingBodyPosition;
            Vector3 offscreenPosition = GetOffscreenPosition(restingPosition, false);
            float returnTime = 0f;
            if (playerEntrance == PlayerEntrance.Reset)
            {
                returnTime = duration * 0.45f;
                float turnaround = duration * 0.06f;
                entrance.Insert(0f, _playerVisual.RunBodyTo(_playerVisual.BodyPosition, offscreenPosition,
                    returnTime, ScreenUp, ScreenRight, 0.14f));
                entrance.InsertCallback(returnTime + turnaround * 0.5f, ResetPlayerCombatState);
                returnTime += turnaround;
            }

            entrance.Insert(returnTime, _playerVisual.RunBodyTo(offscreenPosition, restingPosition, duration - returnTime,
                ScreenUp, ScreenRight, -0.12f));
        }

        private void ResetPlayerCombatState()
        {
            if (_player == null)
                return;

            _player.SetBeforeFirstHitOfLevel(false);
            _player.RequestModRecalculation();
            _player.ProcessPendingModRecalculation();
            _player.ResetCombatState();
        }

        private List<Unit> PrepareEnemies(Sequence entrance, float duration)
        {
            LocationDefinition location = SelectedLocation;
            bool isChallenge = location != null && location.IsChallenge;
            var packages = isChallenge
                ? _waveFactory.CreateChallengeWave(SelectedLevel, location.ChallengeEnemies)
                : _waveFactory.CreateWave(BuildWaveContext(), AffixRules);
            float immortalMaxHealth = isChallenge && location.Challenge == LocationChallenge.Survival
                ? location.SurvivalEnemyMaxHealth : 0f;
            int spawnCount = Mathf.Min(packages.Count, pool.Units.Count);
            pool.PositionEnemies(spawnCount);
            var enemies = new List<Unit>(spawnCount);

            for (int i = 0; i < spawnCount; i++)
            {
                if (pool.Units[i] is not EnemyUnit enemy)
                {
                    packages[i]?.Dispose();
                    continue;
                }

                if (packages[i] == null)
                    continue;

                enemy.SetCombatActive(false);
                enemy.SetHudVisible(false);
                enemy.BattleSlotNumber = i + 1;
                enemy.Initialize(packages[i], immortalMaxHealth);
                if (duration > 0f && enemy.TryGetComponent(out UnitVisual visual) && visual.HasBodyTransform)
                {
                    Vector3 restingPosition = visual.RestingBodyPosition;
                    float lateralOffset = RandomEntranceValue(-0.38f, 0.38f);
                    Vector3 start = GetOffscreenPosition(restingPosition, true) + ScreenRight * lateralOffset;
                    float startTime = duration * RandomEntranceValue(0f, 0.16f);
                    float endTime = duration * RandomEntranceValue(0.89f, 1f);
                    float arc = RandomEntranceValue(-0.25f, 0.25f);
                    visual.PlaceBody(start);
                    entrance.Insert(startTime, visual.RunBodyTo(start, restingPosition, endTime - startTime,
                        ScreenUp, ScreenRight, arc));
                }

                enemy.gameObject.SetActive(true);
                enemies.Add(enemy);
            }

            for (int i = spawnCount; i < packages.Count; i++)
                packages[i]?.Dispose();

            return enemies;
        }

        private Vector3 GetOffscreenPosition(Vector3 position, bool fromTop)
        {
            if (battleCamera == null)
                return position + ScreenUp * (fromTop ? 8f : -8f);

            Vector3 viewportPosition = battleCamera.WorldToViewportPoint(position);
            viewportPosition.y = fromTop ? 1f : 0f;
            return battleCamera.ViewportToWorldPoint(viewportPosition) + ScreenUp * (fromTop ? OffscreenPadding : -OffscreenPadding);
        }

        private float RandomEntranceValue(float min, float max) =>
            Mathf.Lerp(min, max, (float)_entranceRandom.NextDouble());

        private void BeginBattleAttempt()
        {
            _player?.barrier?.ClearTemporary();
            _player?.SetBeforeFirstHitOfLevel(true);
            _player?.ProcessPendingModRecalculation();
            OnBattleAttemptStarted?.Invoke();
            _player?.ProcessPendingModRecalculation();
        }

        private void ActivateWave(List<Unit> enemies)
        {
            LocationDefinition location = SelectedLocation;
            if (location != null && location.IsChallenge)
            {
                if (enemies.Count == 0 || enemies.Count != location.ChallengeEnemies.Count ||
                    (location.Challenge == LocationChallenge.Survival && enemies.Count != 1))
                {
                    Debug.LogError($"Invalid enemy lineup for challenge {location.LocationId}.", location);
                    CancelWave();
                    return;
                }

                _challengeRunning = true;
                _battleTickSystem.OnTickCompleted += HandleChallengeTick;
                _player.OnDeath += HandleChallengePlayerDeath;
            }

            if (_currentClearedWaves == 0)
                BeginBattleAttempt();

            _player?.SetCombatActive(true);
            foreach (EnemyUnit enemy in enemies)
            {
                enemy.OnDeath += HandleEnemyDeath;
                _activeEnemies.Add(enemy);
                enemy.SetCombatActive(true);
                enemy.SetHudVisible(true);
            }

            pool.attackResolver?.SetNewEnemies(enemies);
        }

        private WaveContext BuildWaveContext()
        {
            int wavesInLevel = Mathf.Max(1, WavesToUnlockNextLevelInternal);
            int waveIndex = Mathf.Clamp(_currentClearedWaves + 1, 1, wavesInLevel);
            var draftContext = new WaveContext(SelectedLevel, waveIndex, wavesInLevel);

            if (ActiveDatabase != null &&
                ActiveDatabase.BossBalance != null &&
                ActiveDatabase.BossBalance.TryGetRule(draftContext, out var bossRule))
            {
                return new WaveContext(
                    SelectedLevel,
                    waveIndex,
                    wavesInLevel,
                    true,
                    bossRule.BossCount,
                    bossRule.TotalEnemiesInWave,
                    bossRule.MaxBossAffixes);
            }

            return draftContext;
        }

        private void HandleEnemyDeath(Unit unit)
        {
            if (unit is not EnemyUnit enemy)
                return;

            if (_activeEnemies.Remove(enemy) == false)
                return;

            enemy.SetCombatActive(false);
            enemy.OnDeath -= HandleEnemyDeath;

            if (SelectedLocation != null && SelectedLocation.IsChallenge)
                return;

            GoldDropResult resolvedGold = ResolveGold(enemy);
            if (resolvedGold.HasGold)
                OnEnemyGoldResolved?.Invoke(enemy, resolvedGold);

            if (_activeEnemies.Count > 0)
                return;

            WaveContext clearedContext = BuildWaveContext();
            bool shouldContinueBattle = RegisterWaveClear(clearedContext, out bool advanceLevel);

            if (_battleActive && shouldContinueBattle)
                BeginWave(RespawnDelay, advanceLevel ? PlayerEntrance.Reset : PlayerEntrance.None);
        }

        private void HandleChallengeTick(float deltaTime)
        {
            if (SelectedLocation.Challenge == LocationChallenge.TimedClear && _activeEnemies.Count == 0)
            {
                FinishChallenge(ChallengeResult.Cleared);
                return;
            }

            // A lethal strike can interrupt the tick before the pending attack lands.
            if (_battleTickSystem.IsPaused)
                return;

            ChallengeSecondsRemaining = Math.Max(0d, ChallengeSecondsRemaining - deltaTime);
            if (ChallengeSecondsRemaining <= 0d)
                FinishChallenge(SelectedLocation.Challenge == LocationChallenge.Survival
                    ? ChallengeResult.Cleared : ChallengeResult.TimeExpired);
        }

        private void HandleChallengePlayerDeath(Unit _) => FinishChallenge(ChallengeResult.PlayerDied);

        private void StopChallenge()
        {
            if (!_challengeRunning)
                return;

            _challengeRunning = false;
            _battleTickSystem.OnTickCompleted -= HandleChallengeTick;
            _player.OnDeath -= HandleChallengePlayerDeath;
        }

        private void FinishChallenge(ChallengeResult result)
        {
            StopChallenge();
            _battleTickSystem.AcquirePause(this);
            _challengeResultPauseHeld = true;
            _player.SetCombatActive(false);
            _player.SetBeforeFirstHitOfLevel(false);
            foreach (EnemyUnit enemy in _activeEnemies)
                enemy.SetCombatActive(false);

            if (result == ChallengeResult.Cleared)
            {
                _currentClearedWaves = 1;
                _player.barrier?.ClearTemporary();
                _locationProgress.RegisterCompletedLevel(out _);
                OnLevelChanged?.Invoke();
            }

            OnChallengeFinished?.Invoke(result);
        }

        public GoldDropResult ResolveGold(EnemyUnit enemy)
        {
            if (enemy == null)
                return default;

            _goldDropResolver ??= new GoldDropResolver(ActiveDatabase != null ? ActiveDatabase.GoldDropConfig : null);
            return _goldDropResolver.Resolve(enemy, SelectedLevel, _player);
        }

        private bool RegisterWaveClear(WaveContext clearedContext, out bool advanceLevel)
        {
            _currentClearedWaves++;
            int clearedWaveNumber = _currentClearedWaves;
            bool completedLevelCycle = _currentClearedWaves >= WavesToUnlockNextLevelInternal;

            bool completedLevelFirstTime = false;
            int completedLevel = SelectedLevel;
            if (completedLevelCycle)
            {
                _player?.SetBeforeFirstHitOfLevel(false);
                _player?.barrier?.ClearTemporary();
                completedLevelFirstTime = _locationProgress != null && _locationProgress.RegisterCompletedLevel(out completedLevel);
            }

            bool shouldShowLocationComplete =
                clearedContext.IsBossWave &&
                completedLevelFirstTime;

            advanceLevel = false;
            if (completedLevelCycle && _locationProgress != null && _locationProgress.AutoProgressionEnabled)
            {
                _locationProgress.UnlockNextLevel();
                if (!shouldShowLocationComplete)
                {
                    SetSelectedLevel(SelectedLevel + 1);
                    advanceLevel = true;
                }
            }

            // A farming run repeats the whole stage, rather than clamping every
            // subsequent encounter to its final wave. Preserve completion callbacks.
            if (completedLevelCycle && !shouldShowLocationComplete)
                _currentClearedWaves = 0;

            OnWaveCleared?.Invoke();
            OnWaveClearedNumber?.Invoke(clearedWaveNumber);

            if (shouldShowLocationComplete)
                OnLocationCompletedFirstTime?.Invoke(SelectedLocation, completedLevel);

            return !shouldShowLocationComplete;
        }

        private void CancelWave()
        {
            StopChallenge();
            ChallengeSecondsRemaining = 0d;
            if (_challengeResultPauseHeld)
            {
                _challengeResultPauseHeld = false;
                _battleTickSystem.ReleasePause(this);
            }

            if (_wavePreparation != null)
            {
                StopCoroutine(_wavePreparation);
                _wavePreparation = null;
            }

            _waveEntrance?.Kill();
            _waveEntrance = null;
            UnsubscribeFromActiveEnemies();
            pool?.attackResolver?.SetNewEnemies(null);
            DeactivatePool();
        }

        private void DeactivatePool()
        {
            if (pool == null)
                return;

            foreach (var unit in pool.Units)
            {
                if (unit != null)
                    unit.gameObject.SetActive(false);
            }
        }

        private void UnsubscribeFromActiveEnemies()
        {
            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                if (_activeEnemies[i] != null)
                    _activeEnemies[i].OnDeath -= HandleEnemyDeath;
            }

            _activeEnemies.Clear();
        }

        public ProgressSaveData CaptureSaveData()
        {
            return _locationProgress != null
                ? _locationProgress.CaptureSaveData()
                : new ProgressSaveData();
        }

        public void ApplySaveData(ProgressSaveData saveData)
        {
            _locationProgress ??= new EnemyLocationProgressService(database, locationCatalog);
            _locationProgress.ApplySaveData(saveData);
            ApplyLocationProgressChanges(false);

            if (_hasStarted && isActiveAndEnabled)
            {
                if (_battleActive)
                    BeginWave(RespawnDelay, PlayerEntrance.Reset);
                else
                    DeactivatePool();
            }
        }

        public void ResetProgressToDefaults()
        {
            _locationProgress ??= new EnemyLocationProgressService(database, locationCatalog);
            _locationProgress.ResetProgressToDefaults();
            ApplyLocationProgressChanges(false);

            if (_hasStarted && isActiveAndEnabled)
            {
                if (_battleActive)
                    BeginWave(RespawnDelay, PlayerEntrance.Reset);
                else
                    DeactivatePool();
            }
        }

        private void ApplyLocationProgressChanges(bool respawn)
        {
            CreateWaveFactoryIfPossible();
            _currentClearedWaves = 0;

            OnLocationChanged?.Invoke();
            OnLevelChanged?.Invoke();

            if (!respawn || !_hasStarted || !isActiveAndEnabled)
                return;

            BeginWave(RespawnDelay, PlayerEntrance.Reset);
        }

        private void SetBattleActive(bool battleActive, bool restartCurrentLevel = false)
        {
            if (_battleActive == battleActive)
            {
                if (_battleActive && restartCurrentLevel && _hasStarted && isActiveAndEnabled)
                {
                    _currentClearedWaves = 0;
                    OnLevelChanged?.Invoke();
                    BeginWave(RespawnDelay, PlayerEntrance.Reset);
                }

                return;
            }

            _battleActive = battleActive;
            _currentClearedWaves = 0;
            if (!_battleActive)
            {
                _player?.SetCombatActive(false);
                _player?.SetBeforeFirstHitOfLevel(false);
                _player?.barrier?.ClearTemporary();
                _playerVisual?.RestoreBodyPose();
            }

            CancelWave();
            OnBattleActivityChanged?.Invoke(_battleActive);
            OnLevelChanged?.Invoke();

            if (_battleActive && restartCurrentLevel && _hasStarted && isActiveAndEnabled)
                BeginWave(RespawnDelay, PlayerEntrance.Enter);
        }

        private void CreateWaveFactoryIfPossible()
        {
            if (ActiveDatabase == null)
            {
                _waveFactory = null;
                _goldDropResolver = null;
                return;
            }

            var enemyFactory = new EnemyFactory(ActiveDatabase);
            _waveFactory = new WaveFactory(enemyFactory, ActiveDatabase);
            _goldDropResolver = new GoldDropResolver(ActiveDatabase.GoldDropConfig);
        }
    }
}
