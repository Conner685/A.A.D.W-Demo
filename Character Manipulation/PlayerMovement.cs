using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(MovementModifierController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Orientation")]
    [SerializeField] private Transform orientation;

    [Header("Base Player Stats")]
    [SerializeField] private float baseWalkSpeed = 10f;
    [SerializeField] private float baseSprintSpeedMultiplier = 1.7f;
    [SerializeField] private float baseCrouchSpeedMultiplier = 0.6f;
    [SerializeField] private float baseJumpForce = 7f;
    [SerializeField] private float crouchColliderHeight = 1.2f;
    [SerializeField] private float standingColliderHeight = 2.0f;

    [Header("Movement Tuning")]
    [SerializeField] private float groundAcceleration = 75f;
    [SerializeField] private float airAcceleration = 30f;
    [SerializeField] private float maxGroundSpeedSnapFactor = 0.1f;
    [SerializeField] private float maxAirSpeedSnapFactor = 0.05f;

    [Header("Stamina")]
    [SerializeField] private float baseStaminaCap = 100f;
    [SerializeField] private float staminaDrainRate = 10f;
    [SerializeField] private float staminaRegenRate = 15f;
    [SerializeField] private float jumpStaminaCost = 15f;

    [Header("Physics & Grounding")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.3f;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private LayerMask standUpObstacleMask;
    [SerializeField] private float additionalGravity = 20f;
    [SerializeField] private float groundedStickForce = 5f;
    private Vector3 groundNormal = Vector3.up;

    [SerializeField] private Camera playerCamera;

    //Temp fields
    [SerializeField] private Transform playerModel;
    [SerializeField] private Vector3 normalModelScale = new Vector3(1, 1, 1);
    [SerializeField] private Vector3 crouchModelScale = new Vector3(1, 0.67f, 1);

    public float EffectiveWalkSpeed { get; private set; }
    public float EffectiveSprintSpeedMultiplier { get; private set; }
    public float EffectiveCrouchSpeedMultiplier { get; private set; }
    public float EffectiveJumpForce { get; private set; }
    public float EffectiveStaminaCap { get; private set; }

    private Rigidbody rb;
    private CapsuleCollider capsuleCollider;
    private MovementModifierController modifierController;

    private Vector2 moveInput;
    private bool jumpRequested = false;
    private bool isGrounded;
    private bool isSprinting = false;
    public bool isCrouching = false;
    private float currentStamina;
    private Vector3 originalColliderCenter;

    public bool IsJumpingOrFalling => !isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsuleCollider = GetComponent<CapsuleCollider>();
        modifierController = GetComponent<MovementModifierController>();

        if (orientation == null)
        {
            orientation = transform;
            Debug.LogWarning("PlayerMovement: Orientation transform was not set, defaulting to this object's transform.", this);
        }

        if (groundCheck == null)
        {
            Debug.LogError("GroundCheck transform not assigned in PlayerMovement!");
            groundCheck = new GameObject("GroundCheck").transform;
            groundCheck.SetParent(transform);
            groundCheck.localPosition = new Vector3(0, -capsuleCollider.height / 2f + capsuleCollider.radius, 0);
        }
        rb.freezeRotation = true;

        standingColliderHeight = capsuleCollider.height;
        originalColliderCenter = capsuleCollider.center;

        UpdateEffectiveMovementStats();
        currentStamina = EffectiveStaminaCap;
    }

    void Update()
    {
        if (!isSprinting && currentStamina < EffectiveStaminaCap)
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            currentStamina = Mathf.Min(currentStamina, EffectiveStaminaCap);
        }
    }

    void FixedUpdate()
    {
        GroundCheck();
        HandleHorizontalMovement();
        HandleJump();

        if (!isGrounded)
        {
            rb.AddForce(Vector3.down * additionalGravity, ForceMode.Acceleration);
        }
        else
        {
            if (rb.linearVelocity.y < 0.1f)
            {
                rb.AddForce(Vector3.down * groundedStickForce, ForceMode.Force);
            }
        }
    }

    private void GroundCheck()
    {
        isGrounded = Physics.CheckSphere(
            groundCheck.position,
            groundCheckRadius,
            groundMask,
            QueryTriggerInteraction.Ignore
        );

        if (isGrounded)
        {
            groundNormal = Vector3.up;
        }
    }

    private void HandleHorizontalMovement()
    {
        Vector3 moveDirection = (orientation.right * moveInput.x + orientation.forward * moveInput.y).normalized;

        float targetSpeed = EffectiveWalkSpeed;

        if (isGrounded && isSprinting && !isCrouching && currentStamina > 0)
        {
            targetSpeed *= EffectiveSprintSpeedMultiplier;
            if (moveInput.sqrMagnitude > 0.1f)
            {
                currentStamina -= staminaDrainRate * Time.fixedDeltaTime;
                currentStamina = Mathf.Max(currentStamina, 0);
            }
        }
        else if (isSprinting && currentStamina <= 0)
        {
            isSprinting = false;
        }

        if (isGrounded && isCrouching)
        {
            targetSpeed *= EffectiveCrouchSpeedMultiplier;
        }

        Vector3 currentHorizontalVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        Vector3 targetVelocity = moveDirection * targetSpeed;
        Vector3 velocityDifference = targetVelocity - currentHorizontalVelocity;
        float acceleration = isGrounded ? groundAcceleration : airAcceleration;

        rb.AddForce(new Vector3(velocityDifference.x, 0, velocityDifference.z) * acceleration * Time.fixedDeltaTime, ForceMode.VelocityChange);

        currentHorizontalVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        if (currentHorizontalVelocity.magnitude > targetSpeed && moveInput.sqrMagnitude > 0.01f)
        {
            Vector3 clampedHorizontalVelocity = currentHorizontalVelocity.normalized * targetSpeed;
            float snapFactor = isGrounded ? maxGroundSpeedSnapFactor : maxAirSpeedSnapFactor;
            rb.linearVelocity = new Vector3(
                Mathf.Lerp(currentHorizontalVelocity.x, clampedHorizontalVelocity.x, snapFactor),
                rb.linearVelocity.y,
                Mathf.Lerp(currentHorizontalVelocity.z, clampedHorizontalVelocity.z, snapFactor)
            );
        }
    }

    private void HandleJump()
    {
        if (jumpRequested && isGrounded && currentStamina >= jumpStaminaCost)
        {
            currentStamina -= jumpStaminaCost;
            rb.AddForce(Vector3.up * EffectiveJumpForce, ForceMode.Impulse);
        }
        jumpRequested = false;
    }

    public void SetMoveInput(Vector2 input)
    {
        moveInput = input;
    }

    public void HandleJumpInput()
    {
        jumpRequested = true;
    }

    public void HandleCrouchInput(bool crouchActive)
    {
        if (crouchActive && !isCrouching)
        {
            StartCrouch();
        }
        else if (!crouchActive && isCrouching)
        {
            StopCrouch();
        }
    }

    private void StartCrouch()
    {
        isCrouching = true;
        capsuleCollider.height = crouchColliderHeight;
        playerModel.transform.localScale = crouchModelScale;
        capsuleCollider.center = new Vector3(originalColliderCenter.x, originalColliderCenter.y - (standingColliderHeight - crouchColliderHeight) / 2f, originalColliderCenter.z);
        if (isSprinting) isSprinting = false;
    }

    private void StopCrouch()
    {
        float heightDifference = standingColliderHeight - crouchColliderHeight;
        playerModel.transform.localScale = normalModelScale;


        if (heightDifference <= 0.01f)
        {
            isCrouching = false;
            capsuleCollider.height = standingColliderHeight;
            capsuleCollider.center = originalColliderCenter;
            return;
        }

        float currentCapsuleHeight = capsuleCollider.height;
        Vector3 currentCapsuleCenter_local = capsuleCollider.center;
        float radius = capsuleCollider.radius;

        Vector3 sphereCastOrigin_local = currentCapsuleCenter_local + Vector3.up * (currentCapsuleHeight / 2f - radius + 0.001f);
        Vector3 sphereCastOrigin_world = transform.TransformPoint(sphereCastOrigin_local);
        float castDistance = heightDifference;

        if (Physics.SphereCast(
                sphereCastOrigin_world,
                radius,
                transform.up,
                out RaycastHit hit,
                castDistance,
                standUpObstacleMask,
                QueryTriggerInteraction.Ignore))
        {
            Debug.Log("Cannot stand up, obstacle detected: " + hit.collider.name + " at distance: " + hit.distance + " from cast origin.");
            return;
        }
        isCrouching = false;
        capsuleCollider.height = standingColliderHeight;
        capsuleCollider.center = originalColliderCenter;
    }

    public void SetSprinting(bool sprinting)
    {
        if (sprinting && !isCrouching && isGrounded && currentStamina > 0)
        {
            isSprinting = true;
        }
        else
        {
            isSprinting = false;
        }
    }

    public void UpdateEffectiveMovementStats()
    {
        if (modifierController == null)
        {
            EffectiveWalkSpeed = baseWalkSpeed;
            EffectiveSprintSpeedMultiplier = baseSprintSpeedMultiplier;
            EffectiveCrouchSpeedMultiplier = baseCrouchSpeedMultiplier;
            EffectiveJumpForce = baseJumpForce;
            EffectiveStaminaCap = baseStaminaCap;
            return;
        }
        EffectiveWalkSpeed = baseWalkSpeed * modifierController.GetEffectiveMultiplier(MovementAttribute.WalkSpeed);
        EffectiveSprintSpeedMultiplier = baseSprintSpeedMultiplier * modifierController.GetEffectiveMultiplier(MovementAttribute.SprintSpeedMultiplier);
        EffectiveCrouchSpeedMultiplier = baseCrouchSpeedMultiplier * modifierController.GetEffectiveMultiplier(MovementAttribute.CrouchSpeedMultiplier);
        EffectiveJumpForce = baseJumpForce * modifierController.GetEffectiveMultiplier(MovementAttribute.JumpHeight);
        EffectiveStaminaCap = baseStaminaCap * modifierController.GetEffectiveMultiplier(MovementAttribute.StaminaCap);
        currentStamina = Mathf.Min(currentStamina, EffectiveStaminaCap);
    }
    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}