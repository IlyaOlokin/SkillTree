using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Visual
{
    /// <summary>Briefly separates the existing lock sprite into six pieces when its node unlocks.</summary>
    internal sealed class NodeLockBreakVisual : IDisposable
    {
        private const float Duration = 0.55f;
        private const float FadeDelay = 0.14f;
        private const float CenterMin = 0.36f;
        private const float CenterMax = 0.64f;

        // Two native rectangular sprite crops form each L-shaped arm. All ten crops
        // reconstruct the source exactly, grouped into six independently moving pieces.
        private static readonly Rect[] ArmCrops =
        {
            new(0f, 0.5f, CenterMin, 0.5f),
            new(CenterMin, CenterMax, 0.5f - CenterMin, 1f - CenterMax)
        };
        private static readonly Vector2[] ArmDirections =
        {
            new(-1f, 1f), new(1f, 1f), new(1f, -1f), new(-1f, -1f)
        };

        private readonly SpriteRenderer _source;
        private readonly List<Sprite> _sprites = new(10);
        private GameObject _fragmentRoot;
        private Sequence _sequence;
        private bool _presentationVisible = true;
        private bool _disposed;

        public NodeLockBreakVisual(SpriteRenderer source)
        {
            _source = source;
        }

        public void Play()
        {
            Cancel();
            if (_disposed || !_presentationVisible || _source == null || _source.sprite == null || !_source.enabled)
                return;

            Transform parent = _source.transform.parent;
            GameObject owner = parent != null ? parent.gameObject : _source.gameObject;
            if (!owner.activeInHierarchy)
                return;

            var sourceSprite = _source.sprite;
            Vector2 sourceSize = sourceSprite.bounds.size;
            if (sourceSize.x <= 0f || sourceSize.y <= 0f)
                return;

            _fragmentRoot = new GameObject("Unlock chain fragments");
            _fragmentRoot.layer = _source.gameObject.layer;
            _fragmentRoot.transform.SetParent(parent, false);
            _fragmentRoot.transform.localPosition = _source.transform.localPosition;
            _fragmentRoot.transform.localRotation = _source.transform.localRotation;
            _fragmentRoot.transform.localScale = _source.transform.localScale;

            var properties = new MaterialPropertyBlock();
            _source.GetPropertyBlock(properties);
            Sequence sequence = DOTween.Sequence();
            sequence.Pause();
            _sequence = sequence;
            sequence.SetUpdate(true).SetAutoKill(true).SetLink(owner, LinkBehaviour.KillOnDisable);
            sequence.OnKill(() =>
            {
                if (_sequence != sequence)
                    return;
                _sequence = null;
                ReleaseFragments();
            });

            try
            {
                for (int arm = 0; arm < 4; arm++)
                {
                    Rect[] crops = new Rect[ArmCrops.Length];
                    for (int crop = 0; crop < crops.Length; crop++)
                        crops[crop] = RotateCrop(ArmCrops[crop], arm);

                    Vector2 pivot = RotateAroundCenter(new Vector2(0.25f, 0.75f), arm);
                    Vector2 direction = ArmDirections[arm].normalized;
                    Vector2 travel = direction * 0.22f + Vector2.down * 0.025f;
                    float angle = arm % 2 == 0 ? -24f : 24f;
                    AddFragment(sourceSprite, sourceSize, crops, pivot, travel, angle,
                        "Chain arm " + arm, properties, sequence);
                }

                for (int half = 0; half < 2; half++)
                {
                    float left = half == 0 ? CenterMin : 0.5f;
                    float right = half == 0 ? 0.5f : CenterMax;
                    Rect[] crops = { Rect.MinMaxRect(left, CenterMin, right, CenterMax) };
                    Vector2 pivot = new((left + right) * 0.5f, 0.5f);
                    Vector2 travel = new(half == 0 ? -0.14f : 0.14f, half == 0 ? -0.16f : -0.19f);
                    AddFragment(sourceSprite, sourceSize, crops, pivot, travel,
                        half == 0 ? 20f : -28f, "Lock half " + half, properties, sequence);
                }

                sequence.Play();
            }
            catch
            {
                Cancel();
                throw;
            }
        }

        public void SetPresentationVisible(bool visible)
        {
            _presentationVisible = visible;
            if (!visible)
                Cancel();
        }

        public void Cancel()
        {
            Sequence sequence = _sequence;
            _sequence = null;
            sequence?.Kill(false);
            ReleaseFragments();
        }

        public void Dispose()
        {
            _disposed = true;
            Cancel();
        }

        private void AddFragment(Sprite sourceSprite, Vector2 sourceSize, Rect[] crops,
            Vector2 pivot, Vector2 travel, float angle, string name,
            MaterialPropertyBlock properties, Sequence sequence)
        {
            var piece = new GameObject(name);
            piece.layer = _source.gameObject.layer;
            piece.transform.SetParent(_fragmentRoot.transform, false);
            Vector2 origin = (Vector2)sourceSprite.bounds.min + Vector2.Scale(pivot, sourceSize);
            if (_source.flipX) origin.x = -origin.x;
            if (_source.flipY) origin.y = -origin.y;
            piece.transform.localPosition = origin;
            for (int cropIndex = 0; cropIndex < crops.Length; cropIndex++)
            {
                SpriteRenderer renderer = AddCrop(sourceSprite, sourceSize, crops[cropIndex], origin,
                    piece.transform, name + " crop " + cropIndex, properties);
                sequence.Insert(FadeDelay, renderer.DOFade(0f, Duration - FadeDelay).SetEase(Ease.InQuad));
            }

            if (_source.flipX) travel.x = -travel.x;
            if (_source.flipY) travel.y = -travel.y;
            Vector3 destination = piece.transform.localPosition + (Vector3)Vector2.Scale(travel, sourceSize);
            sequence.Insert(0f, piece.transform.DOLocalMove(destination, Duration).SetEase(Ease.OutCubic));
            sequence.Insert(0f, piece.transform.DOLocalRotate(new Vector3(0f, 0f, angle), Duration).SetEase(Ease.OutCubic));
        }

        private SpriteRenderer AddCrop(Sprite sourceSprite, Vector2 sourceSize, Rect crop,
            Vector2 groupOrigin, Transform parent, string name, MaterialPropertyBlock properties)
        {
            Rect textureRect = sourceSprite.textureRect;
            var pixelRect = new Rect(textureRect.x + crop.x * textureRect.width,
                textureRect.y + crop.y * textureRect.height,
                crop.width * textureRect.width, crop.height * textureRect.height);
            Sprite fragment = Sprite.Create(sourceSprite.texture, pixelRect, new Vector2(0.5f, 0.5f),
                sourceSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            fragment.name = sourceSprite.name + " " + name;
            _sprites.Add(fragment);

            var go = new GameObject(name);
            go.layer = _source.gameObject.layer;
            go.transform.SetParent(parent, false);
            Vector2 center = (Vector2)sourceSprite.bounds.min + Vector2.Scale(crop.center, sourceSize);
            if (_source.flipX) center.x = -center.x;
            if (_source.flipY) center.y = -center.y;
            go.transform.localPosition = center - groupOrigin;
            // Import downscaling can preserve original source bounds. Size each crop
            // against those displayed bounds instead of assuming its PNG pixel density.
            Vector2 expectedSize = Vector2.Scale(crop.size, sourceSize);
            Vector2 importedSize = fragment.bounds.size;
            go.transform.localScale = new Vector3(expectedSize.x / importedSize.x, expectedSize.y / importedSize.y, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = fragment;
            renderer.drawMode = SpriteDrawMode.Simple;
            renderer.sharedMaterial = _source.sharedMaterial;
            renderer.color = _source.color;
            renderer.sortingLayerID = _source.sortingLayerID;
            renderer.sortingOrder = _source.sortingOrder;
            renderer.spriteSortPoint = _source.spriteSortPoint;
            renderer.maskInteraction = _source.maskInteraction;
            renderer.flipX = _source.flipX;
            renderer.flipY = _source.flipY;
            renderer.SetPropertyBlock(properties);
            return renderer;
        }

        private void ReleaseFragments()
        {
            if (_fragmentRoot != null)
            {
                _fragmentRoot.SetActive(false);
                DestroyOwned(_fragmentRoot);
                _fragmentRoot = null;
            }

            for (int i = 0; i < _sprites.Count; i++)
                if (_sprites[i] != null)
                    DestroyOwned(_sprites[i]);
            _sprites.Clear();
        }

        private static Vector2 RotateAroundCenter(Vector2 point, int quarterTurns)
        {
            for (int i = 0; i < quarterTurns; i++)
                point = new Vector2(point.y, 1f - point.x);
            return point;
        }

        private static Rect RotateCrop(Rect crop, int quarterTurns)
        {
            Vector2 first = RotateAroundCenter(crop.min, quarterTurns);
            Vector2 second = RotateAroundCenter(crop.max, quarterTurns);
            return Rect.MinMaxRect(Mathf.Min(first.x, second.x), Mathf.Min(first.y, second.y),
                Mathf.Max(first.x, second.x), Mathf.Max(first.y, second.y));
        }

        private static void DestroyOwned(Object owned)
        {
            if (Application.isPlaying)
                Object.Destroy(owned);
            else
                Object.DestroyImmediate(owned);
        }
    }
}
