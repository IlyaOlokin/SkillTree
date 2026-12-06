using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using Debug = UnityEngine.Debug;

namespace TooltipSystem
{
    public class TooltipUI : MonoBehaviour
    {
        private class TooltipCanvasState
        {
            public Canvas Canvas;
            public Camera WorldCamera;
            public RectTransform CanvasRectTransform;
            public Vector3? WorldPosition;
            public Vector2 WorldScreenPosition;
            public readonly List<TooltipWindow> TooltipWindows = new();
            public readonly List<RectTransform> TooltipWindowRects = new();
            public readonly List<string> TooltipLinkIds = new();
        }

        private class PendingRootTooltip
        {
            public Object Owner;
            public ITooltipDescriptionProvider Provider;
            public string LinkId;
            public Vector2 ScreenPosition;
            public Vector3? WorldPosition;
            public TooltipCanvasTarget CanvasTarget;
        }

        private const float RootHoverDelay = 0.35f;
        private const float RecentCloseGrace = 0.25f;

        [FormerlySerializedAs("initialTooltipWindows")]
        [SerializeField] [Min(1)]
        [Tooltip("Maximum number of open tooltip windows, including the main tooltip.")]
        private int maxTooltipWindows = 5;

        [SerializeField] private TooltipWindow tooltipDescriptionPrefab;
        [SerializeField] private TooltipTermDatabase tooltipTermDatabase;
        [SerializeField] [Min(0f)] private float triggerGap = 12f;
        [SerializeField] private float viewportPadding = 8f;
        [SerializeField] private Canvas targetCanvas;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Canvas battleCanvas;
        [SerializeField] private Camera battleWorldCamera;

        private bool _pendingHideRequest;
        private Object _currentOwner;
        private ITooltipDescriptionProvider _currentTooltipDescriptionProvider;
        private Object _pendingHideOwner;
        private TooltipCanvasTarget _currentCanvasTarget = TooltipCanvasTarget.SkillTree;
        private Vector2 _currentScreenPosition;
        private bool _showOptionalDescriptions;
        private readonly Dictionary<TooltipCanvasTarget, TooltipCanvasState> _canvasStates = new();
        private readonly Vector3[] _screenRectCorners = new Vector3[4];
        private PendingRootTooltip _pendingRootTooltip;
        private Tween _rootHoverDelayTween;
        private Object _delayedRootOwner;
        private float _lastTooltipHideTime = float.NegativeInfinity;
        private bool _pinnedSessionActive;
        private bool _pendingForcedHide;
        private string _dismissedLinkId;
        private Vector2 _dismissedPointerPosition;

        private void Awake()
        {
            tooltipTermDatabase?.SetAsActiveDatabase();
            InitializeCanvasStates();
        }

        private void OnDisable()
        {
            CancelDelayedRootTooltip();
            _pendingRootTooltip = null;
        }

        private void Update()
        {
            bool showOptionalDescriptions = IsTooltipPinned();
            if (!showOptionalDescriptions)
            {
                _pinnedSessionActive = false;
            }
            else if (_currentOwner != null || HasVisibleTooltipWindows())
            {
                _pinnedSessionActive = true;
            }

            if (((Vector2)Input.mousePosition - _dismissedPointerPosition).sqrMagnitude > 16f)
            {
                _dismissedLinkId = null;
            }
            foreach (TooltipCanvasState canvasState in _canvasStates.Values)
            {
                foreach (TooltipWindow window in canvasState.TooltipWindows)
                {
                    window.SetInteractionEnabled(showOptionalDescriptions);
                }
            }

            if (_showOptionalDescriptions != showOptionalDescriptions)
            {
                _showOptionalDescriptions = showOptionalDescriptions;
                if (!showOptionalDescriptions)
                {
                    foreach (TooltipCanvasState canvasState in _canvasStates.Values)
                    {
                        HideTooltipWindowsFrom(canvasState, 1);
                    }
                }
                bool pendingHideRequest = _pendingHideRequest;
                Object pendingHideOwner = _pendingHideOwner;
                bool pendingForcedHide = _pendingForcedHide;
                RefreshCurrentTooltip();
                _pendingHideRequest = pendingHideRequest;
                _pendingHideOwner = pendingHideOwner;
                _pendingForcedHide = pendingForcedHide;
            }

            if (!showOptionalDescriptions)
            {
                if (_pendingForcedHide)
                {
                    HideTooltipInternal();
                }
                DisplayPendingRootTooltip();
            }

            if (!_pendingHideRequest || IsPinnedSession() || IsPointerOverCurrentOwner())
            {
                return;
            }

            _pendingHideRequest = false;
            HideTooltipInternal();
        }

