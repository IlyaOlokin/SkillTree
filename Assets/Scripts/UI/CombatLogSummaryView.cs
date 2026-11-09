using System;
using Battle;
using Battle.CombatLog;
using LocalizationSupport;
using TMPro;
using UnityEngine;

namespace UI
{
    [Serializable]
    public sealed class CombatLogSummaryDetailRow
    {
        public GameObject root;
        public TMP_Text nameLabel;
        public TMP_Text valueLabel;
        public TMP_Text percentLabel;
    }

    /// <summary>Updates only the authored level summary above the existing attack viewport.</summary>
    public sealed class CombatLogSummaryView : MonoBehaviour
    {
        [SerializeField] private TMP_Text dealtLabel, dealtValue, dpsLabel, dpsValue;
        [SerializeField] private TMP_Text takenLabel, takenValue, preventedLabel, preventedValue;
        [SerializeField] private TMP_Text incomingLabel, incomingValue, shareLabel;
        [SerializeField] private CombatLogSummaryBar outgoingBar, incomingBar;
        [SerializeField] private RectTransform outgoingSection, incomingSection;
        [SerializeField] private UnityEngine.UI.Button othersButton;
        [SerializeField] private RectTransform othersArrow;
        [SerializeField] private GameObject othersRoot;
        [SerializeField] private TMP_Text othersTitleLabel;
        [SerializeField] private CombatLogSummaryDetailRow[] detailRows = Array.Empty<CombatLogSummaryDetailRow>();
        [SerializeField] private RectTransform scrollRoot, windowRect, emptyRoot;

        private static readonly DamageType[] Types = { DamageType.Physical, DamageType.Fire, DamageType.Cold,
            DamageType.Lightning, DamageType.Light, DamageType.Darkness };
        private static readonly CombatLogPreventionKind[] Major = { CombatLogPreventionKind.Armor,
            CombatLogPreventionKind.Resistance, CombatLogPreventionKind.Block,
            CombatLogPreventionKind.Parry, CombatLogPreventionKind.Barrier };
        private static readonly CombatLogPreventionKind[] Other = { CombatLogPreventionKind.HallowedHealth,
            CombatLogPreventionKind.MysticNegation, CombatLogPreventionKind.DamageMitigation,
            CombatLogPreventionKind.OtherModifiers };

        private readonly float[] _outgoing = new float[6], _incoming = new float[7], _others = new float[4];
        private readonly string[] _outgoingNames = new string[6], _incomingNames = new string[7], _otherNames = new string[4];
        private readonly string[] _compactIncomingNames = new string[7];
        private CombatLogSummary _summary;
        private bool _othersOpen, _layingOut, _labelsReady;

        private void OnEnable()
        {
            if (othersButton != null) othersButton.onClick.AddListener(ToggleOthers);
            if (outgoingBar != null) outgoingBar.LayoutChanged += RefreshLayout;
            if (incomingBar != null) incomingBar.LayoutChanged += RefreshLayout;
            RefreshLabels();
        }

        private void OnDisable()
        {
            if (othersButton != null) othersButton.onClick.RemoveListener(ToggleOthers);
            if (outgoingBar != null) outgoingBar.LayoutChanged -= RefreshLayout;
            if (incomingBar != null) incomingBar.LayoutChanged -= RefreshLayout;
            StopAnimations();
            _othersOpen = false;
            if (othersRoot != null) othersRoot.SetActive(false);
        }

        private void OnRectTransformDimensionsChange() => RefreshLayout();

        public void Display(CombatLogSummary summary, bool animate)
        {
            _summary = summary;
            if (!_labelsReady) RefreshLabels();
            var dealt = summary != null ? summary.DamageDealt : default;
            var taken = summary != null ? summary.DamageTaken : default;
            float prevented = summary != null ? summary.PreventedDamage : 0f;
            float incoming = summary != null ? summary.IncomingDamage : 0f;
            Set(dealtValue, CombatLogSummaryBar.FormatAmount(dealt.Total));
            Set(takenValue, CombatLogSummaryBar.FormatAmount(taken.Total));
            Set(dpsValue, GameLocalization.FormatGameUI("ui.combatLog.summary.dpsValue", "[[0]] /s",
                CombatLogSummaryBar.FormatAmount(summary != null ? summary.AverageDps : 0d)));
            Set(preventedValue, CombatLogSummaryBar.FormatAmount(prevented) + " · " +
                CombatLogSummaryBar.FormatPercent(incoming > 0f ? prevented / incoming : 0f));
            Set(incomingValue, CombatLogSummaryBar.FormatAmount(incoming));
            for (int i = 0; i < _outgoing.Length; i++) _outgoing[i] = dealt[Types[i]];
            for (int i = 0; i < Major.Length; i++) _incoming[i] = summary != null ? summary.GetPrevented(Major[i]) : 0f;
            _incoming[5] = summary != null ? summary.OthersPrevented : 0f;
            _incoming[6] = taken.Total;
            for (int i = 0; i < _others.Length; i++) _others[i] = summary != null ? summary.GetPrevented(Other[i]) : 0f;
            if (_incoming[5] <= 0f) _othersOpen = false;
            if (outgoingBar != null) outgoingBar.Display(_outgoing, _outgoingNames, animate);
            if (incomingBar != null) incomingBar.Display(_incoming, _incomingNames, animate, _compactIncomingNames);
            RefreshOthers();
            RefreshLayout();
        }

        public void StopAnimations()
        {
            if (outgoingBar != null) outgoingBar.StopAnimation();
            if (incomingBar != null) incomingBar.StopAnimation();
        }

