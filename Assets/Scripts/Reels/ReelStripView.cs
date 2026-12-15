using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnderpinSlot.Data;

namespace UnderpinSlot.Reels
{
    /// <summary>
    /// Renders and animates a single vertical slot reel inside a RectMask2D viewport.
    /// Uses a 5-slot virtual strip for seamless looping, velocity-matched deceleration,
    /// deterministic target symbol locking, and a mechanical spring overshoot settle.
    /// </summary>
    public class ReelStripView : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] private RectTransform stripContainer;
        [SerializeField] private float symbolStepY = 100f;
        [SerializeField] private float symbolSize = 88f;

        private readonly List<Image> _slots = new List<Image>(5);
        private readonly List<SlotSymbolData> _slotData = new List<SlotSymbolData>(5);
        private IReadOnlyList<SlotSymbolData> _catalog;

        private Coroutine _spinCoroutine;
        private SlotSymbolData _currentCenterSymbol;
        private int _visualCursorOffset;

        public bool IsSpinning { get; private set; }
        public SlotSymbolData CurrentSymbol => _currentCenterSymbol;

        public event Action<ReelStripView> OnSymbolTick;
        public event Action<ReelStripView, SlotSymbolData> OnReelStopped;

        /// <summary>
        /// Builds the 5 recycled symbol Image slots (-2, -1, 0, +1, +2 around center)
        /// and initializes them with symbols from the catalog.
        /// </summary>
        public void Initialize(IReadOnlyList<SlotSymbolData> symbolCatalog, int initialIndex = 0)
        {
            _catalog = symbolCatalog;
            _visualCursorOffset = Mathf.Abs(initialIndex);
            if (stripContainer == null)
            {
                stripContainer = GetComponent<RectTransform>();
            }

            // Clear any pre-existing children if re-initialized.
            for (int i = stripContainer.childCount - 1; i >= 0; i--)
            {
                GameObject child = stripContainer.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    child.SetActive(false);
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }

            _slots.Clear();
            _slotData.Clear();

            for (int i = 0; i < 5; i++)
            {
                GameObject slotObj = new GameObject($"SymbolSlot_{i}", typeof(RectTransform), typeof(Image));
                slotObj.transform.SetParent(stripContainer, false);

                RectTransform rt = slotObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(symbolSize, symbolSize);

                Image img = slotObj.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;

                int dataIndex = (initialIndex + i) % _catalog.Count;
                SlotSymbolData data = _catalog[dataIndex];
                img.sprite = data.Sprite;

                _slots.Add(img);
                _slotData.Add(data);
            }

            // Index 2 is the center slot (offset = 0).
            _currentCenterSymbol = _slotData[2];
            ApplySlotPositions(0f);
        }

        /// <summary>
        /// Begins spinning this reel and guarantees it lands on <paramref name="targetSymbol"/>.
        /// </summary>
        public void StartSpin(
            SlotSymbolData targetSymbol,
            float spinDuration,
            float maxSymbolsPerSecond,
            float settleDuration,
            float overshootPixels,
            Action onTick = null)
        {
            if (IsSpinning && _spinCoroutine != null)
            {
                StopCoroutine(_spinCoroutine);
            }

            _spinCoroutine = StartCoroutine(SpinRoutine(
                targetSymbol,
                spinDuration,
                maxSymbolsPerSecond,
                settleDuration,
                overshootPixels,
                onTick));
        }

        /// <summary>
        /// Plays a subtle win pulse on the center winning symbol.
        /// </summary>
        public void PlayWinPulse()
        {
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(WinPulseRoutine());
            }
        }

        private IEnumerator SpinRoutine(
            SlotSymbolData targetSymbol,
            float spinDuration,
            float maxSymbolsPerSecond,
            float settleDuration,
            float overshootPixels,
            Action onTick)
        {
            IsSpinning = true;

            float peakSpeed = Mathf.Max(4f, maxSymbolsPerSecond) * symbolStepY;
            float accelDuration = 0.16f;
            float elapsed = 0f;
            float subOffset = 0f;
            int visualCursor = _visualCursorOffset % _catalog.Count;

            // Phase 1: Accelerate & cruise while randomizing incoming symbols.
            while (elapsed < spinDuration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                float accelT = Mathf.Clamp01(elapsed / accelDuration);
                float speed = Mathf.Lerp(peakSpeed * 0.2f, peakSpeed, accelT * accelT);

                subOffset += speed * dt;
                while (subOffset >= symbolStepY)
                {
                    subOffset -= symbolStepY;
                    visualCursor = (visualCursor + 1) % _catalog.Count;
                    AdvanceStripDownward(_catalog[visualCursor]);
                    onTick?.Invoke();
                    OnSymbolTick?.Invoke(this);
                }

                ApplySlotPositions(subOffset);
                yield return null;
            }

            // Phase 2: Lock target and decelerate smoothly into exact alignment.
            // Ensure enough steps remain so the target enters cleanly from above the mask.
            int stepsToStop = Mathf.Max(5, Mathf.RoundToInt((peakSpeed * settleDuration) / (2.4f * symbolStepY)));
            float totalRemainingPixels = (stepsToStop * symbolStepY) - subOffset;
            float startSubOffset = subOffset;
            float settleElapsed = 0f;
            int totalStepsConsumed = 0;

            // Center slot is index 2; top recycled slot is index 4 (+2 above center).
            // Therefore the target must be placed at top when (stepsToStop - 2) steps remain-to-enter.
            int injectStepNumber = stepsToStop - 2;

            while (settleElapsed < settleDuration)
            {
                settleElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(settleElapsed / settleDuration);

                // Ease-out cubic with a slight overshoot bounce at the end of travel.
                float eased = EaseOutWithBounce(t, overshootPixels / Mathf.Max(1f, totalRemainingPixels));
                float traveled = eased * totalRemainingPixels;
                float absoluteOffset = startSubOffset + traveled;

                int targetStepCount = Mathf.FloorToInt(absoluteOffset / symbolStepY);
                // Clamp so overshoot past the final resting point does not advance an extra step.
                targetStepCount = Mathf.Clamp(targetStepCount, 0, stepsToStop);

                while (totalStepsConsumed < targetStepCount)
                {
                    totalStepsConsumed++;
                    SlotSymbolData nextSymbol;
                    if (totalStepsConsumed == injectStepNumber)
                    {
                        nextSymbol = targetSymbol;
                    }
                    else
                    {
                        visualCursor = (visualCursor + 1) % _catalog.Count;
                        nextSymbol = _catalog[visualCursor];
                    }

                    AdvanceStripDownward(nextSymbol);
                    onTick?.Invoke();
                    OnSymbolTick?.Invoke(this);
                }

                float localSubOffset = absoluteOffset - (totalStepsConsumed * symbolStepY);
                ApplySlotPositions(localSubOffset);
                yield return null;
            }

            // Ensure exact zero-offset alignment on the locked target symbol.
            while (totalStepsConsumed < stepsToStop)
            {
                totalStepsConsumed++;
                SlotSymbolData nextSymbol = (totalStepsConsumed == injectStepNumber)
                    ? targetSymbol
                    : _catalog[(++visualCursor) % _catalog.Count];
                AdvanceStripDownward(nextSymbol);
            }

            _slotData[2] = targetSymbol;
            _slots[2].sprite = targetSymbol.Sprite;
            _currentCenterSymbol = targetSymbol;
            ApplySlotPositions(0f);

            IsSpinning = false;
            _spinCoroutine = null;
            OnReelStopped?.Invoke(this, targetSymbol);
        }

        /// <summary>
        /// Shifts all 5 slots downward visually (slot[0] drops off bottom, slot[4] enters at top).
        /// </summary>
        private void AdvanceStripDownward(SlotSymbolData newTopSymbol)
        {
            for (int i = 0; i < 4; i++)
            {
                _slotData[i] = _slotData[i + 1];
                _slots[i].sprite = _slotData[i].Sprite;
            }

            _slotData[4] = newTopSymbol;
            _slots[4].sprite = newTopSymbol.Sprite;
        }

        private void ApplySlotPositions(float subOffset)
        {
            // Slot indices: 0 (-2), 1 (-1), 2 (center=0), 3 (+1), 4 (+2)
            for (int i = 0; i < 5; i++)
            {
                int relativeIndex = i - 2;
                float y = (relativeIndex * symbolStepY) - subOffset;
                _slots[i].rectTransform.anchoredPosition = new Vector2(0f, y);
            }
        }

        private static float EaseOutWithBounce(float t, float normalizedOvershoot)
        {
            // Smooth cubic deceleration up to t=0.82, then damped overshoot & settle to 1.0.
            const float split = 0.82f;
            if (t <= split)
            {
                float u = t / split;
                float inv = 1f - u;
                return (1f - inv * inv * inv) * (1f + normalizedOvershoot);
            }

            float settleT = (t - split) / (1f - split);
            float smooth = settleT * settleT * (3f - 2f * settleT);
            return Mathf.Lerp(1f + normalizedOvershoot, 1f, smooth);
        }

        private IEnumerator WinPulseRoutine()
        {
            RectTransform centerRt = _slots[2].rectTransform;
            const float duration = 0.55f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = 1f + 0.16f * Mathf.Sin(t * Mathf.PI * 2f);
                centerRt.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            centerRt.localScale = Vector3.one;
        }
    }
}
