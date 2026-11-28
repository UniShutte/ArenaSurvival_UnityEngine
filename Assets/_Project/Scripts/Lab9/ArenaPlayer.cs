using UnityEngine;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArenaHealth), typeof(CharacterController))]
    public sealed class ArenaPlayer : MonoBehaviour
    {
        [SerializeField] private Behaviour[] suspendDuringMenus;

        private bool[] wasEnabled;
        private bool suspended;

        public ArenaHealth Health { get; private set; }

        private void Awake()
        {
            Health = GetComponent<ArenaHealth>();
            suspendDuringMenus ??= System.Array.Empty<Behaviour>();
            wasEnabled = new bool[suspendDuringMenus.Length];
        }

        public void SetSuspended(bool value)
        {
            if (suspended == value) return;
            suspended = value;
            for (int i = 0; i < suspendDuringMenus.Length; i++)
            {
                Behaviour item = suspendDuringMenus[i];
                if (item == null || item == this) continue;
                if (value) wasEnabled[i] = item.enabled;
                item.enabled = !value && wasEnabled[i];
            }

            Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = value;
        }
    }
}
