using System;
using Battle;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class SkillPointVisual : MonoBehaviour
{
    [Inject] private UnitLevel _unitLevel;
    
    [SerializeField] private TMP_Text skillPointCount;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Color defaultColor;
    [SerializeField] private Color activeColor;

    [Header("Tween Settings")]
    [SerializeField] private RectTransform pulseRoot;
    [SerializeField] private float colorTweenDuration = 0.25f;
    [SerializeField] private float pulseScaleAmount = 1.15f;
    [SerializeField] private float pulseDuration = 0.2f;
    [SerializeField] private float idlePulseScaleAmount = 1.05f;
    [SerializeField] private float idlePulseDuration = 0.8f;
    [SerializeField] private float returnToOneDuration = 0.25f;

    [Header("Level Up")]
    [SerializeField] private CanvasGroup levelUpEffect;
    [SerializeField] private CanvasGroup primaryLevelUpRays;
    [SerializeField] private CanvasGroup secondaryLevelUpRays;
    [SerializeField] private float levelUpRevealDuration = 0.32f;
    [SerializeField] private float levelUpHoldDuration = 1.75f;
    [SerializeField] private float levelUpHideDuration = 0.32f;
    [SerializeField] private float levelUpHiddenScale = 0.68f;
    
    private Tween _idlePulseTween;
    private Tween _colorTween;
    private Tween _returnTween;
    private Sequence _changePulseSequence;
    private Sequence _levelUpSequence;

    private float _currentCount;
    private Transform _pulseTarget;
    private Vector3 _restScale;

    private void Start()
    {
        _pulseTarget = pulseRoot != null ? pulseRoot : transform;
        _restScale = _pulseTarget.localScale;
        _unitLevel.OnSkillPointsChanged += UpdateCount;
        _unitLevel.OnLevelUp += PlayLevelUpEffect;

        UpdateCount(_unitLevel.SkillPoints);
    }

    private void OnDisable()
    {
        _levelUpSequence?.Kill();
        HideLevelUpEffect();
    }

    private void OnDestroy()
    {
        if (_unitLevel != null)
        {
            _unitLevel.OnSkillPointsChanged -= UpdateCount;
            _unitLevel.OnLevelUp -= PlayLevelUpEffect;
        }

        _idlePulseTween?.Kill();
        _colorTween?.Kill();
        _returnTween?.Kill();
        _changePulseSequence?.Kill();
    }

    private void PlayLevelUpEffect(int _)
    {
        if (!isActiveAndEnabled || levelUpEffect == null)
            return;

        _levelUpSequence?.Kill();
        Transform effect = levelUpEffect.transform;
        if (!effect.gameObject.activeSelf)
        {
            effect.localScale = Vector3.one * levelUpHiddenScale;
            levelUpEffect.alpha = 0f;
            effect.gameObject.SetActive(true);
        }

        _levelUpSequence = DOTween.Sequence()
            .Append(effect.DOScale(1f, levelUpRevealDuration).SetEase(Ease.OutBack))
            .Join(levelUpEffect.DOFade(1f, levelUpRevealDuration).SetEase(Ease.OutQuad))
            .AppendInterval(levelUpHoldDuration)
            .Append(effect.DOScale(levelUpHiddenScale, levelUpHideDuration).SetEase(Ease.InCubic))
            .Join(levelUpEffect.DOFade(0f, levelUpHideDuration).SetEase(Ease.InQuad))
            .OnComplete(HideLevelUpEffect);

        InsertRayAnimation(primaryLevelUpRays, 0f, 0.82f, 8f);
        InsertRayAnimation(secondaryLevelUpRays, 0.13f, 0.52f, -11f);
    }

    private void InsertRayAnimation(CanvasGroup rays, float delay, float peakAlpha, float sweep)
    {
        if (rays == null)
            return;

        Transform layer = rays.transform;
        if (!rays.gameObject.activeSelf)
        {
            layer.localScale = Vector3.one * 0.45f;
            layer.localRotation = Quaternion.Euler(0f, 0f, -sweep);
            rays.alpha = 0f;
            rays.gameObject.SetActive(true);
        }

        Sequence motion = DOTween.Sequence()
            .Append(layer.DOScale(1f, 0.5f).SetEase(Ease.OutCubic))
            .Join(layer.DOLocalRotate(new Vector3(0f, 0f, sweep * 0.5f), 0.5f).SetEase(Ease.OutSine))
            .Join(rays.DOFade(peakAlpha, 0.28f).SetEase(Ease.OutQuad))
            .Append(layer.DOScale(1.05f, 0.52f).SetEase(Ease.OutSine))
            .Join(layer.DOLocalRotate(new Vector3(0f, 0f, sweep), 0.52f).SetEase(Ease.InOutSine))
            .Join(rays.DOFade(peakAlpha * 0.7f, 0.52f).SetEase(Ease.InOutSine))
            .Append(layer.DOScale(0.8f, 0.46f).SetEase(Ease.InSine))
            .Join(rays.DOFade(0f, 0.46f).SetEase(Ease.InSine));

        _levelUpSequence.Insert(delay, motion);
    }

    private void HideLevelUpEffect()
    {
        if (levelUpEffect != null)
            levelUpEffect.gameObject.SetActive(false);
        if (primaryLevelUpRays != null)
            primaryLevelUpRays.gameObject.SetActive(false);
        if (secondaryLevelUpRays != null)
            secondaryLevelUpRays.gameObject.SetActive(false);
    }

    private void UpdateCount(float _)
    {
        float count = _unitLevel != null ? _unitLevel.SkillPoints : 0;
        skillPointCount.text = count.ToString("0.#");

        bool isActive = count > 0;
        bool becameInactive = _currentCount > 0 && count == 0;

        _currentCount = count;

        UpdateColor(count);

        if (becameInactive)
        {
            StopIdlePulseSmooth();
            return;
        }

        PlayChangePulse(() =>
        {
            if (isActive)
                StartIdlePulse();
        });
    }

    private void UpdateColor(float count)
    {
        _colorTween?.Kill();
        Color target = count > 0 ? activeColor : defaultColor;
        _colorTween = backgroundImage.DOColor(target, colorTweenDuration);
    }

    private void PlayChangePulse(Action onComplete)
    {
        _idlePulseTween?.Kill();
        _returnTween?.Kill();
        _changePulseSequence?.Kill();

        _changePulseSequence = DOTween.Sequence();

        _changePulseSequence
            .Append(_pulseTarget
                .DOScale(_restScale * pulseScaleAmount, pulseDuration)
                .SetEase(Ease.OutQuad))
            .Append(_pulseTarget
                .DOScale(_restScale, pulseDuration)
                .SetEase(Ease.OutBack))
            .OnComplete(() => onComplete?.Invoke());
    }

    private void StartIdlePulse()
    {
        _idlePulseTween?.Kill();
        _returnTween?.Kill();

        _idlePulseTween = _pulseTarget
            .DOScale(_restScale * idlePulseScaleAmount, idlePulseDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    private void StopIdlePulseSmooth()
    {
        _idlePulseTween?.Kill();
        _changePulseSequence?.Kill();
        _returnTween?.Kill();

        _returnTween = _pulseTarget
            .DOScale(_restScale, returnToOneDuration)
            .SetEase(Ease.OutCubic);
    }
}
