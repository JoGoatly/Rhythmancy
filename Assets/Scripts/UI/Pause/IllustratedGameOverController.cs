using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RhythmWitchClone.UI.MainMenu;

namespace RhythmWitchClone.UI.Pause
{
    public sealed class IllustratedGameOverController : MonoBehaviour
    {
        public Button retryButton;
        public Button mainMenuButton;
        public Button quitButton;
        private string _retryScene;
        private string _menuScene;
        private bool _leaving;

        public static bool Show(string retryScene, string menuScene)
        {
            var prefab = Resources.Load<GameObject>("IllustratedGameOver");
            if (prefab == null) return false;
            var menu = Instantiate(prefab).GetComponent<IllustratedGameOverController>();
            menu._retryScene = retryScene;
            menu._menuScene = menuScene;
            menu.retryButton.Select();
            menu.retryButton.GetComponent<MenuDestinationPreview>().Show();
            return true;
        }
        private void Awake()
        {
            retryButton.onClick.AddListener(() => Leave(_retryScene));
            mainMenuButton.onClick.AddListener(() => Leave(_menuScene));
            quitButton.onClick.AddListener(Quit);
        }
        private void Leave(string scene)
        {
            if (_leaving || string.IsNullOrEmpty(scene)) return;
            _leaving = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene, LoadSceneMode.Single);
        }
        private void Quit()
        {
            if (_leaving) return;
            _leaving = true;
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
