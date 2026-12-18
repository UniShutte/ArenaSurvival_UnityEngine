using UnityEngine;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    public sealed class ArenaProjectile : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float radius = 0.035f;
        [SerializeField, Min(0.1f)] private float lifeSeconds = 2f;
        [SerializeField] private AudioSource impactAudio;
        [SerializeField] private ParticleSystem[] impactVariants;
        [SerializeField] private LineRenderer tracer;

        private Vector3 velocity;
        private int damage;
        private int mask;
        private float remaining;

        public float Radius => radius;

        public void Launch(Vector3 flightVelocity, int hitDamage, int collisionMask)
        {
            velocity = flightVelocity;
            damage = hitDamage;
            mask = collisionMask;
            remaining = lifeSeconds;
            DrawTracer(transform.position, transform.position);
        }

        private void FixedUpdate()
        {
            if (Time.timeScale <= 0f) return;
            float stepTime = Mathf.Min(Time.fixedDeltaTime, remaining);
            if (stepTime <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 start = transform.position;
            float distance = velocity.magnitude * stepTime;
            // Проверяем весь отрезок полёта, чтобы не пропустить тонкую стену.
            if (Physics.SphereCast(start, radius, velocity.normalized, out RaycastHit hit, distance, mask,
                    QueryTriggerInteraction.Ignore))
            {
                enabled = false;
                if (impactAudio != null && impactAudio.clip != null)
                {
                    AudioSource sound = Instantiate(impactAudio, hit.point, Quaternion.identity);
                    sound.Play();
                    Destroy(sound.gameObject, sound.clip.length + 0.2f);
                }
                if (impactVariants != null && impactVariants.Length > 0)
                {
                    ParticleSystem variant = impactVariants[Random.Range(0, impactVariants.Length)];
                    if (variant != null)
                    {
                        Quaternion orientation = Quaternion.LookRotation(hit.normal) *
                            Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.forward);
                        Instantiate(variant, hit.point + hit.normal * 0.015f, orientation).Play();
                    }
                }

                RollingEnemy enemy = hit.collider.GetComponentInParent<RollingEnemy>();
                if (enemy != null) enemy.Health.ApplyDamage(damage);
                Destroy(gameObject);
                return;
            }

            transform.position = start + velocity * stepTime;
            DrawTracer(transform.position, transform.position -
                velocity.normalized * Mathf.Min(velocity.magnitude * (lifeSeconds - remaining + stepTime), 1.35f));
            remaining -= stepTime;
        }

        private void DrawTracer(Vector3 tip, Vector3 tail)
        {
            if (tracer == null) return;
            tracer.SetPosition(0, tip);
            tracer.SetPosition(1, tail);
        }
    }
}