        private void LateUpdate()
        {
            foreach (TooltipCanvasState canvasState in _canvasStates.Values)
            {
                UpdateWorldTooltipPositions(canvasState);
            }
        }

        private void UpdateWorldTooltipPositions(TooltipCanvasState canvasState)
        {
            if (!canvasState.WorldPosition.HasValue || canvasState.WorldCamera == null)
            {
                return;
            }

            Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(
                canvasState.WorldCamera, canvasState.WorldPosition.Value);
            Vector2 screenDelta = screenPosition - canvasState.WorldScreenPosition;
            canvasState.WorldScreenPosition = screenPosition;
            if (_canvasStates[_currentCanvasTarget] == canvasState)
            {
                _currentScreenPosition = screenPosition;
            }

            Camera uiCamera = GetUICamera(canvasState);
            bool hasActiveWindows = false;
            foreach (RectTransform windowRect in canvasState.TooltipWindowRects)
            {
                if (!windowRect.gameObject.activeInHierarchy)
                {
                    continue;
                }

                hasActiveWindows = true;
                if (screenDelta.sqrMagnitude == 0f)
                {
                    continue;
                }

                Vector2 pivot = RectTransformUtility.WorldToScreenPoint(uiCamera, windowRect.position);
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                        canvasState.CanvasRectTransform, pivot + screenDelta, uiCamera, out Vector3 worldPoint))
                {
                    // Translate the group without rerunning placement or interrupting its tweens.
                    windowRect.position = worldPoint;
                }
            }

