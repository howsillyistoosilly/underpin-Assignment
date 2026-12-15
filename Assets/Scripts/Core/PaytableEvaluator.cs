using System;
using System.Collections.Generic;
using UnityEngine;
using UnderpinSlot.Data;

namespace UnderpinSlot.Core
{
    /// <summary>
    /// Evaluates stopped reel symbols against the winning rule:
    /// the player wins when all slots land on the exact same symbol.
    /// </summary>
    public sealed class PaytableEvaluator
    {
        /// <summary>
        /// Evaluates a spin outcome and computes payouts including active bonus multipliers.
        /// </summary>
        public SpinResult Evaluate(
            IReadOnlyList<SlotSymbolData> stoppedSymbols,
            int betAmount,
            float activeMultiplier,
            bool wasFreeSpin)
        {
            if (stoppedSymbols == null || stoppedSymbols.Count == 0)
            {
                throw new ArgumentException("Stopped symbols cannot be null or empty.", nameof(stoppedSymbols));
            }

            SlotSymbolData first = stoppedSymbols[0];
            if (first == null)
            {
                return new SpinResult(false, false, wasFreeSpin, null, betAmount, 0, activeMultiplier, 0, 0);
            }

            bool allMatch = true;
            for (int i = 1; i < stoppedSymbols.Count; i++)
            {
                SlotSymbolData current = stoppedSymbols[i];
                if (current == null || !string.Equals(first.SymbolId, current.SymbolId, StringComparison.Ordinal))
                {
                    allMatch = false;
                    break;
                }
            }

            if (!allMatch)
            {
                return new SpinResult(false, false, wasFreeSpin, null, betAmount, 0, activeMultiplier, 0, 0);
            }

            int basePayout = betAmount * first.ThreeOfAKindMultiplier;
            float clampedMultiplier = Mathf.Max(1f, activeMultiplier);
            int totalPayout = Mathf.RoundToInt(basePayout * clampedMultiplier);

            return new SpinResult(
                isWin: true,
                isJackpot: first.IsJackpotSymbol,
                wasFreeSpin: wasFreeSpin,
                winningSymbol: first,
                betAmount: betAmount,
                basePayout: basePayout,
                totalMultiplier: clampedMultiplier,
                totalPayout: totalPayout,
                freeSpinsAwarded: first.FreeSpinsOnWin);
        }
    }
}
