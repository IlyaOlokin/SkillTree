using Battle;
using Battle.CombatLog;
using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.VFX;
using VFX;
using Object = UnityEngine.Object;

namespace Visual
{
    [Serializable]
    public class UnitVisualHitEffectController
    {
        private static readonly int GlowColorId = Shader.PropertyToID("_Color");
        private static readonly int CoreColorId = Shader.PropertyToID("_CoreColor");
        private static readonly System.Random VisualRandom = new(Guid.NewGuid().GetHashCode());

        [FormerlySerializedAs("unitVisual")]
        [SerializeField] private Renderer unitRenderer;
        [Header("Flash")]
        [SerializeField] private Transform wobbleTransform;
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private float flashInDuration = 0.06f;
        [SerializeField] private float flashOutDuration = 0.14f;
        [SerializeField] private float wobbleDuration = 0.18f;
        [SerializeField] private float wobbleZStrength = 8f;
        [SerializeField] private int wobbleVibrato = 12;
        [SerializeField] private float wobbleRandomness = 40f;
        [Header("Scale")]
        [SerializeField] private Transform scaleTransform;
        [SerializeField] private float hitScaleMultiplier = 0.92f;
        [SerializeField] private float hitStretchMultiplier = 1.045f;
        [SerializeField] private float scaleInDuration = 0.04f;
        [SerializeField] private float scaleOutDuration = 0.1f;
        [Header("Knockback")]
        [SerializeField] private Transform knockbackTransform;
        [FormerlySerializedAs("attackMoveDirection")]
        [SerializeField] private Vector2 combatDirection = Vector2.right;
        [SerializeField] private float knockbackDistance = 0.1f;
        [SerializeField] private float knockbackInDuration = 0.05f;
        [SerializeField] private float knockbackReturnDuration = 0.12f;

        [Header("Hit")]
        [SerializeField] private GameObject hitEffectPrefab;
        [SerializeField] private GameObject swordHitEffectPrefab;
        [SerializeField] private GameObject staffHitEffectPrefab;
        [SerializeField] private GameObject hammerHitEffectPrefab;
        [SerializeField, Min(0.01f)] private float hitEffectScale = 0.7f;
        [Tooltip("Maximum impact offset as a fraction of the target renderer's half-width and half-height.")]
        [SerializeField, Range(0f, 1f)] private float hitPositionSpread = 0.4f;
        [SerializeField] private float hitEffectLifetimeFallback = 1f;
        [SerializeField] private float hitEffectDestroyCheckDelay = 0.2f;
        [Header("VFX Damage Flags")]
        [SerializeField] private string physicalDamageFlag = "Physical";
        [SerializeField] private string fireDamageFlag = "Fire";
        [SerializeField] private string coldDamageFlag = "Cold";
        [SerializeField] private string lightningDamageFlag = "Lightning";
        [SerializeField] private string lightDamageFlag = "Light";
        [SerializeField] private string darknessDamageFlag = "Darkness";
        [SerializeField] private string dominantBaseDamageTypeProperty = "DominantBaseDamageType";

        private Color _baseColor;
        private Color _baseGlowColor;
        private Color _baseCoreColor;
        private Transform _ownerTransform;
        private Quaternion _baseWobbleLocalRotation;
        private Vector3 _baseScale;
        private Vector3 _baseKnockbackLocalPosition;
        private bool _isInitialized;
        private bool _isReplacingHitSequence;
        private SpriteRenderer _spriteRenderer;
        private UnitShapeView _unitShapeView;
        private MaterialPropertyBlock _propertyBlock;
        private VisualEffect[] _spawnedHitEffectsBuffer = Array.Empty<VisualEffect>();
        private ProceduralShockwavePlayer[] _spawnedShockwavePlayersBuffer = Array.Empty<ProceduralShockwavePlayer>();

        private Sequence _hitSequence;
        private BattleTickSystem _clock;
        private double _lastAnimationTime;
        private float _flashBlend;

