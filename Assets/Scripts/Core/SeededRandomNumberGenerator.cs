using System;

namespace UnderpinSlot.Core
{
    /// <summary>
    /// Deterministic PRNG used for reproducible unit tests and RTP verification.
    /// </summary>
    public sealed class SeededRandomNumberGenerator : IRandomNumberGenerator
    {
        private readonly Random _random;

        public SeededRandomNumberGenerator(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive),
                    "maxExclusive must be greater than minInclusive.");
            }

            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
