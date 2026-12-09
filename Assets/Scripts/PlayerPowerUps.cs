using System.Text;
using TMPro;
using UnityEngine;

public enum PowerUpType
{
    SpeedBoost,
    RapidFire,
    CoinMagnet,
    DoubleDamage,
    InvincibilityShield,
    HealthBoost
}

/// <summary>Owns the temporary player effects and their HUD timer.</summary>
[DisallowMultipleComponent]
public sealed class PlayerPowerUps : MonoBehaviour
{
    [SerializeField] private float effectDuration = 8f;
    [SerializeField] private float speedMultiplier = 1.45f;
    [SerializeField] private float coinMagnetRadius = 6f;
    [SerializeField] private float coinMagnetSpeed = 8f;

    private PlayerMovement movement;
    private float normalMoveSpeed;
    private float speedRemaining;
    private float rapidFireRemaining;
    private float coinMagnetRemaining;
    private float doubleDamageRemaining;
    private float shieldRemaining;
    private float healthBoostMessageRemaining;
    private string healthBoostMessage;
    private CoinCollect[] sceneCoins;
    private TextMeshProUGUI statusText;
    private PlayerHealth playerHealth;
    private GameObject shieldVisual;
    private int previousTimerSignature = int.MinValue;

    public bool RapidFireActive => rapidFireRemaining > 0f;
    public bool SpeedBoostActive => speedRemaining > 0f;
    public bool CoinMagnetActive => coinMagnetRemaining > 0f;
    public bool DoubleDamageActive => doubleDamageRemaining > 0f;
    public bool ShieldActive => shieldRemaining > 0f;
    public float ProjectileDamageMultiplier => DoubleDamageActive ? 2f : 1f;
    public float NormalMoveSpeed => normalMoveSpeed;
    public float EffectDuration => effectDuration;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.ApplyMetaUpgrades();
        }
        playerHealth = GetComponent<PlayerHealth>();
        normalMoveSpeed = movement != null ? movement.moveSpeed : 0f;
        effectDuration = PlayerMetaProgress.PowerUpDuration;
    }

    private void Start()
    {
        CreateShieldVisual();
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            statusText = RuntimeUI.CreateText(
                canvas.transform,
                "PowerUpStatusText",
                string.Empty,
                Vector2.zero,
                new Vector2(430f, 90f),
                22f,
                TextAlignmentOptions.Center
            );
            statusText.fontStyle = FontStyles.Bold;
            statusText.outlineWidth = 0.16f;
            statusText.outlineColor = new Color(0.03f, 0.06f, 0.09f, 0.95f);
            RectTransform rect = statusText.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 20f);
            rect.sizeDelta = new Vector2(430f, 90f);
        }

        RefreshHud(true);
    }

    public void Activate(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.SpeedBoost:
                speedRemaining = effectDuration;
                if (movement != null)
                {
                    movement.moveSpeed = normalMoveSpeed * speedMultiplier;
                }
                break;
            case PowerUpType.RapidFire:
                rapidFireRemaining = effectDuration;
                break;
            case PowerUpType.CoinMagnet:
                coinMagnetRemaining = effectDuration;
                if (sceneCoins == null)
                {
                    sceneCoins = FindObjectsByType<CoinCollect>(FindObjectsSortMode.None);
                }
                break;
            case PowerUpType.DoubleDamage:
                doubleDamageRemaining = effectDuration;
                break;
            case PowerUpType.InvincibilityShield:
                shieldRemaining = effectDuration;
                if (shieldVisual != null) shieldVisual.SetActive(true);
                break;
            case PowerUpType.HealthBoost:
                bool extraLifeAdded = playerHealth != null && playerHealth.AddExtraLife();
                healthBoostMessage = extraLifeAdded ? "EXTRA LIFE +1" : "LIVES FULL";
                healthBoostMessageRemaining = 2f;
                break;
        }

        RefreshHud(true);
    }

    private void Update()
    {
        AdvanceEffects(Time.deltaTime);
    }

    private void AdvanceEffects(float deltaTime)
    {
        float previousSpeed = speedRemaining;
        speedRemaining = Mathf.Max(0f, speedRemaining - deltaTime);
        rapidFireRemaining = Mathf.Max(0f, rapidFireRemaining - deltaTime);
        coinMagnetRemaining = Mathf.Max(0f, coinMagnetRemaining - deltaTime);
        doubleDamageRemaining = Mathf.Max(0f, doubleDamageRemaining - deltaTime);
        float previousShield = shieldRemaining;
        shieldRemaining = Mathf.Max(0f, shieldRemaining - deltaTime);
        healthBoostMessageRemaining = Mathf.Max(0f, healthBoostMessageRemaining - deltaTime);

        if (previousSpeed > 0f && speedRemaining <= 0f && movement != null)
        {
            movement.moveSpeed = normalMoveSpeed;
        }

        if (coinMagnetRemaining > 0f)
        {
            AttractNearbyCoins();
        }

        if (previousShield > 0f && shieldRemaining <= 0f && shieldVisual != null)
        {
            shieldVisual.SetActive(false);
        }

        RefreshHud(false);
    }

    private void AttractNearbyCoins()
    {
        if (sceneCoins == null)
        {
            sceneCoins = FindObjectsByType<CoinCollect>(FindObjectsSortMode.None);
        }

        float radiusSquared = coinMagnetRadius * coinMagnetRadius;
        for (int i = 0; i < sceneCoins.Length; i++)
        {
            CoinCollect coin = sceneCoins[i];
            if (coin == null || !coin.gameObject.activeInHierarchy || !coin.enabled)
            {
                continue;
            }

            Collider coinCollider = coin.GetComponent<Collider>();
            if (coinCollider == null || !coinCollider.enabled)
            {
                continue;
            }

            Vector3 toPlayer = transform.position - coin.transform.position;
            if (toPlayer.sqrMagnitude <= radiusSquared)
            {
                coin.transform.position = Vector3.MoveTowards(
                    coin.transform.position,
                    transform.position,
                    coinMagnetSpeed * Time.deltaTime
                );
            }
        }
    }

    private void RefreshHud(bool force)
    {
        int speedSeconds = Mathf.CeilToInt(speedRemaining);
        int rapidSeconds = Mathf.CeilToInt(rapidFireRemaining);
        int magnetSeconds = Mathf.CeilToInt(coinMagnetRemaining);
        int damageSeconds = Mathf.CeilToInt(doubleDamageRemaining);
        int shieldSeconds = Mathf.CeilToInt(shieldRemaining);
        int healthMessageSeconds = Mathf.CeilToInt(healthBoostMessageRemaining);
        int signature = speedSeconds | (rapidSeconds << 4) | (magnetSeconds << 8) |
            (damageSeconds << 12) | (shieldSeconds << 16) | (healthMessageSeconds << 20);
        if (!force && signature == previousTimerSignature)
        {
            return;
        }
        previousTimerSignature = signature;

        if (statusText == null)
        {
            return;
        }

        StringBuilder text = new StringBuilder();
        if (speedSeconds > 0)
        {
            text.Append("SPEED BOOST  ").Append(speedSeconds).AppendLine("s");
        }
        if (rapidSeconds > 0)
        {
            text.Append("RAPID FIRE  ").Append(rapidSeconds).AppendLine("s");
        }
        if (magnetSeconds > 0)
        {
            text.Append("COIN MAGNET  ").Append(magnetSeconds).AppendLine("s");
        }
        if (damageSeconds > 0)
        {
            text.Append("DOUBLE DAMAGE  ").Append(damageSeconds).AppendLine("s");
        }
        if (shieldSeconds > 0)
        {
            text.Append("SHIELD  ").Append(shieldSeconds).AppendLine("s");
        }
        if (healthMessageSeconds > 0 && !string.IsNullOrEmpty(healthBoostMessage))
        {
            text.Append(healthBoostMessage).AppendLine();
        }

        statusText.text = text.ToString().TrimEnd();
        statusText.gameObject.SetActive(text.Length > 0);
    }

    private void CreateShieldVisual()
    {
        if (shieldVisual != null)
        {
            return;
        }

        shieldVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shieldVisual.name = "Temporary Invincibility Shield Visual";
        shieldVisual.transform.SetParent(transform, false);
        shieldVisual.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        shieldVisual.transform.localScale = new Vector3(2.2f, 2.45f, 2.2f);
        Collider collider = shieldVisual.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        Renderer renderer = shieldVisual.GetComponent<Renderer>();
        renderer.sharedMaterial = VisualMaterials.Create(
            "Player Invincibility Shield",
            new Color(0.28f, 0.82f, 1f, 0.22f),
            0.25f,
            0.72f,
            new Color(0.08f, 0.48f, 1f) * 0.75f,
            true);
        shieldVisual.SetActive(false);
    }

    private void LateUpdate()
    {
        if (shieldVisual != null && shieldVisual.activeSelf)
        {
            shieldVisual.transform.Rotate(Vector3.up, 26f * Time.deltaTime, Space.Self);
        }
    }
}
