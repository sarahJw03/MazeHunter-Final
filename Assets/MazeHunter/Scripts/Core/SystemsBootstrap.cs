using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Creates the persistent systems (SceneLoader + AudioManager) exactly once,
    /// before the first scene loads. Because of this, any scene can be pressed
    /// Play on in the Editor and the managers still exist, and returning to the
    /// main menu never creates duplicates.
    /// </summary>
    public static class SystemsBootstrap
    {
        const string PrefabPath = "MazeHunterSystems";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CreateSystems()
        {
            if (SceneLoader.Instance != null) return;

            GameObject prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("MazeHunterSystems prefab is missing from a Resources folder.");
                return;
            }

            GameObject systems = Object.Instantiate(prefab);
            systems.name = "MazeHunterSystems";
            Object.DontDestroyOnLoad(systems);

#if !UNITY_EDITOR
            Screen.fullScreen = GameData.Fullscreen;   // apply the saved setting in the built game
#endif
        }
    }
}
