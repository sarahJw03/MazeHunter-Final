using UnityEngine;

namespace MazeHunter
{
    /// <summary>
    /// Moves the player through the maze with WASD / arrow keys.
    /// Uses a CharacterController so the player slides along walls
    /// instead of passing through them.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 6f;
        [SerializeField] float turnSpeed = 720f;     // degrees per second
        [SerializeField] float gravity = -20f;
        [SerializeField] Animator animator;
        [SerializeField] ParticleSystem speedTrail;

        static readonly int SpeedHash = Animator.StringToHash("Speed");

        CharacterController controller;
        float verticalVelocity;
        float speedMultiplier = 1f;
        float boostTimeLeft;

        public bool IsBoosted => boostTimeLeft > 0f;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        void Update()
        {
            // While the game is paused Time.deltaTime is 0. CharacterController.Move must not
            // be called then (Unity divides by deltaTime to compute the velocity).
            if (Time.deltaTime <= 0f) return;

            bool canMove = LevelManager.Instance == null || LevelManager.Instance.IsPlaying;
            Vector2 input = canMove ? GameInput.Move : Vector2.zero;

            // Top-down game: input x/y maps to world x/z.
            Vector3 direction = new Vector3(input.x, 0f, input.y);

            // Simple gravity keeps the player grounded on the floor.
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = direction * (moveSpeed * speedMultiplier);
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);

            // Turn to face the direction of movement.
            if (direction.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
            }

            if (animator != null) animator.SetFloat(SpeedHash, direction.magnitude * speedMultiplier);

            UpdateSpeedBoost();
        }

        void UpdateSpeedBoost()
        {
            if (boostTimeLeft <= 0f) return;
            boostTimeLeft -= Time.deltaTime;
            if (boostTimeLeft <= 0f)
            {
                speedMultiplier = 1f;
                if (speedTrail != null) speedTrail.Stop();
            }
        }

        /// <summary>Speed Boost ability: faster movement for a few seconds.</summary>
        public void ApplySpeedBoost(float multiplier, float duration)
        {
            speedMultiplier = multiplier;
            boostTimeLeft = duration;
            if (speedTrail != null) speedTrail.Play();
        }

        /// <summary>Moves the player instantly (used when respawning).</summary>
        public void Teleport(Vector3 position)
        {
            controller.enabled = false;   // the CharacterController must be off to set the position
            transform.position = position;
            controller.enabled = true;
            verticalVelocity = 0f;
        }
    }
}
