using DG.Tweening;
using UnityEngine;

namespace MenuTree
{
    public class MenuNodeVisual : MonoBehaviour
    {
        private const float ColorTransitionDuration = 0.16f;

        [SerializeField] private MenuNode node;
        [SerializeField] private SpriteRenderer border;
        [SerializeField] private SpriteRenderer nodeImage;
        [Header("Base color")]
        [SerializeField] private Color nodeImageBaseColor;
        [SerializeField] private Color borderBaseColor;
        [Header("Can allocate color")]
        [SerializeField] private Color nodeImageCanAllocateColor;
        [SerializeField] private Color borderCanAllocateColor;
        [Header("Allocated color")]
        [SerializeField] private Color nodeImageAllocatedColor;
        [SerializeField] private Color borderAllocatedColor;

        private Tween colorTween;
        private Color targetBorderColor;
        private Color targetImageColor;
        private bool started;

        private void OnEnable()
        {
            MenuNode.OnAnyNodeAllocatedChanged += OnNodeAllocationChanged;
            if (started)
                Refresh(false);
        }

        private void Start()
        {
            started = true;
            Refresh(false);
        }

        private void OnDisable()
        {
            MenuNode.OnAnyNodeAllocatedChanged -= OnNodeAllocationChanged;
            colorTween?.Kill();
            colorTween = null;
        }

        private void OnNodeAllocationChanged(MenuNode changed)
        {
            if (started && node != null && changed.TreeController == node.TreeController)
                Refresh(true);
        }

        private void Refresh(bool animate)
        {
            if (node == null || border == null || nodeImage == null)
                return;

            Color borderColor;
            Color imageColor;
            if (node.IsAllocated)
            {
                borderColor = borderAllocatedColor;
                imageColor = nodeImageAllocatedColor;
            }
            else if (node.CanAllocate())
            {
                borderColor = borderCanAllocateColor;
                imageColor = nodeImageCanAllocateColor;
            }
            else
            {
                borderColor = borderBaseColor;
                imageColor = nodeImageBaseColor;
            }

            if (animate && targetBorderColor == borderColor && targetImageColor == imageColor)
                return;

            colorTween?.Kill();
            targetBorderColor = borderColor;
            targetImageColor = imageColor;

            if (!animate)
            {
                border.color = borderColor;
                nodeImage.color = imageColor;
                colorTween = null;
                return;
            }

            colorTween = DOTween.Sequence()
                .Join(border.DOColor(borderColor, ColorTransitionDuration))
                .Join(nodeImage.DOColor(imageColor, ColorTransitionDuration))
                .OnKill(() => colorTween = null);
        }
    }
}
