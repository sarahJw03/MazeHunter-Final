using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Base class for things the player picks up by walking into them
    /// (trigger collider). Child classes decide what happens on pickup.
    /// </summary>
    public abstract class Pickup : MonoBehaviour
    {
        [SerializeField] GameObject collectEffect;
        [SerializeField] SoundId collectSound = SoundId.Coin;

        bool collected;

        void OnTriggerEnter(Collider other)
        {
            if (collected || !other.CompareTag("Player")) return;
            if (LevelManager.Instance != null && !LevelManager.Instance.IsPlaying) return;

            collected = true;
            OnCollected();

            if (collectEffect != null)
                Instantiate(collectEffect, transform.position, Quaternion.identity);  // the effect destroys itself
            AudioManager.Play(collectSound);
            gameObject.SetActive(false);
        }

        protected abstract void OnCollected();
    }
}
