using UnityEngine;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class ArenaResultAudio : MonoBehaviour
    {
        [SerializeField] private ArenaRound round;
        [SerializeField] private AudioClip won;
        [SerializeField] private AudioClip lost;
        private AudioSource source;
        private bool played;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.ignoreListenerPause = true;
        }

        private void OnEnable() { if (round != null) round.Changed += PlayResult; }
        private void OnDisable() { if (round != null) round.Changed -= PlayResult; }

        private void PlayResult()
        {
            if (played || (round.State != ArenaState.Won && round.State != ArenaState.Lost)) return;
            played = true;
            AudioClip clip = round.State == ArenaState.Won ? won : lost;
            if (clip != null) source.PlayOneShot(clip);
        }
    }
}
