using UnityEngine;
using UnityEngine.UI;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    public sealed class ArenaMenuSound : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip click;
        private Button[] buttons;
        private Slider[] sliders;
        private float nextTick;

        private void OnEnable()
        {
            if (source == null || click == null) return;
            source.ignoreListenerPause = true;
            buttons = GetComponentsInChildren<Button>(true);
            sliders = GetComponentsInChildren<Slider>(true);
            foreach (Button button in buttons) button.onClick.AddListener(PlayClick);
            foreach (Slider slider in sliders) slider.onValueChanged.AddListener(PlayTick);
        }

        private void OnDisable()
        {
            if (buttons != null)
                foreach (Button button in buttons)
                    if (button != null) button.onClick.RemoveListener(PlayClick);
            if (sliders != null)
                foreach (Slider slider in sliders)
                    if (slider != null) slider.onValueChanged.RemoveListener(PlayTick);
        }

        private void PlayClick() => source.PlayOneShot(click);

        private void PlayTick(float _)
        {
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 0.075f;
            source.PlayOneShot(click, 0.45f);
        }
    }
}
