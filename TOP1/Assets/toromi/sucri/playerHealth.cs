using UnityEngine;
using UnityEngine.Events;

public class PlayerHealth : MonoBehaviour
{
    [Header("体力設定")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float invincibleTime = 0.5f; // 被弾後の無敵時間

    [Header("アニメーション(任意)")]
    [SerializeField] private Animator animator;
    [SerializeField] private string dieTrigger = "die";

    [Header("イベント")]
    public UnityEvent<int, int> onHealthChanged; // (現在HP, 最大HP)
    public UnityEvent onDamaged;
    public UnityEvent onDeath;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    private float lastDamageTime = -999f;

    private void Awake()
    {
        CurrentHealth = maxHealth;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        // UIなどに初期値を通知
        onHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        // 無敵時間中は無視
        if (Time.time < lastDamageTime + invincibleTime)
            return;

        lastDamageTime = Time.time;
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);

        onHealthChanged?.Invoke(CurrentHealth, maxHealth);
        onDamaged?.Invoke();

        if (CurrentHealth <= 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        onHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void Die()
    {
        IsDead = true;

        if (animator != null && !string.IsNullOrEmpty(dieTrigger))
            animator.SetTrigger(dieTrigger);

        onDeath?.Invoke();
    }
}