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
    [SerializeField] private float loseRange = 10f; // これ以上離れたら追跡をやめる

    [Header("攻撃設定")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float attackInterval = 2f;
    [SerializeField] private float attackHitDelay = 0.7f;

    [Header("アニメーション")]
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTrigger = "attack";
    [SerializeField] private string runBool = "isRun";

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

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;

        SetRandomDestination();
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        UpdateAnimation();

        if (isAttacking)
            return;

        if (player == null)
        {
            Wander();
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);

        // 追跡解除
        if (isChasing && distance > loseRange)
        {
            isChasing = false;
            SetRandomDestination();
        }

        if (!isChasing)
        {
            SearchForPlayer();
            if (!isChasing)
            {
                Wander();
                return;
            }
        }

        if (distance <= attackRange)
        {
            agent.isStopped = true;
            StartCoroutine(AttackPlayer());
        }
        else
        {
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
            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    void UpdateAnimation()
    {
        if (animator == null) return;

        bool moving = !isAttacking && agent.velocity.sqrMagnitude > 0.1f;
        animator.SetBool(runBool, moving);
    }

    void SearchForPlayer()
    {
        Vector3 direction = player.position - transform.position;

        if (direction.magnitude > searchRange)
            return;

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return;

        float angle = Vector3.Angle(transform.forward, direction);
        if (angle <= searchAngle / 2f)
            isChasing = true;
    }

    void Wander()
    {
        wanderTimer += Time.deltaTime;

        bool arrived = !agent.pathPending &&
                       (!agent.hasPath ||
                        agent.remainingDistance <= agent.stoppingDistance + 0.2f);

        if (wanderTimer >= wanderInterval && arrived)
            SetRandomDestination();
    }

    IEnumerator AttackPlayer()
    {
        isAttacking = true;
        agent.isStopped = true;

        if (animator != null)
            animator.SetTrigger(attackTrigger);

        yield return new WaitForSeconds(attackHitDelay);

        // 当たる瞬間にまだ範囲内ならダメージ
        if (player != null &&
            Vector3.Distance(transform.position, player.position) <= attackRange + 0.5f)
        {
            // PlayerHealth はあなたのプレイヤー用スクリプト名に置き換えてください
            var health = player.GetComponent<PlayerHealth>();
            if (health != null)
                health.TakeDamage(attackDamage);
        }

        yield return new WaitForSeconds(Mathf.Max(0f, attackInterval - attackHitDelay));

        isAttacking = false;
    }

    void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    void SetRandomDestination()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        for (int i = 0; i < 20; i++)
        {
            Vector3 randomPosition = transform.position + Random.insideUnitSphere * wanderRadius;

            if (NavMesh.SamplePosition(randomPosition, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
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