        public void RefreshLabels()
        {
            Set(dealtLabel, Text("summary.damageDealt", "Damage dealt"));
            Set(dpsLabel, Text("summary.averageDps", "Average DPS"));
            Set(takenLabel, Text("summary.damageTaken", "Damage taken"));
            Set(preventedLabel, Text("summary.damagePrevented", "Damage prevented"));
            Set(incomingLabel, Text("summary.incomingDamage", "Incoming damage"));
            Set(shareLabel, Text("summary.shareIncoming", "Share of incoming damage"));
            string[] typeKeys = { "physical", "fire", "cold", "lightning", "light", "darkness" };
            string[] typeNames = { "Physical", "Fire", "Cold", "Lightning", "Light", "Darkness" };
            for (int i = 0; i < _outgoingNames.Length; i++) _outgoingNames[i] = Text("type." + typeKeys[i], typeNames[i]);
            _incomingNames[0] = Text("stage.armor", "Armor");
            _incomingNames[1] = Text("stage.resistance", "Resistances");
            _incomingNames[2] = Text("block", "Block");
            _incomingNames[3] = Text("parry", "Parry");
            _incomingNames[4] = Text("barrier", "Barrier");
            _incomingNames[5] = Text("summary.others", "Others");
            _incomingNames[6] = Text("summary.taken", "Taken");
            Array.Copy(_incomingNames, _compactIncomingNames, _incomingNames.Length);
            _compactIncomingNames[1] = Text("summary.resistancesShort", "Resist.");
            _otherNames[0] = Text("summary.hallowedHealth", "Hallowed Health");
            _otherNames[1] = Text("stage.mysticNegation", "Mystic negation");
            _otherNames[2] = Text("stage.mitigation", "Damage mitigation");
            _otherNames[3] = Text("summary.otherModifiers", "Other modifiers");
            _labelsReady = true;
        }

        private void ToggleOthers()
        {
            if (_incoming[5] <= 0f) return;
            _othersOpen = !_othersOpen;
            RefreshOthers();
            RefreshLayout();
        }

        private void RefreshOthers()
        {
            if (othersRoot != null) othersRoot.SetActive(_othersOpen);
            if (othersArrow != null)
            {
                othersArrow.localRotation = Quaternion.Euler(0f, 0f, _othersOpen ? 90f : -90f);
                var position = othersArrow.anchoredPosition;
                position.x = ((RectTransform)othersArrow.parent).rect.width - 9f;
                othersArrow.anchoredPosition = position;
            }
            Set(othersTitleLabel, Text("summary.others", "Others") + "  " +
                CombatLogSummaryBar.FormatAmount(_incoming[5]) + " · " +
                CombatLogSummaryBar.FormatPercent(_summary != null && _summary.IncomingDamage > 0f
                    ? _incoming[5] / _summary.IncomingDamage : 0f));
            for (int i = 0; i < detailRows.Length; i++)
            {
                var row = detailRows[i];
                if (row == null) continue;
                bool visible = i < _others.Length && _others[i] > 0f;
                if (row.root != null) row.root.SetActive(visible);
                if (!visible) continue;
                Set(row.nameLabel, _otherNames[i]);
                Set(row.valueLabel, CombatLogSummaryBar.FormatAmount(_others[i]));
                Set(row.percentLabel, CombatLogSummaryBar.FormatPercent(_summary != null && _summary.IncomingDamage > 0f
                    ? _others[i] / _summary.IncomingDamage : 0f));
            }
        }

        private void RefreshLayout()
        {
            if (_layingOut || outgoingBar == null || incomingBar == null) return;
            _layingOut = true;
            try
            {
                float incomingTop = 48f + outgoingBar.PreferredHeight + 12f;
                PositionTop(incomingSection, incomingTop);
                float height = incomingTop + 70f + incomingBar.PreferredHeight;
                if (_othersOpen && othersRoot != null)
                {
                    var othersRect = (RectTransform)othersRoot.transform;
                    PositionTop(othersRect, height + 4f);
                    int columns = ((RectTransform)transform).rect.width >= 360f ? 2 : 1;
                    float columnWidth = ((RectTransform)transform).rect.width / columns;
                    int visible = 0;
                    foreach (var row in detailRows)
                    {
                        if (row?.root == null || !row.root.activeSelf) continue;
                        var rect = (RectTransform)row.root.transform;
                        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                        rect.pivot = new Vector2(0f, 1f);
                        rect.anchoredPosition = new Vector2((visible % columns) * columnWidth, -20f - (visible / columns) * 22f);
                        rect.sizeDelta = new Vector2(columnWidth - 8f, 20f);
                        visible++;
                    }
                    float othersHeight = 24f + Mathf.CeilToInt((float)visible / columns) * 22f;
                    othersRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, othersHeight);
                    height += othersHeight + 8f;
                }
                ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                float scrollTop = 52f + height + 12f;
                if (scrollRoot != null)
                {
                    var offset = scrollRoot.offsetMax;
                    offset.y = -scrollTop;
                    scrollRoot.offsetMax = offset;
                }
                if (emptyRoot != null)
                {
                    var offset = emptyRoot.offsetMax;
                    offset.y = -scrollTop;
                    emptyRoot.offsetMax = offset;
                }
            }
            finally { _layingOut = false; }
        }

        private static void PositionTop(RectTransform rect, float top)
        {
            if (rect == null) return;
            var position = rect.anchoredPosition;
            position.y = -top;
            rect.anchoredPosition = position;
        }

        private static string Text(string key, string fallback) => GameLocalization.GetGameUI("ui.combatLog." + key, fallback);
        private static void Set(TMP_Text label, string value) { if (label != null) label.text = value; }
    }
}
