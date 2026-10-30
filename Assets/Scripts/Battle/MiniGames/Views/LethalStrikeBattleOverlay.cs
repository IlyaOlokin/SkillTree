using System;
using DG.Tweening;
using UnityEngine;

namespace Battle.MiniGames
{
    /// <summary>Battlefield-only dimmer, independent of the mini-game's own fading artwork.</summary>
    public sealed class LethalStrikeBattleOverlay : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Canvas overlayCanvas;
        private Tween _fade;
        public bool IsConfigured => group != null && overlayCanvas != null;
        public int SortingOrder => overlayCanvas != null ? overlayCanvas.sortingOrder : 0;
        public int SortingLayerId => overlayCanvas != null ? overlayCanvas.sortingLayerID : 0;

        public void Show()
        {
            MiniGameTweenUtility.Kill(ref _fade);
            gameObject.SetActive(true);
            group.blocksRaycasts = true;
            _fade = group.DOFade(1f, .12f).SetUpdate(true);
        }

        public void Hide(Action completed)
        {
            MiniGameTweenUtility.Kill(ref _fade);
            _fade = group.DOFade(0f, .16f).SetUpdate(true).OnComplete(() =>
            {
                _fade = null;
                group.blocksRaycasts = false;
                gameObject.SetActive(false);
                completed?.Invoke();
            });
        }

        public void HideImmediate()
        {
            MiniGameTweenUtility.Kill(ref _fade);
            if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
            gameObject.SetActive(false);
        }

        private void OnDisable() => MiniGameTweenUtility.Kill(ref _fade);
        private void OnDestroy() => MiniGameTweenUtility.Kill(ref _fade);
    }
}
