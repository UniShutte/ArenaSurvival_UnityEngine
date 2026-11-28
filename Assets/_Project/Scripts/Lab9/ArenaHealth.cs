using System;
using UnityEngine;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    public sealed class ArenaHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximum = 100;

        public int Current { get; private set; }
        public int Maximum => Mathf.Max(1, maximum);
        public bool IsAlive => Current > 0;
        public event Action Changed;
        public event Action Died;

        private void Awake() => Current = Maximum;

        public bool ApplyDamage(int amount)
        {
            if (!IsAlive || amount <= 0) return false;
            Current = Mathf.Max(0, Current - amount);
            Changed?.Invoke();
            if (!IsAlive) Died?.Invoke();
            return true;
        }
    }
}
