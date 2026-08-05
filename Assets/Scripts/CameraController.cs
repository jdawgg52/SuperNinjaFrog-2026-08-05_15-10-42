using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Horizontal Follow")]
    [SerializeField] private float aheadDistance = 2f;
    [SerializeField] private float horizontalSpeed = 5f;

    [Header("Vertical Follow")]
    [Range(0f, 0.5f)]
    [SerializeField] private float verticalBoundary = 0.3f;

    [SerializeField] private float verticalSpeed = 5f;

    private Camera cameraComponent;

    private float lookAhead;
    private float cameraZ;

    private void Awake()
    {
        cameraComponent = GetComponent<Camera>();
        cameraZ = transform.position.z;
    }

    private void LateUpdate()
    {
        if (player == null)
        {
            return;
        }

        UpdateHorizontalPosition();
        UpdateVerticalPosition();
    }

    private void UpdateHorizontalPosition()
    {
        float facingDirection = Mathf.Sign(player.localScale.x);

        lookAhead = Mathf.Lerp(
            lookAhead,
            aheadDistance * facingDirection,
            Time.deltaTime * horizontalSpeed
        );

        Vector3 position = transform.position;

        position.x = player.position.x + lookAhead;
        position.z = cameraZ;

        transform.position = position;
    }

    private void UpdateVerticalPosition()
    {
        float halfCameraHeight = cameraComponent.orthographicSize;

        float upperBoundary =
            transform.position.y +
            halfCameraHeight * verticalBoundary;

        float lowerBoundary =
            transform.position.y -
            halfCameraHeight * verticalBoundary;

        float targetY = transform.position.y;

        if (player.position.y > upperBoundary)
        {
            targetY =
                player.position.y -
                halfCameraHeight * verticalBoundary;
        }
        else if (player.position.y < lowerBoundary)
        {
            targetY =
                player.position.y +
                halfCameraHeight * verticalBoundary;
        }

        Vector3 position = transform.position;

        position.y = Mathf.Lerp(
            position.y,
            targetY,
            Time.deltaTime * verticalSpeed
        );

        transform.position = position;
    }
}