using UnityEngine;
using UnityEngine.Audio;

namespace MazeHunter
{
    /// <summary>
    /// Plays music and sound effects through an Audio Mixer with two groups
    /// (Music and SFX). The volumes from the Settings menu are applied to the
    /// mixer's exposed parameters. Sound effects use a small fixed set of
    /// AudioSources that are reused, so no objects are created at runtime.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] SoundLibrary library;
        [SerializeField] AudioMixer mixer;
        [SerializeField] AudioMixerGroup musicGroup;
        [SerializeField] AudioMixerGroup sfxGroup;
        [SerializeField] int sfxVoices = 8;

        const string MusicParam = "MusicVolume";
        const string SfxParam = "SfxVolume";

        AudioSource musicSource;
        AudioSource[] voices;
        int nextVoice;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.outputAudioMixerGroup = musicGroup;

            voices = new AudioSource[sfxVoices];
            for (int i = 0; i < sfxVoices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].outputAudioMixerGroup = sfxGroup;
            }
        }

        void Start()
        {
            // Mixer values must be set in Start (setting them in Awake is ignored by Unity).
            ApplyVolumes();
            if (library != null && library.music != null)
            {
                musicSource.clip = library.music;
                musicSource.Play();
            }
        }

        /// <summary>Static shortcut so gameplay code can simply call AudioManager.Play(SoundId.Coin).</summary>
        public static void Play(SoundId id)
        {
            if (Instance != null) Instance.PlaySfx(id);
        }

        public void PlaySfx(SoundId id)
        {
            if (id == SoundId.None || library == null) return;
            if (!library.TryGet(id, out SoundLibrary.Entry entry)) return;

            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;   // round robin over the reused sources
            voice.pitch = Random.Range(0.96f, 1.04f);       // tiny variation so repeats sound less robotic
            voice.PlayOneShot(entry.clip, entry.volume <= 0f ? 1f : entry.volume);
        }

        public void SetMusicVolume(float value)
        {
            GameData.MusicVolume = value;
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            GameData.SfxVolume = value;
            ApplyVolumes();
        }

        void ApplyVolumes()
        {
            if (mixer != null)
            {
                mixer.SetFloat(MusicParam, ToDecibels(GameData.MusicVolume));
                mixer.SetFloat(SfxParam, ToDecibels(GameData.SfxVolume));
            }
            else
            {
                // Fallback if no mixer is assigned: change the sources directly.
                musicSource.volume = GameData.MusicVolume;
                foreach (AudioSource v in voices) v.volume = GameData.SfxVolume;
            }
        }

        /// <summary>Slider value 0..1 to mixer decibels (-80 dB is silence).</summary>
        static float ToDecibels(float value)
        {
            return value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;
        }
    }
}
