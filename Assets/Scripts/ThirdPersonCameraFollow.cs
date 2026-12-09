using UnityEngine;

/// <summary>
/// Smooth third-person camera shared by all gameplay levels. Mouse-look rotates the
/// view independently of world-relative keyboard movement.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]
public sealed class ThirdPersonCameraFollow : MonoBehaviour
{
    [Header("Framing")]
    [SerializeField] private float followDistance = 9f;
    [SerializeField] private float followHeight = 6.8f;
    [SerializeField] private float pivotHeight = 0.9f;
    [SerializeField] private float lookAheadDistance = 2f;
    [SerializeField] private float followSmoothTime = 0.18f;
    [SerializeField] private float headingSmoothSpeed = 12f;

    [Header("Mouse look")]
    [SerializeField] private float mouseSensitivity = 2.8f;
    [SerializeField] private float minimumPitch = 12f;
    [SerializeField] private float maximumPitch = 45f;

    [Header("Camera collision")]
    [SerializeField] private float collisionRadius = 0.24f;
    [SerializeField] private float collisionPadding = 0.2f;

    [Header("Responsive framing")]
    [SerializeField] private float narrowScreenMaxFovIncrease = 7f;
    [SerializeField] private float narrowScreenMaxDistanceIncrease = 0.12f;

    private Transform target;
    private Camera followCamera;
    private Vector3 positionVelocity;
    private Vector3 smoothedHeading = Vector3.forward;
    private readonly RaycastHit[] castHits = new RaycastHit[64];
    private float baseFieldOfView;
    private float headingYaw;
    private float pitch;
    private float smoothedPitch;
    private bool initialized;
    private bool mouseLookEstablished;
    private bool mobileHeadingEstablished;

    /// <summary>Horizontal direction the camera and player are currently aiming toward.</summary>
    public Vector3 AimDirection => smoothedHeading.sqrMagnitude > 0.001f
        ? smoothedHeading.normalized
        : Vector3.forward;

    /// <summary>True after the mobile turn controls have selected a heading.</summary>
    public bool MobileHeadingEstablished => mobileHeadingEstablished;

    private void Awake()
    {
        followCamera = GetComponent<Camera>();
    }

    public void Initialize(Transform followTarget)
    {
        target = followTarget;
        if (target == null || followCamera == null)
        {
            return;
        }

        baseFieldOfView = Mathf.Clamp(followCamera.fieldOfView + 4f, 58f, 70f);
        followCamera.fieldOfView = baseFieldOfView;

        Vector3 initialHeading = Vector3.forward;
        headingYaw = Mathf.Atan2(initialHeading.x, initialHeading.z) * Mathf.Rad2Deg;
        smoothedHeading = initialHeading;
        pitch = GetDefaultPitch();
        smoothedPitch = pitch;

        SnapToTarget();
        initialized = true;
        SetGameplayCursor(true);
    }

    /// <summary>Applies relative mouse movement to the orbiting view.</summary>
    public bool ApplyMouseLook(Vector2 mouseDelta)
    {
        if (!initialized || Time.timeScale <= 0f || mouseDelta.sqrMagnitude < 0.000001f)
        {
            return false;
        }

        float sensitivity = mouseSensitivity * (PlayerPreferences.MouseSensitivity / 2.8f);
        float verticalSign = PlayerPreferences.InvertMouseY ? 1f : -1f;
        headingYaw = Mathf.Repeat(headingYaw + mouseDelta.x * sensitivity, 360f);
        pitch = Mathf.Clamp(pitch + mouseDelta.y * sensitivity * verticalSign, minimumPitch, maximumPitch);
        mouseLookEstablished = true;
        return true;
    }

    /// <summary>Turns the camera and player heading from held mobile turn controls.</summary>
    public void RotateHeadingFromMobileInput(float yawDegrees)
    {
        if (!initialized || Time.timeScale <= 0f || Mathf.Abs(yawDegrees) < 0.0001f)
        {
            return;
        }

        headingYaw = Mathf.Repeat(headingYaw + yawDegrees, 360f);
        mouseLookEstablished = true;
        mobileHeadingEstablished = true;
    }

