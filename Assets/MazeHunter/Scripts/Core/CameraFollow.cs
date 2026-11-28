using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Smooth top-down camera that follows the player and can shake
    /// briefly when the player is hit.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Vector3 offset = new Vector3(0f, 20f, -6f);
        [SerializeField] float smoothTime = 0.18f;

        Vector3 velocity;
        float shakeTimeLeft;
        float shakeStrength;

        public static CameraFollow Instance { get; private set; }

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            if (target != null)
            {
                transform.position = target.position + offset;
                transform.LookAt(target.position);
            }
        }

        void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = target.position + offset;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

            // Look slightly ahead of the player, keeping a fixed angle.
            transform.rotation = Quaternion.LookRotation(-offset.normalized, Vector3.up);

            if (shakeTimeLeft > 0f)
            {
                shakeTimeLeft -= Time.unscaledDeltaTime;
                transform.position += Random.insideUnitSphere * shakeStrength;
            }
        }

        public void Shake(float duration, float strength)
        {
            shakeTimeLeft = duration;
            shakeStrength = strength;
        }
    }
}
