using System;
using UnityEngine;

namespace UnderpinSlot.Bonus
{
    /// <summary>
    /// Manages bonus mechanics: Free Spins (with bonus multiplier) and consecutive Win Streak multipliers.
    /// </summary>
    public sealed class BonusFeatureManager
    {
        private readonly float _freeSpinMultiplier;
        private readonly float[] _streakMultipliers;

        public int FreeSpinsRemaining { get; private set; }
        public int ConsecutiveWins { get; private set; }
        public bool HasFreeSpins => FreeSpinsRemaining > 0;

        public event Action OnBonusStateChanged;

        public BonusFeatureManager(float freeSpinMultiplier, float[] streakMultipliers)
        {
            _freeSpinMultiplier = Mathf.Max(1f, freeSpinMultiplier);
            _streakMultipliers = (streakMultipliers != null && streakMultipliers.Length > 0)
                ? streakMultipliers
                : new[] { 1f, 1.5f, 2f, 3f };
        }

        /// <summary>
        /// Current multiplier from consecutive winning spins (1x on 0 wins, scaling up per streak).
        /// </summary>
        public float CurrentStreakMultiplier
        {
            get
            {
                int index = Mathf.Clamp(ConsecutiveWins, 0, _streakMultipliers.Length - 1);
                return Mathf.Max(1f, _streakMultipliers[index]);
            }
        }

        /// <summary>
        /// Multiplier that applies to the upcoming spin (combines Free Spin bonus and active Streak).
        /// </summary>
        public float GetEffectiveMultiplier(bool isFreeSpin)
        {
            float baseMult = CurrentStreakMultiplier;
            return isFreeSpin ? baseMult * _freeSpinMultiplier : baseMult;
        }

        /// <summary>
        /// Consumes one Free Spin if available and returns true if the spin is free.
        /// </summary>
        public bool TryConsumeFreeSpin()
        {
            if (FreeSpinsRemaining <= 0)
            {
                return false;
            }

            FreeSpinsRemaining--;
            OnBonusStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Updates streak and awards any bonus free spins after spin evaluation.
        /// </summary>
        public void RecordSpinOutcome(bool isWin, int freeSpinsAwarded)
        {
            if (isWin)
            {
                ConsecutiveWins++;
                if (freeSpinsAwarded > 0)
                {
                    FreeSpinsRemaining += freeSpinsAwarded;
                }
            }
            else
            {
                ConsecutiveWins = 0;
            }

            OnBonusStateChanged?.Invoke();
        }

        public void Reset()
        {
            FreeSpinsRemaining = 0;
            ConsecutiveWins = 0;
            OnBonusStateChanged?.Invoke();
        }
    }
}
