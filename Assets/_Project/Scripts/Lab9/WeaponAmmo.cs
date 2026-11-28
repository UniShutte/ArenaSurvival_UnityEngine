using System;

namespace ArenaSurvival.Lab9
{
    public sealed class WeaponAmmo
    {
        public int Loaded { get; private set; }
        public int Reserve { get; private set; }
        public int Capacity { get; }
        public bool CanReload => Loaded < Capacity && Reserve > 0;

        public WeaponAmmo(int capacity, int reserve)
        {
            Capacity = Math.Max(1, capacity);
            Loaded = Capacity;
            Reserve = Math.Max(0, reserve);
        }

        public bool TrySpend()
        {
            if (Loaded == 0) return false;
            Loaded--;
            return true;
        }

        public int Reload()
        {
            int transfer = Math.Min(Capacity - Loaded, Reserve);
            Loaded += transfer;
            Reserve -= transfer;
            return transfer;
        }
    }
}
