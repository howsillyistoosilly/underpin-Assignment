using UnderpinSlot.Data;

namespace UnderpinSlot.Core
{
    /// <summary>
    /// Immutable summary of a completed spin evaluation.
    /// </summary>
    public readonly struct SpinResult
    {
        public bool IsWin { get; }
        public bool IsJackpot { get; }
        public bool WasFreeSpin { get; }
        public SlotSymbolData WinningSymbol { get; }
        public int BetAmount { get; }
        public int BasePayout { get; }
        public float TotalMultiplier { get; }
        public int TotalPayout { get; }
        public int FreeSpinsAwarded { get; }

        public SpinResult(
            bool isWin,
            bool isJackpot,
            bool wasFreeSpin,
            SlotSymbolData winningSymbol,
            int betAmount,
            int basePayout,
            float totalMultiplier,
            int totalPayout,
            int freeSpinsAwarded)
        {
            IsWin = isWin;
            IsJackpot = isJackpot;
            WasFreeSpin = wasFreeSpin;
            WinningSymbol = winningSymbol;
            BetAmount = betAmount;
            BasePayout = basePayout;
            TotalMultiplier = totalMultiplier;
            TotalPayout = totalPayout;
            FreeSpinsAwarded = freeSpinsAwarded;
        }
    }
}
