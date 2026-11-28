using UnityEngine;

namespace MazeHunter
{
    /// <summary>Invisible trigger just behind the door: walking into it finishes the level.</summary>
    public class ExitTrigger : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") && LevelManager.Instance != null)
                LevelManager.Instance.ReachExit();
        }
    }
}