    private void LateUpdate()
    {
        if (!initialized || target == null || followCamera == null)
        {
            return;
        }

        if (Time.timeScale <= 0f)
        {
            SetGameplayCursor(false);
            return;
        }

        SetGameplayCursor(true);

        float deltaTime = Time.deltaTime;
        Vector3 movement = new Vector3(
            Input.GetAxisRaw("Horizontal"),
            0f,
            Input.GetAxisRaw("Vertical")
        );

        // Until the player first uses the mouse, retain the earlier camera behavior
        // of trailing keyboard movement. After that, mouse-look controls the heading.
        if (!mouseLookEstablished && movement.sqrMagnitude > 0.001f)
        {
            Vector3 direction = movement.normalized;
            headingYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        Vector3 targetHeading = Quaternion.Euler(0f, headingYaw, 0f) * Vector3.forward;
        float rotationBlend = 1f - Mathf.Exp(-headingSmoothSpeed * deltaTime);
        smoothedHeading = Vector3.Slerp(smoothedHeading, targetHeading, rotationBlend).normalized;
        smoothedPitch = Mathf.Lerp(smoothedPitch, pitch, rotationBlend);

        float narrowScreen = GetNarrowScreenFactor();
        float distance = followDistance * (1f + narrowScreenMaxDistanceIncrease * narrowScreen);
        followCamera.fieldOfView = baseFieldOfView + narrowScreenMaxFovIncrease * narrowScreen;

        Vector3 pivot = target.position + Vector3.up * pivotHeight;
        Vector3 lookTarget = pivot + smoothedHeading * lookAheadDistance;
        float verticalOffset = Mathf.Tan(smoothedPitch * Mathf.Deg2Rad) * (distance + lookAheadDistance);
        Vector3 desiredPosition = pivot - smoothedHeading * distance + Vector3.up * verticalOffset;
        desiredPosition = ResolveCameraObstruction(pivot, desiredPosition);

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref positionVelocity,
            followSmoothTime,
            Mathf.Infinity,
            deltaTime
        );
        transform.position = ResolveCameraObstruction(pivot, transform.position);

        Vector3 lookDirection = lookTarget - transform.position;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion desiredRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationBlend);
        }
    }

    private float GetDefaultPitch()
    {
        float distanceToLookTarget = Mathf.Max(0.1f, followDistance + lookAheadDistance);
        return Mathf.Clamp(
            Mathf.Atan2(followHeight - pivotHeight, distanceToLookTarget) * Mathf.Rad2Deg,
            minimumPitch,
            maximumPitch
        );
    }

    private float GetNarrowScreenFactor()
    {
        float aspect = Mathf.Clamp(followCamera.aspect, 0.85f, 1.7778f);
        return 1f - Mathf.InverseLerp(0.85f, 1.7778f, aspect);
    }

    private void SnapToTarget()
    {
        float narrowScreen = GetNarrowScreenFactor();
        float distance = followDistance * (1f + narrowScreenMaxDistanceIncrease * narrowScreen);
        Vector3 pivot = target.position + Vector3.up * pivotHeight;
        Vector3 lookTarget = pivot + smoothedHeading * lookAheadDistance;
        float verticalOffset = Mathf.Tan(pitch * Mathf.Deg2Rad) * (distance + lookAheadDistance);
        Vector3 desiredPosition = pivot - smoothedHeading * distance + Vector3.up * verticalOffset;
        transform.position = ResolveCameraObstruction(pivot, desiredPosition);

        Vector3 lookDirection = lookTarget - transform.position;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        }

        positionVelocity = Vector3.zero;
    }

    private Vector3 ResolveCameraObstruction(Vector3 pivot, Vector3 desiredPosition)
    {
        Vector3 path = desiredPosition - pivot;
        float pathLength = path.magnitude;
        if (pathLength <= 0.001f)
        {
            return desiredPosition;
        }

        Vector3 direction = path / pathLength;
        int hitCount = Physics.SphereCastNonAlloc(
            pivot,
            collisionRadius,
            direction,
            castHits,
            pathLength,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearestDistance = pathLength;
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = castHits[i].transform;
            if (hitTransform == target || hitTransform.IsChildOf(target))
            {
                continue;
            }

            nearestDistance = Mathf.Min(nearestDistance, castHits[i].distance);
        }

        if (nearestDistance < pathLength)
        {
            float safeDistance = Mathf.Max(0.25f, nearestDistance - collisionPadding);
            return pivot + direction * safeDistance;
        }

        return desiredPosition;
    }

    private static void SetGameplayCursor(bool gameplayActive)
    {
        Cursor.lockState = gameplayActive ? CursorLockMode.Confined : CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDisable()
    {
        if (Application.isPlaying)
        {
            SetGameplayCursor(false);
        }
    }
}
