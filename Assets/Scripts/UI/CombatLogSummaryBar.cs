using System;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>Positions the authored segments, labels and native Image guide lines.</summary>
    public sealed class CombatLogSummaryBar : MonoBehaviour
    {
        [Serializable]
        public sealed class Segment
        {
            public GameObject root;
            public RectTransform fill;
            public UnityEngine.UI.Image image;
            public TMP_Text insideValue;
            public TMP_Text nameLabel;
            public TMP_Text amountLabel;
            public TMP_Text percentLabel;
            public RectTransform labelRoot;
            public RectTransform[] guides = Array.Empty<RectTransform>();
            public UnityEngine.UI.Button optionalOthersButton;
        }

        [SerializeField] private Segment[] segments = Array.Empty<Segment>();
        [SerializeField] private UnityEngine.UI.Image background;
        [SerializeField, Min(1f)] private float barHeight = 28f;
        [SerializeField, Min(0f)] private float labelGap = 14f;
        [SerializeField, Min(36f)] private float laneHeight = 44f;
        [SerializeField, Min(0f)] private float tweenDuration = 0.16f;

        private RectTransform _rect;
        private float[] _displayed, _targets, _starts, _sourceCenters, _labelCenters, _labelWidths;
        private string[] _fullNames, _compactNames;
        private int[] _active;
        private Tween _tween;
        private bool _rendering;
        private bool _hasValues;

        public float PreferredHeight { get; private set; } = 130f;
        public event Action LayoutChanged;

        public void Display(float[] amounts, string[] names, bool animate, string[] compactNames = null)
        {
            EnsureBuffers();
            bool changed = !_hasValues;
            bool labelsChanged = false;
            for (int i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                string name = names != null && i < names.Length ? names[i] : string.Empty;
                string compactName = compactNames != null && i < compactNames.Length ? compactNames[i] : name;
                if (_fullNames[i] != name || _compactNames[i] != compactName)
                {
                    _fullNames[i] = name;
                    _compactNames[i] = compactName;
                    if (segment?.nameLabel != null) segment.nameLabel.text = name;
                    labelsChanged = true;
                }
                float value = amounts != null && i < amounts.Length && !float.IsNaN(amounts[i]) && !float.IsInfinity(amounts[i])
                    ? Mathf.Max(0f, amounts[i]) : 0f;
                changed |= !Mathf.Approximately(_targets[i], value);
                _targets[i] = value;
            }
            if (!animate)
            {
                StopAnimation();
                _hasValues = true;
                Array.Copy(_targets, _displayed, _displayed.Length);
                Render();
                return;
            }
            if (!changed) { if (labelsChanged) Render(); return; }

            StopAnimation();
            Array.Copy(_displayed, _starts, _displayed.Length);
            bool canAnimate = animate && _hasValues && isActiveAndEnabled && tweenDuration > 0f;
            _hasValues = true;
            if (!canAnimate)
            {
                Array.Copy(_targets, _displayed, _displayed.Length);
                Render();
                return;
            }
            float progress = 0f;
            _tween = DOTween.To(() => progress, value =>
            {
                progress = value;
                for (int i = 0; i < _displayed.Length; i++)
                    _displayed[i] = Mathf.LerpUnclamped(_starts[i], _targets[i], value);
                Render();
            }, 1f, tweenDuration).SetEase(Ease.OutQuad).SetUpdate(true).OnComplete(() => _tween = null);
        }

        public void StopAnimation()
        {
            _tween?.Kill(false);
            _tween = null;
        }

        private void OnEnable() { if (_hasValues) Render(); }
        private void OnDisable() => StopAnimation();
        private void OnDestroy() { StopAnimation(); LayoutChanged = null; }
        private void OnRectTransformDimensionsChange() { if (_hasValues) Render(); }

        private void EnsureBuffers()
        {
            if (_rect == null) _rect = (RectTransform)transform;
            if (_displayed != null && _displayed.Length == segments.Length) return;
            _displayed = new float[segments.Length];
            _targets = new float[segments.Length];
            _starts = new float[segments.Length];
            _sourceCenters = new float[segments.Length];
            _labelCenters = new float[segments.Length];
            _labelWidths = new float[segments.Length];
            _fullNames = new string[segments.Length];
            _compactNames = new string[segments.Length];
            _active = new int[segments.Length];
        }

        private void Render()
        {
            if (_rendering || !_hasValues) return;
            EnsureBuffers();
            if (_rect.rect.width <= 0f) return;
            _rendering = true;
            bool heightChanged = false;
            try
            {
                float width = _rect.rect.width;
                float total = 0f, targetTotal = 0f;
                int count = 0;
                for (int i = 0; i < segments.Length; i++)
                {
                    total += _displayed[i];
                    targetTotal += _targets[i];
                    bool visible = _displayed[i] > 0.0001f || _targets[i] > 0.0001f;
                    if (segments[i]?.root != null) segments[i].root.SetActive(visible);
                    if (visible && segments[i] != null) _active[count++] = i;
                }
                if (background != null) Place(background.rectTransform, 0f, 0f, width, barHeight);
                float gap = count > 1 ? 2f : 0f;
                float availableWidth = Mathf.Max(0f, width - gap * Mathf.Max(0, count - 1));
                float x = 0f;
                bool anyAmountBelow = false;
                for (int a = 0; a < count; a++)
                {
                    int i = _active[a];
                    var segment = segments[i];
                    float segmentWidth = total > 0f ? availableWidth * _displayed[i] / total : 0f;
                    Place(segment.fill, x, 0f, segmentWidth, barHeight);
                    _sourceCenters[i] = x + segmentWidth * .5f;
                    x += segmentWidth + gap;

                    string amount = FormatAmount(_targets[i]);
                    if (segment.insideValue != null) segment.insideValue.text = amount;
                    float textWidth = segment.insideValue != null
                        ? segment.insideValue.GetPreferredValues(amount).x : float.MaxValue;
                    bool inside = segmentWidth >= textWidth + 6f;
                    anyAmountBelow |= !inside;
                    if (segment.insideValue != null) segment.insideValue.gameObject.SetActive(inside);
                    if (segment.amountLabel != null)
                    {
                        segment.amountLabel.text = amount;
                        segment.amountLabel.gameObject.SetActive(!inside);
                    }
                    if (segment.percentLabel != null)
                    {
                        segment.percentLabel.text = FormatPercent(targetTotal > 0f ? _targets[i] / targetTotal : 0f);
                    }
                    if (segment.nameLabel != null) segment.nameLabel.text = _fullNames[i];
                    _labelWidths[i] = MeasureLabel(segment);
                }

                const float labelSpacing = 4f;
                float requiredWidth = labelSpacing * Mathf.Max(0, count - 1);
                for (int a = 0; a < count; a++) requiredWidth += _labelWidths[_active[a]];
                if (requiredWidth > width)
                {
                    requiredWidth = labelSpacing * Mathf.Max(0, count - 1);
                    for (int a = 0; a < count; a++)
                    {
                        int i = _active[a];
                        if (segments[i].nameLabel != null) segments[i].nameLabel.text = _compactNames[i];
                        _labelWidths[i] = MeasureLabel(segments[i]);
                        requiredWidth += _labelWidths[i];
                    }
                }
                float widthScale = requiredWidth > width && requiredWidth > 0f
                    ? Mathf.Max(0f, width - labelSpacing * Mathf.Max(0, count - 1))
                        / Mathf.Max(1f, requiredWidth - labelSpacing * Mathf.Max(0, count - 1)) : 1f;
                for (int a = 0; a < count; a++)
                {
                    int i = _active[a];
                    _labelWidths[i] *= widthScale;
                    float center = Mathf.Clamp(_sourceCenters[i], _labelWidths[i] * .5f, width - _labelWidths[i] * .5f);
                    if (a > 0)
                    {
                        int previous = _active[a - 1];
                        center = Mathf.Max(center, _labelCenters[previous] + (_labelWidths[previous] + _labelWidths[i]) * .5f + labelSpacing);
                    }
                    _labelCenters[i] = center;
                }
                if (count > 0)
                {
                    int last = _active[count - 1];
                    _labelCenters[last] = Mathf.Min(_labelCenters[last], width - _labelWidths[last] * .5f);
                    for (int a = count - 2; a >= 0; a--)
                    {
                        int i = _active[a];
                        int next = _active[a + 1];
                        _labelCenters[i] = Mathf.Min(_labelCenters[i], _labelCenters[next] - (_labelWidths[next] + _labelWidths[i]) * .5f - labelSpacing);
                    }
                }
                for (int a = 0; a < count; a++)
                {
                    int i = _active[a];
                    var segment = segments[i];
                    float labelY = barHeight + labelGap;
                    Place(segment.labelRoot, _labelCenters[i] - _labelWidths[i] * .5f, labelY, _labelWidths[i], 42f);
                    if (segment.nameLabel != null)
                    {
                        segment.nameLabel.overflowMode = TextOverflowModes.Ellipsis;
                        if (segment.optionalOthersButton != null)
                        {
                            var nameRect = segment.nameLabel.rectTransform;
                            nameRect.offsetMin = new Vector2(0f, nameRect.offsetMin.y);
                            nameRect.offsetMax = new Vector2(-12f, nameRect.offsetMax.y);
                        }
                    }
                    if (segment.percentLabel != null)
                    {
                        var position = segment.percentLabel.rectTransform.anchoredPosition;
                        position.y = anyAmountBelow ? -29f : -15f;
                        segment.percentLabel.rectTransform.anchoredPosition = position;
                    }
                    var from = new Vector2(_sourceCenters[i], -barHeight - 1f);
                    var elbow = new Vector2(_sourceCenters[i], -barHeight - 5f);
                    var end = new Vector2(_labelCenters[i], -labelY + 3f);
                    var nearEnd = new Vector2(end.x, end.y + 3f);
                    if (segment.guides.Length > 0) Line(segment.guides[0], from, elbow);
                    if (segment.guides.Length > 1) Line(segment.guides[1], elbow, nearEnd);
                    if (segment.guides.Length > 2) Line(segment.guides[2], nearEnd, end);
                }
                float height = count == 0 ? barHeight + 8f : barHeight + labelGap + laneHeight;
                heightChanged = !Mathf.Approximately(PreferredHeight, height);
                PreferredHeight = height;
                _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            }
            finally { _rendering = false; }
            if (heightChanged) LayoutChanged?.Invoke();
        }

        private static float MeasureLabel(Segment segment)
        {
            float width = segment.nameLabel != null ? segment.nameLabel.GetPreferredValues(segment.nameLabel.text).x : 0f;
            if (segment.optionalOthersButton != null) width += 12f;
            if (segment.amountLabel != null && segment.amountLabel.gameObject.activeSelf)
                width = Mathf.Max(width, segment.amountLabel.GetPreferredValues(segment.amountLabel.text).x);
            if (segment.percentLabel != null)
                width = Mathf.Max(width, segment.percentLabel.GetPreferredValues(segment.percentLabel.text).x);
            return Mathf.Max(22f, width + 4f);
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(Mathf.Max(0f, width), Mathf.Max(0f, height));
        }

        private static void Line(RectTransform rect, Vector2 from, Vector2 to)
        {
            if (rect == null) return;
            Vector2 delta = to - from;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = (from + to) * .5f;
            rect.sizeDelta = new Vector2(delta.magnitude, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        internal static string FormatAmount(double value)
            => double.IsNaN(value) || double.IsInfinity(value) ? "0"
                : Math.Max(0d, value).ToString(value > 0d && value < 10d ? "0.##" : "N0", CultureInfo.InvariantCulture).Replace(',', ' ');

        internal static string FormatPercent(double fraction)
            => (Math.Max(0d, fraction) * 100d).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }
}
