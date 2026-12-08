
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class DogMovement : MonoBehaviour
{
    public DogBase dogBase;

    [Header("Soul & Speed")]
    public float soulCount;
    public int totalSoulCount;
    public float speed;

    [Header("Movement")]
    public float acceleration = 18f;
    public float naturalDeceleration = 7f;
    public float braking = 28f;
    public float reverseSpeedMultiplier = 0.55f;
    public float reverseAcceleration = 14f;
    public float reverseDeceleration = 10f;
    public float stopThreshold = 0.05f;

    [Header("Turning")]
    public float turn;
    public float turnSmoothness = 10f;
    public float uprightSmoothness = 18f;
    public float lowSpeedTurnMultiplier = 0.45f;

    [Header("Ground")]
    public float groundCheckDistance = 0.35f;
    public float groundRayHeight = 0.5f;
    public float groundRayInset = 0.05f;
    public LayerMask groundLayer;
    public float groundAngleLerpSpeed = 15f;

    [Header("Drift")]
    [Range(0f, 1f)]
    public float driftForwardMultiplier = 0.9f;

    [Range(0f, 1f)]
    public float driftSideMultiplier = 0.35f;

    [Header("Air Turning")]
    public float maxAirTurnAngle = 90f;
    public float airTurnSmoothness = 10f;
    public float airUprightSmoothness = 25f;

    [Header("Wall Collision")]
    public string wallTag = "Wall";
    public float wallSkin = 0.03f;
    public float wallCheckDistance = 0.1f;
    public int wallSlideIterations = 3;

    private float fireworkTimer, fireworkJump;
    private float pepperTimer, pepperMult;
    private float boneTimer, boneScale;
    public bool hasPackage = false;
    [SerializeField] private GameObject package;
    public AudioSource audioSource;
    public AudioClip DogEating;
    public AudioClip SprintSFX;
    [Header("Animations")]
    public float walkAnimationSpeed = 2f;
    public float runAnimationSpeed = 5f;
    public Animator animator;

    private string currentAnimation;


    public float currentSpeed;
    private float targetTurn;
    private float airTurnAngle;
    private float airTurnInput;

    private bool grounded, wasGrounded, drifting;
    private float driftDirection;

    private Vector3 driftForward;
    private Vector3 groundNormal = Vector3.up;
    private Vector3 airForward;

    private Collider dogCollider;
    private Vector3 startScale;
    private bool wKey, sKey;


    void Start()
    {
        dogCollider = GetComponent<Collider>();
        startScale = transform.localScale;

        soulCount = 30f;
        totalSoulCount += 30;

        speed = soulCount * dogBase.speed;
        currentSpeed = 0f;

        airForward = HorizontalForward();
    }


    void Update()
    {
        float dt = Time.deltaTime;

        soulCount = Mathf.Max(
            0f,
            soulCount - dogBase.soulConsump * dt
        );

        speed = soulCount * dogBase.speed;

        UpdateGround();
        GroundStateChange();
        if (!drifting)
            UpdateAnimation();

        UpdatePowerups(dt);
        HandleDrift();

        Move(dt);
        Turn(dt);

        if (grounded)
            GroundUpright(dt);
        else
            AirUpright(dt);
    }

    void UpdateAnimation()
    {
        if (animator == null) return;

        string targetAnimation;

        if (currentSpeed < 0.1f)
            targetAnimation = "Idle";
        else if (currentSpeed < runAnimationSpeed)
            targetAnimation = "Walking";
        else
            targetAnimation = "Running";

        ChangeAnimation(targetAnimation);

        if (targetAnimation == "Idle")
        {
            animator.speed = 1f;
        }
        else
        {
            // Increase animation speed as movement speed increases
            float animationSpeed = Mathf.Abs(currentSpeed) / walkAnimationSpeed;

            animator.speed = Mathf.Clamp(animationSpeed, 0.5f, 2.5f);
        }
    }

    public void ChangeAnimation(string animationName)
    {
        if (animator == null) return;

        if (!animator.GetCurrentAnimatorStateInfo(0).IsName(animationName))
            animator.Play(animationName);
    }

    void HandleDrift()
    {
        bool wasDrifting = drifting;

        drifting = false;
        driftDirection = 0f;

        if (Keyboard.current == null || !grounded)
            return;

        bool driftPressed = Keyboard.current.spaceKey.isPressed;

        if (Gamepad.current != null)
        {
            driftPressed |=
                Gamepad.current.rightTrigger.isPressed ||
                Gamepad.current.leftTrigger.isPressed;
        }

        if (!driftPressed)
            return;

        float input = 0f;

        if (Keyboard.current.aKey.isPressed)
            input = -1f;

        if (Keyboard.current.dKey.isPressed)
            input = 1f;

        if (Gamepad.current != null)
        {
            Vector2 leftStick = Gamepad.current.leftStick.ReadValue();

            if (leftStick.x < -0.1f)
                input = -1f;

            if (leftStick.x > 0.1f)
                input = 1f;
        }

        if (Mathf.Abs(input) < 0.1f)
            return;

        if (input == -1f)
        {
            ChangeAnimation("LeftDrift");
        }
        if (input == 1f)
        {
            ChangeAnimation("RightDrift");
        }

        // Capture the original forward direction when the drift begins.
        if (!wasDrifting)
        {
            driftForward =
                Vector3.ProjectOnPlane(
                    transform.forward,
                    groundNormal
                ).normalized;
        }

        drifting = true;
        driftDirection = input;
    }


    Vector3 HorizontalForward()
    {
        Vector3 f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);

        if (f.sqrMagnitude < 0.001f)
            f = Vector3.ProjectOnPlane(transform.right, Vector3.up);

        return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
    }


    void Move(float dt)
    {
        if (Keyboard.current == null)
            return;

        bool wKey = Keyboard.current.wKey.isPressed;
        bool sKey = Keyboard.current.sKey.isPressed;

        if (Gamepad.current != null)
        {
            wKey = Gamepad.current.yButton.isPressed;
            sKey = Gamepad.current.aButton.isPressed;

            if (wKey == false)
                wKey = Keyboard.current.wKey.isPressed;

            if (sKey == false)
                sKey = Keyboard.current.sKey.isPressed;
        }

        float target = 0f;

        if (wKey && !sKey)
            target = speed;
        else if (sKey && !wKey)
            target = -speed * reverseSpeedMultiplier;

        float accel;

        if (wKey && !sKey)
        {
            accel = currentSpeed < 0f ? braking : acceleration;
        }
        else if (sKey && !wKey)
        {
            accel = currentSpeed > 0f ? braking : reverseAcceleration;
        }
        else
        {
            accel = currentSpeed >= 0f
                ? naturalDeceleration
                : reverseDeceleration;
        }

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            target,
            accel * dt
        );

        currentSpeed = Mathf.Clamp(
            currentSpeed,
            -speed * reverseSpeedMultiplier,
            speed
        );

        if (Mathf.Abs(currentSpeed) < stopThreshold)
            currentSpeed = 0f;

        if (currentSpeed == 0f)
            return;

        Vector3 direction = drifting && grounded
            ? driftForward
            : grounded
                ? Vector3.ProjectOnPlane(
                    transform.forward,
                    groundNormal
                ).normalized
                : airForward;

        Vector3 movement = direction * currentSpeed;

        if (drifting && grounded)
        {
            Vector3 sidewaysDirection =
                Vector3.Cross(groundNormal, direction).normalized;

            movement =
                direction * currentSpeed * driftForwardMultiplier +
                sidewaysDirection * currentSpeed *
                driftDirection * driftSideMultiplier;
        }

        MoveWithWalls(movement * dt);
    }


    void Turn(float dt)
    {
        if (Keyboard.current == null)
            return;

        targetTurn = 0f;

        if (Gamepad.current != null)
        {
            Vector2 leftStick = Gamepad.current.leftStick.ReadValue();

            if (Keyboard.current.aKey.isPressed || leftStick.x < -0.1f)
                targetTurn = -dogBase.turnSpeed;

            if (Keyboard.current.dKey.isPressed || leftStick.x > 0.1f)
                targetTurn = dogBase.turnSpeed;
        }

        if (Keyboard.current.aKey.isPressed)
            targetTurn = -dogBase.turnSpeed;

        if (Keyboard.current.dKey.isPressed)
            targetTurn = dogBase.turnSpeed;

        turn = Mathf.Lerp(
            turn,
            targetTurn,
            1f - Mathf.Exp(-turnSmoothness * dt)
        );

        if (grounded)
            GroundTurn(dt);
        else
            AirTurn(dt);
    }


    void GroundTurn(float dt)
    {
        if (Mathf.Abs(turn) < 0.001f)
            return;

        float speedRatio = speed > 0.01f
            ? Mathf.Clamp01(Mathf.Abs(currentSpeed) / speed)
            : 0f;

        float strength = Mathf.Lerp(
            lowSpeedTurnMultiplier,
            1f,
            speedRatio
        );

        float direction = currentSpeed < 0f ? -1f : 1f;

        transform.Rotate(
            groundNormal,
            turn * strength * direction * dt,
            Space.World
        );
    }


    void AirTurn(float dt)
    {
        float input = 0f;

        if (Keyboard.current.aKey.isPressed)
            input = -1f;

        if (Keyboard.current.dKey.isPressed)
            input = 1f;

        airTurnInput = Mathf.Lerp(
            airTurnInput,
            input,
            1f - Mathf.Exp(-airTurnSmoothness * dt)
        );

        if (Mathf.Abs(airTurnInput) < 0.001f)
            return;

        float requested =
            airTurnInput * dogBase.turnSpeed * dt;

        float remaining =
            maxAirTurnAngle - Mathf.Abs(airTurnAngle);

        if (remaining <= 0f)
            return;

        float rotation =
            Mathf.Clamp(requested, -remaining, remaining);

        airForward =
            Quaternion.AngleAxis(rotation, Vector3.up) *
            airForward;

        airForward =
            Vector3.ProjectOnPlane(airForward, Vector3.up).normalized;

        airTurnAngle =
            Mathf.Clamp(
                airTurnAngle + rotation,
                -maxAirTurnAngle,
                maxAirTurnAngle
            );
    }


    void UpdateGround()
    {
        if (!dogCollider)
        {
            grounded = false;
            return;
        }

        Bounds b = dogCollider.bounds;
        Vector3 c = b.center;

        float x = Mathf.Max(0.01f, b.extents.x - groundRayInset);
        float z = Mathf.Max(0.01f, b.extents.z - groundRayInset);
        float y = b.min.y + groundRayHeight;
        float distance = groundRayHeight + groundCheckDistance;

        Vector3[] points =
        {
            new(c.x - x, y, c.z + z),
            new(c.x + x, y, c.z + z),
            new(c.x - x, y, c.z - z),
            new(c.x + x, y, c.z - z)
        };

        Vector3 normal = Vector3.zero;
        int hits = 0;

        foreach (Vector3 point in points)
        {
            if (Physics.Raycast(
                point,
                Vector3.down,
                out RaycastHit hit,
                distance,
                groundLayer,
                QueryTriggerInteraction.Ignore))
            {
                normal += hit.normal;
                hits++;
            }
        }

        bool centerHit = Physics.Raycast(
            new Vector3(c.x, y, c.z),
            Vector3.down,
            out RaycastHit center,
            distance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        if (!centerHit)
        {
            grounded = false;
            return;
        }

        grounded = true;

        Vector3 targetNormal =
            hits > 0 ? (normal / hits).normalized : center.normal;

        float lerp =
            1f - Mathf.Exp(-groundAngleLerpSpeed * Time.deltaTime);

        groundNormal =
            Vector3.Slerp(
                groundNormal,
                targetNormal,
                lerp
            ).normalized;

        if (Vector3.Dot(groundNormal, Vector3.up) < 0f)
            groundNormal = -groundNormal;
    }


    void GroundStateChange()
    {
        if (grounded && !wasGrounded)
        {
            airTurnAngle = 0f;
            airTurnInput = 0f;

            Vector3 forward =
                Vector3.ProjectOnPlane(
                    transform.forward,
                    groundNormal
                );

            if (forward.sqrMagnitude > 0.001f)
                transform.rotation =
                    Quaternion.LookRotation(
                        forward.normalized,
                        groundNormal
                    );
        }

        if (!grounded && wasGrounded)
        {
            airTurnAngle = 0f;
            airTurnInput = 0f;
            airForward = HorizontalForward();
            drifting = false;

            ForceAirUpright();
        }

        wasGrounded = grounded;
    }


    void GroundUpright(float dt)
    {
        Vector3 forward =
            Vector3.ProjectOnPlane(
                transform.forward,
                groundNormal
            );

        if (forward.sqrMagnitude < 0.001f)
            return;

        Quaternion target =
            Quaternion.LookRotation(
                forward.normalized,
                groundNormal
            );

        float t =
            1f - Mathf.Exp(-uprightSmoothness * dt);

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                target,
                t
            );
    }


    void AirUpright(float dt)
    {
        Vector3 forward =
            Vector3.ProjectOnPlane(
                airForward,
                Vector3.up
            );

        if (forward.sqrMagnitude < 0.001f)
            return;

        Quaternion target =
            Quaternion.LookRotation(
                forward.normalized,
                Vector3.up
            );

        float t =
            1f - Mathf.Exp(-airUprightSmoothness * dt);

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                target,
                t
            );
    }


    void ForceAirUpright()
    {
        Vector3 forward =
            Vector3.ProjectOnPlane(
                airForward,
                Vector3.up
            );

        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;

        transform.rotation =
            Quaternion.LookRotation(
                forward.normalized,
                Vector3.up
            );
    }


    void UpdatePowerups(float dt)
    {
        if (fireworkTimer > 0f)
        {
            fireworkTimer -= dt;
            MoveWithWalls(Vector3.up * fireworkJump * dt);
        }

        if (pepperTimer > 0f)
        {
            pepperTimer -= dt;
            speed *= pepperMult;

            currentSpeed = Mathf.Clamp(
                currentSpeed,
                -speed * reverseSpeedMultiplier,
                speed
            );
        }

        if (boneTimer > 0f)
        {
            boneTimer -= dt;

            transform.localScale = Vector3.Lerp(
                transform.localScale,
                Vector3.one * boneScale,
                dt * 5f
            );
        }
        else
        {
            if (transform.localScale != startScale)
                transform.localScale = Vector3.Lerp(
                    startScale,
                    Vector3.one,
                    dt * 5f
                );
        }
    }


    void MoveWithWalls(Vector3 movement)
    {
        if (movement.sqrMagnitude < 0.000001f)
            return;

        if (!dogCollider)
        {
            transform.position += movement;
            return;
        }

        ResolveWallOverlap();

        Vector3 remaining = movement;

        for (int i = 0; i < wallSlideIterations; i++)
        {
            if (remaining.sqrMagnitude < 0.000001f)
                break;

            Vector3 direction = remaining.normalized;
            float distance = remaining.magnitude;

            if (!CheckWall(
                direction,
                distance + wallCheckDistance,
                out RaycastHit hit))
            {
                transform.position += remaining;
                break;
            }

            float safe =
                Mathf.Max(0f, hit.distance - wallSkin);

            transform.position += direction * safe;

            remaining =
                Vector3.ProjectOnPlane(
                    remaining - direction * safe,
                    hit.normal
                );
        }

        ResolveWallOverlap();
    }


    bool CheckWall(
        Vector3 direction,
        float distance,
        out RaycastHit closest)
    {
        Bounds b = dogCollider.bounds;
        Vector3 center = b.center;

        float radius =
            Mathf.Min(b.extents.x, b.extents.z);

        RaycastHit[] hits;

        if (b.size.y > radius * 2f)
        {
            Vector3 bottom =
                center + Vector3.down *
                (b.size.y * 0.5f - radius);

            Vector3 top =
                center + Vector3.up *
                (b.size.y * 0.5f - radius);

            hits = Physics.CapsuleCastAll(
                bottom,
                top,
                radius,
                direction,
                distance,
                Physics.AllLayers,
                QueryTriggerInteraction.Ignore
            );
        }
        else
        {
            hits = Physics.SphereCastAll(
                center,
                radius,
                direction,
                distance,
                Physics.AllLayers,
                QueryTriggerInteraction.Ignore
            );
        }

        closest = default;
        float closestDistance = float.MaxValue;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            Collider c = hit.collider;

            if (!c ||
                c == dogCollider ||
                c.transform == transform ||
                c.transform.IsChildOf(transform))
                continue;

            if (!c.CompareTag(wallTag) &&
                !c.transform.root.CompareTag(wallTag))
                continue;

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closest = hit;
                found = true;
            }
        }

        return found;
    }


    void ResolveWallOverlap()
    {
        if (!dogCollider)
            return;

        Collider[] overlaps = Physics.OverlapBox(
            dogCollider.bounds.center,
            dogCollider.bounds.extents + Vector3.one * wallSkin,
            Quaternion.identity,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider wall in overlaps)
        {
            if (!wall ||
                wall == dogCollider ||
                wall.transform == transform ||
                wall.transform.IsChildOf(transform))
                continue;

            if (!wall.CompareTag(wallTag) &&
                !wall.transform.root.CompareTag(wallTag))
                continue;

            if (Physics.ComputePenetration(
                dogCollider,
                transform.position,
                transform.rotation,
                wall,
                wall.transform.position,
                wall.transform.rotation,
                out Vector3 direction,
                out float distance))
            {
                transform.position +=
                    direction * (distance + wallSkin);
            }
        }
    }


    public bool IsDrifting() => drifting;

    public float GetCurrentSpeed() => currentSpeed;

    public float GetMaxSpeed() => speed;

    public float GetAirTurnAngle() => airTurnAngle;

    public float GetGroundDistance()
    {
        if (!dogCollider)
            return Mathf.Infinity;

        return grounded ? GetGroundDistanceInternal() : Mathf.Infinity;
    }


    float GetGroundDistanceInternal()
    {
        Bounds b = dogCollider.bounds;

        Vector3 origin =
            new Vector3(
                b.center.x,
                b.min.y + groundRayHeight,
                b.center.z
            );

        if (Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            groundRayHeight + groundCheckDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore))
        {
            return Mathf.Max(
                0f,
                hit.distance - groundRayHeight
            );
        }

        return Mathf.Infinity;
    }


    public void ApplyFireWork(
        float duration,
        float jumpStrength)
    {
        fireworkTimer = duration;
        fireworkJump = jumpStrength;
    }


    public void ApplyPepper(
        float duration,
        float multi)
    {
        if(audioSource != null && DogEating != null)
            {
                audioSource.PlayOneShot(DogEating);
            }
        pepperTimer = duration;
        pepperMult = multi;
    }


    public void ApplyBone(
        float duration,
        float scale)
    {
        boneTimer = duration;
        boneScale = scale;
    }


    public void SetHasPackage(bool hasPackage)
    {
        this.hasPackage = hasPackage;
        //package.SetActive(hasPackage);
    }
}
