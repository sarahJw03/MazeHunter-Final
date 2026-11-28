using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// The exit door. It starts closed (a solid collider blocks the way).
    /// When all keys are collected LevelManager calls Open(): the Animator
    /// plays the "Open" animation and the blocking collider is switched off.
    /// </summary>
    public class ExitDoor : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] Collider blockingCollider;
        [SerializeField] Light doorLight;
        [SerializeField] Color lockedColor = new Color(1f, 0.3f, 0.2f);
        [SerializeField] Color openColor = new Color(0.3f, 1f, 0.4f);

        static readonly int OpenHash = Animator.StringToHash("Open");

        public bool IsOpen { get; private set; }

        void Start()
        {
            if (doorLight != null) doorLight.color = lockedColor;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            animator.SetTrigger(OpenHash);
            blockingCollider.enabled = false;
            if (doorLight != null) doorLight.color = openColor;
            AudioManager.Play(SoundId.DoorOpen);
        }
    }
}
