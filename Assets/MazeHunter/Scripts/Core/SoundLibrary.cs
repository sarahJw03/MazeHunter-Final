using UnityEngine;

namespace MazeHunter
{
    /// <summary>All sound effects the game can play.</summary>
    public enum SoundId
    {
        None, Coin, Key, DoorOpen, PlayerHit, AbilityUnlock, SpeedBoost, ExtraLife,
        Freeze, Eliminate, Denied, UiClick, UiHover, LevelComplete, GameOver, Victory
    }

    /// <summary>
    /// ScriptableObject that maps every SoundId to an AudioClip, so gameplay
    /// scripts never reference audio files directly.
    /// </summary>
    [CreateAssetMenu(menuName = "Maze Hunter/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public SoundId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        public AudioClip music;
        public Entry[] sounds;

        public bool TryGet(SoundId id, out Entry entry)
        {
            foreach (Entry e in sounds)
            {
                if (e.id == id && e.clip != null)
                {
                    entry = e;
                    return true;
                }
            }
            entry = default;
            return false;
        }
    }
}
