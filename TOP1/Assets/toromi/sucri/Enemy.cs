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

    [Header("踏み込み設定")]
    [SerializeField] private float lungeStartDelay = 0.2f;   // 攻撃開始から踏み込み開始までの時間
    [SerializeField] private float lungeDuration = 0.25f;    // 踏み込みにかける時間
    [SerializeField] private float lungeDistance = 1.0f;     // 踏み込む距離
    [SerializeField] private float lungeStopDistance = 0.8f; // プレイヤーにここまで近づいたら踏み込みを止める

    [Header("アニメーション")]
    [SerializeField] private Animator animator;
    // Animator側のパラメータ名と完全一致させること(例: "attack")
    [SerializeField] private string attackTrigger = "attack";
    [SerializeField] private string runBool = "isRun";
    [SerializeField] private string walkBool = "isWalk";

    [Header("接触設定")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool gameOverOnTouch = true; // 接触してプレイヤーが消えたあと、ゲームオーバー処理も呼ぶ

    [Header("デバッグ")]
    [SerializeField] private bool debugLog = false; // 攻撃の開始・終了をConsoleに出す

    private int attackHash;
    private int runHash;
    private int walkHash;

    private Transform player;
    private NavMeshAgent agent;

    private bool isChasing = false;
    private bool isAttacking = false;
    private bool playerCaught = false;
    private float wanderTimer = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.updateUpAxis = true;
        agent.speed = moveSpeed;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        attackHash = Animator.StringToHash(attackTrigger);
        runHash = Animator.StringToHash(runBool);
        walkHash = Animator.StringToHash(walkBool);

        ValidateAnimatorParameters();

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;

        SetRandomDestination();
    }

    void OnDisable()
    {
        // 無効化されたときに攻撃状態が残らないようにする
        StopAllCoroutines();
        isAttacking = false;
    }

    // Animatorに該当パラメータが無いと警告を出す(「attak」のようなスペルミス対策)
    void ValidateAnimatorParameters()
    {
        if (animator == null)
        {
            Debug.LogWarning($"{name}: Animatorが見つかりません。", this);
            return;
        }

        CheckParameter(attackTrigger, AnimatorControllerParameterType.Trigger);
        CheckParameter(runBool, AnimatorControllerParameterType.Bool);
        CheckParameter(walkBool, AnimatorControllerParameterType.Bool);
    }

    void CheckParameter(string paramName, AnimatorControllerParameterType type)
    {
        foreach (var p in animator.parameters)
        {
            if (p.name == paramName && p.type == type)
                return;
        }
        Debug.LogWarning(
            $"{name}: Animatorに {type} 型のパラメータ \"{paramName}\" がありません。名前を確認してください。", this);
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

        // 攻撃範囲に入られたら、向きや索敵角度に関係なく発見扱いにする(再接近でも攻撃する)
        if (!isChasing && distance <= attackRange)
            isChasing = true;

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

        // 攻撃中・停止中は walk / run ともに false(Animator側のIdleへ戻る)
        bool moving = !isAttacking && !agent.isStopped && agent.velocity.sqrMagnitude > 0.1f;

        // 移動中かつ未発見なら歩く
        bool walking = moving && !isChasing;

        // 移動中かつ発見済みなら走る
        bool running = moving && isChasing;

        animator.SetBool(walkHash, walking);
        animator.SetBool(runHash, running);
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

        // その場で完全に止まる(isStoppedだけだと減速しながら滑るため、経路と速度もリセットする)
        agent.isStopped = true;
        agent.ResetPath();
        agent.velocity = Vector3.zero;

        if (debugLog) Debug.Log($"{name}: 攻撃開始", this);

        if (animator != null)
        {
            // 前回の未消費トリガーが残っていても、攻撃が二重に再生されないようにする
            animator.SetBool(walkHash, false);
            animator.SetBool(runHash, false);
            animator.ResetTrigger(attackHash);
            animator.SetTrigger(attackHash);
        }

        float elapsed = 0f;
        bool hitDone = false;
        float totalTime = Mathf.Max(attackInterval, attackHitDelay);
        float lungeSpeed = lungeDuration > 0f ? lungeDistance / lungeDuration : 0f;

        while (elapsed < totalTime)
        {
            // 踏み込み: プレイヤーの方向へ短時間だけ前進する
            if (player != null &&
                elapsed >= lungeStartDelay &&
                elapsed < lungeStartDelay + lungeDuration &&
                agent.isOnNavMesh)
            {
                Vector3 toPlayer = player.position - transform.position;
                toPlayer.y = 0f;

                if (toPlayer.magnitude > lungeStopDistance)
                    agent.Move(toPlayer.normalized * lungeSpeed * Time.deltaTime);
            }

            // 攻撃が当たるタイミング
            if (!hitDone && elapsed >= attackHitDelay)
            {
                hitDone = true;

                // 攻撃時にプレイヤーが範囲内なら、プレイヤーを消してゲームオーバー
                if (player != null &&
                    Vector3.Distance(transform.position, player.position) <= attackRange + 0.5f)
                {
                    CatchPlayer(player.gameObject);
                }
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // 消費されなかったトリガーが残って、後から攻撃が暴発しないようにする
        if (animator != null)
            animator.ResetTrigger(attackHash);

        if (debugLog) Debug.Log($"{name}: 攻撃終了", this);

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

    // ---- 接触判定(Collider同士がぶつかったとき) ----
    void OnCollisionEnter(Collision collision)
    {
        TryCatchPlayer(collision.collider);
    }

    void OnTriggerEnter(Collider other)
    {
        TryCatchPlayer(other);
    }

    void TryCatchPlayer(Collider other)
    {
        if (playerCaught)
            return;

        // 子オブジェクトのColliderに当たった場合も、プレイヤー本体として扱う
        bool isPlayer = other.CompareTag(playerTag) ||
                        (player != null && other.transform.IsChildOf(player));
        if (!isPlayer)
            return;

        CatchPlayer(player != null ? player.gameObject : other.gameObject);
    }

    // プレイヤーを消してゲームオーバーにする(接触・攻撃ヒット共通)
    void CatchPlayer(GameObject target)
    {
        if (playerCaught)
            return;

        playerCaught = true;

        if (debugLog) Debug.Log($"{name}: プレイヤーを捕獲 → 非表示", this);

        player playerScript = target.GetComponentInParent<player>();

        // 消えたプレイヤーを追い続けないようにする
        player = null;
        isChasing = false;

        if (playerScript != null && gameOverOnTouch)
        {
            // プレイヤー側で「操作停止 → ゲームオーバー(Timer) → 非表示」をまとめて行う
            playerScript.Die();
        }
        else
        {
            // プレイヤーを消す
            target.SetActive(false);

            if (gameOverOnTouch && Timer.Instance != null)
                Timer.Instance.GameOver();
        }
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