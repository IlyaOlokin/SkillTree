using System;
using UnityEngine;
using UnityEngine.UI;

namespace Battle.MiniGames
{
    public sealed class BattleMiniGameActivator : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image timerFill;

        private BattleMiniGameController _controller;
        private BattleMiniGameEventDefinition _definition;
        private float _timeLeft;
        private float _duration;
        private int _spawnFrame;
        private bool _bound;
        private MiniGameFeedback _feedback;
        private LethalStrikeActivatorPointerInput _pointerInput;

        public BattleMiniGameEventDefinition Definition => _definition;

        public event Action<BattleMiniGameActivator> Expired;

        private void Awake()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }
        }

        private void OnEnable()
        {
            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        private void OnDisable()
        {
            if (_pointerInput != null) _pointerInput.Clicked = null;
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
            }
        }

        public void Bind(
            BattleMiniGameController controller,
            BattleMiniGameEventDefinition definition,
            float activationTime,
            bool lethalStrike = false)
        {
            _controller = controller;
            _definition = definition;
            _duration = Mathf.Max(0.01f, activationTime);
            _timeLeft = _duration;
            _spawnFrame = Time.frameCount;
            _bound = true;

            _feedback = GetComponent<MiniGameFeedback>();
            if (_feedback != null)
            {
                _feedback.Initialize(definition != null && definition.MiniGamePrefab != null &&
                    definition.MiniGamePrefab.GetComponent<RapidClickMiniGameView>() != null, true);
            }

            if (lethalStrike && button != null)
            {
                // A native Button also accepts Submit. This request is mouse-only.
                button.onClick.RemoveListener(HandleClick);
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.enabled = false;
                _pointerInput = button.GetComponent<LethalStrikeActivatorPointerInput>();
                if (_pointerInput == null)
                    throw new InvalidOperationException("The lethal-strike activator prefab requires LethalStrikeActivatorPointerInput on its Button.");
                _pointerInput.Clicked = HandleClick;
            }

            UpdateTimerFill();
        }

        public void Tick(float deltaTime)
        {
            if (!_bound || Time.frameCount == _spawnFrame)
            {
                return;
            }

            _timeLeft -= Mathf.Max(0f, deltaTime);
            UpdateTimerFill();

            if (_timeLeft <= 0f)
            {
                _bound = false;
                Expired?.Invoke(this);
            }
        }

        private void HandleClick()
        {
            if (!_bound) return;
            _controller?.TryActivate(this);
        }

        internal void NotifyClick() => _feedback?.NotifyClick();

        private void UpdateTimerFill()
        {
            _feedback?.ActivatorTime(_timeLeft / Mathf.Max(.01f, _duration));
            if (timerFill != null)
            {
                timerFill.fillAmount = Mathf.Clamp01(_timeLeft / _duration);
            }
        }
    }

}
