using System;
using System.Collections.Generic;
using UnityEngine;

namespace Battle.MiniGames
{
    public sealed class BattleMiniGameController : MonoBehaviour
    {
        private static readonly List<BattleMiniGameController> ActiveControllers =
            new List<BattleMiniGameController>();

        [SerializeField] private Unit player;
        [SerializeField] private EnemySpawner enemySpawner;
        [SerializeField] private Transform activatorParent;
        [SerializeField] private Transform miniGameParent;
        [SerializeField] private CanvasGroup blockedInterfaceGroup;
        [SerializeField] private GameObject miniGameOverlayRoot;
        [Header("Activator Spawn")]
        [SerializeField] private bool randomizeActivatorPosition;
        [SerializeField] private Vector2 activatorMinAnchoredPosition = new Vector2(-300f, -150f);
        [SerializeField] private Vector2 activatorMaxAnchoredPosition = new Vector2(300f, 150f);
        [SerializeField] private List<BattleMiniGameEventDefinition> initialEvents =
            new List<BattleMiniGameEventDefinition>();
        [Header("Enemy Lethal Strike")]
        [SerializeField] private BattleTickSystem battleTickSystem;
        [SerializeField] private BattleMiniGameEventDefinition lethalStrikeEvent;
        [SerializeField, Range(0f, 1f)] private float lethalStrikeChance = .05f;
        [SerializeField, Min(0f)] private float lethalStrikeMoreDamage = 4f;
        [SerializeField] private LethalStrikeBattleOverlay lethalBattleOverlay;
        [SerializeField] private Camera lethalActivatorCamera;
        [SerializeField] private Vector2 lethalActivatorJitter = new Vector2(18f, 14f);

        private readonly List<BattleMiniGameActivator> _activators =
            new List<BattleMiniGameActivator>();
        private readonly Dictionary<BattleMiniGameEventDefinition, float> _triggerCooldownEnds =
            new Dictionary<BattleMiniGameEventDefinition, float>();

        private GameObject _activeMiniGameObject;
        private IBattleMiniGameView _activeMiniGameView;
        private BattleMiniGameRunContext _activeContext;
        private bool _activeResultResolved;
        private bool _isBattleActive;
        private Unit _lethalEnemy;
        private Unit _lethalPlayer;
        private BattleMiniGameActivator _lethalActivator;
        private Action<BattleMiniGameResult> _lethalCompleted;
        private bool _lethalResultResolved;
        private bool _lethalPauseHeld;
        private bool _activeIsLethal;
        private bool _overlayStateCaptured;
        private bool _previousInteractable;
        private bool _previousBlocksRaycasts;
        private bool _lethalFinishing;

        public Unit Player => player;
        public BattleMiniGameRules Rules { get; } = new BattleMiniGameRules();
        public bool IsMiniGameActive => _activeMiniGameView != null;
        public bool IsBattleActive => _isBattleActive;
        public bool IsLethalStrikePending => _lethalPauseHeld;
        public float LethalStrikeMoreDamage => Mathf.Max(0f, lethalStrikeMoreDamage);

        public event Action<BattleMiniGameEventDefinition> EventSpawned;
        public event Action<BattleMiniGameEventDefinition, BattleMiniGameResult> EventResolved;
        public event Action<BattleMiniGameEventDefinition> EventExpired;

        public static BattleMiniGameController For(Unit unit)
        {
            if (unit == null)
            {
                return null;
            }

            for (int i = 0; i < ActiveControllers.Count; i++)
            {
                BattleMiniGameController controller = ActiveControllers[i];
                if (controller != null && controller.Player == unit)
                {
                    return controller;
                }
            }

            return null;
        }

        private void OnEnable()
        {
            if (!ActiveControllers.Contains(this))
            {
                ActiveControllers.Add(this);
            }

            if (enemySpawner != null)
            {
                enemySpawner.OnBattleActivityChanged += SetBattleActive;
                enemySpawner.OnBattleAttemptStarted += HandleBattleAttemptStarted;
                enemySpawner.OnChallengeFinished += HandleChallengeFinished;
                SetBattleActive(enemySpawner.IsBattleActive);
            }

            SetOverlayActive(false);
        }

