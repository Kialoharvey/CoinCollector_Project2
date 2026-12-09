using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime boss encounter for the three campaign milestones. It reuses the project's
/// procedural monster art and only gates completion on boss levels.
/// </summary>
public sealed class CampaignBossController : MonoBehaviour
{
    private Rigidbody body;
    private CapsuleCollider bossCollider;
    private MonsterVisual monsterVisual;
    private Transform monsterModel;
    private Vector3 baseModelScale;
    private Transform player;
    private TMP_Text titleText;
    private TMP_Text statusText;
    private Image healthFill;
    private Vector3 desiredMoveDirection;
    private Vector3 chargeDirection;
    private Quaternion desiredRotation;
    private float desiredMoveSpeed;
    private float health;
    private float maximumHealth;
    private float attackCooldown;
    private float warningRemaining;
    private float chargeRemaining;
    private float difficultyScale = 1f;
    private int level;
    private int world;
    private bool defeated;
    private bool introductionActive;

    public bool IsDefeated => defeated;

    public static CampaignBossController Spawn(int level, VisualPalette palette)
    {
        if (!CampaignLevelCatalog.IsBossLevel(level))
        {
            return null;
        }

        GameObject root = new GameObject("Campaign Boss - " + CampaignLevelCatalog.LevelName(level));
        CampaignBossController boss = root.AddComponent<CampaignBossController>();
        boss.Initialize(level, palette);
        return boss;
    }

    private void Initialize(int bossLevel, VisualPalette palette)
    {
        level = CampaignLevelCatalog.ClampLevel(bossLevel);
        world = CampaignLevelCatalog.WorldNumber(level);
        player = GameObject.Find("Player")?.transform;
        body = gameObject.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        bossCollider = gameObject.AddComponent<CapsuleCollider>();
        bossCollider.center = new Vector3(0f, 1.45f, 0f);
        bossCollider.height = 2.9f;
        bossCollider.radius = 1.1f;

        GameObject model = new GameObject("Boss Monster Model");
        monsterModel = model.transform;
        monsterModel.SetParent(transform, false);
        monsterVisual = model.AddComponent<MonsterVisual>();
        monsterVisual.Configure(level, world % 2, palette);
        monsterModel.localPosition = new Vector3(0f, 1.02f, 0f);
        baseModelScale = Vector3.one * 2.25f;
        monsterModel.localScale = baseModelScale;
        BuildBossRegalia();

        maximumHealth = world == 1 ? 120f : world == 2 ? 175f : 235f;
        switch (PlayerPreferences.Difficulty)
        {
            case LevelDifficulty.Easy:
                difficultyScale = 0.82f;
                break;
            case LevelDifficulty.Hard:
                difficultyScale = 1.2f;
                break;
            case LevelDifficulty.Nightmare:
                difficultyScale = 1.48f;
                break;
        }
        maximumHealth *= difficultyScale;
        health = maximumHealth;
        attackCooldown = world == 1 ? 2.1f : 1.75f;
        if (PlayerPreferences.Difficulty == LevelDifficulty.Nightmare)
        {
            attackCooldown *= 0.82f;
        }

        transform.position = FindSpawnPosition();
        desiredRotation = transform.rotation;
        IgnoreObstacleCollisions();
        BuildHud();
        UpdateHud();
    }

    private Vector3 FindSpawnPosition()
    {
        Vector3 playerPosition = player != null ? player.position : Vector3.zero;
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        Vector3 best = new Vector3(0f, 0f, 10f);
        float bestClearance = -1f;

        for (int i = 0; i < 24; i++)
        {
            float angle = (i * 15f + level * 17f) * Mathf.Deg2Rad;
            Vector3 candidate = new Vector3(Mathf.Cos(angle) * 10f, 0f, Mathf.Sin(angle) * 10f);
            float clearance = Vector3.Distance(candidate, playerPosition);
            for (int j = 0; j < obstacles.Length; j++)
            {
                if (obstacles[j] != null)
                {
                    clearance = Mathf.Min(clearance, Vector3.Distance(candidate, obstacles[j].transform.position));
                }
            }

            if (clearance > bestClearance)
            {
                bestClearance = clearance;
                best = candidate;
            }
        }

        return best;
    }

