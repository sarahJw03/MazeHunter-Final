using System;
using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Unlocking and using the four special abilities.
    ///
    /// 1. Unlock: in the shop (key B) the player pays coins. Unlocks are saved
    ///    with PlayerPrefs, so they stay for the next levels.
    /// 2. Use: the player decides when, with keys 1-4. Every ability then has a
    ///    cooldown, so it has to be used at the right moment.
    /// </summary>
    public class AbilitySystem : MonoBehaviour
    {
        [SerializeField] AbilityDefinition[] abilities;   // index 0..3 = hotkeys 1..4
        [SerializeField] PlayerController movement;
        [SerializeField] PlayerHealth health;

        float[] cooldownLeft;
        float[] activeLeft;

        public static bool CheatNoCooldown;

        public AbilityDefinition[] Abilities => abilities;
        public event Action AbilitiesChanged;

        void Awake()
        {
            cooldownLeft = new float[abilities.Length];
            activeLeft = new float[abilities.Length];
        }

        void OnEnable() { GameData.UnlocksChanged += NotifyChanged; }
        void OnDisable() { GameData.UnlocksChanged -= NotifyChanged; }

        void NotifyChanged() { AbilitiesChanged?.Invoke(); }

        void Update()
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (cooldownLeft[i] > 0f) cooldownLeft[i] -= Time.deltaTime;
                if (activeLeft[i] > 0f) activeLeft[i] -= Time.deltaTime;
            }

            if (LevelManager.Instance == null || !LevelManager.Instance.IsPlaying) return;

            for (int i = 0; i < abilities.Length; i++)
                if (GameInput.AbilityPressed(i)) TryUse(i);
        }

        // ---------------- Queries for the HUD and the shop ----------------

        public bool IsUnlocked(int index) => GameData.IsUnlocked(abilities[index].type);

        /// <summary>0 = ready, 1 = just used.</summary>
        public float CooldownProgress(int index)
        {
            float cd = abilities[index].cooldown;
            return cd <= 0f ? 0f : Mathf.Clamp01(cooldownLeft[index] / cd);
        }

        public float CooldownSeconds(int index) => Mathf.Max(0f, cooldownLeft[index]);
        public bool IsEffectActive(int index) => activeLeft[index] > 0f;

        // ---------------- Unlock ----------------

        public bool TryUnlock(int index)
        {
            AbilityDefinition a = abilities[index];
            if (IsUnlocked(index)) return false;

            if (!GameData.TrySpendCoins(a.unlockCost))
            {
                AudioManager.Play(SoundId.Denied);
                Message($"You need {a.unlockCost} coins to unlock {a.displayName}");
                return false;
            }

            GameData.Unlock(a.type);
            AudioManager.Play(SoundId.AbilityUnlock);
            Message($"{a.displayName} unlocked! Press {index + 1} to use it");
            return true;
        }

        // ---------------- Use ----------------

        public void TryUse(int index)
        {
            AbilityDefinition a = abilities[index];

            if (!IsUnlocked(index))
            {
                AudioManager.Play(SoundId.Denied);
                Message($"{a.displayName} is locked. Press B to open the shop ({a.unlockCost} coins)");
                return;
            }
            if (cooldownLeft[index] > 0f && !CheatNoCooldown)
            {
                AudioManager.Play(SoundId.Denied);
                Message($"{a.displayName} is recharging ({Mathf.CeilToInt(cooldownLeft[index])}s)");
                return;
            }

            if (!Execute(a)) return;   // e.g. no enemy in range: no cooldown is spent

            cooldownLeft[index] = a.cooldown;
            activeLeft[index] = a.duration;
            AbilitiesChanged?.Invoke();
        }

        /// <summary>Runs the actual effect. Returns false when it could not be used.</summary>
        bool Execute(AbilityDefinition a)
        {
            switch (a.type)
            {
                case AbilityType.SpeedBoost:
                    movement.ApplySpeedBoost(a.power, a.duration);
                    AudioManager.Play(SoundId.SpeedBoost);
                    Message("Speed Boost!");
                    return true;

                case AbilityType.ExtraLife:
                    if (!health.AddLife())
                    {
                        AudioManager.Play(SoundId.Denied);
                        Message($"Lives are already at the maximum ({health.MaxLives})");
                        return false;
                    }
                    AudioManager.Play(SoundId.ExtraLife);
                    Message("+1 Life!");
                    return true;

                case AbilityType.FreezeEnemies:
                    if (EnemyAI.Active.Count == 0)
                    {
                        Message("There are no enemies to freeze");
                        return false;
                    }
                    // Copy the list first: abilities must not change it while we loop.
                    foreach (EnemyAI enemy in EnemyAI.Active.ToArray()) enemy.Freeze(a.duration);
                    AudioManager.Play(SoundId.Freeze);
                    Message($"Enemies frozen for {a.duration:0} seconds!");
                    return true;

                case AbilityType.EliminateEnemy:
                    EnemyAI target = FindClosestEnemy(a.power);
                    if (target == null)
                    {
                        AudioManager.Play(SoundId.Denied);
                        Message($"No enemy within {a.power:0} metres");
                        return false;
                    }
                    target.Eliminate();
                    AudioManager.Play(SoundId.Eliminate);
                    Message("Enemy eliminated!");
                    return true;
            }
            return false;
        }

        EnemyAI FindClosestEnemy(float maxRange)
        {
            EnemyAI best = null;
            float bestDistance = maxRange;
            foreach (EnemyAI enemy in EnemyAI.Active)
            {
                float d = Vector3.Distance(transform.position, enemy.transform.position);
                if (d <= bestDistance)
                {
                    bestDistance = d;
                    best = enemy;
                }
            }
            return best;
        }

        public void ResetCooldowns()
        {
            for (int i = 0; i < cooldownLeft.Length; i++) cooldownLeft[i] = 0f;
        }

        static void Message(string text)
        {
            if (LevelManager.Instance != null) LevelManager.Instance.ShowMessage(text);
        }
    }
}
