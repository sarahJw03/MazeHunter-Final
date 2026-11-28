using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MazeHunter
{
    /// <summary>
    /// Enemy brain built on Unity's NavMesh. It is a small state machine:
    ///
    ///   Patrol  - walks between its waypoints.
    ///   Chase   - sees (or hears) the player and runs after them.
    ///   Search  - lost the player, walks to the last known position and looks around.
    ///   Frozen  - stopped by the Freeze Enemies ability.
    ///
    /// Difficulty per level is set with the speed / range fields below.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyAI : MonoBehaviour
    {
        public enum State { Patrol, Chase, Search, Frozen }

        /// <summary>All enemies alive right now (used by the Freeze and Eliminate abilities).</summary>
        public static readonly List<EnemyAI> Active = new List<EnemyAI>();

        [Header("Patrol")]
        [SerializeField] Transform[] waypoints;
        [SerializeField] float patrolSpeed = 2.5f;

        [Header("Chase")]
        [SerializeField] float chaseSpeed = 4f;
        [Tooltip("How far the enemy can see along a corridor.")]
        [SerializeField] float sightRange = 7f;
        [Tooltip("Distance at which the enemy notices the player even through walls.")]
        [SerializeField] float hearingRange = 0f;
        [Tooltip("Seconds without seeing the player before giving up the chase.")]
        [SerializeField] float loseTargetTime = 2f;
        [SerializeField] float searchDuration = 2.5f;
        [SerializeField] LayerMask wallMask;

        [Header("Visuals")]
        [SerializeField] Animator animator;
        [SerializeField] Renderer bodyRenderer;
        [SerializeField] Color patrolColor = new Color(0.85f, 0.25f, 0.2f);
        [SerializeField] Color chaseColor = new Color(1f, 0.05f, 0.05f);
        [SerializeField] Color frozenColor = new Color(0.4f, 0.8f, 1f);
        [SerializeField] GameObject eliminateEffect;

        static readonly int ChasingHash = Animator.StringToHash("Chasing");
        static readonly int FrozenHash = Animator.StringToHash("Frozen");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        NavMeshAgent agent;
        Transform player;
        State state;
        int waypointIndex;
        float lostTimer;
        float searchTimer;
        float frozenTimer;
        float repathTimer;
        Vector3 lastKnownPlayerPosition;
        MaterialPropertyBlock propertyBlock;

        public State CurrentState => state;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            propertyBlock = new MaterialPropertyBlock();
        }

        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        void Start()
        {
            PlayerController p = FindAnyObjectByType<PlayerController>();
            if (p != null) player = p.transform;
            EnterPatrol();
        }

        void Update()
        {
            if (player == null) return;

            switch (state)
            {
                case State.Patrol: UpdatePatrol(); break;
                case State.Chase: UpdateChase(); break;
                case State.Search: UpdateSearch(); break;
                case State.Frozen: UpdateFrozen(); break;
            }
        }

        // ---------------- States ----------------

        void UpdatePatrol()
        {
            if (CanDetectPlayer())
            {
                EnterChase();
                return;
            }
            if (!agent.pathPending && agent.remainingDistance < 0.4f) GoToNextWaypoint();
        }

        void UpdateChase()
        {
            if (CanDetectPlayer())
            {
                lastKnownPlayerPosition = player.position;
                lostTimer = 0f;
            }
            else
            {
                lostTimer += Time.deltaTime;
                if (lostTimer >= loseTargetTime)
                {
                    EnterSearch();
                    return;
                }
            }

            // Recalculating a path every frame is wasteful, 5 times a second is enough.
            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f)
            {
                agent.SetDestination(lastKnownPlayerPosition);
                repathTimer = 0.2f;
            }
        }

        void UpdateSearch()
        {
            if (CanDetectPlayer())
            {
                EnterChase();
                return;
            }
            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                // Arrived at the last known position: turn around for a moment, then give up.
                transform.Rotate(0f, 180f * Time.deltaTime, 0f);
                searchTimer += Time.deltaTime;
                if (searchTimer >= searchDuration) EnterPatrol();
            }
        }

        void UpdateFrozen()
        {
            frozenTimer -= Time.deltaTime;
            if (frozenTimer <= 0f)
            {
                agent.isStopped = false;
                if (animator != null) animator.SetBool(FrozenHash, false);
                EnterPatrol();
            }
        }

        void EnterPatrol()
        {
            state = State.Patrol;
            agent.speed = patrolSpeed;
            SetChasingVisual(false);
            GoToClosestWaypoint();
        }

        void EnterChase()
        {
            state = State.Chase;
            agent.speed = chaseSpeed;
            lostTimer = 0f;
            repathTimer = 0f;
            lastKnownPlayerPosition = player.position;
            SetChasingVisual(true);
        }

        void EnterSearch()
        {
            state = State.Search;
            agent.speed = patrolSpeed;
            searchTimer = 0f;
            agent.SetDestination(lastKnownPlayerPosition);
            SetChasingVisual(false);
        }

        // ---------------- Senses ----------------

        /// <summary>
        /// True if the player is close enough to be heard, or inside sight range
        /// with no wall in between (checked with a raycast against the Walls layer).
        /// </summary>
        bool CanDetectPlayer()
        {
            if (PlayerHealth.CheatInvincible) return false;

            Vector3 eye = transform.position + Vector3.up * 0.8f;
            Vector3 target = player.position + Vector3.up * 0.8f;
            float distance = Vector3.Distance(eye, target);

            if (distance <= hearingRange) return true;
            if (distance > sightRange) return false;
            return !Physics.Raycast(eye, (target - eye).normalized, distance, wallMask);
        }

        // ---------------- Waypoints ----------------

        void GoToNextWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0) return;
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
            agent.SetDestination(waypoints[waypointIndex].position);
        }

        void GoToClosestWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0) return;
            float best = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                float d = (waypoints[i].position - transform.position).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    waypointIndex = i;
                }
            }
            agent.SetDestination(waypoints[waypointIndex].position);
        }

        // ---------------- Abilities ----------------

        public void Freeze(float duration)
        {
            state = State.Frozen;
            frozenTimer = duration;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            SetColor(frozenColor);
            if (animator != null) animator.SetBool(FrozenHash, true);
        }

        public void Eliminate()
        {
            if (eliminateEffect != null)
                Instantiate(eliminateEffect, transform.position + Vector3.up, Quaternion.identity);
            Destroy(gameObject);   // OnDisable removes it from the Active list
        }

        /// <summary>After the player loses a life every enemy calms down and patrols again.</summary>
        public static void SendAllBackToPatrol()
        {
            foreach (EnemyAI enemy in Active)
                if (enemy.state != State.Frozen) enemy.EnterPatrol();
        }

        // ---------------- Touching the player ----------------

        void OnTriggerStay(Collider other)
        {
            if (state == State.Frozen) return;   // frozen enemies are harmless
            if (other.TryGetComponent(out PlayerHealth health)) health.TakeHit();
        }

        // ---------------- Visual feedback ----------------

        void SetChasingVisual(bool chasing)
        {
            if (animator != null) animator.SetBool(ChasingHash, chasing);
            SetColor(chasing ? chaseColor : patrolColor);
        }

        void SetColor(Color color)
        {
            if (bodyRenderer == null) return;
            bodyRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorId, color);
            bodyRenderer.SetPropertyBlock(propertyBlock);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, sightRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, hearingRange);
        }
    }
}