        public void Initialize(Transform ownerTransform, Vector2 fallbackCombatDirection, BattleTickSystem clock = null)
        {
            if (clock != null) _clock = clock;
            if (_isInitialized)
            {
                return;
            }

            _ownerTransform = ownerTransform;
            ResolveUnitRenderer();
            SetCombatDirection(fallbackCombatDirection);
            CaptureBaseVisualColors();
            _baseWobbleLocalRotation = wobbleTransform != null ? wobbleTransform.localRotation : Quaternion.identity;
            if (scaleTransform == null)
            {
                scaleTransform = wobbleTransform;
            }

            if (knockbackTransform == null)
            {
                knockbackTransform = scaleTransform != null ? scaleTransform : wobbleTransform;
            }

            _baseScale = scaleTransform != null ? scaleTransform.localScale : Vector3.one;
            _baseKnockbackLocalPosition = knockbackTransform != null ? knockbackTransform.localPosition : Vector3.zero;
            _isInitialized = true;
        }

        public void SetCombatDirection(Vector2 fallbackCombatDirection)
        {
            if (fallbackCombatDirection.sqrMagnitude > 0.0001f)
            {
                combatDirection = fallbackCombatDirection.normalized;
            }
        }

        public void PlayHitEffect(DamageInfo damageInfo)
        {
            Initialize(_ownerTransform, combatDirection);

            if (unitRenderer == null || damageInfo == null || !HasDamage(damageInfo.DamageInstance))
            {
                return;
            }

            UnitFlash(damageInfo);
            if (damageInfo.IsBlocked) return; // The block event owns the weapon impact.
            var visualDamage = damageInfo.DamageBeforeDefence ?? CombatLogDamage.Capture(damageInfo.DamageInstance);
            SpawnWeaponEffect(damageInfo, visualDamage, GetHitPosition(unitRenderer.bounds));
        }

        internal Action<Vector3> PrepareBlockImpact(DamageInfo attack)
        {
            if (unitRenderer == null || attack == null) return null;

            // The attacker can reuse its damage receipt before the shield reaches contact.
            var visualDamage = attack.DamageBeforeDefence ?? CombatLogDamage.Capture(attack.DamageInstance);
            var (prefab, staffTip) = GetWeaponImpactSource(attack);
            return position => SpawnWeaponEffect(prefab, visualDamage, position, staffTip);
        }

        internal void PlayBodyImpact(Action<Vector3> impact)
        {
            if (unitRenderer != null) impact?.Invoke(GetHitPosition(unitRenderer.bounds));
        }

        public void PlayMissEffect(DamageInfo attack, Vector2 evadeDirection)
        {
            if (unitRenderer == null || attack == null) return;
            Bounds bounds = unitRenderer.bounds;
            Vector2 direction = evadeDirection == Vector2.zero ? Vector2.right : -evadeDirection;
            float edgeDistance = Mathf.Abs(direction.x) * bounds.extents.x + Mathf.Abs(direction.y) * bounds.extents.y;
            Vector2 tangent = Vector2.Perpendicular(direction);
            float jitter = Vector2.Dot(GetHitPosition(bounds) - bounds.center, tangent);
            Vector3 position = bounds.center + (Vector3)(direction * (edgeDistance * 1.1f) + tangent * jitter);

            var visualDamage = attack.DamageBeforeDefence ?? CombatLogDamage.CaptureStats(attack.BaseUnitModifiers);
            SpawnWeaponEffect(attack, visualDamage, position);
        }

        private void SpawnWeaponEffect(DamageInfo damageInfo, CombatLogDamage visualDamage, Vector3 position)
        {
            var (prefab, staffTip) = GetWeaponImpactSource(damageInfo);
            SpawnWeaponEffect(prefab, visualDamage, position, staffTip);
        }

        private (GameObject prefab, Transform staffTip) GetWeaponImpactSource(DamageInfo damageInfo)
        {
            WeaponType attackerWeaponType = damageInfo.Owner != null ? damageInfo.Owner.WeaponType : WeaponType.Unarmed;
            GameObject effectPrefab = GetHitEffectPrefab(attackerWeaponType);
            Transform staffTip = null;
            if (effectPrefab != null && effectPrefab == staffHitEffectPrefab && damageInfo.Owner != null
                && damageInfo.Owner.TryGetComponent(out UnitVisual caster))
            {
                staffTip = caster.GetStaffTip(damageInfo.Hand);
            }
            return (effectPrefab, staffTip);
        }

