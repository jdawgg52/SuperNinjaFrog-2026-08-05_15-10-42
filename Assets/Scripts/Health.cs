using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private float startingHealth = 1f;

    [Header("Respawn")]
    [SerializeField] private float respawnDelay = 1.5f;
    [SerializeField] private float respawnAnimationDelay = 0.5f;

    private float currentHealth;

    private Animator animator;
    private PlayerMovement playerMovement;
    private Rigidbody2D body;

    private Vector3 respawnPosition;
    private RigidbodyConstraints2D originalConstraints;
    private float originalGravityScale;

    private bool isDead;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        playerMovement = GetComponent<PlayerMovement>();
        body = GetComponent<Rigidbody2D>();

        currentHealth = startingHealth;
        respawnPosition = transform.position;

        if (body != null)
        {
            originalConstraints = body.constraints;
            originalGravityScale = body.gravityScale;
        }
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
        {
            return;
        }

        currentHealth = Mathf.Clamp(
            currentHealth - damage,
            0f,
            startingHealth
        );

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        if (animator != null)
        {
            animator.SetBool("Run", false);
            animator.SetTrigger("Die");
        }

        StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelay);

        Respawn();
    }

    private void Respawn()
    {
        transform.position = respawnPosition;

        currentHealth = startingHealth;
        isDead = false;

        if (body != null)
        {
            body.constraints = originalConstraints;
            body.gravityScale = originalGravityScale;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        if (animator != null)
        {
            animator.ResetTrigger("Die");
            animator.SetBool("Run", false);
            animator.SetTrigger("Respawn");
        }

        // PlayerMovement will be re-enabled after respawn animation finishes
        StartCoroutine(RespawnAnimationComplete());
    }

    private IEnumerator RespawnAnimationComplete()
    {
        // wait for respawn animation to play
        yield return new WaitForSeconds(respawnAnimationDelay);

        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }

        if (animator != null)
        {
            animator.ResetTrigger("Respawn");
            animator.Play("Idle");
        }
    }

    public void SetCheckpoint(Vector3 checkpointPosition)
    {
        respawnPosition = checkpointPosition;
    }
}