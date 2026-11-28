using AudioSystem;
using Battle;
using Battle.CombatLog;
using DG.Tweening;
using System.Collections.Generic;
using LocalizationSupport;
using TooltipSystem;
using UnityEngine;
using UnityEngine.VFX;
using VFX;
using Zenject;

namespace Visual
{
    public class UnitVisual : MonoBehaviour
    {
        [Inject] private TooltipUI _tooltipUI;
        [Inject] private BattleTickSystem _ailmentClock;
        private const double IconNotificationInterval = 0.2;
        private const string IgniteLoopCue = "combat.ailment.ignite.loop";
        private const string OverchargeLoopCue = "combat.ailment.overcharge.loop";
        private double _nextIconNotificationTime = double.NegativeInfinity;
        private readonly Queue<(Sprite icon, Color? tint)> _iconNotifications = new();
        [SerializeField] private Unit unit;
        [SerializeField] private UnitNotificationEffect unitNotificationEffect;
        [SerializeField] private UnitVisualEffectsController effectsController;
        [SerializeField] private UnitVisualHitEffectController hitEffectController;
        [SerializeField] private UnitVisualAilmentController ailmentController = new UnitVisualAilmentController();
        [SerializeField] private UnitVisualAttackAnimationController attackAnimationController = new UnitVisualAttackAnimationController();
        [SerializeField] private UnitVisualIdleBreathingController idleBreathingController = new UnitVisualIdleBreathingController();
        [SerializeField] private UnitVisualDefenceAnimationController defenceAnimationController = new UnitVisualDefenceAnimationController();
        [SerializeField] private Transform visualScaleRoot;
        [Header("Audio")]
        [SerializeField] private string swordAttackSoundCueId = "combat.attack.sword";
        [SerializeField] private string hammerAttackSoundCueId = "combat.attack.hammer";
        [Tooltip("Base cue ID for elemental staff attacks.")]
        [SerializeField] private string staffAttackSoundCueId = "combat.attack.staff";

        private Vector3 _bodyLocalPosition;
        private Quaternion _bodyLocalRotation;
        private Vector3 _bodyLocalScale;
        private Camera _battleCamera;
        private VisualEffect _weaponPalette;
        private AudioSource _igniteLoop;
        private AudioSource _overchargeLoop;
        private bool _ailmentLoopsDirty;
        private bool _ailmentLoopsCombatActive;
        private Transform BodyTransform => visualScaleRoot;
        internal Vector3 BodyPosition => BodyTransform.position;
        internal Transform GetStaffTip(AttackPresentationHand hand) => attackAnimationController?.GetStaffTip(hand);
        internal Vector3 RestingBodyPosition => BodyTransform.parent.TransformPoint(_bodyLocalPosition);

        void Awake()
        {
            if (BodyTransform != null)
            {
                _bodyLocalPosition = BodyTransform.localPosition;
                _bodyLocalRotation = BodyTransform.localRotation;
                _bodyLocalScale = BodyTransform.localScale;
            }

            AssignBattleCameraToWorldCanvases();
            attackAnimationController?.Initialize(transform, gameObject);
            attackAnimationController?.ConfigureCombat(unit.attacker, _ailmentClock);
            defenceAnimationController?.Initialize(transform, _ailmentClock, attackAnimationController.CombatDirection);
            idleBreathingController?.Initialize(gameObject);
            effectsController?.Initialize(_tooltipUI);
            ailmentController ??= new UnitVisualAilmentController();
            ailmentController.Initialize(unit, GetComponentInChildren<UnitShapeView>(true), _ailmentClock);
            hitEffectController?.Initialize(
                transform,
                attackAnimationController != null ? attackAnimationController.CombatDirection : Vector2.right,
                _ailmentClock);

            
            unit.health.OnHealthChangedNotification += DisplayHealthChangedNotification;
            unit.OnHitPresentation += DisplayGettingHitEffect;
            unit.OnAttackDamagePresentation += PlayAttackSound;
            unit.effectController.OnEffectAdded += PlayAilmentApplicationSound;
            unit.OnEvadePresentation += DisplayEvadeNotification;
            unit.OnBlockResolved += DisplayBlockNotification;
            unit.OnDeath += DisplayPendingBlockImpacts;
            unit.OnModifierProc += DisplayModifierProcNotification;
            unit.OnParry += DisplayParryNotification;
            unit.OnWeaponTypeChanged += DisplayWeaponTypeChanged;
            unit.OnStatsRecalculated += RefreshEquipment;
            unit.OnCombatStateReset += ResetCombatAnimations;
            if (unit is PlayerUnit player && player.UnitLevel != null)
                player.UnitLevel.OnLevelUp += PlayLevelUpSound;
            DisplayWeaponTypeChanged(unit.WeaponType);
            RefreshOffHand();
            
        }

