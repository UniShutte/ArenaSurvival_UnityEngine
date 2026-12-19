using System;
using Cinemachine;
using UnityEngine;

namespace ArenaSurvival.Lab9
{
    /// <summary>Передаёт состояние существующего оружия в Animator его модели.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArenaWeapon))]
    [DefaultExecutionOrder(300)]
    public sealed class ArenaWeaponAnimation : MonoBehaviour
    {
        private static readonly int Aiming = Animator.StringToHash("Aiming");
        private static readonly int Reloading = Animator.StringToHash("Reloading");
        private static readonly int Fire = Animator.StringToHash("Fire");

        [SerializeField] private CinemachineVirtualCamera aimCamera;
        [SerializeField] private Animator[] animators = new Animator[3];

        private ArenaWeapon weapon;

        private void Awake()
        {
            weapon = GetComponent<ArenaWeapon>();
            if (aimCamera == null || animators == null || animators.Length != 3 ||
                Array.Exists(animators, animator => !IsConfigured(animator)))
            {
                Debug.LogError("ArenaWeaponAnimation: назначьте VC_Aim и три Animator с параметрами Aiming, Reloading и Fire.", this);
                enabled = false;
            }
        }

        private static bool IsConfigured(Animator animator)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            AnimatorControllerParameter[] parameters = animator.parameters;
            return Array.Exists(parameters, item => item.nameHash == Aiming && item.type == AnimatorControllerParameterType.Bool) &&
                   Array.Exists(parameters, item => item.nameHash == Reloading && item.type == AnimatorControllerParameterType.Bool) &&
                   Array.Exists(parameters, item => item.nameHash == Fire && item.type == AnimatorControllerParameterType.Trigger);
        }

        private void OnEnable()
        {
            weapon.Fired += OnFired;
            weapon.ReloadStarted += OnReload;
        }

        private void OnDisable()
        {
            if (weapon == null) return;
            weapon.Fired -= OnFired;
            weapon.ReloadStarted -= OnReload;
        }

        private void Update()
        {
            if (!weapon.IsReady) return;
            foreach (Animator animator in animators)
            {
                if (!animator.isActiveAndEnabled) continue;
                // ArenaWeapon выставляет прицеливающейся камере приоритет 20.
                animator.SetBool(Aiming, aimCamera.Priority == 20);
                animator.SetBool(Reloading, weapon.IsReloading);
            }
        }

        private void OnFired(int index)
        {
            // Номер события соответствует порядку оружия в обоих списках.
            Animator animator = animators[index];
            animator.SetBool(Aiming, aimCamera.Priority == 20);
            animator.SetBool(Reloading, false);
            animator.ResetTrigger(Fire);
            animator.SetTrigger(Fire);
        }

        private void OnReload(int index)
        {
            Animator animator = animators[index];
            // Непотраченный Trigger не должен вызвать отдачу после перезарядки.
            animator.ResetTrigger(Fire);
            animator.SetBool(Aiming, false);
            animator.SetBool(Reloading, true);
        }
    }
}
