using UnityEngine;

[DisallowMultipleComponent]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;

    [Header("Input response")]
    [SerializeField] private float normalAcceleration = 42f;
    [SerializeField] private float normalBraking = 58f;
    [SerializeField] private float easierAcceleration = 60f;
    [SerializeField] private float easierBraking = 80f;

    [Header("On-screen directional controls")]
    [SerializeField] private float mobileTurnSpeed = 180f;

    private Rigidbody rb;
    private Vector3 movementInput;
    private Vector3 keyboardMovementInput;
    private Vector3 currentVelocity;
    private bool forwardButtonHeld;
    private bool backwardButtonHeld;
    private bool turnLeftButtonHeld;
    private bool turnRightButtonHeld;
    private bool mobileMoveButtonHeld;
    private bool previousMobileMoveButtonHeld;
    private ThirdPersonCameraFollow cameraFollow;
    private bool metaUpgradeApplied;

    public Vector3 MovementInput => movementInput;
    public float InputMagnitude => movementInput.magnitude;

    private void Awake()
    {
        ApplyMetaUpgrades();
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    public void ApplyMetaUpgrades()
    {
        if (metaUpgradeApplied)
        {
            return;
        }
        moveSpeed += PlayerMetaProgress.MovementSpeedBonus;
        metaUpgradeApplied = true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            ClearMobileControls();
            movementInput = Vector3.zero;
            keyboardMovementInput = Vector3.zero;
            return;
        }

        // Keyboard controls retain their existing world-relative behavior.
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        keyboardMovementInput = Vector3.ClampMagnitude(new Vector3(horizontal, 0f, vertical), 1f);

        // The mobile D-pad's up/down buttons are relative to the character's
        // actual facing direction. Touch movement takes priority over keyboard
        // movement while held so mixed input cannot create surprising diagonals.
        if (mobileMoveButtonHeld)
        {
            Vector3 facing = transform.forward;
            facing.y = 0f;
            facing = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector3.forward;
            float forwardInput = (forwardButtonHeld ? 1f : 0f) - (backwardButtonHeld ? 1f : 0f);
            movementInput = facing * forwardInput;
        }
        else
        {
            movementInput = keyboardMovementInput;
        }

        float turnInput = (turnRightButtonHeld ? 1f : 0f) - (turnLeftButtonHeld ? 1f : 0f);
        if (Mathf.Abs(turnInput) > 0.001f)
        {
            CacheCameraFollow();
            if (cameraFollow != null)
            {
                // Positive yaw turns right; negative yaw turns left. The camera
                // heading then drives the same smooth player-facing system used
                // by mouse-look.
                cameraFollow.RotateHeadingFromMobileInput(turnInput * mobileTurnSpeed * Time.deltaTime);
            }
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
        {
            return;
        }

        if (previousMobileMoveButtonHeld && !mobileMoveButtonHeld && keyboardMovementInput.sqrMagnitude < 0.0001f)
        {
            // Touch movement should stop on release, without the keyboard
            // acceleration/braking tail used for smoother desktop movement.
            currentVelocity = Vector3.zero;
        }
        previousMobileMoveButtonHeld = mobileMoveButtonHeld;

        Vector3 targetVelocity = movementInput * moveSpeed;
        bool easing = PlayerPreferences.EasierControls;
        float response = targetVelocity.sqrMagnitude > 0.0001f
            ? (easing ? easierAcceleration : normalAcceleration)
            : (easing ? easierBraking : normalBraking);

        currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, response * Time.fixedDeltaTime);
        rb.MovePosition(rb.position + currentVelocity * Time.fixedDeltaTime);

        if (cameraFollow == null)
        {
            float turnInput = (turnRightButtonHeld ? 1f : 0f) - (turnLeftButtonHeld ? 1f : 0f);
            if (Mathf.Abs(turnInput) > 0.001f)
            {
                rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, turnInput * mobileTurnSpeed * Time.fixedDeltaTime, 0f));
            }
        }
    }

    public void SetMobileButton(MobileMovementDirection direction, bool isHeld)
    {
        if (isHeld && Time.timeScale <= 0f)
        {
            return;
        }

        switch (direction)
        {
            case MobileMovementDirection.Forward:
                forwardButtonHeld = isHeld;
                break;
            case MobileMovementDirection.Backward:
                backwardButtonHeld = isHeld;
                break;
            case MobileMovementDirection.TurnLeft:
                turnLeftButtonHeld = isHeld;
                break;
            case MobileMovementDirection.TurnRight:
                turnRightButtonHeld = isHeld;
                break;
        }

        mobileMoveButtonHeld = forwardButtonHeld || backwardButtonHeld;
    }

    private void CacheCameraFollow()
    {
        if (cameraFollow != null && cameraFollow.isActiveAndEnabled)
        {
            return;
        }

        Camera mainCamera = Camera.main;
        cameraFollow = mainCamera != null ? mainCamera.GetComponent<ThirdPersonCameraFollow>() : null;
    }

    private void ClearMobileControls()
    {
        forwardButtonHeld = false;
        backwardButtonHeld = false;
        turnLeftButtonHeld = false;
        turnRightButtonHeld = false;
        mobileMoveButtonHeld = false;
        currentVelocity = Vector3.zero;
    }

    private void OnDisable()
    {
        currentVelocity = Vector3.zero;
        movementInput = Vector3.zero;
        keyboardMovementInput = Vector3.zero;
        ClearMobileControls();
    }
}
