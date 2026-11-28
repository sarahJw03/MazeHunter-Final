using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MazeHunter
{
    /// <summary>
    /// Loads scenes with a fade to black and back. Lives on the persistent
    /// "MazeHunterSystems" object, so only one copy ever exists.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        [SerializeField] CanvasGroup fadeGroup;
        [SerializeField] float fadeDuration = 0.45f;

        bool isLoading;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (fadeGroup != null)
            {
                fadeGroup.alpha = 1f;          // start black and fade in on the first scene
                fadeGroup.blocksRaycasts = false;
            }
        }

        void Start()
        {
            StartCoroutine(Fade(1f, 0f));
        }

        public void LoadScene(string sceneName)
        {
            if (isLoading) return;          // ignore double clicks during a transition
            StartCoroutine(LoadRoutine(sceneName));
        }

        public void ReloadCurrentScene()
        {
            LoadScene(SceneManager.GetActiveScene().name);
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            isLoading = true;
            yield return Fade(fadeGroup != null ? fadeGroup.alpha : 0f, 1f);

            // Always leave pause / slow motion before switching scenes.
            Time.timeScale = 1f;

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone) yield return null;

            yield return Fade(1f, 0f);
            isLoading = false;
        }

        IEnumerator Fade(float from, float to)
        {
            if (fadeGroup == null) yield break;
            fadeGroup.blocksRaycasts = true;   // block clicks while fading
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;   // unscaled: works even when the game is paused
                fadeGroup.alpha = Mathf.Lerp(from, to, t / fadeDuration);
                yield return null;
            }
            fadeGroup.alpha = to;
            fadeGroup.blocksRaycasts = to > 0.5f;
        }

        /// <summary>Quits the built game, or stops Play Mode inside the Unity Editor.</summary>
        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