            if (!hasActiveWindows)
            {
                canvasState.WorldPosition = null;
            }
        }

        public void DisplayTooltip(
            Object owner,
            ITooltipDescriptionProvider tooltipDescriptionProvider,
            Vector3 worldPosition,
            TooltipCanvasTarget canvasTarget = TooltipCanvasTarget.SkillTree)
        {
            if (!TryGetCanvasState(canvasTarget, out TooltipCanvasState canvasState))
            {
                return;
            }

            Camera eventCamera = canvasState.WorldCamera;
            if (eventCamera == null)
            {
                Debug.LogWarning($"Tooltip canvas target '{canvasTarget}' has no world camera assigned.", this);
                return;
            }

            RequestRootTooltip(new PendingRootTooltip
            {
                Owner = owner,
                Provider = tooltipDescriptionProvider,
                ScreenPosition = RectTransformUtility.WorldToScreenPoint(eventCamera, worldPosition),
                WorldPosition = worldPosition,
                CanvasTarget = canvasTarget
            });
        }

        public void DisplayTooltip(
            Object owner,
            ITooltipDescriptionProvider tooltipDescriptionProvider,
            Vector2 screenPosition,
            TooltipCanvasTarget canvasTarget = TooltipCanvasTarget.SkillTree)
        {
            RequestRootTooltip(new PendingRootTooltip
            {
                Owner = owner,
                Provider = tooltipDescriptionProvider,
                ScreenPosition = screenPosition,
                CanvasTarget = canvasTarget
            });
        }

        private void RequestRootTooltip(PendingRootTooltip request)
        {
            CancelDelayedRootTooltip();
            if (!isActiveAndEnabled || request.Owner == null)
            {
                return;
            }

            if (IsCurrentRootPinned())
            {
                _pendingRootTooltip = request;
                return;
            }

            _pendingRootTooltip = null;
            if (request.Provider is SkillTree.Node or MenuTree.MenuNode
                || Time.unscaledTime - _lastTooltipHideTime <= RecentCloseGrace
                || HasVisibleTooltipWindows())
            {
                ShowRootTooltip(request);
                return;
            }

            _delayedRootOwner = request.Owner;
            // Let pointer exits cancel the request before the delay expires in the same frame.
            _rootHoverDelayTween = DOVirtual.DelayedCall(RootHoverDelay, () =>
            {
                _rootHoverDelayTween = null;
                _delayedRootOwner = null;
                if (request.Owner == null || request.Owner is Behaviour owner && !owner.isActiveAndEnabled)
                {
                    return;
                }

                if (request.WorldPosition.HasValue && EventSystem.current != null
                    && EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                request.ScreenPosition = Input.mousePosition;
                ShowRootTooltip(request);
            }).SetUpdate(UpdateType.Late, true);
        }

        private void ShowRootTooltip(PendingRootTooltip request)
        {
            if (request.Provider != null)
            {
                ShowProviderTooltip(request.Owner, request.Provider, request.ScreenPosition, request.CanvasTarget,
                    true, true, request.WorldPosition);
            }
            else
            {
                ShowLinkedRootTooltip(request.Owner, request.LinkId, request.ScreenPosition, request.CanvasTarget);
            }
        }

        private void ShowProviderTooltip(
            Object owner,
            ITooltipDescriptionProvider tooltipDescriptionProvider,
            Vector2 screenPosition,
            TooltipCanvasTarget canvasTarget,
            bool animate,
            bool hideExistingWindows,
            Vector3? worldPosition = null)
        {
            if (!TryGetCanvasState(canvasTarget, out TooltipCanvasState canvasState))
            {
                return;
            }

            if (!hideExistingWindows)
            {
                UpdateWorldTooltipPositions(canvasState);
            }
            if (worldPosition.HasValue && canvasState.WorldCamera != null)
            {
                screenPosition = RectTransformUtility.WorldToScreenPoint(canvasState.WorldCamera, worldPosition.Value);
            }

            if (hideExistingWindows)
            {
                _pendingHideOwner = null;
                _pendingHideRequest = false;
                _pendingForcedHide = false;
            }
            _currentOwner = owner;
            _currentTooltipDescriptionProvider = tooltipDescriptionProvider;
            _currentCanvasTarget = canvasTarget;
            _currentScreenPosition = screenPosition;
            _showOptionalDescriptions = IsPinnedSession();
            _pinnedSessionActive |= _showOptionalDescriptions;

            if (hideExistingWindows)
            {
                HideAllTooltipWindows();
            }

            canvasState.WorldPosition = worldPosition;
            canvasState.WorldScreenPosition = screenPosition;
            bool shouldShowTitle = tooltipDescriptionProvider.ShouldShowTooltipTitle();
            string title = tooltipDescriptionProvider.GetTooltipTitle();
            canvasState.TooltipLinkIds[0] = null;
            ShowTooltipWindow(
                canvasState,
                0,
                GetTooltipDescriptions(tooltipDescriptionProvider),
                GetTooltipIcons(tooltipDescriptionProvider),
                screenPosition,
                shouldShowTitle,
                title,
                animate);
        }

        public void RefreshCurrentTooltip()
        {
            if (_currentOwner == null || _currentTooltipDescriptionProvider == null
                || !_canvasStates.TryGetValue(_currentCanvasTarget, out TooltipCanvasState currentState)
                || !IsWindowVisible(currentState.TooltipWindows[0]))
            {
                return;
            }

            ShowProviderTooltip(
                _currentOwner,
                _currentTooltipDescriptionProvider,
                _currentScreenPosition,
                _currentCanvasTarget,
                false,
                false,
                currentState.WorldPosition);
        }

        public void HideTooltip(Object owner)
        {
            ClearPendingRootTooltip(owner);
            if (owner != _currentOwner)
            {
                return;
            }

            if (IsPinnedSession())
            {
                _pinnedSessionActive = true;
                _pendingHideRequest = true;
                _pendingHideOwner = owner;
                _pendingForcedHide = true;
                return;
            }

            _pendingHideRequest = false;
            _pendingHideOwner = null;
            HideTooltipInternal();
        }

        public bool IsTooltipOwner(Object owner)
        {
            return owner != null && owner == _currentOwner;
        }

        public void RequestHideTooltip(Object owner)
        {
            ClearPendingRootTooltip(owner);
            if (owner != _currentOwner)
            {
                return;
            }

            if (IsPinnedSession())
            {
                _pendingHideRequest = true;
                _pendingHideOwner = owner;
                return;
            }

            if (IsPointerOverCurrentOwner())
            {
                _pendingHideRequest = true;
                _pendingHideOwner = owner;
                return;
            }

            HideTooltip(owner);
        }

        public void DisplayLinkedTooltip(int sourceWindowId, string linkId, Vector2 screenPosition)
        {
            if (!IsPinnedSession() || string.IsNullOrWhiteSpace(linkId))
            {
                return;
            }
            linkId = linkId.Trim();

            if (!TryGetCanvasState(_currentCanvasTarget, out TooltipCanvasState canvasState))
            {
                return;
            }

            if (sourceWindowId < 0 || sourceWindowId >= canvasState.TooltipWindows.Count)
            {
                return;
            }

            TooltipWindow parentWindow = canvasState.TooltipWindows[sourceWindowId];
            if (!IsWindowVisible(parentWindow)
                || (string.Equals(linkId, _dismissedLinkId, System.StringComparison.OrdinalIgnoreCase)
                    && ((Vector2)Input.mousePosition - _dismissedPointerPosition).sqrMagnitude <= 16f))
            {
                return;
            }

            for (int i = 0; i < canvasState.TooltipWindows.Count; i++)
            {
                if (IsWindowVisible(canvasState.TooltipWindows[i])
                    && string.Equals(canvasState.TooltipLinkIds[i], linkId, System.StringComparison.OrdinalIgnoreCase))
                {
                    canvasState.TooltipWindows[i].PlayAttentionAnimation();
                    return;
                }
            }

            if (!TryGetLinkedTooltipDescription(linkId, out TooltipDescriptionData description))
            {
                return;
            }

            int windowId = GetAvailableLinkedWindow(canvasState);
            if (windowId < 0)
            {
                return;
            }

            _pinnedSessionActive = true;
            UpdateWorldTooltipPositions(canvasState);
            parentWindow.PrepareForShow(IsPinnedSession());
            Rect sourceRect = GetWindowScreenRect(canvasState, canvasState.TooltipWindowRects[sourceWindowId]);
            canvasState.TooltipLinkIds[windowId] = linkId;
            ShowTooltipWindow(
                canvasState,
                windowId,
                description.GetLinkedDescriptions(_currentTooltipDescriptionProvider),
                null,
                screenPosition,
                description.ShowTooltipTitle,
                description.Title,
                true,
                sourceRect);
        }

        public void CloseTooltipWindow(TooltipWindow window)
        {
            foreach (TooltipCanvasState canvasState in _canvasStates.Values)
            {
                int windowId = canvasState.TooltipWindows.IndexOf(window);
                if (windowId < 0 || !IsWindowVisible(window))
                {
                    continue;
                }

                _pinnedSessionActive |= IsPinnedSession();
                _dismissedLinkId = canvasState.TooltipLinkIds[windowId];
                _dismissedPointerPosition = Input.mousePosition;
                HideTooltipWindow(canvasState, windowId);
                if (windowId == 0 && _canvasStates[_currentCanvasTarget] == canvasState)
                {
                    _currentOwner = null;
                    _currentTooltipDescriptionProvider = null;
                    _pendingHideOwner = null;
                    _pendingHideRequest = false;
                    _pendingForcedHide = false;
                }

                return;
            }
        }

        public void DisplayLinkedTooltipAsRoot(
            Object owner,
            string linkId,
            Vector2 screenPosition,
            TooltipCanvasTarget canvasTarget = TooltipCanvasTarget.SkillTree)
        {
            RequestRootTooltip(new PendingRootTooltip
            {
                Owner = owner,
                LinkId = linkId,
                ScreenPosition = screenPosition,
                CanvasTarget = canvasTarget
            });
        }

        private void ShowLinkedRootTooltip(
            Object owner, string linkId, Vector2 screenPosition, TooltipCanvasTarget canvasTarget)
        {
            if (!TryGetCanvasState(canvasTarget, out TooltipCanvasState canvasState))
            {
                return;
            }

            if (!TryGetLinkedTooltipDescription(linkId, out TooltipDescriptionData description))
            {
                return;
            }

            _currentOwner = owner;
            _currentTooltipDescriptionProvider = null;
            _currentCanvasTarget = canvasTarget;
            _currentScreenPosition = screenPosition;
            _showOptionalDescriptions = IsPinnedSession();
            _pinnedSessionActive |= _showOptionalDescriptions;
            _pendingHideOwner = null;
            _pendingHideRequest = false;
            _pendingForcedHide = false;
            HideAllTooltipWindows();

            canvasState.WorldPosition = null;
            canvasState.TooltipLinkIds[0] = linkId.Trim();
            ShowTooltipWindow(
                canvasState,
                0,
                description.Descriptions,
                null,
                screenPosition,
                description.ShowTooltipTitle,
                description.Title,
                true);
        }

        public void HideLinkedTooltipsFrom(int tooltipLevel)
        {
            if (IsPinnedSession())
            {
                return;
            }

            if (!TryGetCanvasState(_currentCanvasTarget, out TooltipCanvasState canvasState))
            {
                return;
            }

            HideTooltipWindowsFrom(canvasState, Mathf.Max(tooltipLevel, 0));
        }

        private void SetDescriptionPosition(
            TooltipCanvasState canvasState, int tooltipLevel, Vector2 screenPosition, Rect? sourceRect = null)
        {
            RectTransform tooltipRect = canvasState.TooltipWindowRects[tooltipLevel];
            Camera uiCamera = GetUICamera(canvasState);
            Rect anchor = sourceRect ?? GetOwnerScreenRect(canvasState, screenPosition);
            Rect viewport = GetRectScreenRect(canvasState.CanvasRectTransform, uiCamera);
            if (uiCamera != null)
            {
                Rect cameraRect = uiCamera.pixelRect;
                viewport = Rect.MinMaxRect(
                    Mathf.Max(viewport.xMin, cameraRect.xMin), Mathf.Max(viewport.yMin, cameraRect.yMin),
                    Mathf.Min(viewport.xMax, cameraRect.xMax), Mathf.Min(viewport.yMax, cameraRect.yMax));
            }

            float padding = Mathf.Max(0f, viewportPadding);
            viewport = Rect.MinMaxRect(viewport.xMin + padding, viewport.yMin + padding,
                viewport.xMax - padding, viewport.yMax - padding);
            Rect window = GetWindowScreenRect(canvasState, tooltipRect);
            List<Rect> obstacles = new();
            if (_currentOwner != null)
            {
                obstacles.Add(GetOwnerScreenRect(canvasState, screenPosition));
            }
            for (int i = 0; i < canvasState.TooltipWindows.Count; i++)
            {
                if (i == tooltipLevel)
                {
                    continue;
                }
                TooltipWindow ancestor = canvasState.TooltipWindows[i];
                if (IsWindowVisible(ancestor))
                {
                    ancestor.PrepareForShow(IsPinnedSession());
                    obstacles.Add(GetWindowScreenRect(canvasState, canvasState.TooltipWindowRects[i]));
                }
            }

            Vector2 position = ChooseWindowPosition(anchor, window.size, viewport, tooltipLevel > 0, obstacles);
            Vector2 pivotScreenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, tooltipRect.position);
            Vector2 screenDelta = position - window.position;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    canvasState.CanvasRectTransform, pivotScreenPoint + screenDelta, uiCamera,
                    out Vector3 worldPoint))
            {
                // Assign the pivot in world space; anchoredPosition also includes the authored anchors.
                tooltipRect.position = worldPoint;
            }
        }

        private Rect GetOwnerScreenRect(TooltipCanvasState canvasState, Vector2 fallback, Object owner = null)
        {
            owner = owner != null ? owner : _currentOwner;
            Transform ownerTransform = owner is Component component ? component.transform
                : (owner as GameObject)?.transform;
            if (ownerTransform == null)
            {
                return new Rect(fallback, Vector2.zero);
            }

            if (ownerTransform is RectTransform rect)
            {
                Canvas sourceCanvas = rect.GetComponentInParent<Canvas>();
                Canvas rootCanvas = sourceCanvas != null ? sourceCanvas.rootCanvas : null;
                Camera sourceCamera = rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null : rootCanvas.worldCamera;
                return GetRectScreenRect(rect, sourceCamera);
            }

            Collider2D collider2D = ownerTransform.GetComponent<Collider2D>();
            Collider collider3D = ownerTransform.GetComponent<Collider>();
            if (collider2D == null && collider3D == null)
            {
                return new Rect(RectTransformUtility.WorldToScreenPoint(
                    canvasState.WorldCamera, ownerTransform.position), Vector2.zero);
            }

            Bounds bounds = collider2D != null ? collider2D.bounds : collider3D.bounds;
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f,
                        (i & 4) == 0 ? -1f : 1f));
                Vector2 point = RectTransformUtility.WorldToScreenPoint(canvasState.WorldCamera, corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private Rect GetRectScreenRect(RectTransform rect, Camera camera)
        {
            rect.GetWorldCorners(_screenRectCorners);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (Vector3 corner in _screenRectCorners)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private Rect GetWindowScreenRect(TooltipCanvasState state, RectTransform window)
        {
            // Include the background and other children that extend outside the root rect.
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(window, window);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            Camera camera = GetUICamera(state);
            for (int i = 0; i < 4; i++)
            {
                Vector3 localPoint = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y, 0f);
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, window.TransformPoint(localPoint));
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private Vector2 ChooseWindowPosition(
            Rect anchor, Vector2 size, Rect viewport, bool nested, IReadOnlyList<Rect> obstacles)
        {
            float gap = Mathf.Max(0f, triggerGap);
            Vector2 above = new Vector2(anchor.center.x - size.x * 0.5f, anchor.yMax + gap);
            Vector2 below = new Vector2(anchor.center.x - size.x * 0.5f, anchor.yMin - gap - size.y);
            Vector2 right = new Vector2(anchor.xMax + gap, anchor.center.y - size.y * 0.5f);
            Vector2 left = new Vector2(anchor.xMin - gap - size.x, anchor.center.y - size.y * 0.5f);
            Vector2[] candidates = nested ? new[] { right, left, above, below } : new[] { above, below, right, left };
            List<Rect> excluded = new(obstacles.Count);
            List<float> xPositions = new() { above.x, viewport.xMin, viewport.xMax - size.x };
            List<float> yPositions = new() { right.y, viewport.yMin, viewport.yMax - size.y };
            foreach (Rect obstacle in obstacles)
            {
                Rect padded = Rect.MinMaxRect(obstacle.xMin - gap, obstacle.yMin - gap,
                    obstacle.xMax + gap, obstacle.yMax + gap);
                excluded.Add(padded);
                xPositions.Add(padded.xMin - size.x);
                xPositions.Add(padded.xMax);
                yPositions.Add(padded.yMin - size.y);
                yPositions.Add(padded.yMax);
            }

            Vector2 pointer = Input.mousePosition;
            Rect pointerRect = new Rect(pointer - Vector2.one * 4f, Vector2.one * 8f);
            Vector2 best = candidates[0];
            float bestScore = float.PositiveInfinity;
            float bestDistance = float.PositiveInfinity;
            foreach (Vector2 candidate in candidates)
            {
                Rect placed = ClampPlacement(candidate, size, viewport);
                float score = GetPlacementScore(placed, excluded, pointerRect);
                if (score <= 0f)
                {
                    return placed.position;
                }

                float distance = (placed.center - anchor.center).sqrMagnitude;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestDistance = distance;
                    best = placed.position;
                }
            }

            // Obstacle edges also expose free corner/diagonal positions missed by the four sides.
            foreach (float x in xPositions)
            {
                foreach (float y in yPositions)
                {
                    Rect placed = ClampPlacement(new Vector2(x, y), size, viewport);
                    float score = GetPlacementScore(placed, excluded, pointerRect);
                    float distance = (placed.center - anchor.center).sqrMagnitude;
                    if (score < bestScore || (Mathf.Approximately(score, bestScore) && distance < bestDistance))
                    {
                        bestScore = score;
                        bestDistance = distance;
                        best = placed.position;
                    }
                }
            }

            return best;
        }

        private static Rect ClampPlacement(Vector2 position, Vector2 size, Rect viewport)
        {
            return new Rect(new Vector2(
                Mathf.Clamp(position.x, viewport.xMin, Mathf.Max(viewport.xMin, viewport.xMax - size.x)),
                Mathf.Clamp(position.y, viewport.yMin, Mathf.Max(viewport.yMin, viewport.yMax - size.y))), size);
        }

        private static float GetPlacementScore(Rect placed, IReadOnlyList<Rect> excluded, Rect pointerRect)
        {
            float overlap = 0f;
            foreach (Rect obstacle in excluded)
            {
                overlap += GetOverlapArea(placed, obstacle);
            }

            // If no clear position exists, minimize overlap with the entire chain and keep the pointer clear first.
            return overlap + (placed.Overlaps(pointerRect) ? placed.width * placed.height * (excluded.Count + 1) + 1f : 0f);
        }

        private static float GetOverlapArea(Rect first, Rect second)
        {
            float width = Mathf.Min(first.xMax, second.xMax) - Mathf.Max(first.xMin, second.xMin);
            float height = Mathf.Min(first.yMax, second.yMax) - Mathf.Max(first.yMin, second.yMin);
            // Screen projection roundoff must not alternate the preferred side on repeated shows.
            return width <= 0.05f || height <= 0.05f ? 0f : width * height;
        }

        private static bool IsTooltipPinned()
        {
            return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        }

        private bool IsPinnedSession()
        {
            return _pinnedSessionActive || IsTooltipPinned();
        }

        private static bool IsWindowVisible(TooltipWindow window)
        {
            return window != null && window.gameObject.activeInHierarchy && !window.IsHiding;
        }

        private bool HasVisibleTooltipWindows()
        {
            foreach (TooltipCanvasState canvasState in _canvasStates.Values)
            {
                foreach (TooltipWindow window in canvasState.TooltipWindows)
                {
                    if (IsWindowVisible(window))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool IsCurrentRootPinned()
        {
            if (!IsPinnedSession())
            {
                return false;
            }

            _pinnedSessionActive |= _currentOwner != null || HasVisibleTooltipWindows();
            return _pinnedSessionActive;
        }

        private void ClearPendingRootTooltip(Object owner)
        {
            if (_delayedRootOwner == owner)
            {
                CancelDelayedRootTooltip();
            }

            if (_pendingRootTooltip != null && _pendingRootTooltip.Owner == owner)
            {
                _pendingRootTooltip = null;
            }
        }

        private void CancelDelayedRootTooltip()
        {
            _rootHoverDelayTween?.Kill();
            _rootHoverDelayTween = null;
            _delayedRootOwner = null;
        }

        private void DisplayPendingRootTooltip()
        {
            PendingRootTooltip pending = _pendingRootTooltip;
            _pendingRootTooltip = null;
            if (pending == null || pending.Owner == null
                || !_canvasStates.TryGetValue(pending.CanvasTarget, out TooltipCanvasState canvasState)
                || !GetOwnerScreenRect(canvasState, pending.ScreenPosition, pending.Owner).Contains(Input.mousePosition))
            {
                return;
            }

            ShowRootTooltip(pending);
        }

        private void HideTooltipInternal()
        {
            if (_pendingHideOwner != null && _pendingHideOwner != _currentOwner)
            {
                return;
            }

            _pendingHideOwner = null;
            _pendingHideRequest = false;
            _pendingForcedHide = false;
            _currentOwner = null;
            _currentTooltipDescriptionProvider = null;
            HideAllTooltipWindows();
        }

        private void InitializeCanvasStates()
        {
            RegisterCanvasState(TooltipCanvasTarget.SkillTree, targetCanvas, worldCamera);
            RegisterCanvasState(TooltipCanvasTarget.Battle, battleCanvas, battleWorldCamera);
        }

        private void RegisterCanvasState(TooltipCanvasTarget canvasTarget, Canvas canvas, Camera canvasWorldCamera)
        {
            Canvas resolvedCanvas = ResolveCanvas(canvasTarget, canvas);
            if (resolvedCanvas == null)
            {
                return;
            }

            TooltipCanvasState canvasState = new TooltipCanvasState
            {
                Canvas = resolvedCanvas,
                WorldCamera = canvasWorldCamera != null ? canvasWorldCamera : resolvedCanvas.worldCamera,
                CanvasRectTransform = (RectTransform)resolvedCanvas.transform
            };

            for (int i = 0; i < Mathf.Max(1, maxTooltipWindows); i++)
            {
                CreateTooltipWindow(canvasState);
            }

            _canvasStates[canvasTarget] = canvasState;
        }

        private int CreateTooltipWindow(TooltipCanvasState canvasState)
        {
            int windowId = canvasState.TooltipWindows.Count;
            TooltipWindow window = Instantiate(tooltipDescriptionPrefab, canvasState.CanvasRectTransform, false);
            window.Initialize(this, windowId);
            window.gameObject.SetActive(false);
            canvasState.TooltipWindows.Add(window);
            canvasState.TooltipWindowRects.Add((RectTransform)window.transform);
            canvasState.TooltipLinkIds.Add(null);
            return windowId;
        }

        private int GetAvailableLinkedWindow(TooltipCanvasState canvasState)
        {
            int openWindows = 0;
            foreach (TooltipCanvasState state in _canvasStates.Values)
            {
                foreach (TooltipWindow window in state.TooltipWindows)
                {
                    if (IsWindowVisible(window))
                    {
                        openWindows++;
                    }
                }
            }

            if (openWindows >= Mathf.Max(1, maxTooltipWindows))
            {
                return -1;
            }

            for (int i = 1; i < canvasState.TooltipWindows.Count; i++)
            {
                if (!IsWindowVisible(canvasState.TooltipWindows[i]))
                {
                    return i;
                }
            }

            return CreateTooltipWindow(canvasState);
        }

        private void ShowTooltipWindow(
            TooltipCanvasState canvasState,
            int tooltipLevel,
            IReadOnlyList<string> descriptions,
            IReadOnlyList<TooltipIconData> icons,
            Vector2 screenPosition,
            bool shouldShowTitle,
            string title,
            bool animate,
            Rect? sourceRect = null)
        {
            TooltipWindow tooltipWindow = canvasState.TooltipWindows[tooltipLevel];
            tooltipWindow.SetIcons(icons);
            tooltipWindow.SetTexts(descriptions, shouldShowTitle, title);
            tooltipWindow.Initialize(this, tooltipLevel);
            tooltipWindow.transform.SetAsLastSibling();
            tooltipWindow.PrepareForShow(IsPinnedSession());
            Canvas.ForceUpdateCanvases();
            tooltipWindow.RefreshLayout();
            SetDescriptionPosition(canvasState, tooltipLevel, screenPosition, sourceRect);

            if (animate)
            {
                tooltipWindow.PlayShowAnimation();
            }
        }

        private bool TryGetLinkedTooltipDescription(string linkId, out TooltipDescriptionData description)
        {
            if (tooltipTermDatabase == null)
            {
                Debug.LogWarning("Tooltip term database is not assigned on TooltipUI.", this);
                description = null;
                return false;
            }

            if (tooltipTermDatabase.TryGetDescription(linkId, out description))
            {
                return true;
            }

            Debug.LogWarning($"Tooltip term '{linkId}' was not found in database '{tooltipTermDatabase.name}'.", tooltipTermDatabase);
            return false;
        }

        private static IReadOnlyList<TooltipIconData> GetTooltipIcons(ITooltipDescriptionProvider provider)
        {
            return provider is ITooltipIconProvider iconProvider
                ? iconProvider.GetTooltipIcons()
                : null;
        }

        private IReadOnlyList<string> GetTooltipDescriptions(ITooltipDescriptionProvider provider)
        {
            if (provider is ITooltipDescriptionLineProvider lineProvider)
            {
                return TooltipDescriptionLine.GetVisibleTexts(
                    lineProvider.GetTooltipDescriptionLines(),
                    _showOptionalDescriptions);
            }

            return provider.GetTooltipDescriptions();
        }

        private void HideTooltipWindowsFrom(TooltipCanvasState canvasState, int tooltipLevel)
        {
            for (int i = tooltipLevel; i < canvasState.TooltipWindows.Count; i++)
            {
                HideTooltipWindow(canvasState, i);
            }
        }

        private void HideTooltipWindow(TooltipCanvasState canvasState, int windowId)
        {
            TooltipWindow window = canvasState.TooltipWindows[windowId];
            if (IsWindowVisible(window))
            {
                _lastTooltipHideTime = Time.unscaledTime;
            }

            if (window != null)
                window.Hide();

            canvasState.TooltipLinkIds[windowId] = null;
        }

        private void HideAllTooltipWindows()
        {
            foreach (TooltipCanvasState canvasState in _canvasStates.Values)
            {
                HideTooltipWindowsFrom(canvasState, 0);
            }
        }

        private bool TryGetCanvasState(TooltipCanvasTarget canvasTarget, out TooltipCanvasState canvasState)
        {
            if (_canvasStates.TryGetValue(canvasTarget, out canvasState))
            {
                return true;
            }

            Debug.LogWarning($"Tooltip canvas target '{canvasTarget}' is not configured.", this);
            return false;
        }

        private static Canvas ResolveCanvas(TooltipCanvasTarget canvasTarget, Canvas configuredCanvas)
        {
            if (configuredCanvas != null)
            {
                return configuredCanvas;
            }

            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            string targetName = canvasTarget switch
            {
                TooltipCanvasTarget.Battle => "BattleCanvas",
                _ => "SkillTreeUICanvas"
            };

            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && canvases[i].name == targetName)
                {
                    return canvases[i];
                }
            }

            return null;
        }

        private bool IsPointerOverCurrentOwner()
        {
            return _currentOwner != null
                && TryGetCanvasState(_currentCanvasTarget, out TooltipCanvasState canvasState)
                && GetOwnerScreenRect(canvasState, _currentScreenPosition).Contains(Input.mousePosition);
        }

        private static Camera GetUICamera(TooltipCanvasState canvasState)
        {
            Canvas rootCanvas = canvasState.Canvas.rootCanvas;
            return rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : rootCanvas.worldCamera;
        }
    }
}
