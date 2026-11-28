// The whole cheat manager exists only in the Unity Editor and in Development
// Builds. In a normal release build this file compiles to nothing.
// The course requires exactly this directive; Unity 6.6 marks DEVELOPMENT_BUILD
// as "deprecated" (warning UAC0009) but it still works, so that warning is muted here.
#pragma warning disable UAC0009
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Testing tool. Press F1 during a level to open a small window with
    /// shortcuts: coins, unlock abilities, keys, skip level, freeze enemies,
    /// invincibility and more. It creates itself, so no scene needs it.
    /// </summary>
    public class CheatManager : MonoBehaviour
    {
        bool visible;
        Rect window = new Rect(20, 120, 260, 420);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            GameObject go = new GameObject("CheatManager (Editor/Dev only)");
            go.AddComponent<CheatManager>();
            DontDestroyOnLoad(go);
        }

        void Update()
        {
            if (GameInput.CheatMenuPressed) visible = !visible;
        }

        void OnGUI()
        {
            if (!visible) return;
            window = GUI.Window(4242, window, DrawWindow, "Cheat Manager (F1)");
        }

        void DrawWindow(int id)
        {
            LevelManager level = LevelManager.Instance;
            GUILayout.Label(level != null ? $"Level {level.LevelNumber} - {level.State}" : "Not in a level");

            if (GUILayout.Button("+50 coins")) GameData.AddCoins(50);

            if (GUILayout.Button("Unlock all abilities"))
            {
                GameData.Unlock(AbilityType.SpeedBoost);
                GameData.Unlock(AbilityType.ExtraLife);
                GameData.Unlock(AbilityType.FreezeEnemies);
                GameData.Unlock(AbilityType.EliminateEnemy);
            }

            AbilitySystem.CheatNoCooldown = GUILayout.Toggle(AbilitySystem.CheatNoCooldown, " No ability cooldowns");
            PlayerHealth.CheatInvincible = GUILayout.Toggle(PlayerHealth.CheatInvincible, " Invincible (enemies ignore you)");

            GUI.enabled = level != null && level.IsPlaying;

            if (GUILayout.Button("Collect all keys"))
                while (!level.AllKeysCollected) level.CollectKey();

            if (GUILayout.Button("Teleport to exit door"))
            {
                ExitDoor door = FindAnyObjectByType<ExitDoor>();
                PlayerController player = FindAnyObjectByType<PlayerController>();
                if (door != null && player != null) player.Teleport(door.transform.position - door.transform.forward * 2f);
            }

            if (GUILayout.Button("Freeze all enemies (10s)"))
                foreach (EnemyAI e in EnemyAI.Active.ToArray()) e.Freeze(10f);

            if (GUILayout.Button("+1 life"))
                FindAnyObjectByType<PlayerHealth>()?.AddLife();

            if (GUILayout.Button("Skip level (win)")) level.ForceCompleteLevel();

            if (GUILayout.Button("Lose (Game Over)")) level.TriggerGameOver();

            GUI.enabled = true;

            if (GUILayout.Button("Reset saved data")) GameData.StartNewRun();

            GUI.DragWindow();
        }
    }
}
#endif
