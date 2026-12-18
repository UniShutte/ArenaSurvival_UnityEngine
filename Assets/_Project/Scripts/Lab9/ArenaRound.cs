using System;
using System.Collections;
using System.Collections.Generic;
using ArenaSurvival.Gameplay.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaSurvival.Lab9
{
    public enum ArenaState { Preparing, Playing, Paused, Won, Lost }

    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class ArenaRound : MonoBehaviour
    {
        [SerializeField] private SignalPanel signalPanel;
        [SerializeField] private RollingEnemy[] enemies;

        private readonly HashSet<RollingEnemy> registered = new();
        private bool lastSignal;
        private bool ownsFreeze;

        public ArenaState State { get; private set; }
        public ArenaPlayer Player { get; private set; }
        public ArenaWeapon Weapon { get; private set; }
        public int RemainingEnemies { get; private set; }
        public bool SignalIsOn => signalPanel != null && signalPanel.IsOn;
        public event Action Changed;

        private IEnumerator Start()
        {
            // Ждём кадр, чтобы PlayerSpawner успел создать игрока в своём Start.
            yield return null;
            Player = FindAnyObjectByType<ArenaPlayer>();
            if (Player == null || !Player.TryGetComponent(out ArenaWeapon weapon) || !weapon.IsReady ||
                signalPanel == null || !signalPanel.isActiveAndEnabled || enemies == null || enemies.Length == 0 ||
                Array.Exists(enemies, enemy => enemy == null || !enemy.isActiveAndEnabled || !enemy.Health.IsAlive ||
                    !registered.Add(enemy)))
            {
                Debug.LogError("ArenaRound: проверьте сигнальную панель, список живых врагов без повторов и настройку игрока с оружием.", this);
                enabled = false;
                yield break;
            }

            Weapon = weapon;
            lastSignal = SignalIsOn;
            RemainingEnemies = registered.Count;
            foreach (RollingEnemy enemy in registered) enemy.Health.Died += OnEnemyDied;
            Player.Health.Changed += Notify;
            Player.Health.Died += OnPlayerDied;
            Weapon.Changed += Notify;
            State = ArenaState.Playing;
            if (!Player.Health.IsAlive) OnPlayerDied();
            else Notify();
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (!Application.isFocused || keys == null ||
                (!keys.escapeKey.wasPressedThisFrame && !keys.mKey.wasPressedThisFrame)) return;
            if (State == ArenaState.Playing) SetState(ArenaState.Paused);
            else if (State == ArenaState.Paused) Resume();
        }

        private void LateUpdate()
        {
            if (State != ArenaState.Playing || lastSignal == SignalIsOn) return;
            lastSignal = SignalIsOn;
            CheckVictory();
        }

        public void Resume()
        {
            if (State == ArenaState.Paused) SetState(ArenaState.Playing);
        }

        private void OnEnemyDied()
        {
            if (State != ArenaState.Playing) return;
            RemainingEnemies--;
            CheckVictory();
        }

        private void CheckVictory()
        {
            if (RemainingEnemies == 0 && SignalIsOn) SetState(ArenaState.Won);
            else Notify();
        }

        private void OnPlayerDied()
        {
            if (State == ArenaState.Playing) SetState(ArenaState.Lost);
        }

        private void SetState(ArenaState value)
        {
            State = value;
            ownsFreeze = value != ArenaState.Playing;
            Time.timeScale = ownsFreeze ? 0f : 1f;
            AudioListener.pause = ownsFreeze;
            Player.SetSuspended(ownsFreeze);
            Notify();
        }

        private void Notify() => Changed?.Invoke();

        private void OnDestroy()
        {
            foreach (RollingEnemy enemy in registered)
                if (enemy != null && enemy.Health != null) enemy.Health.Died -= OnEnemyDied;
            if (Player != null)
            {
                Player.Health.Changed -= Notify;
                Player.Health.Died -= OnPlayerDied;
            }
            if (Weapon != null) Weapon.Changed -= Notify;
            if (!ownsFreeze) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
