using System.Collections.Generic;
using UnityEngine;

namespace UnderpinSlot.Data
{
    /// <summary>
    /// Central configuration asset for the slot machine economy, reel timings, and bonus tuning.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotMachineConfig", menuName = "Underpin Slot/Machine Config")]
    public class SlotMachineConfig : ScriptableObject
    {
        [Header("Symbols")]
        [SerializeField] private List<SlotSymbolData> symbols = new List<SlotSymbolData>();

        [Header("Economy & Bets")]
        [Min(10)]
        [SerializeField] private int startingCredits = 1000;
        [SerializeField] private int[] betOptions = new[] { 10, 50, 100 };

        [Header("Reel Animation")]
        [Tooltip("Base spin duration (seconds) for the first reel before deceleration.")]
        [SerializeField] private float firstReelSpinDuration = 1.15f;
        [Tooltip("Additional spin delay (seconds) per subsequent reel for staggered stops.")]
        [SerializeField] private float reelStopStagger = 0.45f;
        [Tooltip("Deceleration and bounce settle duration (seconds) after target lock.")]
        [SerializeField] private float settleDuration = 0.35f;
        [Tooltip("Peak scrolling speed in symbols per second.")]
        [SerializeField] private float maxScrollSpeedSymbolsPerSec = 18f;
        [Tooltip("Overshoot bounce amount in pixels when a reel snaps into place.")]
        [SerializeField] private float settleOvershootPixels = 16f;

        [Header("Bonus Tuning")]
        [Tooltip("Multiplier applied to wins earned during Free Spins.")]
        [SerializeField] private float freeSpinMultiplier = 2f;
        [Tooltip("Win streak multipliers indexed by consecutive win count (clamped at last).")]
        [SerializeField] private float[] streakMultipliers = new[] { 1f, 1.5f, 2f, 3f };

        public IReadOnlyList<SlotSymbolData> Symbols => symbols;
        public int StartingCredits => startingCredits;
        public int[] BetOptions => betOptions;
        public float FirstReelSpinDuration => firstReelSpinDuration;
        public float ReelStopStagger => reelStopStagger;
        public float SettleDuration => settleDuration;
        public float MaxScrollSpeedSymbolsPerSec => maxScrollSpeedSymbolsPerSec;
        public float SettleOvershootPixels => settleOvershootPixels;
        public float FreeSpinMultiplier => freeSpinMultiplier;
        public float[] StreakMultipliers => streakMultipliers;

        public void SetSymbols(List<SlotSymbolData> configuredSymbols)
        {
            symbols = configuredSymbols ?? new List<SlotSymbolData>();
        }
    }
}
