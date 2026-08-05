using UnityEngine;

public class MovingObject : MonoBehaviour
{
    public enum MovementDirection
    {
        Horizontal,
        Vertical
    }

    [Header("Movement")]
    [SerializeField] private MovementDirection direction;
    [SerializeField] private float distance = 5f;
    [SerializeField] private float travelTime = 2f;
    [SerializeField] private bool startMovingForward = true;

    [Header("Movement Style")]
    [SerializeField] private bool useSmoothMovement = true;

    private Vector3 startPosition;
    private Vector3 endPosition;

    private float movementTimer;
    private bool movingForward;

    private void Awake()
    {
        startPosition = transform.position;
        movingForward = startMovingForward;

        Vector3 movementOffset =
            direction == MovementDirection.Horizontal
                ? Vector3.right * distance
                : Vector3.up * distance;

        endPosition = startPosition + movementOffset;

        if (!movingForward)
        {
            transform.position = endPosition;
        }
    }

    private void Update()
    {
        if (travelTime <= 0f)
        {
            return;
        }

        movementTimer += Time.deltaTime / travelTime;

        float progress = Mathf.Clamp01(movementTimer);

        if (useSmoothMovement)
        {
            progress = Mathf.SmoothStep(0f, 1f, progress);
        }

        Vector3 fromPosition =
            movingForward ? startPosition : endPosition;

        Vector3 toPosition =
            movingForward ? endPosition : startPosition;

        transform.position = Vector3.Lerp(
            fromPosition,
            toPosition,
            progress
        );

        if (movementTimer >= 1f)
        {
            transform.position = toPosition;
            movingForward = !movingForward;
            movementTimer = 0f;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 previewStart = Application.isPlaying
            ? startPosition
            : transform.position;

        Vector3 movementOffset =
            direction == MovementDirection.Horizontal
                ? Vector3.right * distance
                : Vector3.up * distance;

        Vector3 previewEnd = previewStart + movementOffset;

        Gizmos.DrawLine(previewStart, previewEnd);
        Gizmos.DrawWireSphere(previewStart, 0.15f);
        Gizmos.DrawWireSphere(previewEnd, 0.15f);
    }
}