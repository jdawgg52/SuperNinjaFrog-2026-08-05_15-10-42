using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private bool activateOnlyOnce = true;

    private bool hasBeenActivated;

    private void Awake()
    {
        Collider2D checkpointCollider = GetComponent<Collider2D>();
        checkpointCollider.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (activateOnlyOnce && hasBeenActivated)
        {
            return;
        }

        Health playerHealth = collision.GetComponentInParent<Health>();

        if (playerHealth == null)
        {
            return;
        }

        Vector3 newRespawnPosition =
            respawnPoint != null
                ? respawnPoint.position
                : transform.position;

        playerHealth.SetCheckpoint(newRespawnPosition);
        hasBeenActivated = true;

        Debug.Log($"Checkpoint activated: {gameObject.name}");
    }
}