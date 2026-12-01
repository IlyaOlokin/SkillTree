using System;
using DG.Tweening;
using LocalizationSupport;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Battle.MiniGames
{
    public sealed class EchoRunesMiniGameView : MonoBehaviour, IBattleMiniGameView
    {
        [Serializable]
        private sealed class RuneSlot
        {
            public UnityEngine.UI.Button button;
            public RectTransform artwork;
            public UnityEngine.UI.Image glow;
            public UnityEngine.UI.Image glyph;
            [NonSerialized] public Tween glowTween;
            [NonSerialized] public Tween colorTween;
            [NonSerialized] public Tween scaleTween;
        }

        [Header("Authored UI")]
        [SerializeField] private CanvasGroup artworkGroup;
        [SerializeField] private RectTransform artwork;
        [SerializeField] private GameObject runesRoot;
        [SerializeField] private RuneSlot[] runes = Array.Empty<RuneSlot>();
        [SerializeField] private UnityEngine.UI.Image timerFill;
        [SerializeField] private UnityEngine.UI.Image[] progressMarks;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private GameObject successRoot;
        [SerializeField] private GameObject failRoot;

        [Header("Gameplay")]
        [SerializeField, Min(.1f)] private float inputTimeSeconds = 3f;
        [SerializeField, Min(0f)] private float leadInSeconds = .35f;
        [SerializeField, Min(.1f)] private float flashSeconds = .4f;
        [SerializeField, Min(.05f)] private float gapSeconds = .18f;

        [Header("Colors")]
        [SerializeField] private Color runeIdleColor = new Color(.73f, .76f, .82f);
        [SerializeField] private Color runeLitColor = new Color(.9f, .8f, 1f);
        [SerializeField] private Color accentColor = new Color(.69f, .52f, 1f);
        [SerializeField] private Color goldColor = new Color(1f, .86f, .46f);
        [SerializeField] private Color failColor = new Color(1f, .48f, .43f);

        private readonly int[] _sequence = new int[3];
        private UnityAction[] _pressHandlers;
        private BattleMiniGameRunContext _context;
        private Sequence _playbackSequence;
        private Sequence _resolveSequence;
        private Tween _fadeTween;
        private Tween _artworkTween;
        private int _entered;
        private float _elapsed;
        private float _inputDuration;
        private bool _acceptingInput;
        private bool _resolved;
        private bool _success;
        private bool _timedOut;

        public event Action<BattleMiniGameResult> Completed;

        private void Awake() => CachePressHandlers();

        private void CachePressHandlers()
        {
            _pressHandlers = new UnityAction[runes.Length];
            for (int i = 0; i < runes.Length; i++)
            {
                int index = i;
                _pressHandlers[i] = () => PressRune(index);
            }
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
            if (_pressHandlers == null || _pressHandlers.Length != runes.Length) CachePressHandlers();
            for (int i = 0; i < runes.Length; i++)
                runes[i].button.onClick.AddListener(_pressHandlers[i]);
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            for (int i = 0; i < runes.Length; i++)
                runes[i].button.onClick.RemoveListener(_pressHandlers[i]);
            KillTweens();
            _acceptingInput = false;
            _context = null;
        }

        public void StartGame(BattleMiniGameRunContext context)
        {
            KillTweens();
            if (runes.Length != 4)
            {
                Debug.LogError("Echo Runes requires four authored rune buttons.", this);
                BattleMiniGameResult failure = BattleMiniGameResult.Fail();
                context?.Complete(failure);
                Completed?.Invoke(failure);
                return;
            }
            _context = context;
            _entered = 0;
            _elapsed = 0f;
            _inputDuration = Mathf.Max(.1f, context != null ? context.Duration : inputTimeSeconds);
            _resolved = _success = _timedOut = _acceptingInput = false;
            runesRoot.SetActive(true);
            successRoot.SetActive(false);
            failRoot.SetActive(false);
            artwork.localScale = Vector3.one;
            artworkGroup.alpha = 0f;
            _fadeTween = artworkGroup.DOFade(1f, .18f);
            timerFill.fillAmount = 1f;
            timerFill.color = new Color(.75f, .57f, .3f);
            SetInput(false);
            for (int i = 0; i < runes.Length; i++) SetRune(i, false, true);
            SetProgress(0);
            RefreshText();

            // Three different runes, sampled without allocating or biasing a shuffle.
            for (int i = 0; i < _sequence.Length; i++)
            {
                int next;
                bool duplicate;
                do
                {
                    next = UnityEngine.Random.Range(0, runes.Length);
                    duplicate = false;
                    for (int previous = 0; previous < i; previous++)
                        duplicate |= _sequence[previous] == next;
                } while (duplicate);
                _sequence[i] = next;
            }

            _playbackSequence = DOTween.Sequence().AppendInterval(leadInSeconds);
            for (int i = 0; i < _sequence.Length; i++)
            {
                int rune = _sequence[i];
                _playbackSequence.AppendCallback(() => SetRune(rune, true));
                _playbackSequence.AppendInterval(flashSeconds);
                _playbackSequence.AppendCallback(() => SetRune(rune, false));
                _playbackSequence.AppendInterval(gapSeconds);
            }
            _playbackSequence.OnComplete(() =>
            {
                _playbackSequence = null;
                _acceptingInput = true;
                SetInput(true);
                RefreshText();
            });
        }

        private void Update()
        {
            if (_context == null || !_acceptingInput || _resolved) return;
            _elapsed += Time.deltaTime;
            float remaining = Mathf.Clamp01(1f - _elapsed / _inputDuration);
            timerFill.fillAmount = remaining;
            if (remaining < .25f) timerFill.color = failColor;
            if (_elapsed >= _inputDuration)
            {
                _timedOut = true;
                Resolve(BattleMiniGameResult.Fail());
            }
        }

        public void PressRune(int index)
        {
            if (_context == null || !_acceptingInput || _resolved || index < 0 || index >= runes.Length) return;
            if (index != _sequence[_entered])
            {
                Resolve(BattleMiniGameResult.Fail());
                return;
            }

            SetRune(index, true);
            _entered++;
            SetProgress(_entered);
            if (_entered == _sequence.Length)
                Resolve(BattleMiniGameResult.Success());
        }

        private void Resolve(BattleMiniGameResult result)
        {
            if (_resolved) return;
            _resolved = true;
            _success = result.IsSuccess;
            _acceptingInput = false;
            SetInput(false);
            MiniGameTweenUtility.Kill(ref _playbackSequence);
            for (int i = 0; i < runes.Length; i++) KillRuneTweens(runes[i]);
            runesRoot.SetActive(false);
            successRoot.SetActive(_success);
            failRoot.SetActive(!_success);
            timerFill.fillAmount = 1f;
            timerFill.color = _success ? goldColor : failColor;
            RefreshText();
            _context?.Complete(result);

            MiniGameTweenUtility.Kill(ref _fadeTween);
            MiniGameTweenUtility.Kill(ref _artworkTween);
            _artworkTween = artwork.DOScale(1.04f, .16f).SetEase(Ease.OutQuad)
                .SetLoops(2, LoopType.Yoyo);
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

        private void SetInput(bool enabled)
        {
            foreach (RuneSlot rune in runes) rune.button.interactable = enabled;
        }

        private void SetRune(int index, bool lit, bool immediate = false)
        {
            RuneSlot rune = runes[index];
            KillRuneTweens(rune);
            Color glow = accentColor;
            glow.a = lit ? .95f : .12f;
            Color glyph = lit ? runeLitColor : runeIdleColor;
            Vector3 scale = Vector3.one * (lit ? 1.06f : 1f);
            if (immediate)
            {
                rune.glow.color = glow;
                rune.glyph.color = glyph;
                rune.artwork.localScale = scale;
                return;
            }
            if (lit) MiniGameAudio.PlayRune();

            // Retarget from displayed values without completing the cancelled tweens.
            rune.glowTween = rune.glow.DOColor(glow, .09f);
            rune.colorTween = rune.glyph.DOColor(glyph, .09f);
            rune.scaleTween = rune.artwork.DOScale(scale, .1f).SetEase(Ease.OutQuad);
        }

        private void SetProgress(int count)
        {
            for (int i = 0; i < progressMarks.Length; i++)
                progressMarks[i].color = i < count ? goldColor : new Color(.24f, .22f, .3f);
        }

        private void LocaleChanged(Locale _) => RefreshText();

        private void RefreshText()
        {
            if (titleText == null || instructionText == null) return;
            titleText.text = Text("echoRunes", "ECHO RUNES");
            titleText.color = new Color(.97f, .94f, .84f);
            instructionText.text = _acceptingInput
                ? Text("echoRepeat", "REPEAT THE ORDER") : Text("echoWatch", "WATCH THE ORDER");
            if (!_resolved) return;
            titleText.text = _success ? Text("success", "SUCCESS")
                : _timedOut ? Text("timeout", "TIME'S UP") : Text("echoWrong", "WRONG RUNE");
            titleText.color = _success ? goldColor : failColor;
            instructionText.text = _success ? Text("elementalReward", "ELEMENTAL DAMAGE BOOSTED")
                : Text("noReward", "NO BONUS");
        }

        private static string Text(string key, string fallback) => GameLocalization.GetGameUI("minigame." + key, fallback);

        private static void KillRuneTweens(RuneSlot rune)
        {
            MiniGameTweenUtility.Kill(ref rune.glowTween);
            MiniGameTweenUtility.Kill(ref rune.colorTween);
            MiniGameTweenUtility.Kill(ref rune.scaleTween);
        }

        private void KillTweens()
        {
            MiniGameTweenUtility.Kill(ref _playbackSequence);
            MiniGameTweenUtility.Kill(ref _resolveSequence);
            MiniGameTweenUtility.Kill(ref _fadeTween);
            MiniGameTweenUtility.Kill(ref _artworkTween);
            foreach (RuneSlot rune in runes) KillRuneTweens(rune);
        }
    }
}
