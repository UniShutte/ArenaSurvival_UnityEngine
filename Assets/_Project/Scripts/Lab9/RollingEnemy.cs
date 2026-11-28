using UnityEngine;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider), typeof(ArenaHealth))]
    public sealed class RollingEnemy : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float aggroRadius = 10f;
        [SerializeField, Min(0.1f)] private float acceleration = 8f;
        [SerializeField, Min(0.1f)] private float maximumSpeed = 3f;
        [SerializeField, Min(1)] private int contactDamage = 10;
        [SerializeField, Min(0.1f)] private float contactInterval = 1f;
        [SerializeField] private float respawnBelowY = -8f;

        private Rigidbody body;
        private SphereCollider shell;
        private ArenaPlayer target;
        private Vector3 home;
        private float attackAt;
        private bool chasing;

        public ArenaHealth Health { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            shell = GetComponent<SphereCollider>();
            Health = GetComponent<ArenaHealth>();
            home = body.position;
        }

        private void OnEnable() => Health.Died += Hide;
        private void OnDisable() => Health.Died -= Hide;

        private void FixedUpdate()
        {
            if (body.position.y < respawnBelowY)
            {
                body.position = home;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                chasing = false;
                return;
            }

            if (target == null) target = FindAnyObjectByType<ArenaPlayer>();
            if (target == null || !target.Health.IsAlive) return;

            Vector3 delta = Vector3.ProjectOnPlane(target.transform.position - body.position, Vector3.up);
            float range = chasing ? aggroRadius * 2f : aggroRadius;
            chasing = delta.sqrMagnitude <= range * range;
            if (!chasing) return;

            Vector3 flat = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
            Vector3 next = Vector3.ClampMagnitude(flat + delta.normalized * acceleration * Time.fixedDeltaTime, maximumSpeed);
            body.AddForce(next - flat, ForceMode.VelocityChange);
        }

        private void OnTriggerStay(Collider other)
        {
            if (!isActiveAndEnabled || !Health.IsAlive || Time.timeScale <= 0f || Time.time < attackAt ||
                !(other is CharacterController controller) || !controller.TryGetComponent(out ArenaPlayer player)) return;

            // Collider.ClosestPoint не поддерживает CharacterController. У обоих корней масштаб 1.
            Vector3 center = controller.transform.TransformPoint(controller.center);
            Vector3 up = controller.transform.up;
            float halfSegment = Mathf.Max(0f, controller.height * 0.5f - controller.radius);
            float height = Mathf.Clamp(Vector3.Dot(body.position - center, up), -halfSegment, halfSegment);
            Vector3 delta = body.position - (center + up * height);
            float touchDistance = shell.radius + controller.radius + controller.skinWidth + 0.03f;
            if (delta.sqrMagnitude > touchDistance * touchDistance) return;

            attackAt = Time.time + contactInterval;
            if (player.Health.ApplyDamage(contactDamage))
                Debug.Log($"Враг нанёс урон. Здоровье: {player.Health.Current}/{player.Health.Maximum}.", player);
        }

        private void Hide() => gameObject.SetActive(false);
    }
}