        private void SpawnWeaponEffect(GameObject effectPrefab, CombatLogDamage visualDamage, Vector3 position, Transform staffTip)
        {
            if (effectPrefab == null) return;

            var hitEffectInstance = Object.Instantiate(
                effectPrefab,
                position,
                effectPrefab.transform.rotation);
            hitEffectInstance.transform.localScale *= hitEffectScale;
            var autoDestroy = hitEffectInstance.GetComponent<AutoDestroyVisualEffect>();
            if (autoDestroy == null)
            {
                autoDestroy = hitEffectInstance.AddComponent<AutoDestroyVisualEffect>();
            }

            int dominant = ApplyDamageTypeFlags(hitEffectInstance, visualDamage);
            if (staffTip != null && hitEffectInstance.TryGetComponent(out VisualEffect burst))
                burst.GetComponentInChildren<StaffTracer>()?.Play(staffTip.position, burst, dominant, _clock);
            autoDestroy.Initialize(hitEffectLifetimeFallback, hitEffectDestroyCheckDelay);
        }

        private Vector3 GetHitPosition(Bounds bounds)
        {
            float angle = (float)VisualRandom.NextDouble() * 2f * Mathf.PI;
            float radius = Mathf.Sqrt((float)VisualRandom.NextDouble()) * hitPositionSpread;
            return bounds.center + new Vector3(
                Mathf.Cos(angle) * radius * bounds.extents.x,
                Mathf.Sin(angle) * radius * bounds.extents.y, 0f);
        }

        internal GameObject GetHitEffectPrefab(WeaponType attackerWeaponType)
        {
            return attackerWeaponType switch
            {
                WeaponType.Sword => swordHitEffectPrefab != null ? swordHitEffectPrefab : hitEffectPrefab,
                WeaponType.FireStaff or WeaponType.ColdStaff or WeaponType.LightningStaff => staffHitEffectPrefab != null ? staffHitEffectPrefab : hitEffectPrefab,
                WeaponType.Hammer => hammerHitEffectPrefab != null ? hammerHitEffectPrefab : hitEffectPrefab,
                _ => hitEffectPrefab
            };
        }

        private void UnitFlash(DamageInfo damageInfo)
        {
            _isReplacingHitSequence = true;
            _hitSequence?.Kill();
            _isReplacingHitSequence = false;

            _hitSequence = DOTween.Sequence();
            if (_clock != null) _hitSequence.SetAutoKill(false).Pause();
            _lastAnimationTime = _clock != null ? _clock.SimulationTime : 0d;
            Vector3 direction = GetKnockbackDirection(damageInfo);
            bool criticalImpact = damageInfo.IsCritical && !damageInfo.IsBlocked;
            float strength = criticalImpact ? 1.6f : 1f;
            float hold = criticalImpact ? 0.035f : 0f;

            // Each channel releases from its own peak. The wobble can outlast the flash.
            _hitSequence.Insert(0f, CreateVisualColorTween(1f, flashInDuration).SetEase(Ease.OutQuad));
            _hitSequence.Insert(flashInDuration + hold, CreateVisualColorTween(0f, flashOutDuration).SetEase(Ease.OutQuad));

            if (wobbleTransform != null)
            {
                // A replacement punch starts at the displayed tilt. Ease that residual tilt home.
                float punchDuration = wobbleDuration * 0.8f;
                _hitSequence.Insert(0f, wobbleTransform.DOPunchRotation(
                    new Vector3(0f, 0f, wobbleZStrength),
                    punchDuration,
                    wobbleVibrato,
                    wobbleRandomness));
                _hitSequence.Insert(punchDuration, wobbleTransform
                    .DOLocalRotateQuaternion(_baseWobbleLocalRotation, wobbleDuration - punchDuration)
                    .SetEase(Ease.OutSine));
            }

            if (scaleTransform != null)
            {
                Vector3 squash = new Vector3(
                    Mathf.Lerp(hitStretchMultiplier, hitScaleMultiplier, direction.x * direction.x),
                    Mathf.Lerp(hitStretchMultiplier, hitScaleMultiplier, direction.y * direction.y), 1f);
                Vector3 hitScale = Vector3.Scale(_baseScale, Vector3.LerpUnclamped(Vector3.one, squash, strength));
                _hitSequence.Insert(0f, scaleTransform.DOScale(hitScale, scaleInDuration)
                    .SetEase(Ease.OutQuad));
                _hitSequence.Insert(scaleInDuration + hold, scaleTransform.DOScale(_baseScale, scaleOutDuration)
                    .SetEase(Ease.OutBack, 1.3f));
            }

            if (knockbackTransform != null)
            {
                float returnAt = 0f;
                if (knockbackDistance > 0f && !damageInfo.IsBlocked)
                {
                    Vector3 impactPosition = _baseKnockbackLocalPosition + direction * (knockbackDistance * strength);
                    _hitSequence.Insert(0f, knockbackTransform.DOLocalMove(impactPosition, knockbackInDuration)
                        .SetEase(Ease.OutCubic));
                    returnAt = knockbackInDuration + hold;
                }
                _hitSequence.Insert(returnAt, knockbackTransform
                    .DOLocalMove(_baseKnockbackLocalPosition, knockbackReturnDuration)
                    .SetEase(Ease.InOutSine));
            }

            _hitSequence.OnComplete(ResetTransformEffects);
            _hitSequence.OnKill(ResetTransformEffectsOnKill);
        }

