using System;
using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Central place for everything that is saved with PlayerPrefs:
    /// coins, unlocked abilities and the player's settings.
    /// Coins and unlocks survive between levels. When a level is restarted
    /// we restore the snapshot taken when that level started, so the player
    /// cannot "farm" coins by restarting.
    /// </summary>
    public static class GameData
    {
        const string CoinsKey = "MH_Coins";
        const string UnlockMaskKey = "MH_UnlockMask";
        const string LevelStartCoinsKey = "MH_LevelStartCoins";
        const string LevelStartMaskKey = "MH_LevelStartMask";
        const string MusicKey = "MH_MusicVolume";
        const string SfxKey = "MH_SfxVolume";
        const string FullscreenKey = "MH_Fullscreen";

        /// <summary>Raised every time the coin total changes (the HUD listens to it).</summary>
        public static event Action<int> CoinsChanged;

        /// <summary>Raised when an ability is unlocked or the unlocks are reset.</summary>
        public static event Action UnlocksChanged;

        // ---------------- Coins ----------------

        public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);

        public static void AddCoins(int amount)
        {
            SetCoins(Coins + amount);
        }

        /// <summary>Spends coins only if the player has enough. Returns true on success.</summary>
        public static bool TrySpendCoins(int amount)
        {
            if (Coins < amount) return false;
            SetCoins(Coins - amount);
            return true;
        }

        static void SetCoins(int value)
        {
            PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, value));
            PlayerPrefs.Save();
            CoinsChanged?.Invoke(Coins);
        }

        // ---------------- Abilities ----------------
        // Unlocked abilities are stored as a bit mask: bit 0 = SpeedBoost, bit 1 = ExtraLife ...

        static int UnlockMask => PlayerPrefs.GetInt(UnlockMaskKey, 0);

        public static bool IsUnlocked(AbilityType type)
        {
            return (UnlockMask & (1 << (int)type)) != 0;
        }

        public static void Unlock(AbilityType type)
        {
            PlayerPrefs.SetInt(UnlockMaskKey, UnlockMask | (1 << (int)type));
            PlayerPrefs.Save();
            UnlocksChanged?.Invoke();
        }

        // ---------------- Run / level snapshots ----------------

        /// <summary>Called from the main menu: a brand new run starts with 0 coins and no abilities.</summary>
        public static void StartNewRun()
        {
            PlayerPrefs.SetInt(UnlockMaskKey, 0);
            PlayerPrefs.SetInt(LevelStartMaskKey, 0);
            PlayerPrefs.SetInt(LevelStartCoinsKey, 0);
            SetCoins(0);
            UnlocksChanged?.Invoke();
        }

        /// <summary>Remembers coins and unlocks at the moment a level begins.</summary>
        public static void MarkLevelStart()
        {
            PlayerPrefs.SetInt(LevelStartCoinsKey, Coins);
            PlayerPrefs.SetInt(LevelStartMaskKey, UnlockMask);
            PlayerPrefs.Save();
        }

        /// <summary>Used by Restart / Try Again: go back to the state the level started with.</summary>
        public static void RevertToLevelStart()
        {
            PlayerPrefs.SetInt(UnlockMaskKey, PlayerPrefs.GetInt(LevelStartMaskKey, 0));
            SetCoins(PlayerPrefs.GetInt(LevelStartCoinsKey, 0));
            UnlocksChanged?.Invoke();
        }

        // ---------------- Settings ----------------

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, 0.6f);
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, 0.8f);
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
