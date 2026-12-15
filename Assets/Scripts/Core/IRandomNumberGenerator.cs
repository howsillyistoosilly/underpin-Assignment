namespace UnderpinSlot.Core
{
    /// <summary>
    /// Abstraction for random number generation so production cryptographic RNG
    /// can be swapped with deterministic seeded RNG in automated tests.
    /// </summary>
    public interface IRandomNumberGenerator
    {
        /// <summary>
        /// Returns an integer in [minInclusive, maxExclusive).
        /// </summary>
        int NextInt(int minInclusive, int maxExclusive);
    }
}
