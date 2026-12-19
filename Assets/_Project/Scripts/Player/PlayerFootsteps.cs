using UnityEngine;
using UnityEngine.Audio;

namespace ArenaSurvival.Player
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup effects;
        [SerializeField] private AudioClip[] earth;
        [SerializeField] private AudioClip[] stone;
        [SerializeField] private TerrainLayer[] stoneLayers;

        private readonly System.Random random = new();
        private CharacterController controller;
        private AudioSource source;
        private Collider ground;
        private float distance;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = effects;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y > 0.5f) ground = hit.collider;
        }

        private void LateUpdate()
        {
            Collider surface = ground;
            ground = null;
            Vector3 velocity = controller.velocity;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            if (!surface || !controller.isGrounded || speed < 0.1f || Time.timeScale == 0f)
            {
                distance = 0f;
                return;
            }

            bool running = speed > 6f;
            float stride = running ? 2.35f : 2f;
            distance += speed * Time.deltaTime;
            if (distance < stride) return;
            distance %= stride;

            var clips = IsStone(surface) ? stone : earth;
            if (clips == null || clips.Length == 0) return;
            int index = random.Next(clips.Length);
            if (clips[index] == source.clip) index = (index + 1) % clips.Length;
            source.clip = clips[index];
            source.pitch = 0.94f + (float)random.NextDouble() * 0.12f;
            source.volume = running ? 0.85f : 0.65f;
            source.Play();
        }

        private bool IsStone(Collider surface)
        {
            if (surface is not TerrainCollider terrain) return true;
            TerrainData data = terrain.terrainData;
            if (!data || data.alphamapLayers == 0) return false;

            // Sample only the texel under the player, once per step.
            Vector3 point = terrain.transform.InverseTransformPoint(transform.position);
            int x = Mathf.Clamp((int)(point.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp((int)(point.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
            int dominant = 0;
            for (int i = 1; i < weights.GetLength(2); i++)
                if (weights[0, 0, i] > weights[0, 0, dominant]) dominant = i;
            return System.Array.IndexOf(stoneLayers, data.terrainLayers[dominant]) >= 0;
        }
    }
}
