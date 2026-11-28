using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Main menu: one main panel and three sub-panels
    /// (How to Play, Settings, Credits). Only one panel is visible at a time.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] GameObject mainPanel;
        [SerializeField] GameObject howToPlayPanel;
        [SerializeField] GameObject settingsPanel;
        [SerializeField] GameObject creditsPanel;

        void Start()
        {
            Time.timeScale = 1f;
            ShowMain();
        }

        void Update()
        {
            // Esc goes back from a sub-panel to the main panel.
            if (GameInput.PausePressed && !mainPanel.activeSelf) ShowMain();
        }

        public void StartGame()
        {
            GameData.StartNewRun();
            SceneLoader.Instance.LoadScene(SceneNames.Level1);
        }

        public void ShowMain() { Show(mainPanel); }
        public void ShowHowToPlay() { Show(howToPlayPanel); }
        public void ShowSettings() { Show(settingsPanel); }
        public void ShowCredits() { Show(creditsPanel); }
        public void ExitGame() { SceneLoader.QuitGame(); }

        void Show(GameObject panel)
        {
            mainPanel.SetActive(panel == mainPanel);
            howToPlayPanel.SetActive(panel == howToPlayPanel);
            settingsPanel.SetActive(panel == settingsPanel);
            creditsPanel.SetActive(panel == creditsPanel);
        }
    }
}
