using System.Collections;
using System.Reflection;
using ArenaSurvival.Lab9;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ArenaSurvival.Lab9.Tests
{
    public sealed class ArenaMenuFlowTests
    {
        private const string MasterKey = "ArenaSurvival.Engine.Lab9.Audio.MasterVolume";
        private bool hadMaster;
        private float previousMaster;
        private Keyboard keyboard;

        [UnitySetUp]
        public IEnumerator OpenMenu()
        {
            hadMaster = PlayerPrefs.HasKey(MasterKey);
            previousMaster = PlayerPrefs.GetFloat(MasterKey);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator RestoreSettings()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            ArenaAudioSettings settings = Object.FindAnyObjectByType<ArenaAudioSettings>();
            if (settings != null) settings.Save();
            if (hadMaster) PlayerPrefs.SetFloat(MasterKey, previousMaster);
            else PlayerPrefs.DeleteKey(MasterKey);
            PlayerPrefs.Save();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SettingsReturnToStartAndUpdateMixer()
        {
            Transform canvas = GameObject.Find("Canvas").transform;
            Button start = canvas.Find("StartButton").GetComponent<Button>();
            Button open = canvas.Find("SettingsButton").GetComponent<Button>();
            Transform panel = canvas.Find("SettingsPanel");
            Button back = panel.Find("BackButton").GetComponent<Button>();
            Slider master = panel.Find("MasterSlider").GetComponent<Slider>();
            var settings = canvas.GetComponent<ArenaAudioSettings>();
            var mixer = (AudioMixer)typeof(ArenaAudioSettings)
                .GetField("mixer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(settings);

            Assert.That(start.gameObject.activeSelf, Is.True);
            Assert.That(panel.gameObject.activeSelf, Is.False);
            open.onClick.Invoke();
            Assert.That(panel.gameObject.activeSelf, Is.True);
            Assert.That(start.gameObject.activeSelf, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(master.gameObject));

            master.value = 0.4f;
            Assert.That(PlayerPrefs.GetFloat(MasterKey), Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(mixer.GetFloat("MasterVolume", out float decibels), Is.True);
            Assert.That(decibels, Is.EqualTo(20f * Mathf.Log10(0.4f)).Within(0.01f));

            back.onClick.Invoke();
            Assert.That(panel.gameObject.activeSelf, Is.False);
            Assert.That(start.gameObject.activeSelf, Is.True);
            Assert.That(open.gameObject.activeSelf, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(start.gameObject));

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Transform reopened = GameObject.Find("Canvas").transform.Find("SettingsPanel");
            Assert.That(reopened.Find("MasterSlider").GetComponent<Slider>().value, Is.EqualTo(0.4f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator StartPauseResumeAndReturnToMenu()
        {
            Transform canvas = GameObject.Find("Canvas").transform;
            canvas.Find("StartButton").GetComponent<Button>().onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != "Arena_02" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena_02"));

            ArenaRound round = Object.FindAnyObjectByType<ArenaRound>();
            while (round != null && round.State == ArenaState.Preparing && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(round, Is.Not.Null);
            Assert.That(round.State, Is.EqualTo(ArenaState.Playing));

            typeof(ArenaRound).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(round, new object[] { ArenaState.Paused });
            Transform pause = GameObject.Find("Canvas_Lab9").transform.Find("PausePanel");
            Assert.That(pause.gameObject.activeSelf, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            pause.Find("ContinueButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(round.State, Is.EqualTo(ArenaState.Playing));
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            typeof(ArenaRound).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(round, new object[] { ArenaState.Paused });
            pause.Find("RetryButton").GetComponent<Button>().onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 20f;
            while (round != null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(round == null, Is.True, "Прежний раунд не уничтожен при перезапуске.");
            round = Object.FindAnyObjectByType<ArenaRound>();
            while (round != null && round.State == ArenaState.Preparing && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(round, Is.Not.Null);
            Assert.That(round.State, Is.EqualTo(ArenaState.Playing));
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            typeof(ArenaRound).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(round, new object[] { ArenaState.Paused });
            pause = GameObject.Find("Canvas_Lab9").transform.Find("PausePanel");
            pause.Find("MenuButton").GetComponent<Button>().onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != "MainMenu" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(AudioListener.pause, Is.False);
        }

        [UnityTest]
        public IEnumerator EscapeOpensAndClosesPause()
        {
            GameObject.Find("Canvas").transform.Find("StartButton").GetComponent<Button>().onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != "Arena_02" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Arena_02"));
            ArenaRound round = Object.FindAnyObjectByType<ArenaRound>();
            while (round != null && round.State == ArenaState.Preparing && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(round, Is.Not.Null);
            Assert.That(round.State, Is.EqualTo(ArenaState.Playing));
            if (!Application.isFocused) Assert.Ignore("Проверка клавиатуры требует фокуса приложения.");

            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Assert.That(round.State, Is.EqualTo(ArenaState.Paused));
            Assert.That(Time.timeScale, Is.Zero);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Assert.That(round.State, Is.EqualTo(ArenaState.Playing));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }
    }
}