        public void Dispose()
        {
            _hitSequence?.Kill();
            _hitSequence = null;
            ResetVisualColor();

            ResetWobbleRotation();
            ResetScale();
            ResetKnockbackPosition();
        }

        public void Tick()
        {
            if (_clock == null) return;
            double now = _clock.SimulationTime;
            float delta = (float)Math.Max(0d, now - _lastAnimationTime);
            _lastAnimationTime = now;
            if (_hitSequence != null && _hitSequence.IsActive() && !_hitSequence.IsComplete() && delta > 0f)
                _hitSequence.Goto(Mathf.Min(_hitSequence.Duration(), _hitSequence.Elapsed() + delta), false);
        }

        private void ResolveUnitRenderer()
        {
            if (_ownerTransform == null)
            {
                return;
            }

            if (_unitShapeView == null)
            {
                _unitShapeView = _ownerTransform.GetComponentInChildren<UnitShapeView>(true);
            }

            if (unitRenderer == null && _unitShapeView != null)
            {
                unitRenderer = _unitShapeView.GetComponent<Renderer>();
            }

            if (unitRenderer == null)
            {
                SpriteRenderer[] spriteRenderers = _ownerTransform.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < spriteRenderers.Length; i++)
                {
                    if (spriteRenderers[i] == null || spriteRenderers[i].name == "Weapon")
                    {
                        continue;
                    }

                    unitRenderer = spriteRenderers[i];
                    break;
                }
            }

            if (_unitShapeView == null && unitRenderer != null)
            {
                _unitShapeView = unitRenderer.GetComponent<UnitShapeView>();
            }

            _spriteRenderer = unitRenderer as SpriteRenderer;
            _propertyBlock ??= new MaterialPropertyBlock();
        }

        private void CaptureBaseVisualColors()
        {
            _spriteRenderer = unitRenderer as SpriteRenderer;
            if (_spriteRenderer != null)
            {
                _baseColor = _spriteRenderer.color;
                return;
            }

            if (_unitShapeView != null)
            {
                _baseGlowColor = _unitShapeView.GlowColor;
                _baseCoreColor = _unitShapeView.CoreColor;
                return;
            }

            _baseGlowColor = GetMaterialColor(GlowColorId, Color.white);
            _baseCoreColor = GetMaterialColor(CoreColorId, Color.white);
        }

        private Tween CreateVisualColorTween(float targetBlend, float duration)
        {
            return DOTween.To(
                () => _flashBlend,
                value =>
                {
                    _flashBlend = value;
                    ApplyVisualFlashBlend(value);
                },
                targetBlend,
                duration);
        }

        private void ApplyVisualFlashBlend(float blend)
        {
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.Lerp(_baseColor, flashColor, blend);
                return;
            }

            if (unitRenderer == null)
            {
                return;
            }

            unitRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(GlowColorId, Color.Lerp(_baseGlowColor, flashColor, blend));
            _propertyBlock.SetColor(CoreColorId, Color.Lerp(_baseCoreColor, flashColor, blend));
            unitRenderer.SetPropertyBlock(_propertyBlock);
        }

        private void ResetVisualColor()
        {
            _flashBlend = 0f;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _baseColor;
                return;
            }

            if (unitRenderer == null)
            {
                return;
            }

            unitRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(GlowColorId, _baseGlowColor);
            _propertyBlock.SetColor(CoreColorId, _baseCoreColor);
            unitRenderer.SetPropertyBlock(_propertyBlock);
        }

        private Color GetMaterialColor(int propertyId, Color fallback)
        {
            if (unitRenderer == null || unitRenderer.sharedMaterial == null || !unitRenderer.sharedMaterial.HasProperty(propertyId))
            {
                return fallback;
            }

            return unitRenderer.sharedMaterial.GetColor(propertyId);
        }

        private static bool HasDamage(DamageInstance damageInstance)
        {
            if (damageInstance == null || damageInstance.Damage == null)
            {
                return false;
            }

            foreach (var pair in damageInstance.Damage)
            {
                if (pair.Value > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private int ApplyDamageTypeFlags(GameObject hitEffectInstance, CombatLogDamage visualDamage)
        {
            _spawnedHitEffectsBuffer = hitEffectInstance.GetComponentsInChildren<VisualEffect>(true);
            int dominantBaseDamageType = WeaponDamagePalette.GetDominant(visualDamage);

            for (int i = 0; i < _spawnedHitEffectsBuffer.Length; i++)
            {
                var visualEffect = _spawnedHitEffectsBuffer[i];
                if (visualEffect == null)
                {
                    continue;
                }

                SetDamageFlag(visualEffect, physicalDamageFlag, visualDamage.Physical > 0f);
                SetDamageFlag(visualEffect, fireDamageFlag, visualDamage.Fire > 0f);
                SetDamageFlag(visualEffect, coldDamageFlag, visualDamage.Cold > 0f);
                SetDamageFlag(visualEffect, lightningDamageFlag, visualDamage.Lightning > 0f);
                SetDamageFlag(visualEffect, lightDamageFlag, visualDamage.Light > 0f);
                SetDamageFlag(visualEffect, darknessDamageFlag, visualDamage.Darkness > 0f);
                SetDamageTypeProperty(visualEffect, dominantBaseDamageTypeProperty, dominantBaseDamageType);
            }

            _spawnedShockwavePlayersBuffer = hitEffectInstance.GetComponentsInChildren<ProceduralShockwavePlayer>(true);
            for (int i = 0; i < _spawnedShockwavePlayersBuffer.Length; i++)
            {
                var shockwavePlayer = _spawnedShockwavePlayersBuffer[i];
                if (shockwavePlayer == null)
                {
                    continue;
                }

                shockwavePlayer.SetDominantBaseDamageType(dominantBaseDamageType);
            }
            return dominantBaseDamageType;
        }

        private static void SetDamageFlag(VisualEffect visualEffect, string propertyName, bool value)
        {
            if (visualEffect == null || string.IsNullOrWhiteSpace(propertyName) || !visualEffect.HasBool(propertyName))
            {
                return;
            }

            visualEffect.SetBool(propertyName, value);
        }

        private static void SetDamageTypeProperty(VisualEffect visualEffect, string propertyName, int value)
        {
            if (visualEffect == null || string.IsNullOrWhiteSpace(propertyName) || !visualEffect.HasInt(propertyName))
            {
                return;
            }

            visualEffect.SetInt(propertyName, value);
        }

        private void ResetWobbleRotation()
        {
            if (wobbleTransform == null)
            {
                return;
            }

            wobbleTransform.localRotation = _baseWobbleLocalRotation;
        }

        private void ResetScale()
        {
            if (scaleTransform == null)
            {
                return;
            }

            scaleTransform.localScale = _baseScale;
        }

        private void ResetKnockbackPosition()
        {
            if (knockbackTransform == null)
            {
                return;
            }

            knockbackTransform.localPosition = _baseKnockbackLocalPosition;
        }

        private Vector3 GetKnockbackDirection(DamageInfo damageInfo)
        {
            if (damageInfo?.Owner != null && _ownerTransform != null)
            {
                Vector3 worldDirection = _ownerTransform.position - damageInfo.Owner.transform.position;
                if (knockbackTransform != null && knockbackTransform.parent != null)
                {
                    worldDirection = knockbackTransform.parent.InverseTransformVector(worldDirection);
                }

                Vector2 direction = new Vector2(worldDirection.x, worldDirection.y);
                if (direction.sqrMagnitude > 0.0001f)
                {
                    return new Vector3(direction.normalized.x, direction.normalized.y, 0f);
                }
            }

            Vector2 fallbackDirection = combatDirection.sqrMagnitude > 0.0001f
                ? -combatDirection.normalized
                : Vector2.left;
            return new Vector3(fallbackDirection.x, fallbackDirection.y, 0f);
        }

        private void ResetTransformEffects()
        {
            ResetWobbleRotation();
            ResetScale();
            ResetKnockbackPosition();
            ResetVisualColor();
        }

        private void ResetTransformEffectsOnKill()
        {
            if (_isReplacingHitSequence)
            {
                return;
            }

            ResetTransformEffects();
        }
    }
}
