using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnderpinSlot.Data;

namespace UnderpinSlot.UI
{
    /// <summary>
    /// Animates the backdrop using the provided halftone gradient texture and
    /// softly drifting, rotating symbol silhouettes that react to wins and jackpots.
    /// </summary>
    public class AnimatedBackgroundController : MonoBehaviour
    {
        [Header("Backdrop Shimmer")]
        [SerializeField] private RawImage scrollingOverlay;
        [SerializeField] private Vector2 uvScrollSpeed = new Vector2(0.018f, 0.025f);
        [SerializeField] private Image baseGradientImage;

        [Header("Floating Symbols")]
        [SerializeField] private RectTransform symbolLayer;
        [SerializeField] private int symbolCount = 12;
        [SerializeField] private float minFloatSpeed = 28f;
        [SerializeField] private float maxFloatSpeed = 62f;
        [SerializeField] private float baseSymbolAlpha = 0.11f;

        private sealed class FloatingItem
        {
            public RectTransform Rect;
            public Image Image;
            public float SpeedY;
            public float SwayPhase;
            public float SwayAmplitude;
            public float SpinSpeed;
            public float BaseScale;
        }

        private readonly List<FloatingItem> _items = new List<FloatingItem>();
        private float _celebrationTimer;
        private float _celebrationDuration;
        private bool _isJackpotBoost;

        private const float HalfWidth = 1040f;
        private const float HalfHeight = 620f;

        /// <summary>
        /// Spawns pooled floating symbol images from the configured symbol catalog.
        /// </summary>
        public void InitializeSymbols(IReadOnlyList<SlotSymbolData> symbols)
        {
            if (symbolLayer == null || symbols == null || symbols.Count == 0)
            {
                return;
            }

            for (int i = symbolLayer.childCount - 1; i >= 0; i--)
            {
                GameObject child = symbolLayer.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }

            _items.Clear();

            for (int i = 0; i < symbolCount; i++)
            {
                SlotSymbolData sym = symbols[i % symbols.Count];
                if (sym == null || sym.Sprite == null)
                {
                    continue;
                }

                GameObject go = new GameObject($"BgSymbol_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(symbolLayer, false);

                RectTransform rt = go.GetComponent<RectTransform>();
                float scale = Mathf.Lerp(0.65f, 1.35f, (i * 0.37f) % 1f);
                rt.sizeDelta = new Vector2(96f, 96f);
                rt.localScale = new Vector3(scale, scale, 1f);

                // Spread evenly across the canvas with deterministic pseudo-random offsets.
                float startX = Mathf.Lerp(-900f, 900f, ((i * 0.6180339f) % 1f));
                float startY = Mathf.Lerp(-540f, 540f, ((i * 0.381966f + 0.15f) % 1f));
                rt.anchoredPosition = new Vector2(startX, startY);
                rt.localRotation = Quaternion.Euler(0f, 0f, (i * 47f) % 360f);

                Image img = go.GetComponent<Image>();
                img.sprite = sym.Sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, baseSymbolAlpha);

                _items.Add(new FloatingItem
                {
                    Rect = rt,
                    Image = img,
                    SpeedY = Mathf.Lerp(minFloatSpeed, maxFloatSpeed, (i * 0.29f) % 1f),
                    SwayPhase = i * 0.9f,
                    SwayAmplitude = 14f + (i % 4) * 6f,
                    SpinSpeed = (i % 2 == 0 ? 1f : -1f) * (10f + (i % 5) * 4f),
                    BaseScale = scale
                });
            }
        }

        /// <summary>
        /// Briefly accelerates and brightens background motion during a win or jackpot.
        /// </summary>
        public void TriggerWinBoost(bool isJackpot)
        {
            _isJackpotBoost = isJackpot;
            _celebrationDuration = isJackpot ? 2.2f : 1.2f;
            _celebrationTimer = _celebrationDuration;
        }

        public void Configure(Image baseBg, RawImage overlay, RectTransform floatingLayer)
        {
            baseGradientImage = baseBg;
            scrollingOverlay = overlay;
            symbolLayer = floatingLayer;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float boostFactor = 1f;
            float alphaBoost = 0f;

            if (_celebrationTimer > 0f)
            {
                _celebrationTimer = Mathf.Max(0f, _celebrationTimer - dt);
                float t = _celebrationTimer / Mathf.Max(0.01f, _celebrationDuration);
                boostFactor = Mathf.Lerp(1f, _isJackpotBoost ? 3.2f : 2.1f, t);
                alphaBoost = (_isJackpotBoost ? 0.16f : 0.09f) * t;
            }

            if (scrollingOverlay != null)
            {
                Rect uv = scrollingOverlay.uvRect;
                uv.x = (uv.x + uvScrollSpeed.x * boostFactor * dt) % 1f;
                uv.y = (uv.y + uvScrollSpeed.y * boostFactor * dt) % 1f;
                scrollingOverlay.uvRect = uv;
            }

            if (baseGradientImage != null)
            {
                float breathe = 0.94f + 0.06f * Mathf.Sin(Time.time * 0.8f);
                baseGradientImage.color = new Color(breathe, breathe, 1f, 1f);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                FloatingItem item = _items[i];
                Vector2 pos = item.Rect.anchoredPosition;
                pos.y += item.SpeedY * boostFactor * dt;
                pos.x += Mathf.Sin(Time.time * 0.7f + item.SwayPhase) * item.SwayAmplitude * dt;

                if (pos.y > HalfHeight)
                {
                    pos.y = -HalfHeight;
                    pos.x = Mathf.Clamp(pos.x, -HalfWidth + 80f, HalfWidth - 80f);
                }

                item.Rect.anchoredPosition = pos;
                item.Rect.Rotate(0f, 0f, item.SpinSpeed * boostFactor * dt);
                item.Image.color = new Color(1f, 1f, 1f, baseSymbolAlpha + alphaBoost);
            }
        }
    }
}
