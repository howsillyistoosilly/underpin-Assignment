using System;
using System.Collections.Generic;
using UnderpinSlot.Data;

namespace UnderpinSlot.Core
{
    /// <summary>
    /// Samples reel outcomes according to each symbol's configured RNG weight.
    /// </summary>
    public sealed class WeightedSymbolSelector
    {
        private readonly IRandomNumberGenerator _rng;
        private readonly IReadOnlyList<SlotSymbolData> _symbols;
        private readonly int _totalWeight;

        public WeightedSymbolSelector(IRandomNumberGenerator rng, IReadOnlyList<SlotSymbolData> symbols)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            if (symbols == null || symbols.Count == 0)
            {
                throw new ArgumentException("Symbol list must contain at least one symbol.", nameof(symbols));
            }

            _symbols = symbols;
            _totalWeight = 0;
            for (int i = 0; i < _symbols.Count; i++)
            {
                if (_symbols[i] == null)
                {
                    throw new ArgumentException($"Symbol at index {i} is null.", nameof(symbols));
                }

                _totalWeight += Math.Max(1, _symbols[i].Weight);
            }
        }

        /// <summary>
        /// Draws a single symbol from the weighted distribution.
        /// </summary>
        public SlotSymbolData SelectNext()
        {
            int roll = _rng.NextInt(0, _totalWeight);
            int cumulative = 0;

            for (int i = 0; i < _symbols.Count; i++)
            {
                cumulative += Math.Max(1, _symbols[i].Weight);
                if (roll < cumulative)
                {
                    return _symbols[i];
                }
            }

            return _symbols[_symbols.Count - 1];
        }

        /// <summary>
        /// Draws an independent outcome for each reel.
        /// </summary>
        public SlotSymbolData[] SelectForReels(int reelCount)
        {
            if (reelCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reelCount), "Reel count must be positive.");
            }

            SlotSymbolData[] results = new SlotSymbolData[reelCount];
            for (int i = 0; i < reelCount; i++)
            {
                results[i] = SelectNext();
            }

            return results;
        }
    }
}
