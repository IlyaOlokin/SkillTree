using System;
using DG.Tweening;
using LocalizationSupport;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Battle.MiniGames
{
    public sealed class OnslaughtMiniGameView : MonoBehaviour, IBattleMiniGameView
    {
        [Header("Authored UI")]
        [SerializeField] private CanvasGroup artworkGroup;
        [SerializeField] private RectTransform artwork;
        [SerializeField] private GameObject boardContents;
        [SerializeField] private UnityEngine.UI.Button pressButton;
        [SerializeField] private RectTransform buttonArtwork;
        [SerializeField] private UnityEngine.UI.Image meterFill;
        [SerializeField] private UnityEngine.UI.Image zoneGlow;
        [SerializeField] private UnityEngine.UI.Image holdProgressFill;
        [SerializeField] private UnityEngine.UI.Image clickFlash;
        [SerializeField] private UnityEngine.UI.Image timerFill;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private GameObject successRoot;
        [SerializeField] private GameObject failRoot;

        [Header("Gameplay")]
        [SerializeField, Min(0f)] private float clickGain = .15f;
        [SerializeField, Min(0f)] private float drainPerSecond = .2f;
        [SerializeField, Range(.01f, 1f)] private float targetThreshold = .8f;
        [SerializeField, Min(.01f)] private float requiredHoldSeconds = 1.5f;
        [SerializeField, Min(.1f)] private float timeLimitSeconds = 5f;

        [Header("Colors")]
        [SerializeField] private Color goldColor = new Color(1f, .86f, .46f);
        [SerializeField] private Color failColor = new Color(1f, .48f, .43f);

        private BattleMiniGameRunContext _context;
        private Sequence _pressSequence;
        private Sequence _resolveSequence;
        private Tween _fadeTween;
        private Tween _artworkTween;
        private Tween _zoneTween;
        private double _lastTickTime;
        private float _level;
        private float _heldSeconds;
        private float _elapsed;
        private float _duration;
        private bool _running;
        private bool _resolved;
        private bool _success;
        private bool _timedOut;
        private bool _inTargetZone;

        public event Action<BattleMiniGameResult> Completed;

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
            if (pressButton != null) pressButton.onClick.AddListener(Press);
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            if (pressButton != null) pressButton.onClick.RemoveListener(Press);
            _running = false;
            _context = null;
            KillTweens();
        }

        private void OnDestroy() => KillTweens();

        public void StartGame(BattleMiniGameRunContext context)
        {
            KillTweens();
            if (!HasAuthoredUI())
            {
                Debug.LogError("Onslaught requires its authored button, meter and result UI references.", this);
                BattleMiniGameResult failure = BattleMiniGameResult.Fail();
                context?.Complete(failure);
                Completed?.Invoke(failure);
                return;
            }

            _context = context;
            _duration = Mathf.Max(.1f, context != null ? context.Duration : timeLimitSeconds);
            _lastTickTime = Time.timeAsDouble;
            _level = _heldSeconds = _elapsed = 0f;
            _resolved = _success = _timedOut = _inTargetZone = false;
            _running = true;
            artwork.localScale = Vector3.one;
            artworkGroup.alpha = 0f;
            buttonArtwork.localScale = Vector3.one;
            boardContents.SetActive(true);
            successRoot.SetActive(false);
            failRoot.SetActive(false);
            pressButton.interactable = true;
            Color glowColor = goldColor;
            glowColor.a = .12f;
            zoneGlow.color = glowColor;
            Color flashColor = clickFlash.color;
            flashColor.a = 0f;
            clickFlash.color = flashColor;
            timerFill.color = new Color(.75f, .57f, .3f);
            RefreshMeters();
            RefreshText();
            _fadeTween = artworkGroup.DOFade(1f, .18f);
        }

        private bool HasAuthoredUI()
        {
            return artworkGroup != null && artwork != null && boardContents != null
                && pressButton != null && buttonArtwork != null && meterFill != null
                && zoneGlow != null && holdProgressFill != null && clickFlash != null
                && timerFill != null && titleText != null && instructionText != null
                && successRoot != null && failRoot != null;
        }

        private void Update() => AdvanceToNow();

        private void AdvanceToNow()
        {
            if (!_running || _resolved) return;
            double now = Time.timeAsDouble;
            float deltaTime = (float)Math.Max(0d, now - _lastTickTime);
            _lastTickTime = now;
            Advance(deltaTime);
        }

        private void Advance(float deltaTime)
        {
            float step = Mathf.Min(deltaTime, Mathf.Max(0f, _duration - _elapsed));
            float drain = Mathf.Max(0f, drainPerSecond);
            float threshold = Mathf.Clamp(targetThreshold, .01f, 1f);
            float holdDuration = Mathf.Max(.01f, requiredHoldSeconds);
            float timeInZone = 0f;
            if (_level >= threshold)
            {
                timeInZone = drain > 0f
                    ? Mathf.Min(step, Mathf.Max(0f, (_level - threshold) / drain))
                    : step;
            }

            // Credit only the part of this tick above the threshold. A long
            // frame cannot earn hold time after the meter has already fallen out.
            if (_heldSeconds + timeInZone >= holdDuration)
            {
                float timeToSuccess = Mathf.Max(0f, holdDuration - _heldSeconds);
                _level = Mathf.Max(0f, _level - drain * timeToSuccess);
                _elapsed += timeToSuccess;
                _heldSeconds = holdDuration;
                RefreshMeters();
                Resolve(BattleMiniGameResult.Success());
                return;
            }

            _level = Mathf.Max(0f, _level - drain * step);
            _elapsed += step;
            _heldSeconds = _level >= threshold ? _heldSeconds + timeInZone : 0f;
            RefreshMeters();
            // Success is evaluated first, including an exact tie at the deadline.
            if (_elapsed >= _duration)
            {
                _timedOut = true;
                Resolve(BattleMiniGameResult.Fail());
            }
        }

        private void Press()
        {
            if (!_running || _resolved) return;
            // Settle elapsed drain before applying this click so it cannot
            // retroactively keep the meter above the threshold earlier in a frame.
            AdvanceToNow();
            if (!_running || _resolved) return;
            _level = Mathf.Clamp01(_level + Mathf.Max(0f, clickGain));
            RefreshMeters();
            MiniGameAudio.PlayTap();

            MiniGameTweenUtility.Kill(ref _pressSequence);
            _pressSequence = DOTween.Sequence()
                .Append(buttonArtwork.DOScale(.93f, .045f).SetEase(Ease.OutQuad))
                .Join(clickFlash.DOFade(.7f, .045f))
                .Append(buttonArtwork.DOScale(1f, .12f).SetEase(Ease.OutQuad))
                .Join(clickFlash.DOFade(0f, .12f))
                .OnComplete(() => _pressSequence = null);
        }

        private void RefreshMeters()
        {
            meterFill.fillAmount = _level;
            holdProgressFill.fillAmount = Mathf.Clamp01(_heldSeconds / Mathf.Max(.01f, requiredHoldSeconds));
            timerFill.fillAmount = Mathf.Clamp01(1f - _elapsed / _duration);
            if (timerFill.fillAmount < .25f) timerFill.color = failColor;

            bool inZone = _level >= Mathf.Clamp(targetThreshold, .01f, 1f);
            if (inZone == _inTargetZone) return;
            _inTargetZone = inZone;
            MiniGameTweenUtility.Kill(ref _zoneTween);
            _zoneTween = zoneGlow.DOFade(inZone ? .7f : .12f, .1f);
        }

        private void Resolve(BattleMiniGameResult result)
        {
            if (_resolved) return;
            _resolved = true;
            _running = false;
            _success = result.IsSuccess;
            pressButton.interactable = false;
            MiniGameTweenUtility.Kill(ref _pressSequence);
            MiniGameTweenUtility.Kill(ref _zoneTween);
            MiniGameTweenUtility.Kill(ref _fadeTween);
            MiniGameTweenUtility.Kill(ref _artworkTween);
            boardContents.SetActive(false);
            successRoot.SetActive(_success);
            failRoot.SetActive(!_success);
            timerFill.fillAmount = 1f;
            timerFill.color = _success ? goldColor : failColor;
            RefreshText();
            _context?.Complete(result);

            _artworkTween = artwork.DOScale(1.04f, .16f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo);
            _resolveSequence = DOTween.Sequence()
                .AppendInterval(.95f)
                .Append(artworkGroup.DOFade(0f, .25f))
                .OnComplete(() =>
                {
                    _resolveSequence = null;
                    _context = null;
                    Completed?.Invoke(result);
                });
        }

        private void LocaleChanged(Locale _) => RefreshText();

        private void RefreshText()
        {
            if (titleText == null || instructionText == null) return;
            titleText.text = Text("onslaught", "ONSLAUGHT");
            titleText.color = new Color(.97f, .94f, .84f);
            instructionText.text = Text("onslaughtRule", "KEEP CLICKING TO HOLD THE METER IN THE TOP ZONE");
            if (!_resolved) return;
            titleText.text = _success ? Text("success", "SUCCESS")
                : _timedOut ? Text("timeout", "TIME'S UP") : Text("fail", "FAILED");
            titleText.color = _success ? goldColor : failColor;
            instructionText.text = _success ? Text("physicalDamageReward", "PHYSICAL DAMAGE BOOSTED")
                : Text("noReward", "NO BONUS");
        }

        private static string Text(string key, string fallback) => GameLocalization.GetGameUI("minigame." + key, fallback);

        private void KillTweens()
        {
            MiniGameTweenUtility.Kill(ref _pressSequence);
            MiniGameTweenUtility.Kill(ref _resolveSequence);
            MiniGameTweenUtility.Kill(ref _fadeTween);
            MiniGameTweenUtility.Kill(ref _artworkTween);
            MiniGameTweenUtility.Kill(ref _zoneTween);
        }
    }
}
