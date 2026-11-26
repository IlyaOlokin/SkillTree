using AudioSystem;
using Battle;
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
        [SerializeField] private string staffAttackSoundCueId = "combat.attack.staff";

        private Vector3 _bodyLocalPosition;
        private Quaternion _bodyLocalRotation;
        private Vector3 _bodyLocalScale;
        private readonly DamageInstance _weaponStatDamage = new();
        private VisualEffect _weaponPalette;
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
            unit.OnAttack += DisplayAttackAnimation;
            unit.OnEvadePresentation += DisplayEvadeNotification;
            unit.OnBlockResolved += DisplayBlockNotification;
            unit.OnModifierProc += DisplayModifierProcNotification;
            unit.OnParry += DisplayParryNotification;
            unit.OnWeaponTypeChanged += DisplayWeaponTypeChanged;
            unit.OnStatsRecalculated += RefreshEquipment;
            unit.OnCombatStateReset += ResetCombatAnimations;
            DisplayWeaponTypeChanged(unit.WeaponType);
            RefreshOffHand();
            
        }

        private void OnEnable()
        {
            if (unit != null) attackAnimationController?.ConfigureCombat(unit.attacker, _ailmentClock);
            idleBreathingController?.Play();
            ailmentController?.Enable();
            RefreshEquipment();
        }

        private void OnDestroy()
        {
            if (unit != null)
            {
                unit.OnHitPresentation -= DisplayGettingHitEffect;
                unit.OnAttack -= DisplayAttackAnimation;
                unit.OnEvadePresentation -= DisplayEvadeNotification;
                unit.OnBlockResolved -= DisplayBlockNotification;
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
            defenceAnimationController?.Tick();
            hitEffectController?.Tick();
            ailmentController?.LateUpdate();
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
            if (!unit.attacker.HasOffHandAttack) defenceAnimationController?.PlayBlock(context);
            if (context.IsParried) return;
            var newEffect = Instantiate(unitNotificationEffect, transform.position, Quaternion.identity);
            newEffect.WriteMessage(GameLocalization.Get("combat.notification.block", "Block"));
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
            WeaponDamagePalette.ReadStats(unit.BaseUnitModifiers, _weaponStatDamage);
            var tint = GetWeaponElement(_weaponPalette, _weaponStatDamage);
            attackAnimationController?.SetVeinTint(AttackPresentationHand.Main, tint);
            attackAnimationController?.SetVeinTint(AttackPresentationHand.Off, tint);
        }

        internal void SetStrikingHandElement(AttackPresentationHand hand, VisualEffect burst, DamageInstance damage)
        {
            attackAnimationController?.SetVeinTint(hand, GetWeaponElement(burst, damage));
        }

        private static Vector4 GetWeaponElement(VisualEffect palette, DamageInstance damage)
        {
            int element = WeaponDamagePalette.GetDominant(damage, includePhysical: false);
            return element != 0 && palette != null ? WeaponDamagePalette.GetColor(palette, element) : Vector4.zero;
        }

        private void DisplayAttackAnimation(ITarget target)
        {
            if (!isActiveAndEnabled) return;
            PlayAttackSound();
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
            PlayAttackSound();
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

            Camera battleCamera = battleCameraObject.GetComponent<Camera>();
            if (battleCamera == null)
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

                canvas.worldCamera = battleCamera;
            }
        }

        private void PlayAttackSound()
        {
            string cueId = GetAttackSoundCueId(unit != null ? unit.WeaponType : WeaponType.Unarmed);
            if (string.IsNullOrWhiteSpace(cueId))
            {
                return;
            }

            GameAudio.Instance?.PlaySfxAt(cueId, transform.position);
        }

        private string GetAttackSoundCueId(WeaponType weaponType)
        {
            return weaponType switch
            {
                WeaponType.Sword => swordAttackSoundCueId,
                WeaponType.Hammer => hammerAttackSoundCueId,
                WeaponType.FireStaff or WeaponType.ColdStaff or WeaponType.LightningStaff => staffAttackSoundCueId,
                _ => null
            };
        }
    }
}
