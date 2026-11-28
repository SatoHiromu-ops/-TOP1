
using UnityEngine;
using UnityEngine.InputSystem;

public class MonsterAttack : MonoBehaviour
{
    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.fKey.wasPressedThisFrame)
        {
            animator.SetTrigger("Attack");
        }
    }
}
