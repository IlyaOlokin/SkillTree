using System;
using System.Collections.Generic;
using AudioSystem;
using Battle;
using CurrencySystem;
using DropSystem;
using InventorySystem;
using LocalizationSupport;
using TMPro;
using TooltipSystem;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Zenject;

public class LocationCompleteWindowController : MonoBehaviour
{
    [Inject] private BattleTickSystem _battleTickSystem;
    [Inject] private PlayerWallet _playerWallet;
    [Inject(Optional = true)] private TooltipUI _tooltipUI;

    [Header("Scene references")]
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private LocationFlowController locationFlowController;
    [SerializeField] private EnemyItemDropSpawner itemDropSpawner;
    [SerializeField] private PlayerInventory playerInventory;

    [Header("UI references")]
    [SerializeField] private GameObject window;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Transform rewardGridRoot;
    [SerializeField] private LocationRewardIconView rewardIconPrefab;
    [SerializeField] private Button claimButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueLabel;
    [SerializeField] private Button exitButton;
    [SerializeField] private bool hideOnAwake = true;

    [Header("Claim motion")]
    [SerializeField] private float claimFlightStagger = 0.08f;

    private readonly List<PendingLocationReward> _pendingRewards = new();
    private readonly List<LocationRewardIconView> _rewardViews = new();
    private bool _isClaiming;
    private bool _hasClaimedWindowRewards = true;
    private int _remainingClaimAnimations;
    private int _claimVersion;
    private LocationDefinition _completedLocation;
    private int _completedLevel;
    private bool _localeSubscribed;

    public event Action<LocationDefinition, int> OnWindowOpened;
    public event Action OnWindowClosed;

    public bool IsOpen => window != null && window.activeSelf;

    private bool HasNextStage => _completedLocation != null && _completedLocation.EnemyDatabase != null
        && _completedLevel > 0 && _completedLevel < _completedLocation.EnemyDatabase.MaxWaveLevel;

    private void Awake()
    {
        if (enemySpawner == null)
            enemySpawner = FindAnyObjectByType<EnemySpawner>();

        if (locationFlowController == null)
            locationFlowController = FindAnyObjectByType<LocationFlowController>();

        if (itemDropSpawner == null)
            itemDropSpawner = FindAnyObjectByType<EnemyItemDropSpawner>();

        if (playerInventory == null)
            playerInventory = FindAnyObjectByType<PlayerInventory>();

        if (continueLabel == null && continueButton != null)
            continueLabel = continueButton.GetComponentInChildren<TMP_Text>(true);

        ResolveTooltipUI();

        if (hideOnAwake)
            HideWindow();
    }

    private void OnEnable()
    {
        if (enemySpawner != null)
        {
            enemySpawner.OnLocationCompletedFirstTime += HandleLocationCompletedFirstTime;
            enemySpawner.OnChallengeFinished += HandleChallengeFinished;
            enemySpawner.OnBattleActivityChanged += HandleBattleActivityChanged;
            enemySpawner.OnLocationChanged += HideWindow;
            enemySpawner.OnLevelChanged += RefreshControls;
        }

        if (locationFlowController != null)
            locationFlowController.OnModeChanged += HandleLocationModeChanged;

        if (claimButton != null)
            claimButton.onClick.AddListener(CollectAllLoot);

        if (continueButton != null)
            continueButton.onClick.AddListener(ContinueBattle);

        if (LocalizationSettings.HasSettings)
        {
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
            _localeSubscribed = true;
        }

        RefreshLabels();
    }

    private void OnDisable()
    {
        if (enemySpawner != null)
        {
            enemySpawner.OnLocationCompletedFirstTime -= HandleLocationCompletedFirstTime;
            enemySpawner.OnChallengeFinished -= HandleChallengeFinished;
            enemySpawner.OnBattleActivityChanged -= HandleBattleActivityChanged;
            enemySpawner.OnLocationChanged -= HideWindow;
            enemySpawner.OnLevelChanged -= RefreshControls;
        }

        if (locationFlowController != null)
            locationFlowController.OnModeChanged -= HandleLocationModeChanged;

        if (claimButton != null)
            claimButton.onClick.RemoveListener(CollectAllLoot);

        if (continueButton != null)
            continueButton.onClick.RemoveListener(ContinueBattle);

        if (_localeSubscribed)
        {
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
            _localeSubscribed = false;
        }

        HideWindow();
    }