    private void IgnoreObstacleCollisions()
    {
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        for (int i = 0; i < obstacles.Length; i++)
        {
            Collider obstacleCollider = obstacles[i].GetComponent<Collider>();
            if (obstacleCollider != null)
            {
                Physics.IgnoreCollision(bossCollider, obstacleCollider, true);
            }
        }
    }

    private void BuildHud()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("Campaign boss has no Canvas; the encounter will run without a boss health display.");
            return;
        }

        GameObject hud = new GameObject("Campaign Boss HUD", typeof(RectTransform));
        hud.transform.SetParent(canvas.transform, false);
        RectTransform hudRect = hud.GetComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0.5f, 1f);
        hudRect.anchorMax = new Vector2(0.5f, 1f);
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.anchoredPosition = new Vector2(0f, -154f);
        hudRect.sizeDelta = new Vector2(640f, 88f);

        string bossName = world == 1 ? "JUNGLE GUARDIAN" : world == 2 ? "LAVA KING" : "DARK MONSTER KING";
        titleText = RuntimeUI.CreateText(hud.transform, "Boss Name", bossName,
            new Vector2(0f, 64f), new Vector2(620f, 27f), 20f, TextAlignmentOptions.Center);
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = world == 1 ? new Color(0.8f, 1f, 0.46f) :
            world == 2 ? new Color(1f, 0.66f, 0.27f) : new Color(0.64f, 0.83f, 1f);
        titleText.outlineWidth = 0.18f;
        titleText.outlineColor = new Color(0.025f, 0.035f, 0.06f, 0.95f);

        GameObject bar = new GameObject("Boss Health Bar", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(hud.transform, false);
        RectTransform barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.5f, 0f);
        barRect.anchorMax = new Vector2(0.5f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.anchoredPosition = new Vector2(0f, 33f);
        barRect.sizeDelta = new Vector2(510f, 19f);
        Image barImage = bar.GetComponent<Image>();
        barImage.sprite = RuntimeUI.GetButtonSprite();
        barImage.color = new Color(0.055f, 0.045f, 0.07f, 0.92f);

        GameObject fill = new GameObject("Boss Health Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bar.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        healthFill = fill.GetComponent<Image>();
        healthFill.sprite = RuntimeUI.GetButtonSprite();
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        healthFill.color = world == 1 ? new Color(0.36f, 0.82f, 0.2f) :
            world == 2 ? new Color(1f, 0.34f, 0.11f) : new Color(0.35f, 0.58f, 1f);

        ScoreManager scoreManager = Object.FindFirstObjectByType<ScoreManager>();
        int coinGoal = scoreManager != null ? scoreManager.coinsToWin : 0;
        statusText = RuntimeUI.CreateText(hud.transform, "Boss Encounter Status",
            "DEFEAT THE BOSS  •  COLLECT " + coinGoal + " COINS",
            new Vector2(0f, 8f), new Vector2(620f, 22f), 15f, TextAlignmentOptions.Center);
        statusText.fontStyle = FontStyles.Bold;
        statusText.color = new Color(1f, 0.94f, 0.76f);
    }

    private void BuildBossRegalia()
    {
        Transform art = monsterModel.Find("Animated Monster Art");
        if (art == null)
        {
            return;
        }

        Color jewelColor = world == 1 ? new Color(0.45f, 0.96f, 0.2f) :
            world == 2 ? new Color(1f, 0.32f, 0.06f) : new Color(0.46f, 0.35f, 1f);
        Color glowColor = world == 1 ? new Color(0.2f, 0.8f, 0.12f) :
            world == 2 ? new Color(1f, 0.14f, 0.015f) : new Color(0.16f, 0.45f, 1f);
        Material jewel = VisualMaterials.Create("Boss World " + world + " Regalia Jewel",
            jewelColor, 0.38f, 0.78f, glowColor * 1.15f);
        Material trim = VisualMaterials.Create("Boss World " + world + " Regalia Trim",
            world == 1 ? new Color(0.25f, 0.39f, 0.11f) :
            world == 2 ? new Color(0.35f, 0.12f, 0.08f) : new Color(0.14f, 0.12f, 0.34f),
            0.42f, 0.7f);

        AddRegaliaPart("Boss Chest Crest", PrimitiveType.Sphere, art,
            new Vector3(0f, -0.13f, -0.43f), new Vector3(0.34f, 0.28f, 0.13f), jewel, Quaternion.identity);
        AddRegaliaPart("Boss Left Shoulder Guard", PrimitiveType.Sphere, art,
            new Vector3(-0.55f, 0.06f, 0f), new Vector3(0.37f, 0.29f, 0.38f), trim,
            Quaternion.Euler(0f, 0f, -20f));
        AddRegaliaPart("Boss Right Shoulder Guard", PrimitiveType.Sphere, art,
            new Vector3(0.55f, 0.06f, 0f), new Vector3(0.37f, 0.29f, 0.38f), trim,
            Quaternion.Euler(0f, 0f, 20f));

        if (world == 1)
        {
            AddRegaliaPart("Jungle Crown Gem", PrimitiveType.Sphere, art,
                new Vector3(0f, 0.79f, 0.01f), new Vector3(0.3f, 0.32f, 0.27f), jewel, Quaternion.identity);
            AddRegaliaPart("Jungle Leaf Crown Left", PrimitiveType.Capsule, art,
                new Vector3(-0.48f, 0.55f, 0f), new Vector3(0.17f, 0.5f, 0.14f), trim,
                Quaternion.Euler(0f, 0f, 32f));
            AddRegaliaPart("Jungle Leaf Crown Right", PrimitiveType.Capsule, art,
                new Vector3(0.48f, 0.55f, 0f), new Vector3(0.17f, 0.5f, 0.14f), trim,
                Quaternion.Euler(0f, 0f, -32f));
        }
        else if (world == 2)
        {
            AddRegaliaPart("Lava Crown Flame", PrimitiveType.Capsule, art,
                new Vector3(0f, 0.84f, 0f), new Vector3(0.24f, 0.62f, 0.22f), jewel,
                Quaternion.Euler(0f, 0f, -8f));
            AddRegaliaPart("Lava Crown Side Flame Left", PrimitiveType.Capsule, art,
                new Vector3(-0.48f, 0.61f, 0f), new Vector3(0.18f, 0.43f, 0.17f), trim,
                Quaternion.Euler(0f, 0f, 28f));
            AddRegaliaPart("Lava Crown Side Flame Right", PrimitiveType.Capsule, art,
                new Vector3(0.48f, 0.61f, 0f), new Vector3(0.18f, 0.43f, 0.17f), trim,
                Quaternion.Euler(0f, 0f, -28f));
        }
        else
        {
            AddRegaliaPart("Dark Crown Central Rune", PrimitiveType.Cube, art,
                new Vector3(0f, 0.82f, -0.02f), new Vector3(0.23f, 0.34f, 0.18f), jewel,
                Quaternion.Euler(0f, 0f, 45f));
            AddRegaliaPart("Dark Crown Rune Left", PrimitiveType.Sphere, art,
                new Vector3(-0.49f, 0.62f, 0f), new Vector3(0.25f, 0.34f, 0.21f), trim, Quaternion.identity);
            AddRegaliaPart("Dark Crown Rune Right", PrimitiveType.Sphere, art,
                new Vector3(0.49f, 0.62f, 0f), new Vector3(0.25f, 0.34f, 0.21f), trim, Quaternion.identity);
        }
    }

    private static void AddRegaliaPart(string name, PrimitiveType primitive, Transform parent,
        Vector3 position, Vector3 scale, Material material, Quaternion rotation)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localRotation = rotation;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
    }

    private void Update()
    {
        if (defeated)
        {
            return;
        }

        if (player == null)
        {
            player = GameObject.Find("Player")?.transform;
            if (player == null)
            {
                return;
            }
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.01f)
        {
            Vector3 facing = -toPlayer.normalized; // MonsterVisual faces local -Z.
            desiredRotation = Quaternion.LookRotation(facing, Vector3.up);
        }

        if (!introductionActive)
        {
            float tellPulse = warningRemaining > 0f || chargeRemaining > 0f
                ? Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.11f
                : Mathf.Sin(Time.time * 2.5f) * 0.025f;
            monsterModel.localScale = new Vector3(
                baseModelScale.x * (1f + tellPulse),
                baseModelScale.y * (1f - tellPulse * 0.55f),
                baseModelScale.z * (1f + tellPulse));
            monsterModel.localRotation = Quaternion.Euler(
                world == 1 && (warningRemaining > 0f || chargeRemaining > 0f) ? -12f : 0f, 0f, 0f);
        }

        if (world == 1)
        {
            UpdateJungleBoss(toPlayer);
        }
        else
        {
            UpdateRangedBoss(toPlayer);
        }
    }

    private void UpdateJungleBoss(Vector3 toPlayer)
    {
        if (chargeRemaining > 0f)
        {
            desiredMoveDirection = chargeDirection;
            desiredMoveSpeed = 4.4f * difficultyScale;
            chargeRemaining -= Time.deltaTime;
            if (chargeRemaining <= 0f)
            {
                attackCooldown = 2.8f / difficultyScale;
                if (statusText != null) statusText.text = "COLLECT THE COINS  •  WATCH FOR THE CHARGE";
            }
            return;
        }

        if (warningRemaining > 0f)
        {
            warningRemaining -= Time.deltaTime;
            desiredMoveDirection = Vector3.zero;
            desiredMoveSpeed = 0f;
            if (warningRemaining <= 0f)
            {
                chargeRemaining = 0.82f;
                if (statusText != null) statusText.text = "CHARGE! DODGE SIDEWAYS!";
            }
            return;
        }

        desiredMoveDirection = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : Vector3.zero;
        desiredMoveSpeed = 1.15f;
        attackCooldown -= Time.deltaTime;
        if (attackCooldown <= 0f)
        {
            chargeDirection = desiredMoveDirection.sqrMagnitude > 0.01f
                ? desiredMoveDirection
                : transform.forward;
            warningRemaining = 0.7f;
            if (statusText != null) statusText.text = "THE GUARDIAN IS WINDING UP!";
        }
    }

    private void UpdateRangedBoss(Vector3 toPlayer)
    {
        float distance = toPlayer.magnitude;
        if (distance > 7.5f)
        {
            desiredMoveDirection = toPlayer.normalized;
            desiredMoveSpeed = 1.45f;
        }
        else if (distance < 4.8f)
        {
            desiredMoveDirection = -toPlayer.normalized;
            desiredMoveSpeed = 1.25f;
        }
        else
        {
            float orbitSign = level % 2 == 0 ? 1f : -1f;
            desiredMoveDirection = Vector3.Cross(Vector3.up, toPlayer.normalized) * orbitSign;
            desiredMoveSpeed = 1.5f;
        }

        if (warningRemaining > 0f)
        {
            warningRemaining -= Time.deltaTime;
            desiredMoveSpeed *= 0.45f;
            if (warningRemaining <= 0f)
            {
                if (world == 2)
                {
                    FireAimedFan(toPlayer);
                }
                else
                {
                    FireRadialBurst();
                }
                attackCooldown = (world == 2 ? 2.65f : 3.05f) / difficultyScale;
                if (statusText != null) statusText.text = "DODGE THE PROJECTILES!";
            }
            return;
        }

        attackCooldown -= Time.deltaTime;
        if (attackCooldown <= 0f)
        {
            warningRemaining = 0.75f;
            if (statusText != null)
            {
                statusText.text = world == 2 ? "THE LAVA KING IS AIMING!" : "DARK MAGIC INCOMING!";
            }
        }
    }

    private void FixedUpdate()
    {
        if (defeated || body == null)
        {
            return;
        }

        body.MoveRotation(Quaternion.RotateTowards(body.rotation, desiredRotation, 260f * Time.fixedDeltaTime));
        if (desiredMoveDirection.sqrMagnitude >= 0.001f)
        {
            Vector3 movement = desiredMoveDirection.normalized * desiredMoveSpeed * Time.fixedDeltaTime;
            Vector3 next = body.position + movement;
            next.x = Mathf.Clamp(next.x, -11.2f, 11.2f);
            next.z = Mathf.Clamp(next.z, -11.2f, 11.2f);
            body.MovePosition(next);
        }
    }

    private void Start()
    {
        StartCoroutine(IntroSequence());
    }

    private IEnumerator IntroSequence()
    {
        introductionActive = true;
        monsterModel.localScale = Vector3.one * 0.15f;
        if (statusText != null) statusText.text = "A BOSS APPROACHES!";
        float elapsed = 0f;
        while (elapsed < 0.8f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 0.8f);
            float eased = 1f - (1f - t) * (1f - t);
            monsterModel.localScale = Vector3.Lerp(Vector3.one * 0.15f, baseModelScale, eased);
            yield return null;
        }
        monsterModel.localScale = baseModelScale;
        introductionActive = false;
        if (statusText != null)
        {
            ScoreManager scoreManager = Object.FindFirstObjectByType<ScoreManager>();
            int goal = scoreManager != null ? scoreManager.coinsToWin : 0;
            statusText.text = "DEFEAT THE BOSS  •  COLLECT " + goal + " COINS";
        }
    }

    private void FireAimedFan(Vector3 toPlayer)
    {
        Vector3 direction = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward;
        Color color = new Color(1f, 0.31f, 0.1f);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 shotDirection = Quaternion.AngleAxis(i * 18f, Vector3.up) * direction;
            CampaignBossProjectile.Fire(transform.position + Vector3.up * 1.2f + shotDirection * 1.6f,
                shotDirection, 7f * Mathf.Lerp(0.9f, 1.08f, difficultyScale - 0.82f), color);
        }
    }

    private void FireRadialBurst()
    {
        Color color = new Color(0.42f, 0.7f, 1f);
        for (int i = 0; i < 8; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            CampaignBossProjectile.Fire(transform.position + Vector3.up * 1.2f + direction * 1.6f,
                direction, 6.3f * Mathf.Lerp(0.92f, 1.08f, difficultyScale - 0.82f), color);
        }
    }

    public void TakeDamage(float amount)
    {
        if (defeated || amount <= 0f)
        {
            return;
        }

        health = Mathf.Max(0f, health - amount);
        monsterVisual?.PlayHitEffect();
        UpdateHud();
        if (health <= 0f)
        {
            StartCoroutine(DefeatSequence());
        }
    }

    private IEnumerator DefeatSequence()
    {
        defeated = true;
        if (bossCollider != null) bossCollider.enabled = false;
        desiredMoveSpeed = 0f;
        if (statusText != null) statusText.text = "BOSS DEFEATED! FINISH THE COIN GOAL!";
        UpdateHud();

        Vector3 startScale = baseModelScale;
        float elapsed = 0f;
        while (elapsed < 0.65f)
        {
            elapsed += Time.deltaTime;
            float amount = Mathf.Clamp01(elapsed / 0.65f);
            monsterModel.localScale = Vector3.Lerp(startScale, Vector3.zero, amount);
            yield return null;
        }

        ScoreManager scoreManager = Object.FindFirstObjectByType<ScoreManager>();
        if (scoreManager != null)
        {
            int scoreReward = world == 1 ? 600 : world == 2 ? 1000 : 1600;
            int coinReward = world == 1 ? 150 : world == 2 ? 300 : 500;
            scoreManager.RegisterBossDefeated(scoreReward, coinReward, level);
        }

        Destroy(gameObject);
    }

    private void UpdateHud()
    {
        if (healthFill != null)
        {
            healthFill.fillAmount = maximumHealth > 0f ? health / maximumHealth : 0f;
        }
        if (titleText != null)
        {
            titleText.text = (world == 1 ? "JUNGLE GUARDIAN" :
                world == 2 ? "LAVA KING" : "DARK MONSTER KING") +
                "  •  " + Mathf.CeilToInt(health) + " HP";
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (defeated)
        {
            return;
        }

        PlayerHealth playerHealth = collision.collider.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage();
        }
    }
}
