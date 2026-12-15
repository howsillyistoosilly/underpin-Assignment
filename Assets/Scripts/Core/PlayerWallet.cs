using System;

namespace UnderpinSlot.Core
{
    /// <summary>
    /// Encapsulates player credit state, wager validation, and payout accounting.
    /// </summary>
    public sealed class PlayerWallet
    {
        public int Balance { get; private set; }

        public event Action<int> OnBalanceChanged;

        public PlayerWallet(int initialBalance)
        {
            Balance = Math.Max(0, initialBalance);
        }

        public bool CanAfford(int amount)
        {
            return amount > 0 && Balance >= amount;
        }

        public bool TryDeduct(int amount)
        {
            if (!CanAfford(amount))
            {
                return false;
            }

            Balance -= amount;
            OnBalanceChanged?.Invoke(Balance);
            return true;
        }

        public void AddCredits(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Balance += amount;
            OnBalanceChanged?.Invoke(Balance);
        }

        public void Reset(int newBalance)
        {
            Balance = Math.Max(0, newBalance);
            OnBalanceChanged?.Invoke(Balance);
        }
    }
}