    public void CollectAllLoot()
    {
        if (!IsOpen || _isClaiming || _pendingRewards.Count == 0)
            return;

        _isClaiming = true;
        int claimVersion = ++_claimVersion;
        _remainingClaimAnimations = 0;
        RefreshControls();

        if (itemDropSpawner == null)
        {
            for (int i = 0; i < _pendingRewards.Count; i++)
            {
                PendingLocationReward pendingReward = _pendingRewards[i];
                if (pendingReward == null || !pendingReward.IsValid)
                    continue;

                if (pendingReward.IsGold)
                    TryCollectGold(pendingReward);
                else
                {
                    playerInventory?.TryAddItem(pendingReward.Item, out _, markAsNew: true);
                    enemySpawner?.TryClaimReward(pendingReward);
                }
            }

            FinishClaiming();
            return;
        }

        // Count before starting flights: the no-Canvas fallback completes synchronously.
        for (int i = 0; i < _rewardViews.Count; i++)
        {
            if (_rewardViews[i]?.PendingReward?.IsValid == true)
                _remainingClaimAnimations++;
        }

        for (int i = 0; i < _rewardViews.Count; i++)
        {
            LocationRewardIconView rewardView = _rewardViews[i];
            PendingLocationReward pendingReward = rewardView != null ? rewardView.PendingReward : null;
            if (pendingReward == null || !pendingReward.IsValid)
                continue;

            if (pendingReward.IsGold && !TryCollectGold(pendingReward))
            {
                _remainingClaimAnimations = Mathf.Max(0, _remainingClaimAnimations - 1);
                continue;
            }

            rewardView.MarkFlying();
            RectTransform source = rewardView.RectTransform;
            float delay = i * Mathf.Max(0f, claimFlightStagger);
            rewardView.gameObject.SetActive(false);

            if (pendingReward.IsGold)
                itemDropSpawner.FlyClaimedGoldFromRectToWallet(pendingReward.GoldAmount, source, delay, () => CompleteClaim(pendingReward, claimVersion));
            else
                itemDropSpawner.FlyItemFromRectToInventory(pendingReward.Item, source, delay, () => CompleteClaim(pendingReward, claimVersion));

        }

        if (_isClaiming && _remainingClaimAnimations <= 0)
            FinishClaiming();
    }

    public void ContinueBattle()
    {
        if (!CanContinueBattle())
            return;

        HideWindow();
        enemySpawner.SelectNextLevel();
        _battleTickSystem?.Resume();
        UiAudio.Play(UiAudio.Confirm);
    }

    public void ExitToMap()
    {
        if (!IsOpen || !_hasClaimedWindowRewards || _isClaiming)
            return;

        HideWindow();

        if (locationFlowController != null)
        {
            locationFlowController.ReturnToMap();
            return;
        }

        _battleTickSystem?.Pause();
        enemySpawner?.ExitBattle();
    }

    public void HideWindow()
    {
        bool wasOpen = IsOpen;
        _claimVersion++;

        if (window != null)
            window.SetActive(false);

        ClearRewardViews();
        _pendingRewards.Clear();
        _isClaiming = false;
        _remainingClaimAnimations = 0;
        _hasClaimedWindowRewards = true;
        _completedLocation = null;
        _completedLevel = 0;
        RefreshControls();

        if (wasOpen)
            OnWindowClosed?.Invoke();
    }

    private void HandleLocationCompletedFirstTime(LocationDefinition location, int completedLevel) =>
        ShowCompletion(location, completedLevel);

    private void HandleChallengeFinished(ChallengeResult result)
    {
        if (result == ChallengeResult.Cleared)
            ShowCompletion(enemySpawner.SelectedLocation, enemySpawner.SelectedLevel);
    }

    private void ShowCompletion(LocationDefinition location, int completedLevel)
    {
        _battleTickSystem?.Pause();
        _claimVersion++;
        _isClaiming = false;
        _remainingClaimAnimations = 0;
        _completedLocation = location;
        _completedLevel = completedLevel;

        RebuildPendingRewards(completedLevel);

        if (window != null)
        {
            window.SetActive(true);
            UiAudio.Play(UiAudio.Victory);
        }

        RefreshLabels();
        RefreshControls();
        OnWindowOpened?.Invoke(location, completedLevel);
    }

    private void RebuildPendingRewards(int completedLevel)
    {
        ClearRewardViews();
        _pendingRewards.Clear();

        if (enemySpawner != null)
            _pendingRewards.AddRange(enemySpawner.GetPendingLocationRewards(completedLevel));

        _hasClaimedWindowRewards = _pendingRewards.Count == 0;

        EnsureRewardGridRoot();
        ResolveTooltipUI();

        for (int i = 0; i < _pendingRewards.Count; i++)
        {
            LocationRewardIconView rewardView = CreateRewardIconView();
            rewardView.Initialize(_pendingRewards[i], _tooltipUI);
            _rewardViews.Add(rewardView);
        }

        RefreshControls();
    }

