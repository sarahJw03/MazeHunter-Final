using UnityEngine;

namespace MazeHunter
{
    public enum AbilityType { SpeedBoost = 0, ExtraLife = 1, FreezeEnemies = 2, EliminateEnemy = 3 }

    /// <summary>
    /// Data for one ability (cost, cooldown, duration, icon). Each ability is an
    /// asset, so balancing the game means editing numbers in the Inspector,
    /// not changing code.
    /// </summary>
    [CreateAssetMenu(menuName = "Maze Hunter/Ability")]
    public class AbilityDefinition : ScriptableObject
    {
        public AbilityType type;
        public string displayName;
        [TextArea] public string description;
        public int unlockCost = 10;
        [Tooltip("Seconds before the ability can be used again.")]
        public float cooldown = 10f;
        [Tooltip("How long the effect lasts (Speed Boost, Freeze).")]
        public float duration = 5f;
        [Tooltip("Speed multiplier for Speed Boost, range in metres for Eliminate Enemy.")]
        public float power = 1.6f;
        public Sprite icon;
    }
}
