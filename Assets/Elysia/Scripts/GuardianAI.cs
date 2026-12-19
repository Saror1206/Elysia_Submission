using UnityEngine;

public class GuardianAI : MonoBehaviour
{
    public float detectionRange = 10f; // The range within which the guardian can detect the player
    public float attackRange = 2f; // The range within which the guardian can attack the player
    public float moveSpeed = 2f; // The speed at which the guardian moves towards the player
    public Transform player; // Reference to the player's transform
    public int attackDamage = 10; // The amount of damage the guardian deals with each attack
    public float attackCooldown = 1f; // The time in seconds between consecutive attacks
    public float nextAttackTime = 0f; // The time at which the guardian can next attack, initialized to 0
    private Animator visualAnimator;
    private string currentAnimation;
    private float animationLockUntil;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        visualAnimator = GetComponentInChildren<Animator>();
        PlayAnimation("Idle");
    }

    // Update is called once per frame
    void Update()
    {
        // Stop if the player is missing or the game is paused.
        if (player == null || Time.timeScale == 0f)
        {
            return;
        }

        // Create a target that preserves the Guardian's height.
        Vector3 targetPosition = new Vector3(player.position.x, transform.position.y,player.position.z);
        
        // Calculate the horizontal distance.
        float distanceToPlayer = Vector3.Distance(transform.position, targetPosition);

        // Chase the player when within detection range but outside attack range.
        if (distanceToPlayer <= detectionRange && distanceToPlayer > attackRange)
        {
            PlayAnimation("Walk");
            // Calculate the direction towards the player.
            Vector3 direction = targetPosition - transform.position;

            // Rotate the Guardian to face the player.
            transform.rotation = Quaternion.LookRotation(direction);
            // Move the Guardian towards the player.
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

        }
        // Attack the player when within attack range and the cooldown has passed.
        else if (distanceToPlayer <= attackRange && Time.time >= nextAttackTime)
        {
            PlayAnimation("Attack01", true);
            Debug.Log("Guardian attacked the player");
            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();// Get the PlayerHealth component from the player GameObject
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(attackDamage);// Call the TakeDamage method on the PlayerHealth component to apply damage to the player
            }
            nextAttackTime = Time.time + attackCooldown;
        }
        else
        {
            PlayAnimation("Idle");
        }
    }

    private void PlayAnimation(string state, bool restart = false)
    {
        if (!visualAnimator || (!restart && currentAnimation == state)) return;
        if (!restart && Time.time < animationLockUntil) return;
        visualAnimator.CrossFade(state, 0.12f);
        currentAnimation = state;
        if (restart) animationLockUntil = Time.time + (state == "Die" ? 10f : .65f);
    }

    public void PlayHit() { PlayAnimation("GetHit", true); }
    public void PlayDeath() { PlayAnimation("Die", true); enabled = false; }
}