        private void OnEnable()
        {
            if (unit != null)
            {
                attackAnimationController?.ConfigureCombat(unit.attacker, _ailmentClock);
                unit.effectController.OnEffectsChanged += OnAilmentEffectsChanged;
            }
            _ailmentLoopsDirty = true;
            idleBreathingController?.Play();
            ailmentController?.Enable();
            RefreshEquipment();
        }

        private void OnDestroy()
        {
            if (unit is PlayerUnit player && player.UnitLevel != null)
                player.UnitLevel.OnLevelUp -= PlayLevelUpSound;

            if (unit != null)
            {
                unit.OnHitPresentation -= DisplayGettingHitEffect;
                unit.OnAttackDamagePresentation -= PlayAttackSound;
                unit.effectController.OnEffectAdded -= PlayAilmentApplicationSound;
                unit.OnEvadePresentation -= DisplayEvadeNotification;
                unit.OnBlockResolved -= DisplayBlockNotification;
                unit.OnDeath -= DisplayPendingBlockImpacts;
                unit.OnModifierProc -= DisplayModifierProcNotification;
                unit.OnParry -= DisplayParryNotification;
                unit.OnWeaponTypeChanged -= DisplayWeaponTypeChanged;
                unit.OnStatsRecalculated -= RefreshEquipment;
                unit.OnCombatStateReset -= ResetCombatAnimations;
            }

            if (unit != null && unit.health != null)
            {
                unit.health.OnHealthChangedNotification -= DisplayHealthChangedNotification;
            }

            effectsController?.ClearAllEffectIcons();
            ailmentController?.Dispose();
            hitEffectController?.Dispose();
            attackAnimationController?.Dispose();
            idleBreathingController?.Dispose();
            defenceAnimationController?.Dispose();
        }

        private void OnDisable()
        {
            if (unit != null && unit.effectController != null)
                unit.effectController.OnEffectsChanged -= OnAilmentEffectsChanged;
            GameAudio.StopSfxLoop(ref _igniteLoop);
            GameAudio.StopSfxLoop(ref _overchargeLoop);
            ailmentController?.Disable();
            attackAnimationController?.Dispose();
            idleBreathingController?.Dispose();
            hitEffectController?.Dispose();
            defenceAnimationController?.Dispose();
            RestoreBodyPose();
        }

        private void Update()
        {
            effectsController?.UpdateEffectIcons(unit);
            TryDisplayQueuedIcon();
        }

        private void LateUpdate()
        {
            attackAnimationController?.Tick();
            hitEffectController?.Tick();
            defenceAnimationController?.Tick();
            ailmentController?.LateUpdate();
            RefreshAilmentLoops();
        }

        private void DisplayHealthChangedNotification(float deltaHealth, bool isCritical)
        {
            if (deltaHealth == 0f) return;
            var newEffect = Instantiate(unitNotificationEffect, transform.position, Quaternion.identity);
            if (deltaHealth > 0f)
            {
                newEffect.WriteDamage(Mathf.Abs(deltaHealth), isCritical: isCritical);
            }
            else if (deltaHealth < 0f)
            {
                newEffect.WriteHeal(Mathf.Abs(deltaHealth));
            }
        }

