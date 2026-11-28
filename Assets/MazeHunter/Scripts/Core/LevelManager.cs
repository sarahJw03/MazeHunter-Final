using System;
using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// The "referee" of one level. It counts keys, opens the exit door when
    /// all keys are collected, and decides when the level is won or lost.
    /// UI scripts listen to its events instead of checking every frame.
    /// </summary>
    [DefaultExecutionOrder(-100)]   // runs before the HUD and menus that listen to it
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("Level")]
        [SerializeField] int levelNumber = 1;
        [Tooltip("Scene loaded after this level. Leave empty on the last level.")]
        [SerializeField] string nextSceneName;

        [Header("References")]
        [SerializeField] ExitDoor exitDoor;
        [SerializeField] Transform playerSpawn;

        public int LevelNumber => levelNumber;
        public bool IsLastLevel => string.IsNullOrEmpty(nextSceneName);
        public int KeysRequired { get; private set; }
        public int KeysCollected { get; private set; }
        public bool AllKeysCollected => KeysCollected >= KeysRequired;
        public Vector3 SpawnPoint => playerSpawn != null ? playerSpawn.position : Vector3.zero;
        public GameState State { get; private set; } = GameState.Playing;
        public bool IsPlaying => State == GameState.Playing;

        public event Action<int, int> KeysChanged;        // collected, required
        public event Action<GameState> StateChanged;
        public event Action<string> MessageShown;

        void Awake()
        {
            Instance = this;
            // Every key placed in the scene must be collected.
            KeysRequired = FindObjectsByType<KeyPickup>().Length;
        }

        void Start()
        {
            Time.timeScale = 1f;
            GameData.MarkLevelStart();          // snapshot for Restart / Try Again
            KeysChanged?.Invoke(KeysCollected, KeysRequired);
            ShowMessage($"Level {levelNumber}: collect all {KeysRequired} keys!");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------------- Keys and door ----------------

        public void CollectKey()
        {
            if (!IsPlaying) return;
            KeysCollected++;
            KeysChanged?.Invoke(KeysCollected, KeysRequired);

            if (AllKeysCollected)
            {
                exitDoor.Open();
                ShowMessage("All keys collected! The exit door is open.");
            }
            else
            {
                ShowMessage($"Key collected ({KeysCollected}/{KeysRequired})");
            }
        }

        /// <summary>Called by the exit trigger behind the door.</summary>
        public void ReachExit()
        {
            if (!IsPlaying || !AllKeysCollected) return;

            if (IsLastLevel)
            {
                AudioManager.Play(SoundId.Victory);
                SetState(GameState.Victory);
            }
            else
            {
                AudioManager.Play(SoundId.LevelComplete);
                SetState(GameState.LevelComplete);
            }
        }

        public void TriggerGameOver()
        {
            if (!IsPlaying) return;
            AudioManager.Play(SoundId.GameOver);
            SetState(GameState.GameOver);
        }

        // ---------------- Pause ----------------

        public void SetPaused(bool paused)
        {
            if (paused && State == GameState.Playing) SetState(GameState.Paused);
            else if (!paused && State == GameState.Paused) SetState(GameState.Playing);
        }

        void SetState(GameState newState)
        {
            State = newState;
            // The world stops for every state except Playing (pause, win and lose screens).
            Time.timeScale = newState == GameState.Playing ? 1f : 0f;
            StateChanged?.Invoke(newState);
        }

        public void ShowMessage(string text)
        {
            MessageShown?.Invoke(text);
        }

        // ---------------- Navigation (called by UI buttons) ----------------

        public void RestartLevel()
        {
            GameData.RevertToLevelStart();
            SceneLoader.Instance.ReloadCurrentScene();
        }

        public void LoadNextLevel()
        {
            if (IsLastLevel) return;
            SceneLoader.Instance.LoadScene(nextSceneName);
        }

        public void PlayAgainFromStart()
        {
            GameData.StartNewRun();
            SceneLoader.Instance.LoadScene(SceneNames.Level1);
        }

        public void GoToMainMenu()
        {
            SceneLoader.Instance.LoadScene(SceneNames.MainMenu);
        }

        /// <summary>Used by the cheat manager to jump straight to the end of the level.</summary>
        public void ForceCompleteLevel()
        {
            while (!AllKeysCollected) CollectKey();
            ReachExit();
        }
    }
}
