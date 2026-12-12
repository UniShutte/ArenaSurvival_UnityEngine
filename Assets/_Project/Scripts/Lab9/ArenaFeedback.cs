using System;
using UnityEngine;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArenaWeapon))]
    public sealed class ArenaFeedback : MonoBehaviour
    {
        [Serializable]
        private sealed class Slot
        {
            public AudioClip shot;
            public AudioClip reload;
            public ParticleSystem flash;
        }

        [SerializeField] private AudioSource weaponAudio;
        [SerializeField] private Slot[] slots = new Slot[3];
        private ArenaWeapon weapon;

        private void Awake() => weapon = GetComponent<ArenaWeapon>();

        private void OnEnable()
        {
            weapon.Fired += OnFired;
            weapon.ReloadStarted += OnReload;
        }

        private void OnDisable()
        {
            weapon.Fired -= OnFired;
            weapon.ReloadStarted -= OnReload;
        }

        private Slot GetSlot(int index) => slots != null && index >= 0 && index < slots.Length ? slots[index] : null;

        private void OnFired(int index)
        {
            Slot slot = GetSlot(index);
            if (slot == null) return;
            Play(slot.shot);
            if (slot.flash == null) return;
            slot.flash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            slot.flash.Play();
        }

        private void OnReload(int index) => Play(GetSlot(index)?.reload);

        private void Play(AudioClip clip)
        {
            if (weaponAudio != null && clip != null) weaponAudio.PlayOneShot(clip);
        }
    }
}
