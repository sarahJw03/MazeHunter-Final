using UnityEngine;
using UnityEngine.UI;

namespace MazeHunter
{
    /// <summary>
    /// Settings shared by the main menu and the pause menu:
    /// music volume, effects volume and full screen. Values are saved in PlayerPrefs.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider musicSlider;
        [SerializeField] Slider sfxSlider;
        [SerializeField] Toggle fullscreenToggle;

        void Awake()
        {
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
        }

        void OnEnable()
        {
            // Show the saved values without triggering the listeners.
            musicSlider.SetValueWithoutNotify(GameData.MusicVolume);
            sfxSlider.SetValueWithoutNotify(GameData.SfxVolume);
            fullscreenToggle.SetIsOnWithoutNotify(GameData.Fullscreen);
        }

        void OnMusicChanged(float value)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(value);
            else GameData.MusicVolume = value;
        }

        void OnSfxChanged(float value)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(value);
            else GameData.SfxVolume = value;
        }

        void OnFullscreenChanged(bool value)
        {
            GameData.Fullscreen = value;
            Screen.fullScreen = value;
        }
    }
}
