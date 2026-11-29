using System;
using UnityEngine;

namespace DreamIsland.Player
{
    /// <summary>
    /// Cozy non-punitive Energy tracker (`DEC-002`: never hard-blocks gameplay; refilled by Food, Resting on chairs, or Sleep).
    /// </summary>
    public sealed class EnergyService
    {
        public const int DefaultMaxEnergy = 100;

        public int MaxEnergy { get; }
        public int CurrentEnergy { get; private set; }
        public float Normalized => MaxEnergy > 0 ? (float)CurrentEnergy / MaxEnergy : 1f;

        public event Action<int, int> EnergyChanged;

        public EnergyService(int maxEnergy = DefaultMaxEnergy, int initialEnergy = DefaultMaxEnergy)
        {
            MaxEnergy = Mathf.Max(10, maxEnergy);
            CurrentEnergy = Mathf.Clamp(initialEnergy, 0, MaxEnergy);
        }

        public bool ConsumeSoft(int amount)
        {
            if (amount <= 0 || CurrentEnergy <= 0)
            {
                return false;
            }

            int next = Mathf.Max(0, CurrentEnergy - amount);
            if (next != CurrentEnergy)
            {
                CurrentEnergy = next;
                EnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
            }
            return true;
        }

        public int Restore(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int prev = CurrentEnergy;
            CurrentEnergy = Mathf.Clamp(CurrentEnergy + amount, 0, MaxEnergy);
            int delta = CurrentEnergy - prev;
            if (delta > 0)
            {
                EnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
            }
            return delta;
        }

        public void RestoreFull()
        {
            CurrentEnergy = MaxEnergy;
            EnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
        }

        public void LoadEnergy(int value)
        {
            CurrentEnergy = Mathf.Clamp(value, 0, MaxEnergy);
            EnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
        }
    }
}
