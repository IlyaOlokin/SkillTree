using CurrencySystem;
using DG.Tweening;
using DropSystem;
using TMPro;
using UnityEngine;
using Zenject;

public sealed class GoldCounterUI : MonoBehaviour
{
    [Inject] private PlayerWallet _wallet;

    [Header("View")]
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private RectTransform flyTarget;
    [SerializeField] private Transform pulseRoot;

    [Header("Optional scene references")]
    [SerializeField] private EnemyItemDropSpawner dropSpawner;

    [Header("Pulse")]
    [SerializeField] [Min(1f)] private float pulseScale = 1.08f;
    [SerializeField] [Min(0f)] private float pulseDuration = 0.22f;
    [SerializeField] private Ease pulseEase = Ease.OutBack;

    private Vector3 _baseScale = Vector3.one;
    private Tween _pulseTween;
    private bool _subscribed;

    private void Awake()
    {
        ResolveReferences();
        CacheBaseTransform();
    }

    private void Start()
    {
        ResolveReferences();
        Subscribe();
        RegisterFlyTarget();

        if (_wallet != null)
            Refresh(_wallet.DisplayedGold);
    }

    private void OnEnable()
    {
        RegisterFlyTarget();
    }

    private void OnDisable()
    {
        StopPulse();
    }

    private void OnDestroy()
    {
        Unsubscribe();
        StopPulse();
    }

    private void ResolveReferences()
    {
        if (goldText == null)
            goldText = GetComponentInChildren<TMP_Text>(true);

        if (flyTarget == null)
            flyTarget = transform as RectTransform;

        if (pulseRoot == null)
            pulseRoot = goldText != null ? goldText.transform : transform;

        if (dropSpawner == null)
            dropSpawner = FindAnyObjectByType<EnemyItemDropSpawner>(FindObjectsInactive.Include);
    }

    private void CacheBaseTransform()
    {
        Transform target = pulseRoot != null ? pulseRoot : transform;
        _baseScale = target.localScale;
    }

    private void Subscribe()
    {
        if (_subscribed || _wallet == null)
            return;

        _wallet.OnGoldDisplayChanged += Refresh;
        _wallet.OnGoldChanged += PlayPulse;
        _subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_subscribed || _wallet == null)
            return;

        _wallet.OnGoldDisplayChanged -= Refresh;
        _wallet.OnGoldChanged -= PlayPulse;
        _subscribed = false;
    }

    private void RegisterFlyTarget()
    {
        if (dropSpawner == null || flyTarget == null)
            return;

        dropSpawner.SetGoldFlyTarget(flyTarget);
    }

    private void Refresh(int displayedGold)
    {
        if (goldText != null)
            goldText.text = displayedGold.ToString();
    }

    private void PlayPulse(int _)
    {
        if (!isActiveAndEnabled)
            return;

        Transform target = pulseRoot != null ? pulseRoot : transform;
        _pulseTween?.Kill();

        float duration = Mathf.Max(0.01f, pulseDuration);
        _pulseTween = DOTween.Sequence()
            .Append(target.DOScale(_baseScale * Mathf.Max(1f, pulseScale), duration).SetEase(pulseEase))
            .Append(target.DOScale(_baseScale, duration).SetEase(pulseEase))
            .SetUpdate(true);
    }

    private void StopPulse()
    {
        _pulseTween?.Kill();
        _pulseTween = null;

        Transform target = pulseRoot != null ? pulseRoot : transform;
        if (target != null)
            target.localScale = _baseScale;
    }
}
