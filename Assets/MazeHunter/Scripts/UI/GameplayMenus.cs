using TMPro;
using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// All menus inside a level: Pause (Esc), Settings, Shop (B),
    /// Level Complete, Game Over and Victory. Buttons call the public methods.
    /// </summary>
    public class GameplayMenus : MonoBehaviour
    {
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject settingsPanel;
        [SerializeField] GameObject shopPanel;
        [SerializeField] GameObject levelCompletePanel;
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] GameObject victoryPanel;
        [SerializeField] TMP_Text levelCompleteText;
        [SerializeField] TMP_Text victoryText;

        LevelManager level;

        void Start()
        {
            level = LevelManager.Instance;
            level.StateChanged += OnStateChanged;
            HideAll();
        }

        void OnDestroy()
        {
            if (level != null) level.StateChanged -= OnStateChanged;
        }

        void Update()
        {
            if (level == null) return;

            if (GameInput.PausePressed)
            {
                if (settingsPanel.activeSelf) CloseSettings();
                else if (shopPanel.activeSelf) CloseShop();
                else if (level.State == GameState.Playing) Pause();
                else if (level.State == GameState.Paused) Resume();
            }
            else if (GameInput.ShopPressed)
            {
                if (shopPanel.activeSelf) CloseShop();
                else if (level.State == GameState.Playing) OpenShop();
            }
        }

        void OnStateChanged(GameState state)
        {
            levelCompletePanel.SetActive(state == GameState.LevelComplete);
            gameOverPanel.SetActive(state == GameState.GameOver);
            victoryPanel.SetActive(state == GameState.Victory);

            if (state == GameState.LevelComplete)
                levelCompleteText.text = $"Level {level.LevelNumber} complete!\nCoins: {GameData.Coins}";
            if (state == GameState.Victory)
                victoryText.text = $"You escaped all three mazes!\nCoins collected: {GameData.Coins}";
        }

        void HideAll()
        {
            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            shopPanel.SetActive(false);
            levelCompletePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            victoryPanel.SetActive(false);
        }

        // ---------------- Button actions ----------------

        public void Pause()
        {
            level.SetPaused(true);
            pausePanel.SetActive(true);
        }

        public void Resume()
        {
            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            level.SetPaused(false);
        }

        public void OpenSettings()
        {
            pausePanel.SetActive(false);
            settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            settingsPanel.SetActive(false);
            pausePanel.SetActive(true);
        }

        public void OpenShop()
        {
            level.SetPaused(true);
            shopPanel.SetActive(true);
        }

        public void CloseShop()
        {
            shopPanel.SetActive(false);
            level.SetPaused(false);
        }

        public void Restart() { level.RestartLevel(); }
        public void NextLevel() { level.LoadNextLevel(); }
        public void PlayAgain() { level.PlayAgainFromStart(); }
        public void MainMenu() { level.GoToMainMenu(); }
        public void ExitGame() { SceneLoader.QuitGame(); }
    }
}