    private LocationRewardIconView CreateRewardIconView()
    {
        if (rewardIconPrefab != null)
            return Instantiate(rewardIconPrefab, rewardGridRoot);

        GameObject iconObject = new("RewardIcon", typeof(RectTransform), typeof(CanvasRenderer));
        RectTransform rectTransform = iconObject.transform as RectTransform;
        rectTransform.SetParent(rewardGridRoot, false);
        rectTransform.sizeDelta = new Vector2(48f, 48f);

        Image iconImage = iconObject.AddComponent<Image>();
        iconImage.preserveAspect = true;

        GameObject amountObject = new("Amount", typeof(RectTransform), typeof(CanvasRenderer));
        RectTransform amountTransform = amountObject.transform as RectTransform;
        amountTransform.SetParent(rectTransform, false);
        amountTransform.anchorMin = new Vector2(1f, 0f);
        amountTransform.anchorMax = new Vector2(1f, 0f);
        amountTransform.pivot = new Vector2(1f, 0f);
        amountTransform.anchoredPosition = Vector2.zero;
        amountTransform.sizeDelta = new Vector2(42f, 22f);

        TMP_Text amountText = amountObject.AddComponent<TextMeshProUGUI>();
        amountText.alignment = TextAlignmentOptions.BottomRight;
        amountText.fontSize = 16f;

        LocationRewardIconView rewardView = iconObject.AddComponent<LocationRewardIconView>();
        rewardView.Configure(iconImage, amountText, null, _tooltipUI);
        return rewardView;
    }

    private void CompleteClaim(PendingLocationReward pendingReward, int claimVersion)
    {
        if (!pendingReward.IsGold)
            enemySpawner?.TryClaimReward(pendingReward);

        // The item flight may outlive its original window. Its delivery still
        // records the claim, but it must not unlock controls in a later window.
        if (claimVersion != _claimVersion || !_isClaiming)
            return;

        _remainingClaimAnimations = Mathf.Max(0, _remainingClaimAnimations - 1);

        if (_remainingClaimAnimations <= 0)
            FinishClaiming();
    }

    private bool TryCollectGold(PendingLocationReward pendingReward)
    {
        if (_playerWallet == null || enemySpawner == null || !enemySpawner.TryClaimReward(pendingReward))
            return false;

        _playerWallet.AddGold(pendingReward.GoldAmount);
        return true;
    }

    private void FinishClaiming()
    {
        int rewardCountBefore = _pendingRewards.Count;
        _isClaiming = false;
        RebuildPendingRewards(_completedLevel);
        if (_pendingRewards.Count < rewardCountBefore) UiAudio.Play(UiAudio.Claim);
    }

    private void RefreshControls()
    {
        if (claimButton != null)
            claimButton.interactable = IsOpen && _pendingRewards.Count > 0 && !_isClaiming;

        if (continueButton != null)
        {
            continueButton.interactable = CanContinueBattle();
            continueButton.gameObject.SetActive(HasNextStage);
        }

        if (exitButton != null)
            exitButton.interactable = IsOpen && _hasClaimedWindowRewards && !_isClaiming;
    }

    private bool CanContinueBattle()
    {
        return IsOpen && _hasClaimedWindowRewards && !_isClaiming && HasNextStage
            && enemySpawner != null && enemySpawner.IsBattleActive
            && enemySpawner.SelectedLocation == _completedLocation
            && enemySpawner.SelectedLevel == _completedLevel
            && (locationFlowController == null || locationFlowController.IsBattleMode);
    }

    private void EnsureRewardGridRoot()
    {
        if (rewardGridRoot != null)
            return;

        Transform parent = window != null ? window.transform : transform;
        GameObject gridObject = new("RewardGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        RectTransform rectTransform = gridObject.transform as RectTransform;
        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = new Vector2(360f, 96f);

        GridLayoutGroup grid = gridObject.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(48f, 48f);
        grid.spacing = new Vector2(8f, 8f);
        grid.childAlignment = TextAnchor.MiddleCenter;

        rewardGridRoot = gridObject.transform;
    }

    private void ClearRewardViews()
    {
        for (int i = _rewardViews.Count - 1; i >= 0; i--)
        {
            if (_rewardViews[i] != null)
                Destroy(_rewardViews[i].gameObject);
        }

        _rewardViews.Clear();
    }

    private void ResolveTooltipUI()
    {
        if (_tooltipUI != null)
            return;

        _tooltipUI = FindAnyObjectByType<TooltipUI>(FindObjectsInactive.Include);
    }

    private void HandleLocaleChanged(Locale _) => RefreshLabels();

    private void RefreshLabels()
    {
        if (continueLabel != null)
            continueLabel.text = GameLocalization.GetGameUI("ui.locationComplete.continue", "Continue battle");

        if (titleText == null || !IsOpen)
            return;

        bool isFinalStage = _completedLocation != null && _completedLocation.EnemyDatabase != null
            && _completedLevel >= _completedLocation.EnemyDatabase.MaxWaveLevel;
        titleText.text = isFinalStage
            ? GameLocalization.FormatGameUI("ui.locationComplete.locationTitle", "[[0]] complete", _completedLocation.DisplayName)
            : GameLocalization.FormatGameUI("ui.locationComplete.stageTitle", "Stage [[0]] complete", _completedLevel);
    }

    private void HandleBattleActivityChanged(bool isBattleActive)
    {
        if (!isBattleActive)
            HideWindow();
    }

    private void HandleLocationModeChanged(LocationFlowController.FlowMode mode)
    {
        if (mode != LocationFlowController.FlowMode.Battle)
            HideWindow();
    }
}
