using System;
using DG.Tweening;
using LocalizationSupport;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Battle.MiniGames
{
    public sealed class DirectionalDragMiniGameView : MonoBehaviour, IBattleMiniGameView,
        IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Serializable]
        private sealed class DirectionTarget
        {
            public RectTransform socket;
            public RectTransform feedbackRoot;
            public UnityEngine.UI.Image acceptFlash;
            public UnityEngine.UI.Image rail;
            public UnityEngine.UI.Image ring;
            public UnityEngine.UI.Image arrow;
            [NonSerialized] public Tween railTween;
            [NonSerialized] public Tween ringTween;
            [NonSerialized] public Tween arrowTween;
            [NonSerialized] public Sequence acceptSequence;
        }

        private const float AcceptFeedbackDuration = .22f;

        [Header("Authored UI")]
        [SerializeField] private CanvasGroup artworkGroup;
        [SerializeField] private RectTransform artwork;
        [SerializeField] private GameObject boardContents;
        [SerializeField] private RectTransform dragSpace;
        [SerializeField] private RectTransform token;
        [SerializeField] private CanvasGroup tokenGroup;
        [SerializeField] private UnityEngine.UI.Image tokenHitArea;
        [SerializeField] private DirectionTarget[] targets = Array.Empty<DirectionTarget>();
        [SerializeField] private UnityEngine.UI.Image timerFill;
        [SerializeField] private RectTransform timerTrack;
        [SerializeField] private UnityEngine.UI.Image[] progressMarks;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private GameObject successRoot;
        [SerializeField] private GameObject failRoot;

        [Header("Gameplay")]
        [SerializeField, Min(1)] private int requiredTransfers = 3;
        [SerializeField, Min(.1f)] private float timeLimitSeconds = 4f;
        [SerializeField, Min(1f)] private float deliveryRadius = 16f;
        [SerializeField, Min(0f)] private float railSelectionRadius = 6f;

        [Header("Colors")]
        [SerializeField] private Color targetColor = new Color(.75f, 1f, .32f);
        [SerializeField] private Color goldColor = new Color(1f, .86f, .46f);
        [SerializeField] private Color failColor = new Color(1f, .48f, .43f);

        private BattleMiniGameRunContext _context;
        private Sequence _transitionSequence;
        private Sequence _resolveSequence;
        private Tween _fadeTween;
        private Tween _artworkTween;
        private Tween _railSwitchTween;
        private Tween _railResumeTween;
        private Vector2 _grabOffset;
        private Vector2 _dragPointerPosition;
        private int _pointerId;
        private int _railDirection = -1;
        private int _targetDirection;
        private int _completedTransfers;
        private float _elapsed;
        private float _duration;
        private float _timerFullWidth;
        private bool _dragging;
        private bool _returning;
        private bool _resolved;
        private bool _success;
        private bool _timedOut;

        public event Action<BattleMiniGameResult> Completed;

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += LocaleChanged;

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
            KillTweens();
            _context = null;
            _dragging = _returning = false;
        }

        public void StartGame(BattleMiniGameRunContext context)
        {
            KillTweens();
            if (targets.Length != 4)
            {
                Debug.LogError("Critical Focus requires four authored direction targets.", this);
                BattleMiniGameResult failure = BattleMiniGameResult.Fail();
                context?.Complete(failure);
                Completed?.Invoke(failure);
                return;
            }
            _context = context;
            _duration = Mathf.Max(.1f, context != null ? context.Duration : timeLimitSeconds);
            _elapsed = 0f;
            _completedTransfers = 0;
            _railDirection = -1;
            _dragging = _returning = _resolved = _success = _timedOut = false;
            artwork.localScale = Vector3.one;
            artworkGroup.alpha = 0f;
            _fadeTween = artworkGroup.DOFade(1f, .18f);
            boardContents.SetActive(true);
            successRoot.SetActive(false);
            failRoot.SetActive(false);
            token.anchoredPosition = Vector2.zero;
            token.localScale = Vector3.one;
            tokenGroup.alpha = 1f;
            tokenHitArea.raycastTarget = true;
            _timerFullWidth = timerTrack != null ? timerTrack.rect.width : timerFill.rectTransform.rect.width;
            SetTimer(1f);
            timerFill.color = new Color(.75f, .57f, .3f);
            UpdateProgress();
            ChooseTarget(true);
            RefreshText();
        }

        private void Update()
        {
            if (_context == null || _resolved) return;
            _elapsed += Time.deltaTime;
            float remaining = Mathf.Clamp01(1f - _elapsed / _duration);
            SetTimer(remaining);
            if (remaining < .25f) timerFill.color = failColor;
            if (_elapsed >= _duration)
            {
                _timedOut = true;
                Resolve(BattleMiniGameResult.Fail());
            }
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (eventData != null) eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left
                || _context == null || _resolved || _returning || _dragging) return;
            if (!RectTransformUtility.RectangleContainsScreenPoint(tokenHitArea.rectTransform,
                    eventData.position, eventData.pressEventCamera)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(dragSpace,
                    eventData.position, eventData.pressEventCamera, out Vector2 point)) return;

            _pointerId = eventData.pointerId;
            _railDirection = -1;
            _grabOffset = token.anchoredPosition - point;
            _dragPointerPosition = token.anchoredPosition;
            _dragging = true;
            MiniGameAudio.PlayTap();
        }

        public void OnBeginDrag(PointerEventData eventData) => Drag(eventData);
        public void OnDrag(PointerEventData eventData) => Drag(eventData);
        public void OnPointerUp(PointerEventData eventData) => Release(eventData);
        public void OnEndDrag(PointerEventData eventData) => Release(eventData);

        private void Drag(PointerEventData eventData)
        {
            if (eventData == null || !_dragging || _resolved || eventData.pointerId != _pointerId
                || eventData.button != PointerEventData.InputButton.Left) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(dragSpace,
                    eventData.position, eventData.pressEventCamera, out Vector2 point)) return;

            MoveAlongRails(point + _grabOffset);
        }

        private void MoveAlongRails(Vector2 pointerPosition)
        {
            _dragPointerPosition = pointerPosition;
            // While returning to the junction, keep the latest intent without
            // restarting the tween on every mouse event.
            if (_railSwitchTween != null) return;
            MiniGameTweenUtility.Kill(ref _railResumeTween);

            int direction = FindRailDirection(pointerPosition);
            if (direction != _railDirection && token.anchoredPosition.sqrMagnitude > .001f)
            {
                _railSwitchTween = token.DOAnchorPos(Vector2.zero, .07f).SetEase(Ease.OutQuad)
                    .OnComplete(ResumeDragFromJunction);
                return;
            }

            _railDirection = direction;
            Vector2 destination = GetRailPosition(direction, pointerPosition);
            // Check the swept rail segment, so a fast flick cannot skip its dock.
            if (TryFindDelivery(token.anchoredPosition, destination, out int deliveredDirection))
            {
                Deliver(deliveredDirection);
                return;
            }
            token.anchoredPosition = destination;
        }

        private int FindRailDirection(Vector2 pointerPosition)
        {
            if (pointerPosition.sqrMagnitude <= railSelectionRadius * railSelectionRadius)
                return -1;

            int direction = -1;
            float bestProjection = float.NegativeInfinity;
            for (int i = 0; i < targets.Length; i++)
            {
                float projection = Vector2.Dot(pointerPosition, targets[i].socket.anchoredPosition.normalized);
                if (projection <= bestProjection) continue;
                bestProjection = projection;
                direction = i;
            }
            return direction;
        }

        private Vector2 GetRailPosition(int railDirection, Vector2 pointerPosition)
        {
            if (railDirection < 0) return Vector2.zero;
            Vector2 endpoint = targets[railDirection].socket.anchoredPosition;
            float distance = endpoint.magnitude;
            Vector2 direction = endpoint.normalized;
            return direction * Mathf.Clamp(Vector2.Dot(pointerPosition, direction), 0f, distance);
        }

        private void ResumeDragFromJunction()
        {
            _railSwitchTween = null;
            if (!_dragging || _resolved) return;
            _railDirection = FindRailDirection(_dragPointerPosition);
            if (_railDirection < 0) return;

            Vector2 destination = GetRailPosition(_railDirection, _dragPointerPosition);
            Vector2 previousPosition = token.anchoredPosition;
            _railResumeTween = token.DOAnchorPos(destination, .06f).SetEase(Ease.OutQuad)
                .OnUpdate(() =>
                {
                    Vector2 displayedPosition = token.anchoredPosition;
                    if (_dragging && !_resolved && TryFindDelivery(previousPosition, displayedPosition, out int direction))
                        Deliver(direction);
                    previousPosition = displayedPosition;
                })
                .OnComplete(() =>
                {
                    _railResumeTween = null;
                    if (_dragging && !_resolved) MoveAlongRails(_dragPointerPosition);
                });
        }

        private void Release(PointerEventData eventData)
        {
            if (eventData == null || !_dragging || eventData.pointerId != _pointerId
                || eventData.button != PointerEventData.InputButton.Left) return;
            Drag(eventData);
            if (_dragging) ReturnToken();
        }

        private bool TryFindDelivery(Vector2 from, Vector2 to, out int direction)
        {
            direction = -1;
            Vector2 travel = to - from;
            float lengthSquared = travel.sqrMagnitude;
            float earliest = float.PositiveInfinity;
            for (int i = 0; i < targets.Length; i++)
            {
                Vector2 offset = from - targets[i].socket.anchoredPosition;
                float c = offset.sqrMagnitude - deliveryRadius * deliveryRadius;
                float hitTime;
                if (c <= 0f) hitTime = 0f;
                else
                {
                    if (lengthSquared < .0001f) continue;
                    float b = Vector2.Dot(offset, travel);
                    float discriminant = b * b - lengthSquared * c;
                    if (discriminant < 0f) continue;
                    hitTime = (-b - Mathf.Sqrt(discriminant)) / lengthSquared;
                    if (hitTime < 0f || hitTime > 1f) continue;
                }
                if (hitTime >= earliest) continue;
                earliest = hitTime;
                direction = i;
            }
            return direction >= 0;
        }

        private void Deliver(int direction)
        {
            _dragging = false;
            KillDragTweens();
            if (direction != _targetDirection)
            {
                Resolve(BattleMiniGameResult.Fail());
                return;
            }

            token.anchoredPosition = targets[direction].socket.anchoredPosition;
            PlayTargetFeedback(direction);
            _completedTransfers++;
            UpdateProgress();
            if (_completedTransfers >= requiredTransfers)
            {
                Resolve(BattleMiniGameResult.Success());
                return;
            }

            MiniGameAudio.PlayAccept();
            _returning = true;
            tokenHitArea.raycastTarget = false;
            _transitionSequence = DOTween.Sequence()
                .Append(token.DOScale(0f, .1f).SetEase(Ease.InQuad))
                .Join(tokenGroup.DOFade(0f, .1f))
                .AppendCallback(() =>
                {
                    token.anchoredPosition = Vector2.zero;
                    ChooseTarget(false);
                })
                .Append(token.DOScale(1f, .12f).SetEase(Ease.OutQuad))
                .Join(tokenGroup.DOFade(1f, .12f))
                .OnComplete(CompleteReturn);
        }

        private void ReturnToken()
        {
            _dragging = false;
            KillDragTweens();
            _returning = true;
            tokenHitArea.raycastTarget = false;
            MiniGameTweenUtility.Kill(ref _transitionSequence);
            _transitionSequence = DOTween.Sequence()
                .Append(token.DOAnchorPos(Vector2.zero, .14f).SetEase(Ease.OutQuad))
                .OnComplete(CompleteReturn);
        }

        private void CompleteReturn()
        {
            _transitionSequence = null;
            _returning = false;
            tokenHitArea.raycastTarget = true;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && _dragging && !_resolved) ReturnToken();
        }

        private void ChooseTarget(bool immediate)
        {
            // Independent rolls intentionally allow the same direction again.
            _targetDirection = UnityEngine.Random.Range(0, targets.Length);
            for (int i = 0; i < targets.Length; i++)
            {
                DirectionTarget target = targets[i];
                KillTargetTweens(target);
                Color ring = i == _targetDirection ? targetColor : new Color(.18f, .22f, .23f);
                Color arrow = i == _targetDirection ? new Color(.94f, 1f, .8f) : new Color(.35f, .4f, .41f);
                Color rail = i == _targetDirection ? new Color(.42f, .54f, .19f) : new Color(.13f, .18f, .16f);
                if (target.rail != null)
                {
                    if (immediate) target.rail.color = rail;
                    else target.railTween = target.rail.DOColor(rail, .1f);
                }
                if (immediate) { target.ring.color = ring; target.arrow.color = arrow; }
                else
                {
                    target.ringTween = target.ring.DOColor(ring, .1f);
                    target.arrowTween = target.arrow.DOColor(arrow, .1f);
                }
            }
        }

        private void UpdateProgress()
        {
            for (int i = 0; i < progressMarks.Length; i++)
                progressMarks[i].color = i < _completedTransfers ? goldColor : new Color(.24f, .25f, .2f);
        }

        private void PlayTargetFeedback(int direction)
        {
            DirectionTarget target = targets[direction];
            if (target.feedbackRoot == null || target.acceptFlash == null) return;
            StopTargetFeedback(target, false);

            // Recoil only the artwork; the socket used by delivery checks stays fixed.
            Vector2 recoil = target.socket.anchoredPosition.normalized * 3.5f;
            target.acceptSequence = DOTween.Sequence()
                .Append(target.feedbackRoot.DOAnchorPos(recoil, .055f).SetEase(Ease.OutQuad))
                .Join(target.feedbackRoot.DOScale(1.12f, .055f).SetEase(Ease.OutQuad))
                .Join(target.acceptFlash.DOFade(.9f, .04f))
                .Join(target.acceptFlash.rectTransform.DOScale(1.03f, .055f))
                .Append(target.feedbackRoot.DOAnchorPos(Vector2.zero, .165f).SetEase(Ease.OutQuad))
                .Join(target.feedbackRoot.DOScale(1f, .165f).SetEase(Ease.OutQuad))
                .Join(target.acceptFlash.DOFade(0f, .165f))
                .Join(target.acceptFlash.rectTransform.DOScale(1.24f, .165f).SetEase(Ease.OutQuad))
                .OnComplete(() => target.acceptSequence = null);
        }

        private static void StopTargetFeedback(DirectionTarget target, bool reset)
        {
            MiniGameTweenUtility.Kill(ref target.acceptSequence);
            if (!reset) return;
            if (target.feedbackRoot != null)
            {
                target.feedbackRoot.anchoredPosition = Vector2.zero;
                target.feedbackRoot.localScale = Vector3.one;
            }
            if (target.acceptFlash != null)
            {
                Color color = target.acceptFlash.color;
                color.a = 0f;
                target.acceptFlash.color = color;
                target.acceptFlash.rectTransform.localScale = Vector3.one;
            }
        }

        private void HideBoardContents()
        {
            foreach (DirectionTarget target in targets) StopTargetFeedback(target, true);
            boardContents.SetActive(false);
        }

        private void Resolve(BattleMiniGameResult result)
        {
            if (_resolved) return;
            _resolved = true;
            _success = result.IsSuccess;
            _dragging = _returning = false;
            KillDragTweens();
            MiniGameTweenUtility.Kill(ref _transitionSequence);
            foreach (DirectionTarget target in targets) KillTargetTweens(target);
            tokenHitArea.raycastTarget = false;
            if (!_success) HideBoardContents();
            successRoot.SetActive(_success);
            failRoot.SetActive(!_success);
            SetTimer(1f);
            timerFill.color = _success ? goldColor : failColor;
            RefreshText();
            _context?.Complete(result);

            MiniGameTweenUtility.Kill(ref _fadeTween);
            MiniGameTweenUtility.Kill(ref _artworkTween);
            _artworkTween = artwork.DOScale(1.04f, .16f).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo);
            _resolveSequence = DOTween.Sequence();
            if (_success)
            {
                // Keep the last socket visible long enough to show its acceptance cue.
                _resolveSequence.Append(token.DOScale(0f, .1f).SetEase(Ease.InQuad))
                    .Join(tokenGroup.DOFade(0f, .1f))
                    .AppendInterval(AcceptFeedbackDuration - .1f)
                    .AppendCallback(HideBoardContents);
            }
            _resolveSequence.AppendInterval(.95f - (_success ? AcceptFeedbackDuration : 0f))
                .Append(artworkGroup.DOFade(0f, .25f))
                .OnComplete(() =>
                {
                    _resolveSequence = null;
                    _context = null;
                    Completed?.Invoke(result);
                });
        }

        private void LocaleChanged(Locale _) => RefreshText();

        private void SetTimer(float remaining)
        {
            timerFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                _timerFullWidth * Mathf.Clamp01(remaining));
        }

        private void RefreshText()
        {
            if (titleText == null || instructionText == null) return;
            titleText.text = Text("criticalFocus", "CRITICAL FOCUS");
            titleText.color = new Color(.97f, .94f, .84f);
            instructionText.text = Text("dragToTarget", "DRAG THE TOKEN TO THE LIT TARGET");
            if (!_resolved) return;
            titleText.text = _success ? Text("success", "SUCCESS")
                : _timedOut ? Text("timeout", "TIME'S UP") : Text("wrongDirection", "WRONG DIRECTION");
            titleText.color = _success ? goldColor : failColor;
            instructionText.text = _success ? Text("critChanceReward", "CRIT CHANCE BOOSTED") : Text("noReward", "NO BONUS");
        }

        private static string Text(string key, string fallback) => GameLocalization.GetGameUI("minigame." + key, fallback);

        private static void KillTargetTweens(DirectionTarget target)
        {
            MiniGameTweenUtility.Kill(ref target.railTween);
            MiniGameTweenUtility.Kill(ref target.ringTween);
            MiniGameTweenUtility.Kill(ref target.arrowTween);
        }

        private void KillTweens()
        {
            KillDragTweens();
            MiniGameTweenUtility.Kill(ref _transitionSequence);
            MiniGameTweenUtility.Kill(ref _resolveSequence);
            MiniGameTweenUtility.Kill(ref _fadeTween);
            MiniGameTweenUtility.Kill(ref _artworkTween);
            foreach (DirectionTarget target in targets)
            {
                KillTargetTweens(target);
                StopTargetFeedback(target, true);
            }
        }

        private void KillDragTweens()
        {
            MiniGameTweenUtility.Kill(ref _railSwitchTween);
            MiniGameTweenUtility.Kill(ref _railResumeTween);
        }
    }
}
