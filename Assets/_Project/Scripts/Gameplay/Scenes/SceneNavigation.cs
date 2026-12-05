using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Gameplay.Scenes
{
    [DisallowMultipleComponent]
    public sealed class SceneNavigation : MonoBehaviour
    {
        [SerializeField] private string menuScene = "MainMenu";
        [SerializeField] private string arenaScene = "Arena_02";
        [SerializeField] private bool listenForMenuKey;

        private bool isLoading;

        private void Start()
        {
            if (gameObject.scene.name != menuScene) 
                return;

            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (!listenForMenuKey || gameObject.scene.name != arenaScene || !Application.isFocused) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame) ReturnToMenu();
        }

        public void StartGame() => LoadScene(arenaScene);
        public void RestartArena() => LoadScene(arenaScene);
        public void ReturnToMenu() => LoadScene(menuScene);

        private void LoadScene(string sceneName)
        {
            if (isLoading) 
                return;

            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"SceneNavigation: не удалось загрузить сцену «{sceneName}». Проверьте её имя и список сцен активного Build Profile.", this);
                return;
            }

            isLoading = true;
            SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }
    }
}