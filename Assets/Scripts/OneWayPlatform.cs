using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(PlatformEffector2D))]
public class OneWayPlatform : MonoBehaviour
{
    private Collider2D platformCollider;
    private PlatformEffector2D platformEffector;

    private void Awake()
    {
        platformCollider = GetComponent<Collider2D>();
        platformEffector = GetComponent<PlatformEffector2D>();

        platformCollider.usedByEffector = true;
        platformEffector.useOneWay = true;
        platformEffector.useOneWayGrouping = true;
        platformEffector.surfaceArc = 180f;
    }
}