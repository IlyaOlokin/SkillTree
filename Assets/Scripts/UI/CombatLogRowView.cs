using System;
using System.Globalization;
using System.Text;
using Battle;
using Battle.CombatLog;
using LocalizationSupport;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>An authored, reusable row. It never creates UI objects at runtime.</summary>
    public sealed class CombatLogRowView : MonoBehaviour
    {
        [Serializable]
        private sealed class DamageField
        {
            public DamageType type;
            public GameObject root;
            public UnityEngine.UI.Image icon;
            public TMP_Text amount;
        }

        [SerializeField] private UnityEngine.UI.Button entryButton;
        [SerializeField] private UnityEngine.UI.Image directionAccent;
        [SerializeField] private TMP_Text actorLabel;
        [SerializeField] private TMP_Text damageLabel;
        [SerializeField] private TMP_Text criticalLabel;
        [SerializeField] private TMP_Text summaryLabel;
        [SerializeField] private DamageField[] damageFields = Array.Empty<DamageField>();
        [SerializeField] private TMP_Text additionalTypesLabel;
        [SerializeField] private RectTransform disclosureArrow;
        [SerializeField] private RectTransform detailRoot;
        [SerializeField] private TMP_Text detailLabel;
        [SerializeField] private UnityEngine.UI.LayoutElement rowLayout;
        [SerializeField] private float collapsedHeight = 86f;
        [SerializeField] private Color outgoingColor = new Color32(139, 215, 124, 255);
        [SerializeField] private Color incomingColor = new Color32(231, 132, 114, 255);

        private CombatLogEntry _entry;
        public event Action<CombatLogRowView> Clicked;
        public long EntryId => _entry != null ? _entry.Id : -1;
        public RectTransform DetailRoot => detailRoot;

        private void OnEnable()
        {
            if (entryButton != null) entryButton.onClick.AddListener(HandleClicked);
        }

        private void OnDisable()
        {
            if (entryButton != null) entryButton.onClick.RemoveListener(HandleClicked);
        }

        private void HandleClicked() => Clicked?.Invoke(this);

        public void Display(CombatLogEntry entry, bool expanded)
        {
            _entry = entry;
            gameObject.SetActive(entry != null);
            if (entry == null) return;

            Color direction = entry.IsPlayerAttack ? outgoingColor : incomingColor;
            if (directionAccent != null) directionAccent.color = direction;
            if (actorLabel != null)
            {
                actorLabel.color = direction;
                actorLabel.text = Actor(entry.AttackerName) + "  →  " + Actor(entry.DefenderName);
            }
            if (damageLabel != null)
            {
                damageLabel.color = direction;
                damageLabel.text = Headline(entry);
            }
            if (criticalLabel != null)
            {
                criticalLabel.gameObject.SetActive(entry.IsCritical);
                string criticalText = entry.CriticalLayerCount > 1
                    ? GameLocalization.FormatGameUI("ui.combatLog.critLayers", "CRIT×[[0]]", entry.CriticalLayerCount)
                    : GameLocalization.GetGameUI("ui.combatLog.crit", "CRIT");
                criticalLabel.text = "<b>" + criticalText + "</b>";
            }
            DamageType largest = DamageType.Physical, second = DamageType.Physical;
            float largestValue = 0f, secondValue = 0f;
            int typeCount = 0;
            foreach (DamageType type in Types)
            {
                float value = entry.HealthDamage[type];
                if (value <= 0f) continue;
                typeCount++;
                if (value > largestValue) { second = largest; secondValue = largestValue; largest = type; largestValue = value; }
                else if (value > secondValue) { second = type; secondValue = value; }
            }
            foreach (DamageField field in damageFields)
            {
                if (field == null || field.root == null) continue;
                float value = entry.HealthDamage[field.type];
                field.root.SetActive(value > 0f && !entry.IsEvaded && (field.type == largest || (secondValue > 0f && field.type == second)));
                if (field.amount != null) field.amount.text = TypeName(field.type) + " <b>" + Number(value) + "</b>";
            }
            if (additionalTypesLabel != null)
            {
                additionalTypesLabel.gameObject.SetActive(typeCount > 2 && !entry.IsEvaded);
                additionalTypesLabel.text = GameLocalization.FormatGameUI("ui.combatLog.moreTypes", "+[[0]] types", typeCount - 2);
            }
            if (summaryLabel != null) summaryLabel.text = Summary(entry);
            if (disclosureArrow != null)
                disclosureArrow.localRotation = Quaternion.Euler(0f, 0f, expanded ? -90f : 0f);
            if (detailRoot != null) detailRoot.gameObject.SetActive(expanded);
            float height = collapsedHeight;
            if (expanded && detailLabel != null && detailRoot != null)
            {
                detailLabel.text = Details(entry);
                float width = Mathf.Max(160f, ((RectTransform)transform).rect.width - 38f);
                float detailHeight = Mathf.Ceil(detailLabel.GetPreferredValues(detailLabel.text, width, 0f).y) + 12f;
                detailRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, detailHeight);
                height += detailHeight + 14f;
            }
            if (rowLayout != null) rowLayout.preferredHeight = height;
        }

        private static string Actor(string name)
        {
            if (name == "You") return GameLocalization.GetGameUI("ui.combatLog.you", "You");
            if (name != null && name.StartsWith("Enemy ", StringComparison.Ordinal))
                return GameLocalization.FormatGameUI("ui.combatLog.enemy", "Enemy [[0]]", Safe(name.Substring(6)));
            return Safe(name);
        }

        private static string Headline(CombatLogEntry entry)
        {
            if (entry.IsEvaded) return GameLocalization.GetGameUI("ui.combatLog.evaded", "Evaded");
            if (entry.HealthDamage.Total > 0f)
                return GameLocalization.FormatGameUI("ui.combatLog.damage", "<b>[[0]]</b> damage", Number(entry.HealthDamage.Total));
            if (entry.DeferredDamage.HealthTotal > 0f)
                return GameLocalization.GetGameUI("ui.combatLog.deferredOutcome", "Damage deferred");
            if (entry.BarrierAbsorbed.Total > 0f)
                return GameLocalization.GetGameUI("ui.combatLog.absorbed", "Absorbed");
            if (entry.IsBlocked || entry.IsParried)
                return GameLocalization.GetGameUI("ui.combatLog.blocked", "Blocked");
            return GameLocalization.GetGameUI("ui.combatLog.noDamage", "No damage");
        }

        private static string Summary(CombatLogEntry entry)
        {
            var text = new StringBuilder(100);
            if (entry.IsBlocked) AddSummary(text, GameLocalization.GetGameUI("ui.combatLog.block", "Block"), entry.BlockAbsorbed.Total);
            if (entry.IsParried) AddSummary(text, GameLocalization.GetGameUI("ui.combatLog.parry", "Parry"), entry.ParryAbsorbed.Total);
            if (entry.BarrierAbsorbed.Total > 0f) AddSummary(text, GameLocalization.GetGameUI("ui.combatLog.barrier", "Barrier"), entry.BarrierAbsorbed.Total);
            if (entry.DeferredDamage.HealthTotal > 0f) AddSummary(text, GameLocalization.GetGameUI("ui.combatLog.deferred", "Deferred"), entry.DeferredDamage.HealthTotal);
            if (entry.IsFatal)
            {
                Separator(text);
                text.Append("<b>").Append(GameLocalization.GetGameUI("ui.combatLog.fatal", "Fatal")).Append("</b>");
            }
            return text.ToString();
        }

        private static void AddSummary(StringBuilder text, string label, float amount)
        {
            Separator(text);
            text.Append(label);
            if (amount > 0f) text.Append(" <b>").Append(Number(amount)).Append("</b>");
        }

        private static void Separator(StringBuilder text)
        {
            if (text.Length > 0) text.Append("  ·  ");
        }

        private static string Details(CombatLogEntry entry)
        {
            var text = new StringBuilder(700);
            if (entry.IsEvaded)
            {
                text.Append(GameLocalization.GetGameUI("ui.combatLog.evadedDetail", "The attack was evaded before damage was calculated."));
                AppendEffects(text, entry);
                return text.ToString();
            }

            Section(text, GameLocalization.GetGameUI("ui.combatLog.incoming", "Incoming attack"));
            text.Append(GameLocalization.FormatGameUI("ui.combatLog.damage", "<b>[[0]]</b> damage", Number(entry.IncomingDamage.Total))).Append('\n');
            AppendTypes(text, entry.IncomingDamage);
            CombatLogDamage previous = entry.IncomingDamage;
            foreach (CombatLogStage stage in entry.Stages)
            {
                if (stage.Kind == CombatLogStageKind.Calculated) { previous = stage.Damage; continue; }
                if (stage.Kind == CombatLogStageKind.HealthApplied) continue;
                if (Same(previous, stage.Damage)) { previous = stage.Damage; continue; }
                Section(text, StageName(stage.Kind));
                float difference = previous.Total - stage.Damage.Total;
                if (Mathf.Approximately(difference, 0f))
                {
                    text.Append(GameLocalization.FormatGameUI(
                        "ui.combatLog.remaining", "Remaining <b>[[0]]</b>", Number(stage.Damage.Total)));
                }
                else
                {
                    text.Append(difference > 0f
                        ? GameLocalization.FormatGameUI("ui.combatLog.preventedRemaining", "Prevented <b>[[0]]</b> · Remaining <b>[[1]]</b>", Number(difference), Number(stage.Damage.Total))
                        : GameLocalization.FormatGameUI("ui.combatLog.increasedRemaining", "Increased by <b>[[0]]</b> · Remaining <b>[[1]]</b>", Number(-difference), Number(stage.Damage.Total)));
                }
                if (stage.Kind == CombatLogStageKind.DamageConversion ||
                    (stage.Kind == CombatLogStageKind.MysticNegation && MysticTypesChanged(previous, stage.Damage)))
                    AppendTypeChanges(text, previous, stage.Damage);
                else
                {
                    text.Append('\n');
                    AppendTypes(text, stage.Damage);
                }
                if (stage.Kind == CombatLogStageKind.Barrier && entry.BarriersSpent > 0)
                    DetailValue(text, GameLocalization.GetGameUI("ui.combatLog.barriersSpent", "Barriers spent"), entry.BarriersSpent.ToString(CultureInfo.InvariantCulture));
                previous = stage.Damage;
            }

            if (entry.DeferredDamage.HealthTotal > 0f)
            {
                Section(text, GameLocalization.GetGameUI("ui.combatLog.deferral", "Damage deferral"));
                text.Append(GameLocalization.FormatGameUI("ui.combatLog.deferredImmediate", "Deferred <b>[[0]]</b> · Immediate <b>[[1]]</b>",
                    Number(entry.DeferredDamage.HealthTotal), Number(entry.HealthDamage.HealthTotal)));
            }

            Section(text, GameLocalization.GetGameUI("ui.combatLog.result", "Result"));
            text.Append(GameLocalization.FormatGameUI("ui.combatLog.damage", "<b>[[0]]</b> damage", Number(entry.HealthDamage.Total))).Append('\n');
            AppendTypes(text, entry.HealthDamage);
            DetailValue(text, GameLocalization.GetGameUI("ui.combatLog.healthApplied", "Applied to Health"), Number(entry.HealthDamage.HealthTotal));
            DetailValue(text, GameLocalization.GetGameUI("ui.combatLog.healthChange", "Health"), Number(entry.HealthBefore) + " → " + Number(entry.HealthAfter));
            if (!Mathf.Approximately(entry.MysticBefore, entry.MysticAfter))
                DetailValue(text, GameLocalization.GetGameUI("ui.combatLog.mysticAbsorption", "Mystic absorption"), Mystic(entry.MysticBefore) + " → " + Mystic(entry.MysticAfter));
            AppendEffects(text, entry);
            return text.ToString();
        }

        private static void AppendEffects(StringBuilder text, CombatLogEntry entry)
        {
            if (entry.Effects.Count == 0) return;
            Section(text, GameLocalization.GetGameUI("ui.combatLog.effectsApplied", "Effects applied"));
            bool firstTarget = true;
            for (int i = 0; i < entry.Effects.Count; i++)
            {
                CombatLogEffect effect = entry.Effects[i];
                bool alreadyShown = false;
                for (int j = 0; j < i; j++)
                    if (entry.Effects[j].TargetName == effect.TargetName) { alreadyShown = true; break; }
                if (alreadyShown) continue;

                if (!firstTarget) text.Append('\n');
                firstTarget = false;
                text.Append(Actor(effect.TargetName)).Append(": ");
                bool firstEffect = true;
                for (int j = i; j < entry.Effects.Count; j++)
                {
                    CombatLogEffect applied = entry.Effects[j];
                    if (applied.TargetName != effect.TargetName) continue;
                    if (!firstEffect) text.Append(" · ");
                    firstEffect = false;
                    text.Append("<b>").Append(Safe(applied.Name));
                    if (applied.Count > 1) text.Append(" ×").Append(applied.Count.ToString(CultureInfo.InvariantCulture));
                    text.Append("</b>");
                }
            }
        }

        private static void Section(StringBuilder text, string title)
        {
            if (text.Length > 0) text.Append("\n\n");
            text.Append("<b>").Append(title).Append("</b>\n");
        }

        private static bool MysticTypesChanged(CombatLogDamage before, CombatLogDamage after)
            => !Mathf.Approximately(before.Light, after.Light) || !Mathf.Approximately(before.Darkness, after.Darkness);

        private static void AppendTypeChanges(StringBuilder text, CombatLogDamage before, CombatLogDamage after)
        {
            text.Append('\n');
            bool first = true;
            foreach (DamageType type in Types)
            {
                if (Mathf.Approximately(before[type], after[type])) continue;
                if (!first) text.Append(" · ");
                first = false;
                text.Append(TypeName(type)).Append(" <b>").Append(Number(before[type])).Append(" → ")
                    .Append(Number(after[type])).Append("</b>");
            }
        }

        private static void DetailValue(StringBuilder text, string label, string value)
        {
            text.Append('\n').Append(label).Append(": <b>").Append(value).Append("</b>");
        }

        private static string Mystic(float value)
        {
            if (Mathf.Approximately(value, 0f)) return "0";
            return TypeName(value > 0f ? DamageType.Light : DamageType.Darkness) + " " + Number(Mathf.Abs(value));
        }

        private static void AppendTypes(StringBuilder text, CombatLogDamage damage)
        {
            bool first = true;
            foreach (DamageType type in Types)
            {
                float value = damage[type];
                if (value <= 0f) continue;
                if (!first) text.Append(" · ");
                first = false;
                text.Append(TypeName(type)).Append(" <b>").Append(Number(value)).Append("</b>");
            }
            if (first) text.Append('0');
        }

        private static readonly DamageType[] Types =
        {
            DamageType.Physical, DamageType.Fire, DamageType.Cold,
            DamageType.Lightning, DamageType.Light, DamageType.Darkness
        };

        private static string TypeName(DamageType type)
        {
            switch (type)
            {
                case DamageType.Physical: return GameLocalization.GetGameUI("ui.combatLog.type.physical", "Physical");
                case DamageType.Fire: return GameLocalization.GetGameUI("ui.combatLog.type.fire", "Fire");
                case DamageType.Cold: return GameLocalization.GetGameUI("ui.combatLog.type.cold", "Cold");
                case DamageType.Lightning: return GameLocalization.GetGameUI("ui.combatLog.type.lightning", "Lightning");
                case DamageType.Light: return GameLocalization.GetGameUI("ui.combatLog.type.light", "Light");
                default: return GameLocalization.GetGameUI("ui.combatLog.type.darkness", "Darkness");
            }
        }

        private static string StageName(CombatLogStageKind kind)
        {
            switch (kind)
            {
                case CombatLogStageKind.IncomingModifiers: return GameLocalization.GetGameUI("ui.combatLog.stage.incomingModifiers", "Attack modifiers");
                case CombatLogStageKind.DamageConversion: return GameLocalization.GetGameUI("ui.combatLog.stage.conversion", "Damage conversion");
                case CombatLogStageKind.Armor: return GameLocalization.GetGameUI("ui.combatLog.stage.armor", "Armor");
                case CombatLogStageKind.Resistance: return GameLocalization.GetGameUI("ui.combatLog.stage.resistance", "Resistances");
                case CombatLogStageKind.MysticNegation: return GameLocalization.GetGameUI("ui.combatLog.stage.mysticNegation", "Mystic negation");
                case CombatLogStageKind.DamageMitigation: return GameLocalization.GetGameUI("ui.combatLog.stage.mitigation", "Damage mitigation");
                case CombatLogStageKind.DefenderModifiers: return GameLocalization.GetGameUI("ui.combatLog.stage.defenderModifiers", "Defender modifiers");
                case CombatLogStageKind.Block: return GameLocalization.GetGameUI("ui.combatLog.block", "Block");
                case CombatLogStageKind.Parry: return GameLocalization.GetGameUI("ui.combatLog.parry", "Parry");
                case CombatLogStageKind.Barrier: return GameLocalization.GetGameUI("ui.combatLog.barrier", "Barrier");
                case CombatLogStageKind.BeforeDeferral: return GameLocalization.GetGameUI("ui.combatLog.stage.beforeDeferral", "Before deferral");
                default: return GameLocalization.GetGameUI("ui.combatLog.healthApplied", "Applied to Health");
            }
        }

        private static bool Same(CombatLogDamage a, CombatLogDamage b)
        {
            foreach (DamageType type in Types)
                if (!Mathf.Approximately(a[type], b[type])) return false;
            return true;
        }

        private static string Number(float value)
        {
            if (value != 0f && Mathf.Abs(value) < 0.1f) return value.ToString("0.###", CultureInfo.CurrentCulture);
            return value.ToString("0.#", CultureInfo.CurrentCulture);
        }

        private static string Safe(string value) => string.IsNullOrEmpty(value) ? string.Empty : value.Replace("<", "‹").Replace(">", "›");
    }
}
