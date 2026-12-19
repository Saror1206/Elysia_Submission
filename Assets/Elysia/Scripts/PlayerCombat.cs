using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    public int attackDamage = 20; // The amount of damage the player deals with each attack
    public float attackRange = 2f;// The range within which the player can attack enemies
    public Transform guardian;// The Transform component of the guardian, used to determine its position in the game world
    public float attackCooldown = 1f;// The time in seconds between consecutive attacks
    private float nextAttackTime = 0f;// The time at which the player can next attack, initialized to 0
    private Animator animator; // Reference to the Animator component for controlling animations
    private ElysiaPlayerVisual assassinVisual;

    // Update is called once per frame
    void Update()
    {
        if(Time.timeScale== 0f)// Check if the game is paused
        {
            return; // If the game is paused, exit the Update method
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Time.time >= nextAttackTime)
        {
            Attack();
            nextAttackTime = Time.time + attackCooldown;
        }

    }
    void Attack()
    {
        if (assassinVisual) assassinVisual.PlayAttack();
        if (animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle Walk Run Blend"))
        {
            animator.SetTrigger("Attack");
        }

        if (guardian == null)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, guardian.position);

        if (distance <= attackRange)//check if the guardin is within attack range
        {
            GuardianHealth guardianHealth = guardian.GetComponent<GuardianHealth>();// Get the GuardianHealth component from the guardian GameObject

            if (guardianHealth != null)// Check if the guardian has a GuardianHealth component
            {
                guardianHealth.TakeDamage(attackDamage);
                Debug.Log("Guardian took damage");
            }
        }
        else
        {
            Debug.Log("Attack missed");
        }
    }
    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        assassinVisual = GetComponentInChildren<ElysiaPlayerVisual>();
    }
}