        private void OnDisable()
        {
            ActiveControllers.Remove(this);

            if (enemySpawner != null)
            {
                enemySpawner.OnBattleActivityChanged -= SetBattleActive;
                enemySpawner.OnBattleAttemptStarted -= HandleBattleAttemptStarted;
                enemySpawner.OnChallengeFinished -= HandleChallengeFinished;
            }

            CancelLethalStrike();
            ClearActivators();
            EndActiveMiniGame(BattleMiniGameResult.Cancelled(), false);
        }

        private void Update()
        {
            if (IsLethalStrikePending && !_lethalFinishing &&
                (_lethalEnemy == null || !_lethalEnemy.isActiveAndEnabled ||
                 _lethalPlayer == null || !_lethalPlayer.isActiveAndEnabled ||
                 (!_activeIsLethal && _lethalActivator == null) ||
                 (_activeIsLethal && (_activeMiniGameObject == null || !_activeMiniGameObject.activeInHierarchy ||
                    (_activeMiniGameView is Behaviour view && (view == null || !view.isActiveAndEnabled))))))
            {
                CancelLethalStrike();
            }

            for (int i = _activators.Count - 1; i >= 0; i--)
            {
                // Expiry can kill the player and clear the collection synchronously.
                if (i >= _activators.Count) continue;
                BattleMiniGameActivator activator = _activators[i];
                if (activator == null)
                {
                    _activators.RemoveAt(i);
                    continue;
                }

                bool pauseActivator = Time.timeScale == 0f || IsMiniGameActive ||
                    (IsLethalStrikePending && activator != _lethalActivator);
                activator.Tick(activator.IsLethalStrike ? Time.unscaledDeltaTime : Time.deltaTime, pauseActivator);
            }
        }

        public void SetPlayer(Unit value)
        {
            if (player != value) CancelLethalStrike();
            player = value;
        }

        private void HandleBattleAttemptStarted() => SetBattleActive(true);

        private void HandleChallengeFinished(ChallengeResult _) => SetBattleActive(false);

        public void SetBattleActive(bool active)
        {
            _isBattleActive = active;
            if (!active)
            {
                CancelLethalStrike();
                ClearActivators();
                EndActiveMiniGame(BattleMiniGameResult.Cancelled(), false);
            }
        }

        public bool TryBeginLethalStrike(Unit enemy, Action<BattleMiniGameResult> completed)
        {
            if (enemySpawner == null || enemySpawner.SelectedLocationId == "level-1" ||
                enemySpawner.SelectedLocationId == "level-2") return false;

            if (!isActiveAndEnabled || !_isBattleActive || IsLethalStrikePending || IsMiniGameActive ||
                enemy == null || !enemy.isActiveAndEnabled || player == null || !player.isActiveAndEnabled ||
                completed == null || lethalStrikeEvent == null || lethalStrikeEvent.ActivatorPrefab == null ||
                lethalStrikeEvent.MiniGamePrefab == null || FindMiniGameView(lethalStrikeEvent.MiniGamePrefab) == null ||
                lethalStrikeEvent.ActivatorPrefab.GetComponent<BattleMiniGameActivator>() == null ||
                lethalBattleOverlay == null || !lethalBattleOverlay.IsConfigured)
            {
                return false;
            }

            if (battleTickSystem == null) battleTickSystem = FindAnyObjectByType<BattleTickSystem>();
            float chance = Mathf.Clamp01(lethalStrikeChance);
            if (battleTickSystem == null || battleTickSystem.IsPaused ||
                chance <= 0f || (chance < 1f && UnityEngine.Random.value >= chance))
            {
                return false;
            }

            _lethalEnemy = enemy;
            _lethalPlayer = player;
            _lethalCompleted = completed;
            _lethalResultResolved = false;
            _lethalFinishing = false;
            _lethalEnemy.OnDeath += HandleLethalOwnerInvalidated;
            _lethalPlayer.OnDeath += HandleLethalOwnerInvalidated;
            _lethalEnemy.OnCombatStateReset += HandleLethalCombatReset;
            _lethalPlayer.OnCombatStateReset += HandleLethalCombatReset;
            _lethalPauseHeld = true;
            battleTickSystem.AcquirePause(this);

            try
            {
                ShowLethalOverlay();
                Transform parent = activatorParent != null ? activatorParent : transform;
                GameObject instance = Instantiate(lethalStrikeEvent.ActivatorPrefab, parent);
                _lethalActivator = instance.GetComponent<BattleMiniGameActivator>();
                PositionLethalActivator(instance, enemy);
                _lethalActivator.Bind(this, lethalStrikeEvent, lethalStrikeEvent.ActivationTime, true);
                PrepareLethalForeground(instance);
                _lethalActivator.Expired += HandleActivatorExpired;
                _activators.Add(_lethalActivator);
                EventSpawned?.Invoke(lethalStrikeEvent);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                CancelLethalStrike();
            }

            // Once the request owns the attack, even synchronous cancellation consumes it.
            return true;
        }

