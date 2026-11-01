using DG.Tweening;
using UnityEngine;

namespace Battle.MiniGames
{
    /// <summary>Only animates the authored artwork; the activator owns input and expiry.</summary>
    public sealed class EchoRunesActivatorFeedback : MonoBehaviour
    {
        [SerializeField] private CanvasGroup artworkGroup;
        [SerializeField] private RectTransform artwork;
        private Tween _fadeTween;
        private Tween _breatheTween;

        private void OnEnable()
        {
            if (artworkGroup != null)
            {
                artworkGroup.alpha = 0f;
                _fadeTween = artworkGroup.DOFade(1f, .18f);
            }
            if (artwork != null)
            {
                artwork.localScale = Vector3.one;
                _breatheTween = artwork.DOScale(1.025f, .8f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }
        }

        private void OnDisable()
        {
            MiniGameTweenUtility.Kill(ref _fadeTween);
            MiniGameTweenUtility.Kill(ref _breatheTween);
        }
    }
}
