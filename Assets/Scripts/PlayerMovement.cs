using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public class PlayerMovement : MonoBehaviour
{
    private const float DefaultGravity = 3f; private const float InputThreshold = 0.01f;

    [Header("Visual")]
    [Tooltip("Assign the child object containing the SpriteRenderer and Animator.")]
    [SerializeField] private Transform playerVisual;

    [Header("Movement")]
    [SerializeField] private float speed = 6f;
    [SerializeField] private float jumpPower = 12f;

    [Header("Variable Jump")]
    [SerializeField] private float maxJumpHoldTime = 0.25f;
    [SerializeField] private float jumpHoldForce = 6f;

    [Header("Falling")]
    [SerializeField] private float maxFallSpeed = 18f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 20f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.2f;
    [SerializeField] private float dashExitSpeed = 8f;
    [SerializeField] private TrailRenderer dashTrail;

    [Header("Surface Detection")]
    [SerializeField] private float groundCheckDistance = 0.12f;

    [Range(0.1f, 1f)]
    [SerializeField] private float groundCheckWidth = 0.75f;

    [SerializeField] private float wallCheckDistance = 0.08f;

    [Range(0.1f, 1f)]
    [SerializeField] private float wallCheckHeight = 0.7f;

    [Header("Wall Movement")]
    [Tooltip("Ideally, include only objects that should allow wall sliding.")]
    [SerializeField] private LayerMask wallLayer;

    [SerializeField] private float wallSlideSpeed = 2f;
    [SerializeField] private float wallClimbSpeed = 3f;
    [SerializeField] private float wallSlideAcceleration = 4f;
    [SerializeField] private float maxWallSlideSpeed = 12f;
    [SerializeField] private float wallGrabDelay = 0.25f;

    [Header("Wall Jump")]
    [SerializeField] private float wallJumpX = 8f;
    [SerializeField] private float wallJumpY = 16f;
    [SerializeField] private float wallJumpLockDuration = 0.18f;

    [Header("Ground Slam")]
    [SerializeField] private float slamInitialSpeed = 8f;
    [SerializeField] private float slamAcceleration = 60f;
    [SerializeField] private float slamGravity = 6f;

    [Header("Slam Jump")]
    [SerializeField] private float slamJumpPower = 18f;
    [SerializeField] private float slamJumpWindow = 0.18f;

    [Header("One-Way Platforms")]
    [SerializeField] private LayerMask oneWayPlatformLayer;
    [SerializeField] private float dropThroughDuration = 0.25f;
    [SerializeField] private float dropThroughSpeed = 2f;

    [Header("Squash and Stretch")]
    [SerializeField] private float scaleDuration = 0.12f;
    [SerializeField] private Vector2 jumpScale = new Vector2(0.9f, 1.15f);
    [SerializeField] private Vector2 slamJumpScale = new Vector2(0.8f, 1.3f);
    [SerializeField] private Vector2 slamScale = new Vector2(1.25f, 0.8f);
    [SerializeField] private Vector2 dashScale = new Vector2(1.35f, 0.75f);
    [SerializeField] private Vector2 jumpPadScale = new Vector2(0.75f, 1.4f);

    [Header("Particles")]
    [SerializeField] private ParticleSystem movementParticles;
    [SerializeField] private ParticleSystem jumpParticles;
    [SerializeField] private ParticleSystem slamLandParticles;

    private Rigidbody2D body;
    private Animator animator;
    private CapsuleCollider2D playerCollider;

    private Vector3 baseVisualScale;
    private int facingDirection = 1;

    private bool isHoldingJump;
    private float jumpHoldTimer;

    private bool isSlamming;
    private float slamJumpTimer;
    private bool wasGrounded;

    private bool isDashing;
    private bool airDashAvailable = true;
    private float dashTimer;
    private float dashCooldownTimer;
    private float dashDirection;

    private float wallGrabTimer;
    private float wallSlideTimer;

    private float wallJumpLockTimer;
    private float wallJumpStartX;
    private float wallJumpTargetX;

    private Collider2D ignoredOneWayPlatform;
    private float dropThroughTimer;

    private bool isScaling;
    private float scaleTimer;
    private Vector3 scaleStart;

    private float lastWalkParticleTime;
    private float lastWallSlideParticleTime;
    private bool wasSlammingLastFrame;
    private int lastHorizontalDirection;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<CapsuleCollider2D>();

        if (playerVisual == null)
        {
            Animator childAnimator = GetComponentInChildren<Animator>();

            if (childAnimator != null)
            {
                playerVisual = childAnimator.transform;
            }
        }

        if (playerVisual == null)
        {
            Debug.LogError(
                "Player Visual is not assigned. Create a child object " +
                "containing the SpriteRenderer and Animator, then assign it.",
                this
            );

            playerVisual = transform;
        }

        animator = playerVisual.GetComponent<Animator>();

        if (animator == null)
        {
            animator = playerVisual.GetComponentInChildren<Animator>();
        }

        baseVisualScale = playerVisual.localScale;
        baseVisualScale.x = Mathf.Abs(baseVisualScale.x);
        baseVisualScale.y = Mathf.Abs(baseVisualScale.y);

        facingDirection =
            playerVisual.localScale.x >= 0f
                ? 1
                : -1;

        // Keep the root object's collider scale unchanged.
        if (playerVisual != transform)
        {
            transform.localScale = Vector3.one;
        }

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
            dashTrail.Clear();
        }

        ApplyNormalVisualScale();

        wasGrounded = IsGrounded();
    }

    private void OnDisable()
    {
        RestoreOneWayPlatformCollision();

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
            dashTrail.Clear();
        }


    }

    private void Update()
    {
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        float verticalInput = Input.GetAxisRaw("Vertical");

        UpdateFacingDirection(horizontalInput);

        bool grounded = IsGrounded();
        bool touchingWall = IsTouchingWall() && !grounded;

        bool usingWallMovement =
            touchingWall &&
            (body.linearVelocity.y <= 0f ||
             verticalInput > InputThreshold);

        UpdateTimers();

        // set animator parameters based on player state
        if (animator != null)
        {
            animator.SetBool("OnWall", touchingWall);
            animator.SetBool("Grounded", grounded);
        }

        if (grounded && !isDashing)
        {
            airDashAvailable = true;
        }

        TryStartDash(horizontalInput, grounded);
        UpdateRunAnimation(horizontalInput, grounded);

        if (isDashing)
        {

        

            UpdateDash();
            UpdateScale();
            return;
        }

        UpdateHorizontalMovement(
            horizontalInput,
            touchingWall,
            usingWallMovement
        );

        if (usingWallMovement)
        {
            HandleWallMovement(verticalInput);
        }
        else
        {
            HandleGroundMovement(grounded);
        }

        HandleGroundSlam(
            grounded,
            usingWallMovement
        );

        HandleJumpHold();
        HandleLanding(grounded);
        LimitFallSpeed(usingWallMovement);
        wasGrounded = grounded;


        UpdateScale();


    }

    private void UpdateTimers()
    {
        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -= Time.deltaTime;
        }

        if (slamJumpTimer > 0f)
        {
            slamJumpTimer -= Time.deltaTime;
        }

        if (dropThroughTimer > 0f)
        {
            dropThroughTimer -= Time.deltaTime;

            if (dropThroughTimer <= 0f)
            {
                RestoreOneWayPlatformCollision();
            }
        }
    }

    private void UpdateRunAnimation(
        float horizontalInput,
        bool grounded)
    {
        if (animator == null)
        {
            return;
        }

        bool isRunning =
            grounded &&
            !isDashing &&
            Mathf.Abs(horizontalInput) > InputThreshold;

        animator.SetBool("Run", isRunning);
    }

    private void UpdateFacingDirection(float horizontalInput)
    {
        if (horizontalInput > InputThreshold)
        {
            facingDirection = 1;
        }
        else if (horizontalInput < -InputThreshold)
        {
            facingDirection = -1;
        }
    }

    private void TryStartDash(
        float horizontalInput,
        bool grounded)
    {
        bool dashPressed =
            Input.GetKeyDown(KeyCode.LeftShift) ||
            Input.GetKeyDown(KeyCode.RightShift);

        if (!dashPressed ||
            isDashing ||
            dashCooldownTimer > 0f)
        {
            return;
        }

        if (!grounded && !airDashAvailable)
        {
            return;
        }

        StartDash(horizontalInput, grounded);
    }

    private void StartDash(
        float horizontalInput,
        bool grounded)
    {
        dashDirection = GetDashDirection(horizontalInput);
        facingDirection = dashDirection > 0f ? 1 : -1;

        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;

        isHoldingJump = false;
        jumpHoldTimer = 0f;

        isSlamming = false;
        slamJumpTimer = 0f;

        wallGrabTimer = 0f;
        wallSlideTimer = 0f;
        wallJumpLockTimer = 0f;

        if (!grounded)
        {
            airDashAvailable = false;
        }

        body.gravityScale = 0f;

        SetVelocity(
            dashDirection * dashSpeed,
            0f
        );


        if (dashTrail != null)
        {
            dashTrail.Clear();
            dashTrail.emitting = true;
        }

        StartScale(dashScale);
    }

    private float GetDashDirection(float horizontalInput)
    {
        if (Mathf.Abs(body.linearVelocity.x) > InputThreshold)
        {
            return Mathf.Sign(body.linearVelocity.x);
        }

        if (Mathf.Abs(horizontalInput) > InputThreshold)
        {
            return Mathf.Sign(horizontalInput);
        }

        return facingDirection;
    }

    private void UpdateDash()
    {
        dashTimer -= Time.deltaTime;

        SetVelocity(
            dashDirection * dashSpeed,
            0f
        );

        if (dashTimer <= 0f)
        {
            EndDash();
        }
    }

    private void EndDash()
    {
        isDashing = false;
        body.gravityScale = DefaultGravity;

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
        }

        SetVelocity(
            dashDirection * dashExitSpeed,
            body.linearVelocity.y
        );
    }

    private void UpdateHorizontalMovement(
        float horizontalInput,
        bool touchingWall,
        bool usingWallMovement)
    {
        if (wallJumpLockTimer > 0f)
        {
            wallJumpLockTimer -= Time.deltaTime;

            float progress =
                1f -
                wallJumpLockTimer /
                Mathf.Max(wallJumpLockDuration, 0.001f);

            float horizontalSpeed = Mathf.Lerp(
                wallJumpStartX,
                wallJumpTargetX,
                Mathf.Clamp01(progress)
            );

            SetVelocity(
                horizontalSpeed,
                body.linearVelocity.y
            );

            return;
        }

        bool pressingIntoWall =
            touchingWall &&
            Mathf.Abs(horizontalInput) > InputThreshold &&
            Mathf.Sign(horizontalInput) == facingDirection;

        if (pressingIntoWall && !usingWallMovement)
        {
            SetVelocity(
                0f,
                body.linearVelocity.y
            );

            return;
        }

        SetVelocity(
            horizontalInput * speed,
            body.linearVelocity.y
        );
    }

    private void HandleWallMovement(float verticalInput)
    {
        body.gravityScale = 0f;
        wallGrabTimer += Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            WallJump();
            return;
        }

        if (wallGrabTimer < wallGrabDelay)
        {
            float clingSpeed =
                Mathf.Max(
                    0.5f,
                    wallSlideSpeed * 0.2f
                );

            SetVelocity(
                0f,
                -clingSpeed
            );

            return;
        }

        if (verticalInput > InputThreshold)
        {
            SetVelocity(
                0f,
                verticalInput * wallClimbSpeed
            );

            return;
        }

        wallSlideTimer += Time.deltaTime;

        float slideSpeed = Mathf.Min(
            wallSlideSpeed +
            wallSlideTimer * wallSlideAcceleration,
            maxWallSlideSpeed
        );

        SetVelocity(
            0f,
            -slideSpeed
        );
    }

    private void HandleGroundMovement(bool grounded)
    {
        body.gravityScale = DefaultGravity;

        wallGrabTimer = 0f;
        wallSlideTimer = 0f;

        if (!grounded)
        {
            return;
        }

        bool dropThroughPressed =
            Input.GetKey(KeyCode.S) &&
            Input.GetKeyDown(KeyCode.Space);

        if (dropThroughPressed &&
            TryDropThroughPlatform())
        {
            return;
        }

        // emit movement particles when changing direction on ground
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        int currentDirection = Mathf.Abs(horizontalInput) > InputThreshold ? 
            (horizontalInput > 0 ? 1 : -1) : 0;

        if (movementParticles != null &&
            currentDirection != 0 &&
            lastHorizontalDirection != currentDirection)
        {
            movementParticles.Emit(5);  // burst of 5 particles on direction change
            lastHorizontalDirection = currentDirection;
        }
        else if (currentDirection == 0)
        {
            lastHorizontalDirection = 0;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            Jump();
        }
    }

    private void Jump()
    {
        bool useSlamJump =
            isSlamming ||
            slamJumpTimer > 0f;

        float currentJumpPower =
            useSlamJump
                ? slamJumpPower
                : jumpPower;

        isSlamming = false;
        slamJumpTimer = 0f;

        body.gravityScale = DefaultGravity;

        SetVelocity(
            body.linearVelocity.x,
            currentJumpPower
        );

        BeginJumpHold();

        // trigger jump animation
        if (animator != null)
        {
            animator.SetTrigger("Jump");
        }

        // play jump particle
        if (jumpParticles != null)
        {
            jumpParticles.Play();
        }

        StartScale(
            useSlamJump
                ? slamJumpScale
                : jumpScale
        );
    }

    private void WallJump()
    {
        wallJumpStartX = body.linearVelocity.x;
        wallJumpTargetX = -facingDirection * wallJumpX;
        wallJumpLockTimer = wallJumpLockDuration;

        isSlamming = false;
        slamJumpTimer = 0f;

        SetVelocity(
            wallJumpStartX,
            wallJumpY
        );

        BeginJumpHold();

        facingDirection *= -1;

        wallGrabTimer = 0f;
        wallSlideTimer = 0f;

        // trigger jump animation
        if (animator != null)
        {
            animator.SetTrigger("Jump");
        }

        // emit wall jump particle burst
        if (movementParticles != null)
        {
            movementParticles.Emit(8);  // burst of 8 particles on wall jump
        }

        StartScale(jumpScale);
    }

    private void BeginJumpHold()
    {
        isHoldingJump = true;
        jumpHoldTimer = 0f;
    }

    private void HandleJumpHold()
    {
        if (!isHoldingJump)
        {
            return;
        }

        bool canContinueJump =
            Input.GetKey(KeyCode.Space) &&
            jumpHoldTimer < maxJumpHoldTime;

        if (!canContinueJump)
        {
            isHoldingJump = false;
            return;
        }

        SetVelocity(
            body.linearVelocity.x,
            body.linearVelocity.y +
            jumpHoldForce * Time.deltaTime
        );

        jumpHoldTimer += Time.deltaTime;
    }

    private void HandleGroundSlam(
        bool grounded,
        bool usingWallMovement)
    {
        if (Input.GetKeyDown(KeyCode.S) &&
            !grounded &&
            !usingWallMovement &&
            !isSlamming)
        {
            StartGroundSlam();
        }

        if (!isSlamming)
        {
            return;
        }

        SetVelocity(
            body.linearVelocity.x,
            body.linearVelocity.y -
            slamAcceleration * Time.deltaTime
        );
    }

    private void StartGroundSlam()
    {
        isSlamming = true;
        isHoldingJump = false;

        jumpHoldTimer = 0f;
        slamJumpTimer = 0f;

        body.gravityScale = slamGravity;

        SetVelocity(
            body.linearVelocity.x,
            -slamInitialSpeed
        );

        StartScale(slamScale);
    }

    private void HandleLanding(bool grounded)
    {
        if (!grounded ||
            body.linearVelocity.y > InputThreshold)
        {
            return;
        }

        isHoldingJump = false;
        jumpHoldTimer = 0f;

        if (!isSlamming)
        {
            return;
        }

        isSlamming = false;
        slamJumpTimer = slamJumpWindow;
        body.gravityScale = DefaultGravity;

        // play slam land particle
        if (slamLandParticles != null)
        {
            slamLandParticles.Play();
        }

    }

    

    private bool TryDropThroughPlatform()
    {
        Collider2D platform = GetOneWayPlatformBelow();

        if (platform == null)
        {
            return false;
        }

        RestoreOneWayPlatformCollision();

        ignoredOneWayPlatform = platform;
        dropThroughTimer = dropThroughDuration;

        Physics2D.IgnoreCollision(
            playerCollider,
            ignoredOneWayPlatform,
            true
        );

        isHoldingJump = false;
        jumpHoldTimer = 0f;

        SetVelocity(
            body.linearVelocity.x,
            -dropThroughSpeed
        );

        return true;
    }

    private Collider2D GetOneWayPlatformBelow()
    {
        Bounds bounds = playerCollider.bounds;

        Vector2 checkSize = new Vector2(
            bounds.size.x * groundCheckWidth,
            groundCheckDistance
        );

        Vector2 checkCenter = new Vector2(
            bounds.center.x,
            bounds.min.y -
            groundCheckDistance * 0.5f
        );

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            checkCenter,
            checkSize,
            0f,
            oneWayPlatformLayer
        );

        foreach (Collider2D hit in hits)
        {
            if (!IsValidSurface(hit))
            {
                continue;
            }

            if (hit.GetComponent<PlatformEffector2D>() == null)
            {
                continue;
            }

            return hit;
        }

        return null;
    }

    private void RestoreOneWayPlatformCollision()
    {
        if (ignoredOneWayPlatform == null)
        {
            return;
        }

        Physics2D.IgnoreCollision(
            playerCollider,
            ignoredOneWayPlatform,
            false
        );

        ignoredOneWayPlatform = null;
        dropThroughTimer = 0f;
    }

    private void StartScale(Vector2 multiplier)
    {
        if (playerVisual == null)
        {
            return;
        }

        scaleStart = new Vector3(
            baseVisualScale.x *
            multiplier.x *
            facingDirection,

            baseVisualScale.y *
            multiplier.y,

            baseVisualScale.z
        );

        playerVisual.localScale = scaleStart;

        scaleTimer = 0f;
        isScaling = true;
    }

    private void UpdateScale()
    {
        if (playerVisual == null)
        {
            return;
        }

        Vector3 targetScale = new Vector3(
            baseVisualScale.x * facingDirection,
            baseVisualScale.y,
            baseVisualScale.z
        );

        if (!isScaling)
        {
            playerVisual.localScale = targetScale;
            return;
        }

        scaleTimer += Time.deltaTime;

        float duration =
            Mathf.Max(scaleDuration, 0.001f);

        float progress = Mathf.Clamp01(
            scaleTimer / duration
        );

        playerVisual.localScale = Vector3.Lerp(
            scaleStart,
            targetScale,
            progress
        );

        isScaling = progress < 1f;
    }

    private void ApplyNormalVisualScale()
    {
        if (playerVisual == null)
        {
            return;
        }

        playerVisual.localScale = new Vector3(
            baseVisualScale.x * facingDirection,
            baseVisualScale.y,
            baseVisualScale.z
        );
    }

    private void SetVelocity(float x, float y)
    {
        body.linearVelocity = new Vector2(x, y);
    }

    private bool IsGrounded()
    {
        Bounds bounds = playerCollider.bounds;

        Vector2 checkSize = new Vector2(
            bounds.size.x * groundCheckWidth,
            groundCheckDistance
        );

        Vector2 checkCenter = new Vector2(
            bounds.center.x,
            bounds.min.y -
            groundCheckDistance * 0.5f
        );

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            checkCenter,
            checkSize,
            0f
        );

        foreach (Collider2D hit in hits)
        {
            if (IsValidSurface(hit))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsTouchingWall()
    {
        Bounds bounds = playerCollider.bounds;

        Vector2 checkSize = new Vector2(
            wallCheckDistance,
            bounds.size.y * wallCheckHeight
        );

        float sideX =
            facingDirection > 0
                ? bounds.max.x +
                  wallCheckDistance * 0.5f
                : bounds.min.x -
                  wallCheckDistance * 0.5f;

        Vector2 checkCenter = new Vector2(
            sideX,
            bounds.center.y
        );

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            checkCenter,
            checkSize,
            0f,
            wallLayer
        );

        foreach (Collider2D hit in hits)
        {
            if (IsValidSurface(hit))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsValidSurface(Collider2D surface)
    {
        if (surface == null)
        {
            return false;
        }

        if (surface == playerCollider)
        {
            return false;
        }

        if (surface == ignoredOneWayPlatform)
        {
            return false;
        }

        if (surface.isTrigger)
        {
            return false;
        }

        if (surface.transform == transform ||
            surface.transform.IsChildOf(transform))
        {
            return false;
        }

        return true;
    }

    public void LaunchFromJumpPad(float launchPower)
    {
        isDashing = false;
        isSlamming = false;
        isHoldingJump = false;

        dashTimer = 0f;
        slamJumpTimer = 0f;
        jumpHoldTimer = 0f;

        wallGrabTimer = 0f;
        wallSlideTimer = 0f;
        wallJumpLockTimer = 0f;

        airDashAvailable = true;

        body.gravityScale = DefaultGravity;

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
        }


        SetVelocity(
            body.linearVelocity.x,
            launchPower
        );


        StartScale(jumpPadScale);
    }

    private void OnDrawGizmosSelected()
    {
        CapsuleCollider2D currentCollider =
            playerCollider != null
                ? playerCollider
                : GetComponent<CapsuleCollider2D>();

        if (currentCollider == null)
        {
            return;
        }

        Bounds bounds = currentCollider.bounds;

        Vector2 groundSize = new Vector2(
            bounds.size.x * groundCheckWidth,
            groundCheckDistance
        );

        Vector2 groundCenter = new Vector2(
            bounds.center.x,
            bounds.min.y -
            groundCheckDistance * 0.5f
        );

        Gizmos.DrawWireCube(
            groundCenter,
            groundSize
        );

        Vector2 wallSize = new Vector2(
            wallCheckDistance,
            bounds.size.y * wallCheckHeight
        );

        float wallX =
            facingDirection > 0
                ? bounds.max.x +
                  wallCheckDistance * 0.5f
                : bounds.min.x -
                  wallCheckDistance * 0.5f;

        Vector2 wallCenter = new Vector2(
            wallX,
            bounds.center.y
        );

        Gizmos.DrawWireCube(
            wallCenter,
            wallSize
        );
    }

    private void LimitFallSpeed(bool usingWallMovement)
    {
        // Ground slam has intentionally unlimited downward acceleration.
        // Wall sliding already uses maxWallSlideSpeed.
        if (isSlamming ||
            isDashing ||
            usingWallMovement)
        {
            return;
        }

        if (body.linearVelocity.y < -maxFallSpeed)
        {
            SetVelocity(
                body.linearVelocity.x,
                -maxFallSpeed
            );
        }
    }

}