        public void CancelLethalStrike(Unit enemy)
        {
            if (enemy != null && enemy == _lethalEnemy) CancelLethalStrike();
        }

        private void HandleLethalOwnerInvalidated(Unit unit) => CancelLethalStrike();
        private void HandleLethalCombatReset() => CancelLethalStrike();

        private void CancelLethalStrike()
        {
            if (!IsLethalStrikePending) return;
            // A lethal hit can synchronously open the death screen during final delivery.
            if (_lethalFinishing && _lethalResultResolved) return;
            if (_activeIsLethal) ClearActiveView();

            if (_lethalActivator != null)
            {
                RemoveActivator(_lethalActivator, true);
                _lethalActivator = null;
            }
            try { ResolveLethalStrike(BattleMiniGameResult.Cancelled()); }
            finally { ReleaseLethalStrike(); }
        }

        private void ShowLethalOverlay()
        {
            lethalBattleOverlay.Show();
        }

        private void PrepareLethalForeground(GameObject root)
        {
            if (lethalBattleOverlay == null) return;
            var canvas = root.GetComponent<Canvas>();
            if (canvas == null || root.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                throw new InvalidOperationException("Lethal-strike prefabs require an authored Canvas and GraphicRaycaster.");
            canvas.overrideSorting = true;
            canvas.sortingLayerID = lethalBattleOverlay.SortingLayerId;
            canvas.sortingOrder = lethalBattleOverlay.SortingOrder + 1;
        }

        private void BeginLethalExit(BattleMiniGameResult result,
            BattleMiniGameEventDefinition definition, bool expired)
        {
            if (!IsLethalStrikePending || _lethalFinishing) return;
            _lethalFinishing = true;
            void CompleteExit()
            {
                if (!IsLethalStrikePending) return;
                try
                {
                    // The view and battlefield shade are gone before damage/death callbacks run.
                    ResolveLethalStrike(result);
                    if (definition != null)
                    {
                        if (expired) EventExpired?.Invoke(definition);
                        else EventResolved?.Invoke(definition, result);
                    }
                }
                finally { ReleaseLethalStrike(); }
            }
            if (lethalBattleOverlay != null) lethalBattleOverlay.Hide(CompleteExit);
            else CompleteExit();
        }

        private void ClearActiveView()
        {
            if (_activeContext != null) _activeContext.Completed -= HandleMiniGameResult;
            if (_activeMiniGameView != null) _activeMiniGameView.Completed -= HandleMiniGameViewCompleted;
            if (_activeMiniGameObject != null)
            {
                _activeMiniGameObject.SetActive(false);
                Destroy(_activeMiniGameObject);
            }
            _activeMiniGameObject = null;
            _activeMiniGameView = null;
            _activeContext = null;
            _activeResultResolved = false;
            _activeIsLethal = false;
            SetOverlayActive(false);
        }

        private void ResolveLethalStrike(BattleMiniGameResult result)
        {
            if (!IsLethalStrikePending || _lethalResultResolved) return;
            _lethalResultResolved = true;
            Action<BattleMiniGameResult> completed = _lethalCompleted;
            _lethalCompleted = null;
            try { completed?.Invoke(result); }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                CancelLethalStrike();
            }
        }

