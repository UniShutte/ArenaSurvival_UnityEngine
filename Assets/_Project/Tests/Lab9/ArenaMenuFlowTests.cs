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
        public IEnumerator WeaponClipsMoveOnlyTheVisualBranch()
        {
            yield return SceneManager.LoadSceneAsync("Arena_02");
            yield return null;
            ArenaPlayer player = Object.FindAnyObjectByType<ArenaPlayer>();
            Assert.That(player, Is.Not.Null);

            foreach (string name in new[] { "Pistol", "Rifle", "Shotgun" })
            {
                Transform view = player.transform.Find($"PlayerCamera/{name}View");
                Assert.That(view, Is.Not.Null, name);
                Transform model = view.Find("AnimatedRoot");
                Assert.That(model, Is.Not.Null, name);
                Transform muzzle = model.Find("Muzzle");
                Assert.That(muzzle, Is.Not.Null, name);

                Animator animator = view.GetComponent<Animator>();
                Assert.That(animator, Is.Not.Null, name);
                Assert.That(animator.runtimeAnimatorController, Is.Not.Null, name);
                AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
                Assert.That(clips, Has.Length.EqualTo(5), name);

                Vector3 viewPosition = view.localPosition;
                Quaternion viewRotation = view.localRotation;
                Vector3 muzzlePosition = muzzle.localPosition;
                view.gameObject.SetActive(true);

                foreach (string action in new[] { "Idle", "Aim", "Fire", "FireAim", "Reload" })
                {
                    string clipName = $"{name}_{action}";
                    AnimationClip clip = System.Array.Find(clips, item => item.name == clipName);
                    Assert.That(clip, Is.Not.Null, clipName);
                    Assert.That(clip.events, Is.Empty, clipName);
                    bool pistolAim = clipName == "Pistol_Aim";
                    model.SetLocalPositionAndRotation(Vector3.zero,
                        pistolAim ? Quaternion.Euler(-9f, 0f, 4f) : Quaternion.identity);
                    clip.SampleAnimation(view.gameObject, clip.length * 0.5f);
                    if (pistolAim)
                        Assert.That(Quaternion.Angle(model.localRotation, Quaternion.identity), Is.LessThan(0.1f), clipName);
                    Assert.That(model.localPosition.sqrMagnitude > 0.000001f ||
                        Quaternion.Angle(model.localRotation, Quaternion.identity) > 0.1f, Is.True, clipName);
                    Assert.That(Vector3.Distance(view.localPosition, viewPosition), Is.LessThan(0.0001f), clipName);
                    Assert.That(Quaternion.Angle(view.localRotation, viewRotation), Is.LessThan(0.1f), clipName);
                    Assert.That(Vector3.Distance(muzzle.localPosition, muzzlePosition), Is.LessThan(0.0001f), clipName);
                    if (action == "Reload" && name != "Shotgun")
                    {
                        Transform magazine = model.Find(name == "Pistol"
                            ? "Tactical Pistol/Magazine"
                            : "Assault Rifle/Magazine.001");
                        Assert.That(magazine, Is.Not.Null, clipName);
                        Vector3 duringReload = magazine.localPosition;
                        clip.SampleAnimation(view.gameObject, 0f);
                        Assert.That(Vector3.Distance(magazine.localPosition, duringReload), Is.GreaterThan(0.01f), clipName);
                    }
                }

                view.gameObject.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator HudTracksDamageAndActiveSlot()
        {
            yield return SceneManager.LoadSceneAsync("Arena_02");
            var round = Object.FindAnyObjectByType<ArenaRound>();
            float deadline = Time.realtimeSinceStartup + 20f;
            while (round.State == ArenaState.Preparing && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(round.State, Is.EqualTo(ArenaState.Playing));

            Transform canvas = GameObject.Find("Canvas_Lab9").transform;
            var fill = canvas.Find("HealthCard/HealthTrack/HealthFill").GetComponent<Image>();
            Assert.That(fill.fillAmount, Is.EqualTo(1f));
            ArenaHealth health = round.Player.Health;
            Assert.That(health.ApplyDamage(25), Is.True);
            Assert.That(fill.fillAmount, Is.EqualTo((float)health.Current / health.Maximum).Within(0.001f));
            Assert.That(fill.fillAmount, Is.LessThan(1f));

            var weapon = canvas.Find("LoadoutCard/WeaponIcon").GetComponent<RawImage>();
            var ammo = canvas.Find("LoadoutCard/AmmoIcon").GetComponent<Image>();
            var select = typeof(ArenaWeapon).GetMethod("Select", BindingFlags.Instance | BindingFlags.NonPublic);
            var cartridges = new System.Collections.Generic.HashSet<Sprite>();
            bool hasGraphics = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            for (int slot = 0; slot < 3; slot++)
            {
                select.Invoke(round.Weapon, new object[] { slot });
                Assert.That(weapon.texture, Is.Not.Null);
                Assert.That(ammo.sprite, Is.Not.Null);
                Assert.That(cartridges.Add(ammo.sprite), Is.True);
                if (!hasGraphics) continue;

                Assert.That(weapon.texture, Is.TypeOf<RenderTexture>());
                var stage = GameObject.Find("HUD Weapon Preview Stage").transform;
                var model = stage.Find(round.Weapon.ActiveModel.parent.name);
                Assert.That(model, Is.Not.Null);
                var expected = round.Weapon.ActiveModel.GetComponentsInChildren<MeshRenderer>();
                var actual = model.GetComponentsInChildren<MeshRenderer>();
                Assert.That(actual, Is.Not.Empty);
                Assert.That(actual, Has.Length.EqualTo(expected.Length));
                for (int i = 0; i < actual.Length; i++)
                {
                    Assert.That(actual[i].GetComponent<MeshFilter>().sharedMesh,
                        Is.SameAs(expected[i].GetComponent<MeshFilter>().sharedMesh));
                    Assert.That(actual[i].sharedMaterials, Is.EqualTo(expected[i].sharedMaterials));
                }

                Quaternion before = model.rotation;
                yield return new WaitForSeconds(0.08f);
                Assert.That(Quaternion.Angle(before, model.rotation), Is.GreaterThan(1f));
            }
        }

        [UnityTest]
        public IEnumerator MOpensPauseAndEscapeClosesIt()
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
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.M));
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
