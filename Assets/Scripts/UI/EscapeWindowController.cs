using System;
using System.Collections.Generic;
using Battle.MiniGames;
using UnityEngine;

namespace UI
{
    /// <summary>One authored scene component consumes Escape for one visible window.</summary>
    [DefaultExecutionOrder(-32000)]
    [DisallowMultipleComponent]
    public sealed class EscapeWindowController : MonoBehaviour
    {
        [Tooltip("Mandatory death, reward and tutorial window roots. An active higher window prevents dismissing windows underneath it.")]
        [SerializeField] private GameObject[] blockingWindows = Array.Empty<GameObject>();
        [SerializeField] private BattleMiniGameController miniGameController;

        private static readonly List<EscapeDismissibleWindow> Windows = new();
        private static long _openSequence;
        private static int _handledFrame = -1;

        public static bool HasHandledEscapeThisFrame => _handledFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistration()
        {
            Windows.Clear();
            _openSequence = 0;
            _handledFrame = -1;
        }

        internal static long Register(EscapeDismissibleWindow window)
        {
            if (!Windows.Contains(window)) Windows.Add(window);
            return ++_openSequence;
        }

        internal static void Unregister(EscapeDismissibleWindow window) => Windows.Remove(window);

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) TryCloseTopmostWindow();
        }

        public bool TryCloseTopmostWindow()
        {
            if (_handledFrame == Time.frameCount) return false;
            if (miniGameController != null &&
                (miniGameController.IsMiniGameActive || miniGameController.IsLethalStrikePending))
            {
                _handledFrame = Time.frameCount;
                return false;
            }

            EscapeDismissibleWindow topmost = null;
            for (int i = Windows.Count - 1; i >= 0; i--)
            {
                EscapeDismissibleWindow window = Windows[i];
                if (window == null) { Windows.RemoveAt(i); continue; }
                if (!window.isActiveAndEnabled || !window.gameObject.activeInHierarchy) continue;
                int order = topmost != null ? CompareVisualOrder(window.transform, topmost.transform) : 1;
                if (topmost == null || order > 0 ||
                    (order == 0 &&
                     window.OpenSequence > topmost.OpenSequence)) topmost = window;
            }
            if (topmost == null)
            {
                foreach (GameObject blocker in blockingWindows)
                    if (blocker != null && blocker.activeInHierarchy) _handledFrame = Time.frameCount;
                return false;
            }

            _handledFrame = Time.frameCount;

            foreach (GameObject blocker in blockingWindows)
                if (blocker != null && blocker.activeInHierarchy &&
                    CompareVisualOrder(blocker.transform, topmost.transform) >= 0) return false;

            topmost.Dismiss();
            return true;
        }

        private static int CompareVisualOrder(Transform left, Transform right)
        {
            Canvas leftCanvas = EffectiveCanvas(left);
            Canvas rightCanvas = EffectiveCanvas(right);
            int comparison = RenderBand(leftCanvas).CompareTo(RenderBand(rightCanvas));
            if (comparison != 0) return comparison;
            comparison = CameraDepth(leftCanvas).CompareTo(CameraDepth(rightCanvas));
            if (comparison != 0) return comparison;
            comparison = LayerValue(leftCanvas).CompareTo(LayerValue(rightCanvas));
            if (comparison != 0) return comparison;
            comparison = (leftCanvas != null ? leftCanvas.sortingOrder : 0)
                .CompareTo(rightCanvas != null ? rightCanvas.sortingOrder : 0);
            if (comparison != 0) return comparison;
            if (leftCanvas != rightCanvas) return 0;

            var leftPath = new List<Transform>();
            var rightPath = new List<Transform>();
            for (Transform current = left; current != null; current = current.parent) leftPath.Add(current);
            for (Transform current = right; current != null; current = current.parent) rightPath.Add(current);
            int leftIndex = leftPath.Count - 1;
            int rightIndex = rightPath.Count - 1;
            while (leftIndex >= 0 && rightIndex >= 0 && leftPath[leftIndex] == rightPath[rightIndex])
            {
                leftIndex--;
                rightIndex--;
            }
            if (leftIndex < 0 || rightIndex < 0) return leftIndex.CompareTo(rightIndex);
            return leftPath[leftIndex].GetSiblingIndex().CompareTo(rightPath[rightIndex].GetSiblingIndex());
        }

        private static Canvas EffectiveCanvas(Transform target)
        {
            for (Transform current = target; current != null; current = current.parent)
            {
                Canvas canvas = current.GetComponent<Canvas>();
                if (canvas != null && (canvas.isRootCanvas || canvas.overrideSorting)) return canvas;
            }
            return null;
        }

        private static int RenderBand(Canvas canvas) => canvas != null &&
            canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? 1 : 0;
        private static int LayerValue(Canvas canvas) => canvas != null
            ? SortingLayer.GetLayerValueFromID(canvas.sortingLayerID) : 0;
        private static float CameraDepth(Canvas canvas)
        {
            Camera camera = canvas != null ? canvas.rootCanvas.worldCamera : null;
            return camera != null ? camera.depth : 0f;
        }
    }
}
