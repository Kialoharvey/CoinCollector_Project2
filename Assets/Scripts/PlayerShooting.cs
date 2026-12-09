using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerShooting : MonoBehaviour
{
    public GameObject projectilePrefab;
    public float shootForce = 30f;
    public float rapidFireInterval = 0.18f;

    [Header("Facing")]
    [SerializeField] private float facingTurnSpeed = 900f;

    private Vector3 shootDirection = Vector3.forward;
    private Vector3 lastMovementDirection = Vector3.forward;
    private PlayerPowerUps powerUps;
    private Rigidbody playerBody;
    private Camera aimCamera;
    private ThirdPersonCameraFollow cameraFollow;
    private Quaternion desiredFacingRotation;
    private float nextRapidFireShotTime;
    private bool mouseAimAvailable;

    private void Awake()
    {
        playerBody = GetComponent<Rigidbody>();
        desiredFacingRotation = transform.rotation;
        CacheAimCamera();
    }

    private void Update()
    {
        // Pause and end screens stop both facing updates and firing.
        if (Time.timeScale <= 0f)
        {
            return;
        }

        CacheAimCamera();

        Vector3 movement = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        if (movement.sqrMagnitude > 0.01f)
        {
            lastMovementDirection = movement.normalized;
        }

        if (powerUps == null)
        {
            powerUps = GetComponent<PlayerPowerUps>();
        }

        Vector3 mousePosition = Input.mousePosition;
        bool pointerOverUi = PointerIsOverUi();
        bool pointerInsideGameView = PointerInsideGameView(mousePosition);
        bool pointerCanAim = !pointerOverUi && pointerInsideGameView;

        // Mouse X/Y are relative deltas, like a third-person shooter. The cursor
        // position itself never moves the character or defines a world point.
        if (pointerCanAim && cameraFollow != null)
        {
            Vector2 mouseDelta = new Vector2(
                Input.GetAxisRaw("Mouse X"),
                Input.GetAxisRaw("Mouse Y")
            );

            if (cameraFollow.ApplyMouseLook(mouseDelta))
            {
                mouseAimAvailable = true;
            }
        }

        if ((mouseAimAvailable || (cameraFollow != null && cameraFollow.MobileHeadingEstablished)) && cameraFollow != null)
        {
            shootDirection = cameraFollow.AimDirection;
        }
        else
        {
            // Before the first mouse-look input, Space and left-click follow the
            // last world-relative movement direction (or the initial forward aim).
            shootDirection = lastMovementDirection;
        }

        UpdateFacing();

        bool mousePressed = Input.GetMouseButtonDown(0) && pointerCanAim;
        bool mouseHeld = Input.GetMouseButton(0) && pointerCanAim;
        bool rapidFire = powerUps != null && powerUps.RapidFireActive;
        bool wantsToShoot = rapidFire
            ? Input.GetKey(KeyCode.Space) || mouseHeld
            : Input.GetKeyDown(KeyCode.Space) || mousePressed;

        if (!wantsToShoot)
        {
            return;
        }

        if (!rapidFire || Time.time >= nextRapidFireShotTime)
        {
            Shoot();
            if (rapidFire)
            {
                nextRapidFireShotTime = Time.time + Mathf.Max(0.07f,
                    rapidFireInterval - PlayerMetaProgress.RapidFireIntervalReduction);
            }
        }
    }

    private void FixedUpdate()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        Quaternion currentRotation = playerBody != null ? playerBody.rotation : transform.rotation;
        Quaternion nextRotation = Quaternion.RotateTowards(
            currentRotation,
            desiredFacingRotation,
            Mathf.Max(0f, facingTurnSpeed) * Time.fixedDeltaTime
        );

        if (playerBody != null)
        {
            playerBody.MoveRotation(nextRotation);
        }
        else
        {
            transform.rotation = nextRotation;
        }
    }

    private void CacheAimCamera()
    {
        if (aimCamera == null || !aimCamera.isActiveAndEnabled)
        {
            aimCamera = Camera.main;
            cameraFollow = aimCamera != null ? aimCamera.GetComponent<ThirdPersonCameraFollow>() : null;
        }
        else if (cameraFollow == null)
        {
            cameraFollow = aimCamera.GetComponent<ThirdPersonCameraFollow>();
        }
    }

    private bool PointerInsideGameView(Vector3 mousePosition)
    {
        return aimCamera != null && aimCamera.pixelRect.Contains(mousePosition);
    }

    private void UpdateFacing()
    {
        Vector3 horizontalDirection = shootDirection;
        horizontalDirection.y = 0f;
        if (horizontalDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        // Player visuals are oriented so their face and transform.forward share
        // the same direction. This keeps mobile forward movement aligned with
        // mouse-look and projectile aim.
        desiredFacingRotation = Quaternion.LookRotation(horizontalDirection.normalized, Vector3.up);
    }

    private static bool PointerIsOverUi()
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        if (EventSystem.current.IsPointerOverGameObject())
        {
            return true;
        }

        // The old Input API may mirror a touch as a mouse click on mobile. Check
        // touch pointer IDs too so pressing a D-pad button can never fire.
        for (int i = 0; i < Input.touchCount; i++)
        {
            if (EventSystem.current.IsPointerOverGameObject(Input.GetTouch(i).fingerId))
            {
                return true;
            }
        }

        return false;
    }

    private void Shoot()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("Projectile prefab is not assigned!");
            return;
        }

        int volleyRank = PlayerMetaProgress.TwinVolleyRank;
        int projectileCount = volleyRank <= 0 ? 1 : volleyRank == 1 ? 2 : 3;
        float spread = volleyRank == 1 ? 6f : volleyRank == 2 ? 8f : 10f;
        float sideDamageMultiplier = volleyRank == 1 ? 0.7f : volleyRank == 2 ? 0.42f : 0.5f;

        for (int i = 0; i < projectileCount; i++)
        {
            float angle = 0f;
            float damageMultiplier = 1f;
            if (volleyRank == 1)
            {
                angle = i == 0 ? -spread : spread;
                damageMultiplier = sideDamageMultiplier;
            }
            else if (volleyRank > 1 && i > 0)
            {
                angle = i == 1 ? -spread : spread;
                damageMultiplier = sideDamageMultiplier;
            }

            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * shootDirection;
            Vector3 spawnPosition = transform.position + direction * 2f + Vector3.up * 0.5f;
            GameObject projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
            Projectile projectileBehaviour = projectile.GetComponent<Projectile>();
            if (projectileBehaviour != null)
            {
                projectileBehaviour.damage = (20f + PlayerMetaProgress.ProjectileDamageBonus) * damageMultiplier;
                projectileBehaviour.lifetime += PlayerMetaProgress.ProjectileLifetimeBonus;
            }

            Rigidbody projectileRb = projectile.GetComponent<Rigidbody>();
            if (projectileRb != null)
            {
                projectileRb.AddForce(direction * (shootForce + PlayerMetaProgress.ProjectileForceBonus), ForceMode.Impulse);
            }
        }
        GameAudioFeedback.PlayShot();
    }
}
