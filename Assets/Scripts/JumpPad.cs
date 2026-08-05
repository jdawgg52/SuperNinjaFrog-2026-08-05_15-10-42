using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class JumpPad : MonoBehaviour
{
    [Header("Launch")]
    [SerializeField] private float launchPower = 22f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string launchTrigger = "Launch";

    private void Awake()
    {
        Collider2D jumpPadCollider = GetComponent<Collider2D>();
        jumpPadCollider.isTrigger = true;

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        PlayerMovement player =
            collision.GetComponentInParent<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        player.LaunchFromJumpPad(launchPower);

        if (animator != null)
        {
            animator.SetTrigger(launchTrigger);
        }
    }
}