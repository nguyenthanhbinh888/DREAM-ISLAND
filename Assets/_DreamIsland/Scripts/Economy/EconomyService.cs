using System;

namespace DreamIsland.Economy
{
    /// <summary>
    /// Pure domain Gold wallet enforcing non-negative balances and post-commit CurrencyChanged events.
    /// </summary>
    public sealed class EconomyService
    {
        public const int DefaultStartingGold = 50;

        public int Gold { get; private set; }

        public event Action<int> CurrencyChanged;

        public EconomyService(int initialGold = DefaultStartingGold)
        {
            Gold = Math.Max(0, initialGold);
        }

        public bool CanAfford(int amount)
        {
            return amount >= 0 && Gold >= amount;
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0 || Gold < amount)
            {
                return false;
            }

            Gold -= amount;
            CurrencyChanged?.Invoke(Gold);
            return true;
        }

        public bool TryAddGold(int amount)
        {
            if (amount <= 0)
            {
                return false;
            }

            long next = (long)Gold + amount;
            Gold = next >= int.MaxValue ? int.MaxValue : (int)next;
            CurrencyChanged?.Invoke(Gold);
            return true;
        }

        public void LoadGold(int savedGold)
        {
            int next = Math.Max(0, savedGold);
            Gold = next;
            CurrencyChanged?.Invoke(Gold);
        }
    }
}
