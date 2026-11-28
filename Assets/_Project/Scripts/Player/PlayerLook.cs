using UnityEngine;

namespace ArenaSurvival.Player
{
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerLook : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.08f;
        [SerializeField, Range(0f, 89f)] private float verticalLookLimit = 85f;
        [SerializeField] private bool useArenaPause;

        private PlayerInputReader inputReader;
        private float cameraPitch;

        private void Awake()
        {
            inputReader = GetComponent<PlayerInputReader>();
            if (cameraTransform == null && !useArenaPause)
            {
                Camera existing = GetComponentInChildren<Camera>();
                if (existing != null) cameraTransform = existing.transform;
            }
            if (cameraTransform == null || cameraTransform == transform ||
                !cameraTransform.IsChildOf(transform) || (useArenaPause && cameraTransform.TryGetComponent<Camera>(out _)))
            {
                Debug.LogError("PlayerLook: Camera Transform must be the child AimTarget, not PlayerCamera.", this);
                enabled = false;
                return;
            }

            SetCursorLocked(true);
        }

        private void Update()
        {
            if (!Application.isFocused || Time.timeScale <= 0f) return;
            if (!useArenaPause && inputReader.WasCursorReleasePressed())
            {
                SetCursorLocked(false);
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (inputReader.WasPrimaryButtonPressed()) SetCursorLocked(true);
                return;
            }

            Vector2 delta = inputReader.ReadLookDelta();
            transform.Rotate(Vector3.up, delta.x * mouseSensitivity, Space.Self);
            cameraPitch = Mathf.Clamp(cameraPitch - delta.y * mouseSensitivity, -verticalLookLimit, verticalLookLimit);
            cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SetCursorLocked(false);
        }

        private void OnDisable() => SetCursorLocked(false);

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
