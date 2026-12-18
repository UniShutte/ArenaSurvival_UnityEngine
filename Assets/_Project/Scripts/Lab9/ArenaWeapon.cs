using System;
using Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class ArenaWeapon : MonoBehaviour
    {
        [Serializable]
        private sealed class Slot
        {
            public ArenaWeaponData data;
            public GameObject view;
            public Transform muzzle;
            [NonSerialized] public WeaponAmmo ammo;
            [NonSerialized] public float readyAt;
        }

        [SerializeField] private Camera viewCamera;
        [SerializeField] private CinemachineVirtualCamera aimCamera;
        [SerializeField] private Slot[] slots = new Slot[3];
        [SerializeField, Min(1f)] private float maximumAimDistance = 60f;

        private int current;
        private int shotMask;
        private float reloadEnd;
        private bool requireRelease = true;
        private Slot Current => slots[current];

        public bool IsReady { get; private set; }
        public bool IsReloading { get; private set; }
        public ArenaWeaponData ActiveWeapon => IsReady ? Current.data : null;
        public Transform ActiveModel => IsReady ? Current.view.transform.Find("AnimatedRoot") : null;
        public string WeaponName => ActiveWeapon != null ? ActiveWeapon.displayName : "-";
        public int Loaded => IsReady ? Current.ammo.Loaded : 0;
        public int Reserve => IsReady ? Current.ammo.Reserve : 0;
        public event Action Changed;
        public event Action<int> Fired;
        public event Action<int> ReloadStarted;

        private void Awake()
        {
            int player = LayerMask.NameToLayer("Player");
            if (viewCamera == null || aimCamera == null || player < 0 || slots == null || slots.Length != 3 ||
                Array.Exists(slots, slot => slot == null || slot.view == null || slot.muzzle == null ||
                    slot.data == null || slot.data.projectilePrefab == null || slot.data.roundsPerMinute <= 0f))
            {
                Debug.LogError("ArenaWeapon: проверьте слой Player, назначьте обе камеры и заполните три слота оружия.", this);
                enabled = false;
                return;
            }

            shotMask = Physics.DefaultRaycastLayers & ~(1 << player);
            // Каждый слот хранит собственный магазин и резерв.
            foreach (Slot slot in slots) slot.ammo = new WeaponAmmo(slot.data.magazineSize, slot.data.startingReserve);
            IsReady = true;
            Select(0);
        }

        private void Update()
        {
            if (!IsReady || Time.timeScale <= 0f || !Application.isFocused || Cursor.lockState != CursorLockMode.Locked)
            {
                ReleaseInput();
                return;
            }

            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame && current != 0) Select(0);
                else if (keys.digit2Key.wasPressedThisFrame && current != 1) Select(1);
                else if (keys.digit3Key.wasPressedThisFrame && current != 2) Select(2);
            }

            if (IsReloading && Time.time >= reloadEnd)
            {
                IsReloading = false;
                Current.ammo.Reload();
                Changed?.Invoke();
            }

            if (keys != null && keys.rKey.wasPressedThisFrame && !IsReloading && Current.ammo.CanReload)
            {
                IsReloading = true;
                reloadEnd = Time.time + Mathf.Max(0.1f, Current.data.reloadSeconds);
                ReloadStarted?.Invoke(current);
                Changed?.Invoke();
            }

            Mouse mouse = Mouse.current;
            aimCamera.Priority = !IsReloading && mouse != null && mouse.rightButton.isPressed ? 20 : 0;
        }

        private void LateUpdate()
        {
            if (!IsReady || Time.timeScale <= 0f || !Application.isFocused || Cursor.lockState != CursorLockMode.Locked) return;
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            if (!mouse.leftButton.isPressed)
            {
                requireRelease = false;
                return;
            }

            if (!requireRelease && !IsReloading && Loaded > 0 && Time.time >= Current.readyAt &&
                (Current.data.automatic || mouse.leftButton.wasPressedThisFrame)) Fire();
        }

        private void Select(int index)
        {
            current = index;
            IsReloading = false;
            for (int i = 0; i < slots.Length; i++) slots[i].view.SetActive(i == current);
            Changed?.Invoke();
        }

        private void Fire()
        {
            ArenaWeaponData data = Current.data;
            Vector3 muzzle = Current.muzzle.position;
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            Vector3 point = Physics.Raycast(ray, out RaycastHit hit, maximumAimDistance, shotMask,
                QueryTriggerInteraction.Ignore) ? hit.point : ray.GetPoint(maximumAimDistance);
            Vector3 direction = point - muzzle;
            if (Vector3.Dot(direction, ray.direction) <= 0f ||
                Physics.Linecast(viewCamera.transform.position, muzzle, shotMask, QueryTriggerInteraction.Ignore) ||
                Physics.CheckSphere(muzzle, data.projectilePrefab.Radius, shotMask, QueryTriggerInteraction.Ignore) ||
                !Current.ammo.TrySpend()) return;

            Quaternion basis = Quaternion.LookRotation(direction);
            Current.readyAt = Time.time + 60f / data.roundsPerMinute;
            float cone = Mathf.Tan(data.spreadDegrees * Mathf.Deg2Rad);
            for (int i = 0; i < data.pellets; i++)
            {
                Vector2 spread = UnityEngine.Random.insideUnitCircle * cone;
                Vector3 flight = (basis * new Vector3(spread.x, spread.y, 1f)).normalized;
                ArenaProjectile projectile = Instantiate(data.projectilePrefab, muzzle, Quaternion.LookRotation(flight));
                projectile.Launch(flight * data.projectileSpeed, data.damage, shotMask);
            }

            Fired?.Invoke(current);
            Changed?.Invoke();
        }

        private void ReleaseInput()
        {
            requireRelease = true;
            if (aimCamera != null) aimCamera.Priority = 0;
        }

        private void OnDisable() => ReleaseInput();
        private void OnApplicationFocus(bool focused) { if (!focused) ReleaseInput(); }
    }
}