        private void ReleaseLethalStrike()
        {
            if (_lethalEnemy != null)
            {
                _lethalEnemy.OnDeath -= HandleLethalOwnerInvalidated;
                _lethalEnemy.OnCombatStateReset -= HandleLethalCombatReset;
            }
            if (_lethalPlayer != null)
            {
                _lethalPlayer.OnDeath -= HandleLethalOwnerInvalidated;
                _lethalPlayer.OnCombatStateReset -= HandleLethalCombatReset;
            }
            _lethalEnemy = null;
            _lethalPlayer = null;
            _lethalCompleted = null;
            _lethalActivator = null;
            _lethalResultResolved = false;
            _lethalFinishing = false;
            lethalBattleOverlay?.HideImmediate();
            if (_lethalPauseHeld && battleTickSystem != null) battleTickSystem.ReleasePause(this);
            _lethalPauseHeld = false;
        }

        public bool TrySpawnRandom()
        {
            BattleMiniGameEventDefinition definition = PickRandomAvailableEvent();
            return TrySpawn(definition);
        }

        public bool TrySpawnRandom(BattleMiniGameEventDefinition definition)
        {
            return definition != null
                && definition.RandomSpawnEnabled
                && IsEventAvailable(definition)
                && TrySpawn(definition);
        }

        public bool TrySpawnById(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                return false;
            }

            BattleMiniGameEventDefinition definition = FindAvailableEventById(eventId);
            return TrySpawn(definition);
        }

        public bool TrySpawnTriggeredById(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                return false;
            }

