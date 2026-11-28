using System.Collections;
using TMPro;
using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Heads-up display: coins, keys, level number, lives, objective,
    /// ability slots and short pop-up messages. It reacts to events from
    /// GameData, LevelManager and PlayerHealth, so it never searches the scene.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] TMP_Text coinsText;
        [SerializeField] TMP_Text keysText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text livesText;
        [SerializeField] TMP_Text objectiveText;
        [SerializeField] TMP_Text messageText;
        [SerializeField] CanvasGroup messageGroup;
        [SerializeField] AbilitySlotUI[] abilitySlots;

        [SerializeField] PlayerHealth playerHealth;
        [SerializeField] AbilitySystem abilitySystem;

        Coroutine messageRoutine;

        void OnEnable()
        {
            GameData.CoinsChanged += UpdateCoins;
            playerHealth.LivesChanged += UpdateLives;
            if (LevelManager.Instance != null) Subscribe(LevelManager.Instance);
        }

        void Start()
        {
            // LevelManager.Awake has run by now, so subscribe here if OnEnable was too early.
            if (!subscribed && LevelManager.Instance != null) Subscribe(LevelManager.Instance);

            levelText.text = $"Level {LevelManager.Instance.LevelNumber}";
            UpdateCoins(GameData.Coins);
            UpdateLives(playerHealth.Lives);
            UpdateKeys(LevelManager.Instance.KeysCollected, LevelManager.Instance.KeysRequired);
            messageGroup.alpha = 0f;

            for (int i = 0; i < abilitySlots.Length; i++)
                abilitySlots[i].Setup(abilitySystem.Abilities[i], i);
        }

        bool subscribed;

        void Subscribe(LevelManager level)
        {
            if (subscribed) return;
            level.KeysChanged += UpdateKeys;
            level.MessageShown += ShowMessage;
            level.StateChanged += OnStateChanged;
            subscribed = true;
        }

        void OnDisable()
        {
            GameData.CoinsChanged -= UpdateCoins;
            playerHealth.LivesChanged -= UpdateLives;
            if (subscribed && LevelManager.Instance != null)
            {
                LevelManager.Instance.KeysChanged -= UpdateKeys;
                LevelManager.Instance.MessageShown -= ShowMessage;
                LevelManager.Instance.StateChanged -= OnStateChanged;
            }
            subscribed = false;
        }

        void Update()
        {
            // Four small icons, refreshed every frame for the cooldown animation.
            for (int i = 0; i < abilitySlots.Length; i++)
            {
                abilitySlots[i].Refresh(abilitySystem.IsUnlocked(i), abilitySystem.CooldownProgress(i),
                    abilitySystem.CooldownSeconds(i), abilitySystem.IsEffectActive(i));
            }
        }

        void UpdateCoins(int coins) { coinsText.text = coins.ToString(); }

        void UpdateLives(int lives) { livesText.text = $"x {Mathf.Max(0, lives)}"; }

        void UpdateKeys(int collected, int required)
        {
            keysText.text = $"{collected} / {required}";
            objectiveText.text = collected >= required
                ? "The door is open! Reach the EXIT"
                : "Collect all keys to open the door";
        }

        /// <summary>Hide the pop-up message when a win / lose window opens.</summary>
        void OnStateChanged(GameState state)
        {
            if (state == GameState.LevelComplete || state == GameState.GameOver || state == GameState.Victory)
            {
                if (messageRoutine != null) StopCoroutine(messageRoutine);
                messageGroup.alpha = 0f;
            }
        }

        void ShowMessage(string text)
        {
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageRoutine(text));
        }

        IEnumerator MessageRoutine(string text)
        {
            messageText.text = text;
            messageGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(2.2f);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                messageGroup.alpha = 1f - t / 0.4f;
                yield return null;
            }
            messageGroup.alpha = 0f;
        }
    }
}
