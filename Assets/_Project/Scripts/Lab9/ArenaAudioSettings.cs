using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    public sealed class ArenaAudioSettings : MonoBehaviour
    {
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private Slider master;
        [SerializeField] private Slider effects;
        [SerializeField] private Slider ambience;
        [SerializeField] private Slider ui;

        private const string Prefix = "ArenaSurvival.Engine.Lab9.Audio.";
        private bool dirty;

        private void Start()
        {
            if (mixer == null || master == null || effects == null || ambience == null)
            {
                Debug.LogError("ArenaAudioSettings: назначьте аудиомикшер и три ползунка громкости.", this);
                return;
            }

            Initialize(master, "MasterVolume");
            Initialize(effects, "EffectsVolume");
            Initialize(ambience, "AmbienceVolume");
            master.onValueChanged.AddListener(SetMaster);
            effects.onValueChanged.AddListener(SetEffects);
            ambience.onValueChanged.AddListener(SetAmbience);
            if (ui != null)
            {
                Initialize(ui, "UiVolume");
                ui.onValueChanged.AddListener(SetUi);
            }
            else Apply("UiVolume", Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "UiVolume", 0.8f)));
        }

        private void Initialize(Slider slider, string parameter)
        {
            float value = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + parameter, 0.8f));
            slider.SetValueWithoutNotify(value);
            Apply(parameter, value);
        }

        private void SetMaster(float value) => Set("MasterVolume", value);
        private void SetEffects(float value) => Set("EffectsVolume", value);
        private void SetAmbience(float value) => Set("AmbienceVolume", value);
        private void SetUi(float value) => Set("UiVolume", value);

        private void Set(string parameter, float value)
        {
            value = Mathf.Clamp01(value);
            if (!Apply(parameter, value)) return;
            PlayerPrefs.SetFloat(Prefix + parameter, value);
            dirty = true;
        }

        private bool Apply(string parameter, float value)
        {
            // Ползунок задаёт линейную громкость, а микшер принимает децибелы.
            float decibels = 20f * Mathf.Log10(Mathf.Max(0.0001f, value));
            if (mixer.SetFloat(parameter, decibels)) return true;
            Debug.LogWarning($"ArenaAudioSettings: добавьте «{parameter}» в список Exposed Parameters аудиомикшера.", this);
            return false;
        }

        public void Save()
        {
            if (!dirty) return;
            PlayerPrefs.Save();
            dirty = false;
        }

        private void OnApplicationFocus(bool focused) { if (!focused) Save(); }
        private void OnApplicationQuit() => Save();

        private void OnDestroy()
        {
            if (master != null) master.onValueChanged.RemoveListener(SetMaster);
            if (effects != null) effects.onValueChanged.RemoveListener(SetEffects);
            if (ambience != null) ambience.onValueChanged.RemoveListener(SetAmbience);
            if (ui != null) ui.onValueChanged.RemoveListener(SetUi);
            Save();
        }
    }
}
