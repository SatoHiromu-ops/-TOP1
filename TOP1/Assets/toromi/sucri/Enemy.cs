
using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour
{
    [Header("移動設定")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float rotationSpeed = 360f;

    [Header("自由移動設定")]
    [SerializeField] private float wanderRadius = 10f;
    [SerializeField] private float wanderInterval = 3f;

    [Header("索敵設定")]
    [SerializeField] private float searchRange = 5f;
    [SerializeField] private float searchAngle = 90f;

    [Header("攻撃設定")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float attackInterval = 2f;
    [SerializeField] private float attackHitDelay = 0.7f;

    [Header("アニメーション")]
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTrigger = "Attack";

    private Transform player;
    private NavMeshAgent agent;

    private bool isChasing = false;
    private bool isAttacking = false;

    private float wanderTimer = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        agent.updateRotation = false;
        agent.updateUpAxis = true;

        agent.speed = moveSpeed;
        agent.angularSpeed = rotationSpeed;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;

        SetRandomDestination();
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        if (player == null)
        {
            SearchForPlayer();
            Wander();
            return;
        }

        // プレイヤー発見前
        if (!isChasing)
        {
            SearchForPlayer();

            if (!isChasing)
            {
                Wander();
                return;
            }
        }

        float distance =
            Vector3.Distance(transform.position, player.position);

        // 攻撃中
        if (isAttacking)
            return;

        // 攻撃範囲に入った
        if (distance <= attackRange)
        {
            agent.isStopped = true;
            FacePlayer();
            StartCoroutine(AttackPlayer());
        }
        else
        {
            // 追跡
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
    }

    void LateUpdate()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        if (isAttacking && player != null)
        {
            FacePlayer();
            return;
        }

        Vector3 direction = agent.velocity;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction.normalized);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }

    void SearchForPlayer()
    {
        if (player == null)
            return;

        Vector3 direction = player.position - transform.position;

        if (direction.magnitude > searchRange)
            return;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        float angle = Vector3.Angle(
            transform.forward,
            direction
        );

        if (angle <= searchAngle / 2f)
        {
            isChasing = true;
        }
    }

    void Wander()
    {
        wanderTimer += Time.deltaTime;

        if (!agent.pathPending &&
            (!agent.hasPath ||
             agent.remainingDistance <= agent.stoppingDistance + 0.2f))
        {
            if (wanderTimer >= wanderInterval)
                SetRandomDestination();
        }

        if (wanderTimer >= wanderInterval)
            SetRandomDestination();
    }

    IEnumerator AttackPlayer()
    {
        isAttacking = true;
        agent.isStopped = true;

        if (animator != null)
            animator.SetTrigger(attackTrigger);

        // 攻撃が当たるタイミングまで待つ
        yield return new WaitForSeconds(attackHitDelay);

        if (player != null)
        {
            float distance =
                Vector3.Distance(transform.position, player.position);

            if (distance <= attackRange + 0.3f)
            {
                PlayerHealth health =
                    player.GetComponent<PlayerHealth>();

                if (health != null)
                {
                    health.TakeDamage(attackDamage);
                }
            }
        }

        // 次の攻撃まで待つ
        yield return new WaitForSeconds(
            Mathf.Max(0f, attackInterval - attackHitDelay)
        );

        isAttacking = false;
    }

    void FacePlayer()
    {
        if (player == null)
            return;

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction.normalized);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    void SetRandomDestination()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        for (int i = 0; i < 20; i++)
        {
            Vector3 randomPosition =
                transform.position +
                Random.insideUnitSphere * wanderRadius;

            if (NavMesh.SamplePosition(
                randomPosition,
                out NavMeshHit hit,
                wanderRadius,
                NavMesh.AllAreas))
            {
                NavMeshPath path = new NavMeshPath();

                if (agent.CalculatePath(hit.position, path) &&
                    path.status == NavMeshPathStatus.PathComplete)
                {
                    agent.isStopped = false;
                    agent.SetDestination(hit.position);
                    wanderTimer = 0f;
                    return;
                }
            }
        }

        wanderTimer = 0f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, searchRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, wanderRadius);
    }
}