        private void DisplayEvadeNotification(DamageInfo attack)
        {
            if (!isActiveAndEnabled) return;
            try
            {
                Vector2 evadeDirection = defenceAnimationController?.PlayEvade() ?? Vector2.zero;
                hitEffectController?.PlayMissEffect(attack, evadeDirection);
                var newEffect = Instantiate(unitNotificationEffect, transform.position, Quaternion.identity);
                newEffect.WriteMessage(GameLocalization.Get("combat.notification.evade", "Evade"));
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        /// <summary>Show a transient proc icon. Gameplay callers choose when it fires.</summary>
        private void DisplayModifierProcNotification(Sprite icon)
        {
            DisplayIconNotification(icon);
        }

        public void DisplayIconNotification(Sprite icon, Color? tint = null)
        {
            if (icon == null || unitNotificationEffect == null) return;
            _iconNotifications.Enqueue((icon, tint));
            TryDisplayQueuedIcon();
        }

        private void TryDisplayQueuedIcon()
        {
            if (!isActiveAndEnabled || unitNotificationEffect == null || _iconNotifications.Count == 0) return;
            double now = Time.unscaledTimeAsDouble;
            if (now < _nextIconNotificationTime) return;
            var request = _iconNotifications.Dequeue();
            _nextIconNotificationTime = now + IconNotificationInterval;
            var notification = Instantiate(unitNotificationEffect, transform.position, Quaternion.identity);
            notification.ShowIcon(request.icon, request.tint);
        }

        private void DisplayBlockNotification(AttackContext context)
        {
            if (!isActiveAndEnabled) return;
            PlayCombatSound("combat.defence.block", CombatSoundPosition);
            try
            {
                var impact = hitEffectController?.PrepareBlockImpact(context.DamageInfo);
                if (unit.attacker.HasOffHandAttack || defenceAnimationController?.PlayBlock(context, impact) != true)
                    hitEffectController?.PlayBodyImpact(impact);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }
            if (context.IsParried) return;
            var newEffect = Instantiate(unitNotificationEffect, transform.position, Quaternion.identity);
            newEffect.WriteMessage(GameLocalization.Get("combat.notification.block", "Block"));
        }

        private void DisplayPendingBlockImpacts(Unit dyingUnit)
        {
            try
            {
                defenceAnimationController?.FinishBlockImpacts();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void DisplayParryNotification()
        {
            var newEffect = Instantiate(unitNotificationEffect, transform.position, Quaternion.identity);
            newEffect.WriteMessage(GameLocalization.Get("combat.notification.parry", "Parry"));
        }

        private void DisplayGettingHitEffect(DamageInfo damageInfo)
        {
            if (!isActiveAndEnabled) return;
            try
            {
                hitEffectController?.PlayHitEffect(damageInfo);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void DisplayWeaponTypeChanged(WeaponType weaponType)
        {
            attackAnimationController?.SetWeaponType(weaponType);
            var hitPrefab = hitEffectController?.GetHitEffectPrefab(weaponType);
            _weaponPalette = hitPrefab != null ? hitPrefab.GetComponent<VisualEffect>() : null;
            RefreshWeaponElement();
        }

        private void RefreshEquipment()
        {
            RefreshOffHand();
            RefreshWeaponElement();
        }

        private void RefreshWeaponElement()
        {
            if (unit == null) return;
            var damage = CombatLogDamage.CaptureStats(unit.BaseUnitModifiers);
            int element = WeaponDamagePalette.GetDominant(damage, includePhysical: false);
            var tint = element != 0 && _weaponPalette != null
                ? WeaponDamagePalette.GetColor(_weaponPalette, element)
                : Vector4.zero;
            attackAnimationController?.SetVeinTint(AttackPresentationHand.Main, tint);
            attackAnimationController?.SetVeinTint(AttackPresentationHand.Off, tint);
        }

        private void PlayAilmentApplicationSound(BaseEffect effect)
        {
            if (!isActiveAndEnabled || !unit.IsCombatActive) return;

            string cueId = effect switch
            {
                Bleed => "combat.ailment.bleed",
                Ignite => "combat.ailment.ignite",
                Chill => "combat.ailment.chill",
                Freeze => "combat.ailment.freeze",
                Overcharge => "combat.ailment.overcharge",
                _ => null
            };
            if (cueId == null) return;

            // A hit can apply an ailment before it deals lethal damage.
            AttackProcessor.RunAfterCurrentAttack(() =>
            {
                if (this != null && isActiveAndEnabled && unit != null && unit.health.CurrentHealth > 0f)
                    PlayCombatSound(cueId, CombatSoundPosition);
            });
        }

        private void OnAilmentEffectsChanged()
        {
            EffectController effects = unit.effectController;
            if (_igniteLoop != null && !effects.HasEffect<Ignite>())
                GameAudio.StopSfxLoop(ref _igniteLoop);
            if (_overchargeLoop != null && !effects.HasEffect<Overcharge>())
                GameAudio.StopSfxLoop(ref _overchargeLoop);

            _ailmentLoopsDirty = true;
        }

        private void RefreshAilmentLoops()
        {
            bool combatActive = unit != null && unit.IsCombatActive && unit.health.CurrentHealth > 0f;
            if (!_ailmentLoopsDirty && combatActive == _ailmentLoopsCombatActive)
                return;

            // Reconcile after combat updates so a lethal hit never starts a loop.
            _ailmentLoopsDirty = false;
            _ailmentLoopsCombatActive = combatActive;
            SyncAilmentLoop(ref _igniteLoop, IgniteLoopCue, combatActive && unit.effectController.HasEffect<Ignite>());
            SyncAilmentLoop(ref _overchargeLoop, OverchargeLoopCue, combatActive && unit.effectController.HasEffect<Overcharge>());
        }

        private void SyncAilmentLoop(ref AudioSource source, string cueId, bool present)
        {
            if (!present)
                GameAudio.StopSfxLoop(ref source);
            else if (source == null)
                source = GameAudio.Instance?.PlaySfxLoopAt(cueId, CombatSoundPosition, _battleCamera);
        }

        private void RefreshOffHand()
        {
            if (unit == null || unit.attacker == null) return;
            bool dualWielding = unit.attacker.HasOffHandAttack;
            attackAnimationController?.SetDualWielding(dualWielding);
            defenceAnimationController?.SetShieldVisible(!dualWielding &&
                unit.BaseUnitModifiers != null && unit.BaseUnitModifiers.GetStatValue(StatType.BlockChance) > 0f);
        }

        private void ResetCombatAnimations()
        {
            attackAnimationController?.Dispose();
            hitEffectController?.Dispose();
            defenceAnimationController?.Dispose();
            if (isActiveAndEnabled) attackAnimationController?.ConfigureCombat(unit.attacker, _ailmentClock);
            RefreshEquipment();
        }

        public void PlayAttackAnimation(Vector2 direction)
        {
            attackAnimationController?.PlayAttackAnimation(direction);
            PlayAttackSound(AttackPresentationHand.Main, CombatLogDamage.CaptureStats(unit?.BaseUnitModifiers));
        }

        public void SetVisualScale(Vector3 scale)
        {
            Transform target = visualScaleRoot != null ? visualScaleRoot : transform;
            target.localScale = scale;
            _bodyLocalScale = scale;
        }

        internal bool HasBodyTransform => BodyTransform != null;

        internal void RestoreBodyPose()
        {
            if (!HasBodyTransform)
                return;

            BodyTransform.localPosition = _bodyLocalPosition;
            BodyTransform.localRotation = _bodyLocalRotation;
            BodyTransform.localScale = _bodyLocalScale;
        }

        internal void PlaceBody(Vector3 position)
        {
            RestoreBodyPose();
            BodyTransform.position = position;
        }

        internal Tween RunBodyTo(Vector3 start, Vector3 destination, float duration,
            Vector3 screenUp, Vector3 screenRight, float arc)
        {
            Transform body = BodyTransform;
            Quaternion startRotation = body.localRotation;
            Vector3 startScale = body.localScale;
            float strideCount = Mathf.Max(1f, Vector3.Distance(start, destination) / 0.95f);
            return DOVirtual.Float(0f, 1f, duration, time =>
                {
                    float progress = Mathf.SmoothStep(0f, 1f, time);
                    float step = progress * strideCount * 2f * Mathf.PI;
                    float strideStrength = Mathf.Sin(Mathf.PI * time);
                    float sway = Mathf.Sin(step * 0.5f);
                    float lift = Mathf.Abs(Mathf.Sin(step * 0.5f + 0.3f)) * 0.13f;
                    float stretch = Mathf.Cos(step) * 0.055f * strideStrength;

                    body.position = Vector3.LerpUnclamped(start, destination, progress)
                        + screenRight * (Mathf.Sin(Mathf.PI * progress) * arc + sway * strideStrength * 0.075f)
                        + screenUp * (lift * strideStrength);
                    body.localRotation = Quaternion.Slerp(startRotation, _bodyLocalRotation, time)
                        * Quaternion.Euler(0f, 0f, (sway * 7f - arc * 10f) * strideStrength);
                    body.localScale = Vector3.Scale(Vector3.Lerp(startScale, _bodyLocalScale, time),
                        new Vector3(1f - stretch, 1f + stretch, 1f));
                })
                .SetEase(Ease.Linear)
                .OnComplete(() => PlaceBody(destination));
        }

        private void AssignBattleCameraToWorldCanvases()
        {
            GameObject battleCameraObject = GameObject.FindWithTag("BattleCamera");
            if (battleCameraObject == null)
            {
                return;
            }

            _battleCamera = battleCameraObject.GetComponent<Camera>();
            if (_battleCamera == null)
            {
                return;
            }

            Canvas[] canvases = GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas.renderMode != RenderMode.WorldSpace)
                {
                    continue;
                }

                canvas.worldCamera = _battleCamera;
            }
        }

        private Vector3 CombatSoundPosition => BodyTransform != null ? BodyTransform.position : transform.position;

        private static void PlayLevelUpSound(int _) => UiAudio.Play(UiAudio.LevelUp);

        private void PlayAttackSound(AttackPresentationHand hand, CombatLogDamage damage)
        {
            if (!isActiveAndEnabled || unit == null) return;

            Vector3 position = CombatSoundPosition;

            switch (unit.WeaponType)
            {
                case WeaponType.Sword:
                    PlayCombatSound(swordAttackSoundCueId, position);
                    PlayCombatSound("combat.swing.sword", position);
                    break;
                case WeaponType.Hammer:
                    PlayCombatSound(hammerAttackSoundCueId, position);
                    PlayCombatSound("combat.swing.hammer", position);
                    break;
                case WeaponType.FireStaff:
                case WeaponType.ColdStaff:
                case WeaponType.LightningStaff:
                    Transform staffTip = GetStaffTip(hand);
                    if (staffTip != null) position = staffTip.position;

                    string staffElement = GetStaffSoundSuffix(damage);
                    if (!string.IsNullOrWhiteSpace(staffAttackSoundCueId))
                        PlayCombatSound(staffAttackSoundCueId + staffElement, position);
                    PlayCombatSound("combat.swing.staff" + staffElement, position);
                    break;
            }

            if (damage.Fire > 0f) PlayCombatSound("combat.attack.element.fire", position);
            if (damage.Cold > 0f) PlayCombatSound("combat.attack.element.cold", position);
            if (damage.Lightning > 0f) PlayCombatSound("combat.attack.element.lightning", position);
            if (damage.Light > 0f) PlayCombatSound("combat.attack.element.light", position);
            if (damage.Darkness > 0f) PlayCombatSound("combat.attack.element.darkness", position);
        }

        private static string GetStaffSoundSuffix(CombatLogDamage damage)
        {
            if (damage.Fire >= damage.Cold && damage.Fire >= damage.Lightning) return ".fire";
            if (damage.Cold >= damage.Lightning) return ".cold";
            return ".lightning";
        }

        private void PlayCombatSound(string cueId, Vector3 position)
        {
            if (!string.IsNullOrWhiteSpace(cueId))
                GameAudio.Instance?.PlaySfxAt(cueId, position, _battleCamera);
        }

    }
}
