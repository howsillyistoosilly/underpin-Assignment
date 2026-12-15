using System;
using System.Collections.Generic;
using System.Text;
using UnderpinSlot.Data;

namespace UnderpinSlot.Core
{
    /// <summary>
    /// Immutable record of a single completed spin for the Win History log.
    /// </summary>
    public readonly struct SpinHistoryEntry
    {
        public int SpinNumber { get; }
        public int BetAmount { get; }
        public string SymbolsSummary { get; }
        public bool IsWin { get; }
        public bool IsJackpot { get; }
        public bool WasFreeSpin { get; }
        public float Multiplier { get; }
        public int Payout { get; }
        public IReadOnlyList<SlotSymbolData> Symbols { get; }

        public SpinHistoryEntry(
            int spinNumber,
            int betAmount,
            string symbolsSummary,
            bool isWin,
            bool isJackpot,
            bool wasFreeSpin,
            float multiplier,
            int payout,
            IReadOnlyList<SlotSymbolData> symbols = null)
        {
            SpinNumber = spinNumber;
            BetAmount = betAmount;
            SymbolsSummary = symbolsSummary;
            IsWin = isWin;
            IsJackpot = isJackpot;
            WasFreeSpin = wasFreeSpin;
            Multiplier = multiplier;
            Payout = payout;

            if (symbols != null && symbols.Count > 0)
            {
                SlotSymbolData[] copy = new SlotSymbolData[symbols.Count];
                for (int i = 0; i < symbols.Count; i++)
                {
                    copy[i] = symbols[i];
                }

                Symbols = copy;
            }
            else
            {
                Symbols = Array.Empty<SlotSymbolData>();
            }
        }
    }

    /// <summary>
    /// Tracks recent spin outcomes and aggregate session win statistics.
    /// </summary>
    public sealed class SpinHistoryTracker
    {
        private readonly List<SpinHistoryEntry> _entries = new List<SpinHistoryEntry>();
        private readonly int _maxEntries;

        public int TotalSpins { get; private set; }
        public int TotalWins { get; private set; }
        public int TotalWagered { get; private set; }
        public int TotalWon { get; private set; }
        public int BiggestWin { get; private set; }
        public int NetCredits => TotalWon - TotalWagered;
        public float WinRatePercent => TotalSpins > 0 ? (TotalWins * 100f) / TotalSpins : 0f;
        public IReadOnlyList<SpinHistoryEntry> Entries => _entries;

        public SpinHistoryTracker(int maxEntries = 15)
        {
            _maxEntries = Math.Max(1, maxEntries);
        }

        public void RecordSpin(IReadOnlyList<SlotSymbolData> stoppedSymbols, SpinResult result)
        {
            TotalSpins++;
            if (!result.WasFreeSpin)
            {
                TotalWagered += result.BetAmount;
            }

            if (result.IsWin)
            {
                TotalWins++;
                TotalWon += result.TotalPayout;
                if (result.TotalPayout > BiggestWin)
                {
                    BiggestWin = result.TotalPayout;
                }
            }

            StringBuilder symText = new StringBuilder();
            if (stoppedSymbols != null)
            {
                for (int i = 0; i < stoppedSymbols.Count; i++)
                {
                    if (i > 0) symText.Append(" | ");
                    symText.Append(stoppedSymbols[i] != null ? stoppedSymbols[i].DisplayName : "?");
                }
            }

            SpinHistoryEntry entry = new SpinHistoryEntry(
                spinNumber: TotalSpins,
                betAmount: result.BetAmount,
                symbolsSummary: symText.ToString(),
                isWin: result.IsWin,
                isJackpot: result.IsJackpot,
                wasFreeSpin: result.WasFreeSpin,
                multiplier: result.TotalMultiplier,
                payout: result.TotalPayout,
                symbols: stoppedSymbols);

            // Insert newest first for easy top-down display.
            _entries.Insert(0, entry);
            if (_entries.Count > _maxEntries)
            {
                _entries.RemoveAt(_entries.Count - 1);
            }
        }

        public void Clear()
        {
            _entries.Clear();
            TotalSpins = 0;
            TotalWins = 0;
            TotalWagered = 0;
            TotalWon = 0;
            BiggestWin = 0;
        }

        public string BuildFormattedReport(int maxRowsToShow = 8)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"SESSION STATS:  Spins: {TotalSpins}   |   Wins: {TotalWins}   |   Best Win: {BiggestWin:N0}G");
            sb.AppendLine();

            if (_entries.Count == 0)
            {
                sb.Append("No spins recorded yet. Pull the lever or press SPIN to start!");
                return sb.ToString();
            }

            int count = Math.Min(maxRowsToShow, _entries.Count);
            sb.AppendLine($"RECENT SPINS (Latest {count}):");
            for (int i = 0; i < count; i++)
            {
                SpinHistoryEntry e = _entries[i];
                string tag = e.WasFreeSpin ? "FREE" : $"{e.BetAmount}G";
                string outcome = e.IsWin
                    ? (e.IsJackpot ? $"JACKPOT +{e.Payout:N0}G!" : $"WIN +{e.Payout:N0}G ({e.Multiplier:0.#}x)")
                    : "No win";
                sb.AppendLine($"  #{e.SpinNumber:00} [{tag}]  {e.SymbolsSummary}  —  {outcome}");
            }

            return sb.ToString().TrimEnd();
        }
    }
}