            BattleMiniGameEventDefinition definition = FindAvailableEventById(eventId);
            return TrySpawnTriggered(definition);
        }

        public bool TrySpawnTriggered(BattleMiniGameEventDefinition definition)
        {
            if (definition == null || IsTriggerOnCooldown(definition))
            {
                return false;
            }

            bool spawned = TrySpawn(definition);
            if (spawned && definition.TriggerCooldown > 0f)
            {
                _triggerCooldownEnds[definition] = Time.time + definition.TriggerCooldown;
            }

            return spawned;
        }

        public bool IsTriggerOnCooldown(BattleMiniGameEventDefinition definition)
        {
            return GetTriggerCooldownLeft(definition) > 0f;
        }

        public float GetTriggerCooldownLeft(BattleMiniGameEventDefinition definition)
        {
            if (definition == null || !_triggerCooldownEnds.TryGetValue(definition, out float endTime))
            {
                return 0f;
            }

            float timeLeft = endTime - Time.time;
            if (timeLeft <= 0f)
            {
                _triggerCooldownEnds.Remove(definition);
                return 0f;
            }

            return timeLeft;
        }

        public bool TrySpawn(BattleMiniGameEventDefinition definition)
        {
            if (!_isBattleActive || IsLethalStrikePending || definition == null || definition.ActivatorPrefab == null)
            {
                return false;
            }

            Transform parent = activatorParent != null ? activatorParent : transform;
            GameObject instance = Instantiate(definition.ActivatorPrefab, parent);
            BattleMiniGameActivator activator = instance.GetComponent<BattleMiniGameActivator>();
            if (activator == null)
            {
                activator = instance.AddComponent<BattleMiniGameActivator>();
            }

            PositionActivator(instance);
            activator.Bind(this, definition, definition.ActivationTime);
            activator.Expired += HandleActivatorExpired;
            _activators.Add(activator);

            EventSpawned?.Invoke(definition);
            return true;
        }

        public bool TryActivate(BattleMiniGameActivator activator)
        {
            if (Time.timeScale == 0f || activator == null || IsMiniGameActive ||
                (IsLethalStrikePending && activator != _lethalActivator))
            {
                return false;
            }

            BattleMiniGameEventDefinition definition = activator.Definition;
            if (definition == null || definition.MiniGamePrefab == null)
            {
                if (activator == _lethalActivator) FailLethalActivator(activator);
                return false;
            }

            _activeIsLethal = IsLethalStrikePending && activator == _lethalActivator;
            try
            {
                Transform parent = miniGameParent != null ? miniGameParent : transform;
                _activeMiniGameObject = Instantiate(definition.MiniGamePrefab, parent);
                PositionMiniGame(_activeMiniGameObject, activator, definition);
                if (_activeIsLethal) PrepareLethalForeground(_activeMiniGameObject);
                RemoveActivator(activator, true);
                if (_activeIsLethal) _lethalActivator = null;

                _activeMiniGameView = FindMiniGameView(_activeMiniGameObject);
                if (_activeMiniGameView == null)
                {
                    Debug.LogError($"Mini-game prefab '{definition.MiniGamePrefab.name}' has no IBattleMiniGameView component.", this);
                    EndActiveMiniGame(BattleMiniGameResult.Fail(), false);
                    return false;
                }

                _activeContext = new BattleMiniGameRunContext(
                    definition,
                    player,
                    Rules.GetPower(definition),
                    definition.MiniGameTime);

                _activeResultResolved = false;
                _activeContext.Completed += HandleMiniGameResult;
                _activeMiniGameView.Completed += HandleMiniGameViewCompleted;

                SetOverlayActive(true);
                _activeMiniGameView.StartGame(_activeContext);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                EndActiveMiniGame(BattleMiniGameResult.Fail(), false);
                return false;
            }
        }

        private void HandleMiniGameResult(BattleMiniGameResult result)
        {
            ResolveActiveMiniGameResult(result, true);
        }

        private void HandleMiniGameViewCompleted(BattleMiniGameResult result)
        {
            EndActiveMiniGame(result, true);
        }

        private void EndActiveMiniGame(BattleMiniGameResult result, bool applyReward)
        {
            bool wasLethal = _activeIsLethal;
            if (wasLethal)
            {
                var definition = _activeContext != null ? _activeContext.Definition : lethalStrikeEvent;
                ClearActiveView();
                BeginLethalExit(result, definition, false);
                return;
            }
            try
            {
                ResolveActiveMiniGameResult(result, applyReward);
            }
            finally
            {
                if (_activeContext != null)
                {
                    _activeContext.Completed -= HandleMiniGameResult;
                }

                if (_activeMiniGameView != null)
                {
                    _activeMiniGameView.Completed -= HandleMiniGameViewCompleted;
                }

                if (_activeMiniGameObject != null)
                {
                    Destroy(_activeMiniGameObject);
                }

                _activeMiniGameObject = null;
                _activeMiniGameView = null;
                _activeContext = null;
                _activeResultResolved = false;
                _activeIsLethal = false;
                SetOverlayActive(false);
            }
        }

        private void ResolveActiveMiniGameResult(BattleMiniGameResult result, bool applyReward)
        {
            if (_activeContext == null || _activeResultResolved)
            {
                return;
            }

            _activeResultResolved = true;

            BattleMiniGameEventDefinition definition = _activeContext.Definition;
            float power = _activeContext.Power;

            // Lethal results stay pending until Completed and the final overlay fade.
            if (_activeIsLethal) return;

            if (applyReward && result.IsSuccess && definition?.Reward != null && player != null)
            {
                var rewardContext = new BattleMiniGameRewardContext(definition, result, power, 1f);
                definition.Reward.Apply(player, rewardContext);
            }

            if (definition != null)
            {
                EventResolved?.Invoke(definition, result);
            }
        }

        private void HandleActivatorExpired(BattleMiniGameActivator activator)
        {
            BattleMiniGameEventDefinition definition = activator != null ? activator.Definition : null;
            bool wasLethal = IsLethalStrikePending && activator == _lethalActivator;
            RemoveActivator(activator, true);

            if (wasLethal)
            {
                _lethalActivator = null;
                BeginLethalExit(BattleMiniGameResult.Fail(), definition, true);
                return;
            }

            float ignoreRewardPercent = Rules.GetIgnoreRewardPercent(definition);
            if (definition?.Reward != null && player != null && ignoreRewardPercent > 0f)
            {
                var context = new BattleMiniGameRewardContext(
                    definition,
                    BattleMiniGameResult.Cancelled(),
                    Rules.GetPower(definition),
                    1f);

                definition.Reward.ApplyPartial(player, context, ignoreRewardPercent);
            }

            if (definition != null)
            {
                EventExpired?.Invoke(definition);
            }
        }

        private void FailLethalActivator(BattleMiniGameActivator activator)
        {
            RemoveActivator(activator, true);
            _lethalActivator = null;
            BeginLethalExit(BattleMiniGameResult.Fail(), lethalStrikeEvent, false);
        }

        private BattleMiniGameEventDefinition PickRandomAvailableEvent()
        {
            List<BattleMiniGameEventDefinition> available = GetAvailableEvents();
            for (int i = available.Count - 1; i >= 0; i--)
            {
                BattleMiniGameEventDefinition definition = available[i];
                if (definition == null || !definition.RandomSpawnEnabled)
                {
                    available.RemoveAt(i);
                }
            }

            if (available.Count == 0)
            {
                return null;
            }

            return available[UnityEngine.Random.Range(0, available.Count)];
        }

        private BattleMiniGameEventDefinition FindAvailableEventById(string eventId)
        {
            List<BattleMiniGameEventDefinition> available = GetAvailableEvents();
            for (int i = 0; i < available.Count; i++)
            {
                BattleMiniGameEventDefinition definition = available[i];
                if (definition != null && definition.Id == eventId)
                {
                    return definition;
                }
            }

            return null;
        }

        public List<BattleMiniGameEventDefinition> GetAvailableEvents()
        {
            var result = new List<BattleMiniGameEventDefinition>();

            for (int i = 0; i < initialEvents.Count; i++)
            {
                BattleMiniGameEventDefinition definition = initialEvents[i];
                if (definition != null && !result.Contains(definition))
                {
                    result.Add(definition);
                }
            }

            Rules.AppendUnlockedEventsTo(result);
            return result;
        }

        public bool IsEventAvailable(BattleMiniGameEventDefinition definition)
        {
            if (definition == null)
            {
                return false;
            }

            List<BattleMiniGameEventDefinition> availableEvents = GetAvailableEvents();
            return availableEvents.Contains(definition);
        }

        private void RemoveActivator(BattleMiniGameActivator activator, bool destroy)
        {
            if (activator == null)
            {
                return;
            }

            activator.Expired -= HandleActivatorExpired;
            _activators.Remove(activator);

            if (destroy)
            {
                Destroy(activator.gameObject);
            }
        }

        private void ClearActivators()
        {
            for (int i = _activators.Count - 1; i >= 0; i--)
            {
                BattleMiniGameActivator activator = _activators[i];
                if (activator != null)
                {
                    activator.Expired -= HandleActivatorExpired;
                    Destroy(activator.gameObject);
                }
            }

            _activators.Clear();
        }

        private void SetOverlayActive(bool active)
        {
            if (miniGameOverlayRoot != null)
            {
                miniGameOverlayRoot.SetActive(active);
            }

            if (blockedInterfaceGroup != null)
            {
                if (active)
                {
                    if (!_overlayStateCaptured)
                    {
                        _previousInteractable = blockedInterfaceGroup.interactable;
                        _previousBlocksRaycasts = blockedInterfaceGroup.blocksRaycasts;
                        _overlayStateCaptured = true;
                    }
                    blockedInterfaceGroup.interactable = false;
                    blockedInterfaceGroup.blocksRaycasts = false;
                }
                else if (_overlayStateCaptured)
                {
                    blockedInterfaceGroup.interactable = _previousInteractable;
                    blockedInterfaceGroup.blocksRaycasts = _previousBlocksRaycasts;
                    _overlayStateCaptured = false;
                }
            }
        }

        private static IBattleMiniGameView FindMiniGameView(GameObject root)
        {
            if (root == null)
            {
                return null;
            }

            MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IBattleMiniGameView view)
                {
                    return view;
                }
            }

            return null;
        }

        private void PositionLethalActivator(GameObject activatorObject, Unit enemy)
        {
            var rect = activatorObject.transform as RectTransform;
            var parentRect = rect != null ? rect.parent as RectTransform : null;
            if (rect == null || parentRect == null)
                throw new InvalidOperationException("Lethal activators require an authored RectTransform parent.");

            Canvas parentCanvas = parentRect.GetComponentInParent<Canvas>();
            Canvas rootCanvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
            Camera canvasCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? rootCanvas.worldCamera : null;
            Camera worldCamera = lethalActivatorCamera != null ? lethalActivatorCamera : canvasCamera;
            if (worldCamera == null)
                throw new InvalidOperationException("Assign the battle camera for lethal activator placement.");

            var shape = enemy.GetComponentInChildren<Visual.UnitShapeView>();
            Vector3 worldAnchor = shape != null ? shape.transform.position : enemy.transform.position;
            Vector3 screenPoint = worldCamera.WorldToScreenPoint(worldAnchor);
            if (screenPoint.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentRect, screenPoint, canvasCamera, out Vector2 localPoint))
                throw new InvalidOperationException("The lethal attacker cannot be projected into the activator canvas.");

            localPoint += new Vector2(
                UnityEngine.Random.Range(-Mathf.Abs(lethalActivatorJitter.x), Mathf.Abs(lethalActivatorJitter.x)),
                UnityEngine.Random.Range(-Mathf.Abs(lethalActivatorJitter.y), Mathf.Abs(lethalActivatorJitter.y)));
            // The conversion is parent-local; localPosition also works with non-centred anchors.
            rect.localPosition = new Vector3(localPoint.x, localPoint.y, rect.localPosition.z);
        }

        private void PositionActivator(GameObject activatorObject)
        {
            if (!randomizeActivatorPosition || activatorObject == null)
            {
                return;
            }

            float x = UnityEngine.Random.Range(activatorMinAnchoredPosition.x, activatorMaxAnchoredPosition.x);
            float y = UnityEngine.Random.Range(activatorMinAnchoredPosition.y, activatorMaxAnchoredPosition.y);
            Vector2 position = new Vector2(x, y);

            if (activatorObject.transform is RectTransform rectTransform)
            {
                rectTransform.anchoredPosition = position;
                return;
            }

            activatorObject.transform.localPosition = position;
        }

        private static void PositionMiniGame(
            GameObject miniGameObject,
            BattleMiniGameActivator activator,
            BattleMiniGameEventDefinition definition)
        {
            if (miniGameObject == null
                || activator == null
                || definition == null
                || definition.MiniGameSpawnPlacement == BattleMiniGameSpawnPlacement.Default)
            {
                return;
            }

            if (definition.MiniGameSpawnPlacement != BattleMiniGameSpawnPlacement.Activator)
            {
                return;
            }

            RectTransform miniGameRect = miniGameObject.transform as RectTransform;
            RectTransform activatorRect = activator.transform as RectTransform;
            if (miniGameRect == null || activatorRect == null)
            {
                miniGameObject.transform.position = activator.transform.position;
                return;
            }

            RectTransform parentRect = miniGameRect.parent as RectTransform;
            if (parentRect == null)
            {
                miniGameRect.position = activatorRect.position;
                return;
            }

            Canvas activatorCanvas = activatorRect.GetComponentInParent<Canvas>();
            Camera activatorCamera = activatorCanvas != null && activatorCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? activatorCanvas.worldCamera
                : null;

            Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(activatorCamera, activatorRect.position);

            Canvas parentCanvas = parentRect.GetComponentInParent<Canvas>();
            Camera parentCamera = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? parentCanvas.worldCamera
                : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentRect,
                    screenPosition,
                    parentCamera,
                    out Vector2 localPoint))
            {
                miniGameRect.anchoredPosition = localPoint + definition.MiniGameSpawnOffset;
            }
        }
    }
}
