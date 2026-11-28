using System;
using System.Collections;
using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Player lives. Touching an enemy costs one life: the player returns to
    /// the start of the level and is invincible for a short time (the model
    /// blinks). With zero lives left the level is lost (Game Over).
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] int startingLives = 1;
        [SerializeField] int maxLives = 3;
        [SerializeField] float invincibleDuration = 2f;
        [SerializeField] Renderer[] blinkRenderers;

        /// <summary>Set by the cheat manager.</summary>
        public static bool CheatInvincible;

        public int Lives { get; private set; }
        public int MaxLives => maxLives;
        public bool IsInvincible => invincibleTimeLeft > 0f || CheatInvincible;

        public event Action<int> LivesChanged;

        PlayerController movement;
        float invincibleTimeLeft;

        void Awake()
        {
            movement = GetComponent<PlayerController>();
            Lives = startingLives;
        }

        void Start()
        {
            LivesChanged?.Invoke(Lives);
        }

        void Update()
        {
            if (invincibleTimeLeft > 0f)
            {
                invincibleTimeLeft -= Time.deltaTime;
                if (invincibleTimeLeft <= 0f) SetVisible(true);
            }
        }

        /// <summary>Called by an enemy that touches the player.</summary>
        public void TakeHit()
        {
            if (IsInvincible) return;
            if (LevelManager.Instance != null && !LevelManager.Instance.IsPlaying) return;

            Lives--;
            LivesChanged?.Invoke(Lives);
            AudioManager.Play(SoundId.PlayerHit);
            if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.3f, 0.35f);

            if (Lives <= 0)
            {
                LevelManager.Instance.TriggerGameOver();
                return;
            }

            // Lose a life: back to the spawn point, enemies forget the player.
            movement.Teleport(LevelManager.Instance.SpawnPoint);
            EnemyAI.SendAllBackToPatrol();
            LevelManager.Instance.ShowMessage($"Caught! {Lives} {(Lives == 1 ? "life" : "lives")} left");
            invincibleTimeLeft = invincibleDuration;
            StartCoroutine(Blink());
        }

        /// <summary>Extra Life ability. Returns false if the player already has the maximum.</summary>
        public bool AddLife()
        {
            if (Lives >= maxLives) return false;
            Lives++;
            LivesChanged?.Invoke(Lives);
            return true;
        }

        IEnumerator Blink()
        {
            if (blinkRenderers == null || blinkRenderers.Length == 0) yield break;
            while (invincibleTimeLeft > 0f)
            {
                SetVisible(!blinkRenderers[0].enabled);
                yield return new WaitForSeconds(0.1f);
            }
            SetVisible(true);
        }

        void SetVisible(bool visible)
        {
            foreach (Renderer r in blinkRenderers)
                if (r != null) r.enabled = visible;
        }
    }
}
