using TMPro;
using UnityEngine;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    public sealed class ArenaHud : MonoBehaviour
    {
        [SerializeField] private ArenaRound round;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text objectivesText;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultTitle;

        private void OnEnable()
        {
            if (round == null || healthText == null || ammoText == null || objectivesText == null ||
                pausePanel == null || resultPanel == null || resultTitle == null ||
                transform.IsChildOf(pausePanel.transform) || transform.IsChildOf(resultPanel.transform))
            {
                Debug.LogError("ArenaHud: заполните все поля и разместите компонент на Canvas, а не внутри панели.", this);
                enabled = false;
                return;
            }

            round.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() { if (round != null) round.Changed -= Refresh; }

        private void Refresh()
        {
            ArenaState state = round.State;
            pausePanel.SetActive(state == ArenaState.Paused);
            bool finished = state == ArenaState.Won || state == ArenaState.Lost;
            resultPanel.SetActive(finished);
            if (finished) resultTitle.text = state == ArenaState.Won ? "Победа" : "Поражение";
            if (round.Player == null || round.Weapon == null) return;

            ArenaHealth health = round.Player.Health;
            ArenaWeapon weapon = round.Weapon;
            healthText.text = $"Здоровье: {health.Current}/{health.Maximum}";
            ammoText.text = $"{weapon.WeaponName}  {weapon.Loaded} / {weapon.Reserve}" +
                (weapon.IsReloading ? "  Перезарядка" : "");
            objectivesText.text = $"Враги: {round.RemainingEnemies}\nСигнал: {(round.SignalIsOn ? "включён" : "выключен")}";
        }
    }
}
