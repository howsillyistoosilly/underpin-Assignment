using System;
using System.Security.Cryptography;

namespace UnderpinSlot.Core
{
    /// <summary>
    /// Unbiased cryptographic RNG using System.Security.Cryptography.RandomNumberGenerator
    /// with rejection sampling to eliminate modulo bias.
    /// </summary>
    public sealed class CryptoRandomNumberGenerator : IRandomNumberGenerator, IDisposable
    {
        private readonly RandomNumberGenerator _rng = RandomNumberGenerator.Create();

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive),
                    "maxExclusive must be greater than minInclusive.");
            }

            uint range = (uint)(maxExclusive - minInclusive);
            if (range == 1)
            {
                return minInclusive;
            }

            // Rejection sampling ensures uniform distribution across [0, range).
            uint maxValid = uint.MaxValue - (uint.MaxValue % range);
            byte[] buffer = new byte[4];
            uint sample;
            do
            {
                _rng.GetBytes(buffer);
                sample = BitConverter.ToUInt32(buffer, 0);
            }
            while (sample >= maxValid);

            return (int)(minInclusive + (sample % range));
        }

        public void Dispose()
        {
            _rng.Dispose();
        }
    }
}
