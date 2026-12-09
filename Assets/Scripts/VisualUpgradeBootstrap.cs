using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Adds the lightweight presentation layer to the existing gameplay scene.
/// Gameplay roots, colliders, and gameplay scripts remain untouched.
/// </summary>
[DefaultExecutionOrder(-1000)]
public sealed class VisualUpgradeBootstrap : MonoBehaviour
{
    private const float LevelDuration = 60f;
    private Material atmosphereMaterial;
    private Camera atmosphereCamera;
    private Light atmosphereSun;
    private GameTimer atmosphereTimer;
    private MonsterVisual[] atmosphereMonsters;
    private CoinVisual[] atmosphereCoins;
    private VisualPalette atmospherePalette;
    private float baseSunIntensity;
    private Material previousSkybox;
    private UnityEngine.Rendering.AmbientMode previousAmbientMode;
    private Color previousAmbientLight;
    private bool previousFog;
    private Color previousFogColor;
    private FogMode previousFogMode;
    private float previousFogDensity;
    private CameraClearFlags previousCameraClearFlags;
    private Color previousCameraBackground;

    private void Awake()
    {
        previousSkybox = RenderSettings.skybox;
        previousAmbientMode = RenderSettings.ambientMode;
        previousAmbientLight = RenderSettings.ambientLight;
        previousFog = RenderSettings.fog;
        previousFogColor = RenderSettings.fogColor;
        previousFogMode = RenderSettings.fogMode;
        previousFogDensity = RenderSettings.fogDensity;
        atmosphereCamera = Camera.main;
        if (atmosphereCamera != null)
        {
            previousCameraClearFlags = atmosphereCamera.clearFlags;
            previousCameraBackground = atmosphereCamera.backgroundColor;
        }

        bool secretBonus = SecretBonusLevelMode.IsActive;
        int level = secretBonus
            ? SecretBonusLevelMode.ThemeLevel
            : GameProgress.LevelForScene(SceneManager.GetActiveScene().name);
        if (secretBonus)
        {
            ConfigureLevelLayout(4);
        }
        else if (level > 3)
        {
            ConfigureLevelLayout(level);
        }
        LevelDifficultyProfiles.Apply(level, PlayerPreferences.Difficulty);
        BuildWorld(level);
        ConfigureMonsterTypes(level);
        SetupRewardContent(level);
        CampaignBossController.Spawn(level, VisualPalette.ForLevel(level));
        if (SurvivalMode.IsActive && GameObject.Find("Survival Wave Director") == null)
        {
            new GameObject("Survival Wave Director").AddComponent<SurvivalWaveController>();
        }
        SetupAtmosphere(level);
        SetupGameplayCamera();
        SetupMobileDirectionalControls();
        SetupPauseMenu();
        if (SecretBonusLevelMode.IsActive)
        {
            SetSecretBonusHudLabel();
        }
    }

    private static void SetSecretBonusHudLabel()
    {
        TMP_Text[] labels = FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
        for (int i = 0; i < labels.Length; i++)
        {
            if (string.Equals(labels[i].text.Trim(), "LEVEL 3", System.StringComparison.OrdinalIgnoreCase))
            {
                labels[i].text = "SECRET BONUS";
            }
        }
    }

    private static void SetupPauseMenu()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null && canvas.GetComponent<PauseMenuController>() == null)
        {
            canvas.gameObject.AddComponent<PauseMenuController>();
        }
    }

    private static void SetupMobileDirectionalControls()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null && canvas.GetComponent<MobileDirectionalControls>() == null)
        {
            // Shared runtime HUD setup keeps the same touch controls available in
            // every gameplay scene without hand-editing duplicated scene files.
            canvas.gameObject.AddComponent<MobileDirectionalControls>();
        }
    }

    private static void ConfigureLevelLayout(int level)
    {
        GameObject[] monsters = GameObject.FindGameObjectsWithTag("Obstacle");
        System.Array.Sort(monsters, (left, right) => string.CompareOrdinal(left.name, right.name));
        float phase = (level - 3) * 19.5f;
        for (int i = 0; i < monsters.Length; i++)
        {
            int ringIndex = i % 5;
            float offset = i < 5 ? 0f : 36f;
            float angle = (ringIndex * 72f + offset + phase) * Mathf.Deg2Rad;
            float radius = i < 5 ? 4.5f : 9f;
            Vector3 position = monsters[i].transform.position;
            monsters[i].transform.position = new Vector3(
                Mathf.Cos(angle) * radius,
                position.y,
                Mathf.Sin(angle) * radius);
        }

        CoinCollect[] coins = FindObjectsByType<CoinCollect>(FindObjectsSortMode.None);
        System.Array.Sort(coins, (left, right) => string.CompareOrdinal(left.name, right.name));
        for (int i = 0; i < coins.Length; i++)
        {
            Vector3 origin = coins[i].transform.position;
            Vector3 placed = origin;
            bool foundClearPosition = false;
            for (int attempt = 0; attempt < 32 && !foundClearPosition; attempt++)
            {
                float angle = (i * 137.5f + level * 31f + attempt * 23f) * Mathf.Deg2Rad;
                float radius = 2.4f + ((i + attempt) % 5) * 1.55f;
                Vector3 candidate = new Vector3(Mathf.Cos(angle) * radius, origin.y,
                    Mathf.Sin(angle) * radius);
                if (Mathf.Abs(candidate.x) > 10f || Mathf.Abs(candidate.z) > 10f)
                {
                    continue;
                }

                bool clear = true;
                for (int j = 0; j < monsters.Length; j++)
                {
                    Vector2 coinXZ = new Vector2(candidate.x, candidate.z);
                    Vector2 monsterXZ = new Vector2(monsters[j].transform.position.x, monsters[j].transform.position.z);
                    if (Vector2.Distance(coinXZ, monsterXZ) < 1.75f)
                    {
                        clear = false;
                        break;
                    }
                }
                for (int j = 0; j < i && clear; j++)
                {
                    Vector2 otherXZ = new Vector2(coins[j].transform.position.x, coins[j].transform.position.z);
                    if (Vector2.Distance(new Vector2(candidate.x, candidate.z), otherXZ) < 1.1f)
                    {
                        clear = false;
                    }
                }

                if (clear)
                {
                    placed = candidate;
                    foundClearPosition = true;
                }
            }

            coins[i].transform.position = placed;
        }
    }

    private static void SetupRewardContent(int level)
    {
        ConfigurePowerUpCarriers(level);
        SpawnExtraLifeHearts();
        SpawnHiddenTreasure(level);

        GameObject player = GameObject.Find("Player");
        if (player != null && player.GetComponent<PlayerPowerUps>() == null)
        {
            player.AddComponent<PlayerPowerUps>();
        }
    }

    private static void ConfigureMonsterTypes(int level)
    {
        GameObject[] monsters = GameObject.FindGameObjectsWithTag("Obstacle");
        System.Array.Sort(monsters, (left, right) => string.CompareOrdinal(left.name, right.name));
        for (int i = 0; i < monsters.Length; i++)
        {
            MonsterCombatBehavior behavior = monsters[i].GetComponent<MonsterCombatBehavior>();
            if (behavior == null) behavior = monsters[i].AddComponent<MonsterCombatBehavior>();
            MonsterEnemyType type = (MonsterEnemyType)((i + level - 1) % 6);
            behavior.Configure(type, i + level * 7);
        }
    }

    private static void SpawnHiddenTreasure(int level)
    {
        if ((level != 3 && level != 13) || PlayerMetaProgress.HasFoundTreasure(level))
        {
            return;
        }

        Vector3[] candidates =
        {
            new Vector3(-9.5f, 0f, -9.5f), new Vector3(-9.5f, 0f, 9.5f),
            new Vector3(9.5f, 0f, -9.5f), new Vector3(9.5f, 0f, 9.5f),
            new Vector3(0f, 0f, -10.5f), new Vector3(0f, 0f, 10.5f),
            new Vector3(-10.5f, 0f, 0f), new Vector3(10.5f, 0f, 0f)
        };
        GameObject[] monsters = GameObject.FindGameObjectsWithTag("Obstacle");
        CoinCollect[] coins = FindObjectsByType<CoinCollect>(FindObjectsSortMode.None);
        Vector3 chosen = candidates[0];
        float bestClearance = float.NegativeInfinity;

        for (int i = 0; i < candidates.Length; i++)
        {
            float clearance = float.PositiveInfinity;
            bool coinOverlap = false;
            for (int j = 0; j < monsters.Length; j++)
            {
                clearance = Mathf.Min(clearance,
                    Vector2.Distance(new Vector2(candidates[i].x, candidates[i].z),
                        new Vector2(monsters[j].transform.position.x, monsters[j].transform.position.z)));
            }
            for (int j = 0; j < coins.Length; j++)
            {
                float distance = Vector2.Distance(new Vector2(candidates[i].x, candidates[i].z),
                    new Vector2(coins[j].transform.position.x, coins[j].transform.position.z));
                clearance = Mathf.Min(clearance, distance + 1f);
                if (distance < 1.7f) coinOverlap = true;
            }

            if (!coinOverlap && clearance > bestClearance)
            {
                bestClearance = clearance;
                chosen = candidates[i];
            }
        }

        HiddenTreasurePickup.Spawn(level, chosen, level == 3 ? 60 : 150);
    }

    private static void ConfigurePowerUpCarriers(int level)
    {
        GameObject[] monsters = GameObject.FindGameObjectsWithTag("Obstacle");
        if (monsters.Length < 2)
        {
            Debug.LogWarning("This level has fewer than two obstacle-based monsters for power-up drops.");
            return;
        }

        System.Array.Sort(monsters, (left, right) =>
        {
            int xOrder = left.transform.position.x.CompareTo(right.transform.position.x);
            return xOrder != 0 ? xOrder : left.transform.position.z.CompareTo(right.transform.position.z);
        });

        int firstCarrier = 0;
        int secondCarrier = monsters.Length - 1;
        float farthestDistance = -1f;
        for (int i = 0; i < monsters.Length; i++)
        {
            for (int j = i + 1; j < monsters.Length; j++)
            {
                float distance = (monsters[i].transform.position - monsters[j].transform.position).sqrMagnitude;
                if (distance > farthestDistance)
                {
                    farthestDistance = distance;
                    firstCarrier = i;
                    secondCarrier = j;
                }
            }
        }

        PowerUpType firstDrop = (PowerUpType)((level - 1) % 6);
        PowerUpType secondDrop = (PowerUpType)((level + 2) % 6);
        ConfigureCarrier(monsters[firstCarrier], firstDrop);
        ConfigureCarrier(monsters[secondCarrier], secondDrop);
    }

    private static void ConfigureCarrier(GameObject monsterObject, PowerUpType type)
    {
        MonsterPowerUpCarrier carrier = monsterObject.GetComponent<MonsterPowerUpCarrier>();
        if (carrier == null)
        {
            carrier = monsterObject.AddComponent<MonsterPowerUpCarrier>();
        }
        carrier.Configure(type);
    }

    private static void SpawnExtraLifeHearts()
    {
        CoinCollect[] coins = FindObjectsByType<CoinCollect>(FindObjectsSortMode.None);
        Vector3 firstAnchor = new Vector3(-5f, 0.5f, -4f);
        Vector3 secondAnchor = new Vector3(5f, 0.5f, 4f);

        if (coins.Length > 0)
        {
            firstAnchor = coins[0].transform.position;
            secondAnchor = coins[0].transform.position;
            float farthestDistance = 0f;
            for (int i = 0; i < coins.Length; i++)
            {
                for (int j = i + 1; j < coins.Length; j++)
                {
                    float distance = (coins[i].transform.position - coins[j].transform.position).sqrMagnitude;
                    if (distance > farthestDistance)
                    {
                        farthestDistance = distance;
                        firstAnchor = coins[i].transform.position;
                        secondAnchor = coins[j].transform.position;
                    }
                }
            }
        }

        Vector3 firstPosition = FindHeartPosition(firstAnchor);
        Vector3 secondPosition = FindHeartPosition(secondAnchor);
        ExtraLifePickup.Spawn(firstPosition);
        ExtraLifePickup.Spawn(secondPosition);
    }

    private static Vector3 FindHeartPosition(Vector3 anchor)
    {
        Vector3[] directions = {
            Vector3.right, Vector3.left, Vector3.forward, Vector3.back,
            (Vector3.right + Vector3.forward).normalized,
            (Vector3.right + Vector3.back).normalized,
            (Vector3.left + Vector3.forward).normalized,
            (Vector3.left + Vector3.back).normalized
        };

        for (int radiusStep = 0; radiusStep < 5; radiusStep++)
        {
            float radius = 1.5f + radiusStep * 0.65f;
            for (int i = 0; i < directions.Length; i++)
            {
                Vector3 candidate = anchor + directions[i] * radius;
                candidate.x = Mathf.Clamp(candidate.x, -11.5f, 11.5f);
                candidate.z = Mathf.Clamp(candidate.z, -11.5f, 11.5f);
                candidate.y = anchor.y + 0.28f;
                if (IsHeartPositionClear(candidate))
                {
                    return candidate;
                }
            }
        }

        return new Vector3(Mathf.Clamp(anchor.x, -11.5f, 11.5f), anchor.y + 0.28f,
            Mathf.Clamp(anchor.z, -11.5f, 11.5f));
    }

    private static bool IsHeartPositionClear(Vector3 position)
    {
        Collider[] overlaps = Physics.OverlapSphere(position, 0.5f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < overlaps.Length; i++)
        {
            Collider overlap = overlaps[i];
            if (overlap == null || overlap.gameObject.name == "Ground")
            {
                continue;
            }
            if (overlap.CompareTag("Obstacle") || overlap.GetComponentInParent<ObstacleRespawn>() != null)
            {
                return false;
            }
        }
        return Mathf.Abs(position.x) <= 11.5f && Mathf.Abs(position.z) <= 11.5f;
    }

    private void SetupGameplayCamera()
    {
        if (atmosphereCamera == null)
        {
            atmosphereCamera = Camera.main;
        }

        GameObject player = GameObject.Find("Player");
        if (atmosphereCamera == null || player == null)
        {
            return;
        }

        ThirdPersonCameraFollow cameraFollow = atmosphereCamera.GetComponent<ThirdPersonCameraFollow>();
        if (cameraFollow == null)
        {
            cameraFollow = atmosphereCamera.gameObject.AddComponent<ThirdPersonCameraFollow>();
        }

        cameraFollow.Initialize(player.transform);
    }

    private static void SetDistantLighting(Renderer renderer)
    {
        if (renderer == null)
        {
            return;
        }
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private IEnumerator Start()
    {
        // Let ScoreManager, GameTimer, and PlayerHealth write their initial values first.
        yield return null;
        int level = GameProgress.LevelForScene(SceneManager.GetActiveScene().name);
        StyleHud(level);
    }

    private void OnDestroy()
    {
        if (atmosphereMaterial != null && RenderSettings.skybox == atmosphereMaterial)
        {
            RenderSettings.skybox = previousSkybox;
        }
        RenderSettings.ambientMode = previousAmbientMode;
        RenderSettings.ambientLight = previousAmbientLight;
        RenderSettings.fog = previousFog;
        RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogMode = previousFogMode;
        RenderSettings.fogDensity = previousFogDensity;
        if (atmosphereCamera != null)
        {
            atmosphereCamera.clearFlags = previousCameraClearFlags;
            atmosphereCamera.backgroundColor = previousCameraBackground;
        }
        if (atmosphereMaterial != null)
        {
            Destroy(atmosphereMaterial);
        }
    }

    private void SetupAtmosphere(int level)
    {
        atmospherePalette = VisualPalette.ForLevel(level);
        atmosphereCamera = Camera.main;
        atmosphereSun = GameObject.Find("Directional Light")?.GetComponent<Light>();
        baseSunIntensity = atmosphereSun != null ? atmosphereSun.intensity : 1.2f;
        atmosphereTimer = FindFirstObjectByType<GameTimer>();

        Shader skyShader = Resources.Load<Shader>("MonsterMayhemAtmosphere");
        if (skyShader == null)
        {
            skyShader = Shader.Find("Monster Mayhem/Atmosphere Sky");
        }
        if (skyShader == null)
        {
            Debug.LogWarning("Monster Mayhem atmosphere shader was not found. Using the level's fallback sky color.");
            return;
        }

        atmosphereMaterial = new Material(skyShader) { name = "Monster Mayhem Atmosphere Runtime" };
        atmosphereMaterial.SetFloat("_LevelStyle", atmospherePalette.Level);
        RenderSettings.skybox = atmosphereMaterial;
        if (atmosphereCamera != null)
        {
            atmosphereCamera.clearFlags = CameraClearFlags.Skybox;
        }

        atmosphereMonsters = FindObjectsByType<MonsterVisual>(FindObjectsSortMode.None);
        atmosphereCoins = FindObjectsByType<CoinVisual>(FindObjectsSortMode.None);
        ApplyAtmosphere();
    }

    private void Update()
    {
        if (atmosphereMaterial != null)
        {
            ApplyAtmosphere();
        }
    }

    private void ApplyAtmosphere()
    {
        float duration = SecretBonusLevelMode.IsActive ? SecretBonusLevelMode.DurationSeconds : LevelDuration;
        float elapsed = SecretBonusLevelMode.IsActive
            ? Mathf.Clamp(duration - SecretBonusLevelMode.TimeRemaining, 0f, duration)
            : atmosphereTimer != null
                ? Mathf.Clamp(LevelDuration - atmosphereTimer.timeRemaining, 0f, LevelDuration)
                : Mathf.Clamp(Time.timeSinceLevelLoad, 0f, LevelDuration);
        float progress = elapsed / duration;

        // Each level runs one smooth full-day loop in its 60-second timer.
        // World 2 begins at sunset and World 3 begins in the moonlit segment.
        float phaseOffset = atmospherePalette.Level == 2 ? 0.48f : atmospherePalette.Level == 3 ? 0.78f : 0f;
        float phase = Mathf.Repeat(progress + phaseOffset, 1f);
        atmosphereMaterial.SetFloat("_Cycle", phase);

        float nightRise = Mathf.SmoothStep(0.56f, 0.81f, phase);
        float nightFade = 1f - Mathf.SmoothStep(0.88f, 0.995f, phase);
        float night = nightRise * nightFade;
        float day = 1f - night;
        float dusk = Mathf.Clamp01(1f - Mathf.Abs(phase - 0.56f) / 0.17f);
        float dawn = Mathf.Max(1f - Mathf.SmoothStep(0f, 0.2f, phase), Mathf.SmoothStep(0.88f, 1f, phase));
        float warmLight = Mathf.Max(dusk, dawn);
        Color nightTint = atmospherePalette.Level == 3
            ? new Color(0.54f, 0.63f, 0.98f)
            : new Color(0.48f, 0.59f, 0.88f);
        Color twilightTint = new Color(1f, 0.55f, 0.39f);
        RenderSettings.ambientLight = Color.Lerp(
            Color.Lerp(nightTint * 0.62f, atmospherePalette.Ambient, day), twilightTint, warmLight * 0.22f);
        RenderSettings.fogColor = Color.Lerp(atmospherePalette.Sky, nightTint * 0.72f, night);
        if (atmosphereSun != null)
        {
            float minimumLight = atmospherePalette.Level == 3 ? 0.66f : 0.56f;
            atmosphereSun.intensity = baseSunIntensity * Mathf.Lerp(minimumLight, 1f, day);
            atmosphereSun.color = Color.Lerp(nightTint, atmospherePalette.Sunlight, day);
            atmosphereSun.color = Color.Lerp(atmosphereSun.color, twilightTint, warmLight * 0.55f);
        }

        float glow = atmospherePalette.Level == 3 ? Mathf.Lerp(0.56f, 1f, night) : night;
        if (atmosphereMonsters != null)
        {
            for (int i = 0; i < atmosphereMonsters.Length; i++)
            {
                if (atmosphereMonsters[i] != null)
                {
                    atmosphereMonsters[i].SetNightGlow(glow);
                }
            }
        }
        if (atmosphereCoins != null)
        {
            for (int i = 0; i < atmosphereCoins.Length; i++)
            {
                if (atmosphereCoins[i] != null)
                {
                    atmosphereCoins[i].SetNightGlow(night);
                }
            }
        }
    }

    private static void BuildWorld(int level)
    {
        GameObject ground = GameObject.Find("Ground");
        if (ground == null)
        {
            return;
        }

        Transform oldEnvironment = ground.transform.parent != null
            ? ground.transform.parent.Find("CoinCollectorVisualEnvironment")
            : null;
        if (oldEnvironment != null)
        {
            Destroy(oldEnvironment.gameObject);
        }

        VisualPalette palette = VisualPalette.ForLevel(level);
        Renderer groundRenderer = ground.GetComponent<Renderer>();
        if (groundRenderer != null)
        {
            groundRenderer.sharedMaterial = VisualMaterials.Ground(palette);
        }

        Camera camera = Camera.main;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = palette.Sky;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = palette.Ambient;
        int worldIndex = CampaignLevelCatalog.WorldIndex(level);
        RenderSettings.fog = worldIndex > 0;
        RenderSettings.fogColor = palette.Sky;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = worldIndex == 1 ? 0.005f : worldIndex == 2 ? 0.003f : 0f;

        Light sun = GameObject.Find("Directional Light")?.GetComponent<Light>();
        if (sun != null)
        {
            sun.color = palette.Sunlight;
            sun.intensity = worldIndex == 2 ? 1.5f : worldIndex == 1 ? 1.65f : 1.9f;
        }

        GameObject environment = new GameObject("CoinCollectorVisualEnvironment");
        environment.transform.position = Vector3.zero;
        AddEnvironment(environment.transform, level, palette);
        if (SecretBonusLevelMode.IsActive)
        {
            BuildSecretTreasureVault(environment.transform);
        }
        AddPlayerVisual(GameObject.Find("Player"), palette);
        AddMonsterVisuals(level, palette);
        AddCoinVisuals();
    }

    private static void BuildSecretTreasureVault(Transform parent)
    {
        Material stone = VisualMaterials.Create("Secret Vault Stone", new Color(0.15f, 0.2f, 0.22f), 0.18f, 0.58f);
        Material gold = VisualMaterials.Create("Secret Vault Gold", new Color(1f, 0.63f, 0.14f), 0.62f, 0.82f,
            new Color(1f, 0.34f, 0.04f) * 0.5f);
        Material crystal = VisualMaterials.Create("Secret Vault Crystal", new Color(0.25f, 0.94f, 0.82f), 0.3f, 0.8f,
            new Color(0.05f, 0.95f, 0.72f) * 0.75f);

        for (int side = -1; side <= 1; side += 2)
        {
            for (int row = 0; row < 4; row++)
            {
                float z = -8.5f + row * 5.4f;
                Vector3 basePosition = new Vector3(side * 10.8f, 0.42f, z);
                CreatePrimitive("Secret Vault Pillar Base", PrimitiveType.Cube, parent,
                    basePosition, new Vector3(1.25f, 0.72f, 1.25f), gold);
                CreatePrimitive("Secret Vault Pillar", PrimitiveType.Cube, parent,
                    basePosition + Vector3.up * 1.65f, new Vector3(0.76f, 2.7f, 0.76f), stone);
                CreatePrimitive("Secret Vault Pillar Crown", PrimitiveType.Cube, parent,
                    basePosition + Vector3.up * 3.1f, new Vector3(1.05f, 0.38f, 1.05f), gold);
                CreatePrimitive("Secret Vault Pillar Crystal", PrimitiveType.Sphere, parent,
                    basePosition + Vector3.up * 3.68f, new Vector3(0.42f, 0.62f, 0.42f), crystal);
            }
        }

        CreatePrimitive("Secret Vault Rear Lintel", PrimitiveType.Cube, parent,
            new Vector3(0f, 5.4f, 11.2f), new Vector3(15.2f, 0.9f, 1.15f), stone);
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive("Secret Vault Rear Arch", PrimitiveType.Cylinder, parent,
                new Vector3(side * 6.8f, 2.7f, 11.2f), new Vector3(0.72f, 2.7f, 0.72f), gold);
        }
        CreatePrimitive("Secret Vault Rear Gem", PrimitiveType.Sphere, parent,
            new Vector3(0f, 5.1f, 11.2f), new Vector3(0.75f, 0.95f, 0.75f), crystal);
    }

    private static void AddEnvironment(Transform parent, int level, VisualPalette palette)
    {
        int worldIndex = CampaignLevelCatalog.WorldIndex(level);
        switch (worldIndex)
        {
            case 1:
                BuildVolcano(parent, palette);
                if (CampaignLevelCatalog.LevelInWorld(level) == 3 ||
                    CampaignLevelCatalog.LevelInWorld(level) == 5)
                {
                    BuildVolcanicGate(parent, palette);
                }
                break;
            case 2:
                BuildMidnightKingdom(parent, palette);
                BuildDarkWorldVariation(parent, palette, CampaignLevelCatalog.LevelInWorld(level));
                break;
            default:
                if (level == 2 || level == 3 || level == 4)
                {
                    BuildMysticForest(parent, palette);
                }
                else
                {
                    BuildForest(parent, palette);
                }
                break;
        }

        BuildDistantScenery(parent, level, palette);
    }

    private static void BuildDarkWorldVariation(Transform parent, VisualPalette palette, int worldLevel)
    {
        Material stone = VisualMaterials.Create("Castle Route Stone", new Color(0.16f, 0.2f, 0.34f), 0.05f, 0.38f);
        Material glow = VisualMaterials.Create("Castle Route Rune Glow", new Color(0.3f, 0.75f, 1f), 0f, 0.4f,
            new Color(0.12f, 0.58f, 1f) * 1.3f);

        if (worldLevel == 2)
        {
            for (int i = 0; i < 8; i++)
            {
                float x = -11f + i * 3.15f;
                CreatePrimitive("Haunted Courtyard Marker", PrimitiveType.Cube, parent,
                    new Vector3(x, 0.65f, i % 2 == 0 ? -12.5f : 12.5f),
                    new Vector3(0.45f, 1.3f + (i % 3) * 0.18f, 0.35f), stone,
                    Quaternion.Euler(0f, (i % 2) * 8f, 0f));
            }
        }
        else if (worldLevel == 3)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    CreatePrimitive("Monster Dungeon Rune Pillar", PrimitiveType.Cube, parent,
                        new Vector3(side * (8.5f + i * 0.42f), 1.2f, -10f + i * 4f),
                        new Vector3(0.45f, 2.4f, 0.55f), i % 2 == 0 ? stone : glow);
                }
            }
        }
        else if (worldLevel == 4)
        {
            CreatePrimitive("Final Challenge Moon Arch", PrimitiveType.Cube, parent,
                new Vector3(0f, 4.8f, 21f), new Vector3(16f, 1.1f, 1.4f), stone);
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePrimitive("Final Challenge Arch Pillar", PrimitiveType.Cylinder, parent,
                    new Vector3(side * 7.25f, 2.35f, 21f), new Vector3(1f, 2.35f, 1f), stone);
            }
        }
        else if (worldLevel == 5)
        {
            Material altar = VisualMaterials.Create("Ultimate Castle Altar", new Color(0.18f, 0.14f, 0.32f), 0.12f, 0.52f,
                new Color(0.3f, 0.12f, 0.9f) * 0.8f);
            CreatePrimitive("Ultimate Boss Altar", PrimitiveType.Cylinder, parent,
                new Vector3(0f, 0.28f, 15f), new Vector3(4.4f, 0.28f, 4.4f), altar);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 9.4f, 2.2f, 15f + Mathf.Sin(angle) * 9.4f);
                CreatePrimitive("Ultimate Boss Altar Rune", PrimitiveType.Cylinder, parent,
                    pos, new Vector3(0.55f, 2.2f, 0.55f), glow);
            }
        }
    }

    private static void BuildDistantScenery(Transform parent, int level, VisualPalette palette)
    {
        int worldIndex = CampaignLevelCatalog.WorldIndex(level);
        if (worldIndex == 0 && (level == 1 || level == 3 || level == 5))
        {
            Material distantLeaf = VisualMaterials.Create("Distant Enchanted Foliage", new Color(0.12f, 0.34f, 0.32f), 0f, 0.2f);
            Material distantBark = VisualMaterials.Create("Distant Enchanted Bark", new Color(0.23f, 0.21f, 0.24f), 0f, 0.18f);
            Material hill = VisualMaterials.Create("Distant Emerald Hills", new Color(0.15f, 0.4f, 0.38f), 0f, 0.18f);
            for (int i = 0; i < 7; i++)
            {
                float x = -34f + i * 11.3f;
                float z = 25f + (i % 2) * 3f;
                SetDistantLighting(CreatePrimitive("Distant Forest Hill", PrimitiveType.Sphere, parent,
                    new Vector3(x, 0.4f, z), new Vector3(13f, 4f + (i % 3), 8f), hill).GetComponent<Renderer>());
                CreateDistantTree(parent, new Vector3(x, 0f, z - 2f), distantBark, distantLeaf, 1.05f + (i % 3) * 0.16f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    CreateDistantTree(parent, new Vector3(side * 23f, 0f, -5f + i * 8.5f),
                        distantBark, distantLeaf, 0.9f + (i % 2) * 0.14f);
                }
            }
            return;
        }

        if (worldIndex == 0)
        {
            Material farRidge = VisualMaterials.Create("Twilight Valley Distant Ridge", new Color(0.25f, 0.19f, 0.39f), 0.04f, 0.28f);
            Material nearRidge = VisualMaterials.Create("Twilight Valley Violet Ridge", new Color(0.35f, 0.2f, 0.43f), 0.03f, 0.3f);
            for (int i = 0; i < 11; i++)
            {
                float x = -47f + i * 9.4f;
                float radius = 5.8f + (i % 3) * 1.4f;
                GameObject mountain = CreateCone(parent, "Twilight Valley Mountain", new Vector3(x, -1.2f, 33f + (i % 2) * 5f),
                    radius, 9f + (i % 4) * 2.2f, i % 3 == 0 ? nearRidge : farRidge);
                SetDistantLighting(mountain.GetComponent<Renderer>());
                if (i % 2 == 0)
                {
                    CreatePrimitive("Twilight Ridge Glow", PrimitiveType.Sphere, parent,
                        new Vector3(x - 1.4f, 2.4f, 32.4f + (i % 2) * 5f), new Vector3(2.8f, 0.38f, 0.7f),
                        VisualMaterials.Create("Twilight Ridge Amber", new Color(1f, 0.43f, 0.22f), 0f, 0.25f,
                            new Color(1f, 0.2f, 0.08f) * 0.45f));
                }
            }
            return;
        }

        if (worldIndex == 1)
        {
            BuildDistantVolcanicRidge(parent);
            return;
        }

        BuildMidnightMountains(parent);
    }

    private static void BuildDistantVolcanicRidge(Transform parent)
    {
        Material farRock = VisualMaterials.Create("Distant Volcanic Basalt", new Color(0.18f, 0.105f, 0.13f), 0.04f, 0.3f);
        Material nearRock = VisualMaterials.Create("Distant Volcanic Emberstone", new Color(0.29f, 0.12f, 0.095f), 0.05f, 0.34f);
        Material lava = VisualMaterials.Create("Distant Lava Glow", new Color(1f, 0.25f, 0.045f), 0f, 0.3f,
            new Color(1f, 0.16f, 0.025f) * 0.7f);
        for (int i = 0; i < 11; i++)
        {
            float x = -48f + i * 9.6f;
            float height = 10f + (i % 4) * 2.4f;
            GameObject peak = CreateCone(parent, "Distant Lava Kingdom Peak",
                new Vector3(x, -1.5f, 36f + (i % 2) * 4f), 6f + (i % 3), height,
                i % 3 == 0 ? nearRock : farRock);
            SetDistantLighting(peak.GetComponent<Renderer>());
            if (i % 2 == 0)
            {
                CreatePrimitive("Distant Volcano Lava Vein", PrimitiveType.Capsule, parent,
                    new Vector3(x + 1.1f, 1.8f, 32f + (i % 2) * 4f),
                    new Vector3(0.19f, 1.3f, 0.16f), lava, Quaternion.Euler(0f, 0f, 16f));
            }
        }
    }

    private static void BuildVolcanicGate(Transform parent, VisualPalette palette)
    {
        Material basalt = VisualMaterials.Create("Lava Citadel Basalt", new Color(0.22f, 0.14f, 0.16f), 0.04f, 0.34f);
        Material ember = VisualMaterials.Create("Lava Citadel Ember Trim", new Color(1f, 0.29f, 0.035f), 0f, 0.3f,
            new Color(1f, 0.12f, 0.015f) * 0.8f);
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive("Lava Citadel Gate Pillar", PrimitiveType.Cube, parent,
                new Vector3(side * 11.2f, 3.2f, 18f), new Vector3(2.2f, 6.4f, 2f), basalt);
            CreatePrimitive("Lava Citadel Ember Rune", PrimitiveType.Cube, parent,
                new Vector3(side * 11.2f, 3.2f, 16.92f), new Vector3(0.28f, 2.5f, 0.08f), ember);
        }
        CreatePrimitive("Lava Citadel Gate Lintel", PrimitiveType.Cube, parent,
            new Vector3(0f, 6.2f, 18f), new Vector3(24.4f, 1.7f, 2f), basalt);
        CreatePrimitive("Lava Citadel Gate Crown", PrimitiveType.Cube, parent,
            new Vector3(0f, 7.05f, 16.9f), new Vector3(7.6f, 0.24f, 0.16f), ember);
    }

    private static void CreateDistantTree(Transform parent, Vector3 position, Material bark, Material leaves, float size)
    {
        SetDistantLighting(CreatePrimitive("Distant Forest Trunk", PrimitiveType.Cylinder, parent,
            position + Vector3.up * (1.15f * size), new Vector3(0.38f * size, 1.15f * size, 0.38f * size), bark).GetComponent<Renderer>());
        SetDistantLighting(CreatePrimitive("Distant Forest Canopy", PrimitiveType.Sphere, parent,
            position + Vector3.up * (3f * size), new Vector3(2.35f * size, 2.1f * size, 2f * size), leaves).GetComponent<Renderer>());
        SetDistantLighting(CreatePrimitive("Distant Forest Canopy Highlight", PrimitiveType.Sphere, parent,
            position + new Vector3(0.44f, 2.7f, -0.3f) * size, new Vector3(1.05f, 0.92f, 0.92f) * size, leaves).GetComponent<Renderer>());
    }

    private static void BuildMidnightMountains(Transform parent)
    {
        Material distantPeak = VisualMaterials.Create("Midnight Kingdom Distant Mountains", new Color(0.075f, 0.1f, 0.23f), 0.02f, 0.32f);
        Material nearPeak = VisualMaterials.Create("Midnight Kingdom Violet Mountains", new Color(0.13f, 0.12f, 0.29f), 0.03f, 0.36f);
        for (int i = 0; i < 10; i++)
        {
            float x = -43f + i * 9.6f;
            GameObject mountain = CreateCone(parent, "Midnight Kingdom Mountain", new Vector3(x, -1.5f, 37f + (i % 2) * 4.5f),
                6.5f + (i % 3) * 1.2f, 11f + (i % 4) * 2.1f, i % 3 == 0 ? nearPeak : distantPeak);
            SetDistantLighting(mountain.GetComponent<Renderer>());
        }
    }

    private static void BuildMidnightKingdom(Transform parent, VisualPalette palette)
    {
        Material wall = VisualMaterials.Create("Midnight Castle Blue Stone", new Color(0.12f, 0.17f, 0.32f), 0.04f, 0.35f);
        Material wallLight = VisualMaterials.Create("Midnight Castle Moonlit Stone", new Color(0.2f, 0.25f, 0.43f), 0.05f, 0.39f);
        Material roof = VisualMaterials.Create("Midnight Castle Violet Roof", new Color(0.19f, 0.12f, 0.33f), 0.08f, 0.43f);
        Material window = VisualMaterials.Create("Midnight Castle Enchanted Windows", new Color(0.38f, 0.86f, 1f), 0f, 0.45f,
            new Color(0.12f, 0.62f, 1f) * 1.8f);
        Material banner = VisualMaterials.Create("Midnight Castle Purple Banners", new Color(0.54f, 0.2f, 0.75f), 0.02f, 0.4f,
            new Color(0.2f, 0.04f, 0.42f) * 0.45f);

        CreatePrimitive("Castle Outer Wall Left", PrimitiveType.Cube, parent,
            new Vector3(-8.5f, 1.45f, 25f), new Vector3(16f, 2.9f, 0.8f), wall);
        CreatePrimitive("Castle Outer Wall Right", PrimitiveType.Cube, parent,
            new Vector3(8.5f, 1.45f, 25f), new Vector3(16f, 2.9f, 0.8f), wall);
        CreatePrimitive("Castle Gate Lintel", PrimitiveType.Cube, parent,
            new Vector3(0f, 3.05f, 25f), new Vector3(4.2f, 0.55f, 1.05f), wallLight);
        CreatePrimitive("Castle Keep", PrimitiveType.Cube, parent,
            new Vector3(0f, 3.25f, 29f), new Vector3(9f, 6.5f, 3.6f), wall);
        CreatePrimitive("Castle Keep Moonlit Face", PrimitiveType.Cube, parent,
            new Vector3(-1.8f, 3.35f, 27.1f), new Vector3(4.6f, 5.7f, 0.22f), wallLight);

        for (int i = 0; i < 6; i++)
        {
            float x = -17.5f + i * 7f;
            float height = 5.4f + (i % 3) * 0.45f;
            float z = i == 2 || i == 3 ? 28.5f : 24.7f;
            CreatePrimitive("Castle Round Tower", PrimitiveType.Cylinder, parent,
                new Vector3(x, height * 0.5f, z), new Vector3(1.32f, height * 0.5f, 1.32f), i % 2 == 0 ? wallLight : wall);
            GameObject spire = CreateCone(parent, "Castle Tower Spire", new Vector3(x, height, z), 1.55f, 2.5f + (i % 2) * 0.45f, roof);
            SetDistantLighting(spire.GetComponent<Renderer>());
            CreatePrimitive("Castle Tower Glowing Window", PrimitiveType.Cube, parent,
                new Vector3(x, 2.6f, z - 0.72f), new Vector3(0.28f, 0.76f, 0.08f), window);
            CreatePrimitive("Castle Tower Banner", PrimitiveType.Cube, parent,
                new Vector3(x + 0.38f, height * 0.78f, z - 0.25f), new Vector3(0.46f, 1.2f, 0.12f), banner);
        }

        for (int floor = 0; floor < 2; floor++)
        {
            for (int column = -2; column <= 2; column++)
            {
                CreatePrimitive("Castle Keep Glowing Window", PrimitiveType.Cube, parent,
                    new Vector3(column * 1.55f, 2.1f + floor * 2.3f, 26.85f), new Vector3(0.38f, 0.82f, 0.1f), window);
            }
        }

        Material mushroomStem = VisualMaterials.Create("Midnight Glow Mushroom Stem", new Color(0.45f, 0.63f, 0.88f), 0f, 0.28f,
            new Color(0.08f, 0.22f, 0.62f) * 0.45f);
        Material mushroomCap = VisualMaterials.Create("Midnight Glow Mushroom Cap", new Color(0.55f, 0.23f, 0.82f), 0f, 0.36f,
            new Color(0.36f, 0.06f, 0.88f) * 1.1f);
        Material firefly = VisualMaterials.Create("Midnight Firefly Glow", new Color(0.48f, 0.95f, 1f), 0f, 0.25f,
            new Color(0.12f, 0.72f, 1f) * 1.5f);
        for (int i = 0; i < 5; i++)
        {
            float z = -10f + i * 5.2f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 position = new Vector3(side * 17.1f, 0f, z + (side < 0 ? 0.5f : 0f));
                SetDistantLighting(CreatePrimitive("Midnight Mushroom Stem", PrimitiveType.Cylinder, parent,
                    position + Vector3.up * 0.28f, new Vector3(0.19f, 0.28f, 0.19f), mushroomStem).GetComponent<Renderer>());
                SetDistantLighting(CreatePrimitive("Midnight Glowing Mushroom", PrimitiveType.Sphere, parent,
                    position + Vector3.up * 0.62f, new Vector3(0.66f, 0.4f, 0.66f), mushroomCap).GetComponent<Renderer>());
                SetDistantLighting(CreatePrimitive("Midnight Firefly", PrimitiveType.Sphere, parent,
                    position + new Vector3(side * 1.15f, 1.55f + (i % 2) * 0.4f, 0.1f), Vector3.one * 0.17f, firefly).GetComponent<Renderer>());
            }
        }
    }

    private static void BuildForest(Transform parent, VisualPalette palette)
    {
        Material bark = VisualMaterials.Create("Forest Bark", new Color(0.31f, 0.17f, 0.09f), 0f, 0.18f);
        Material leaf = VisualMaterials.Create("Forest Leaf", new Color(0.12f, 0.48f, 0.21f), 0f, 0.25f);
        Material leafLight = VisualMaterials.Create("Forest Light Leaf", new Color(0.32f, 0.67f, 0.25f), 0f, 0.22f);
        Material rock = VisualMaterials.Create("Forest Stone", new Color(0.38f, 0.43f, 0.38f), 0f, 0.22f);
        Material mushroom = VisualMaterials.Create("Mushroom Cap", new Color(0.91f, 0.24f, 0.23f), 0f, 0.32f);
        Material cream = VisualMaterials.Create("Mushroom Stem", new Color(0.96f, 0.83f, 0.60f), 0f, 0.2f);
        Material flowerBlue = VisualMaterials.Create("Blue Flower", new Color(0.34f, 0.62f, 1f), 0f, 0.25f);
        Material flowerYellow = VisualMaterials.Create("Yellow Flower", new Color(1f, 0.77f, 0.16f), 0f, 0.25f);

        for (int i = 0; i < 7; i++)
        {
            float along = -12f + i * 4f;
            CreateTree(parent, new Vector3(-14.1f, 0f, along), bark, i % 2 == 0 ? leaf : leafLight, 1f + (i % 3) * 0.12f);
            CreateTree(parent, new Vector3(14.1f, 0f, along + 1.5f), bark, i % 2 == 0 ? leafLight : leaf, 0.9f + (i % 2) * 0.2f);
        }

        for (int i = 0; i < 5; i++)
        {
            float x = -10f + i * 5f;
            CreateBush(parent, new Vector3(x, 0.15f, -14.15f), leafLight, 1.2f);
            CreateBush(parent, new Vector3(x + 1.5f, 0.15f, 14.15f), leaf, 1.05f);
        }

        for (int i = 0; i < 8; i++)
        {
            Vector3 rockPosition = i % 2 == 0
                ? new Vector3(-13.8f, 0.18f, -11f + i * 3f)
                : new Vector3(13.8f, 0.18f, -11f + i * 3f);
            CreatePrimitive("Forest Rock", PrimitiveType.Sphere, parent, rockPosition,
                new Vector3(0.8f + (i % 3) * 0.15f, 0.42f, 0.58f), rock,
                Quaternion.Euler(0f, i * 31f, i % 2 == 0 ? 8f : -6f));
        }

        for (int i = 0; i < 14; i++)
        {
            float x = -12f + (i % 7) * 4f + (i % 2) * 0.8f;
            float z = i < 7 ? -12.8f : 12.8f;
            CreateMushroom(parent, new Vector3(x, 0f, z), cream, mushroom, 0.55f + (i % 3) * 0.12f);
            CreateFlower(parent, new Vector3(x + 0.65f, 0f, z + 0.35f), i % 2 == 0 ? flowerBlue : flowerYellow, leaf);
        }
    }

    private static void CreateTree(Transform parent, Vector3 position, Material bark, Material leaves, float size)
    {
        CreatePrimitive("Tree Trunk", PrimitiveType.Cylinder, parent,
            position + Vector3.up * (1.05f * size), new Vector3(0.36f * size, 1.05f * size, 0.36f * size), bark);
        CreatePrimitive("Tree Crown", PrimitiveType.Sphere, parent,
            position + Vector3.up * (2.55f * size), new Vector3(1.7f * size, 1.65f * size, 1.45f * size), leaves);
        CreatePrimitive("Tree Crown Detail", PrimitiveType.Sphere, parent,
            position + new Vector3(0.42f, 2.2f, -0.35f) * size, new Vector3(0.85f, 0.82f, 0.82f) * size,
            VisualMaterials.Create("Leaf Highlight " + size, new Color(0.43f, 0.73f, 0.29f), 0f, 0.2f));
    }

    private static void CreateBush(Transform parent, Vector3 position, Material material, float size)
    {
        for (int i = 0; i < 3; i++)
        {
            CreatePrimitive("Bush", PrimitiveType.Sphere, parent,
                position + new Vector3((i - 1) * 0.42f, (i % 2) * 0.12f, 0f) * size,
                new Vector3(0.85f, 0.58f, 0.72f) * size, material);
        }
    }

    private static void CreateMushroom(Transform parent, Vector3 position, Material stem, Material cap, float size)
    {
        CreatePrimitive("Mushroom Stem", PrimitiveType.Cylinder, parent,
            position + Vector3.up * (0.22f * size), new Vector3(0.24f * size, 0.25f * size, 0.24f * size), stem);
        CreatePrimitive("Mushroom Cap", PrimitiveType.Sphere, parent,
            position + Vector3.up * (0.51f * size), new Vector3(0.68f * size, 0.36f * size, 0.68f * size), cap);
    }

    private static void CreateFlower(Transform parent, Vector3 position, Material petal, Material leaf)
    {
        CreatePrimitive("Flower Stem", PrimitiveType.Cylinder, parent, position + Vector3.up * 0.22f,
            new Vector3(0.035f, 0.22f, 0.035f), leaf);
        CreatePrimitive("Flower Center", PrimitiveType.Sphere, parent, position + Vector3.up * 0.48f,
            new Vector3(0.22f, 0.13f, 0.22f), petal);
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 90f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0.16f, 0.5f, 0f);
            CreatePrimitive("Flower Petal", PrimitiveType.Sphere, parent, position + offset,
                new Vector3(0.13f, 0.13f, 0.13f), petal);
        }
    }

    private static void BuildMysticForest(Transform parent, VisualPalette palette)
    {
        Material bark = VisualMaterials.Create("Mystic Forest Bark", new Color(0.16f, 0.12f, 0.24f), 0f, 0.22f);
        Material canopy = VisualMaterials.Create("Mystic Canopy Blue Green", new Color(0.08f, 0.3f, 0.33f), 0f, 0.3f);
        Material canopyLight = VisualMaterials.Create("Mystic Canopy Teal", new Color(0.12f, 0.43f, 0.43f), 0f, 0.32f);
        Material stone = VisualMaterials.Create("Mystic Forest Stone", new Color(0.2f, 0.24f, 0.35f), 0.08f, 0.34f);
        Material mushroomStem = VisualMaterials.Create("Mystic Mushroom Stem", new Color(0.76f, 0.8f, 0.94f), 0f, 0.28f);
        Material mushroomCap = VisualMaterials.Create("Mystic Mushroom Cap", new Color(0.37f, 0.19f, 0.67f), 0f, 0.42f,
            new Color(0.21f, 0.08f, 0.72f) * 1.25f);
        Material glowPlant = VisualMaterials.Create("Mystic Glow Plant", new Color(0.18f, 0.69f, 0.84f), 0f, 0.35f,
            new Color(0.07f, 0.52f, 1f) * 1.6f);
        Material flower = VisualMaterials.Create("Mystic Blue Blossom", new Color(0.53f, 0.72f, 1f), 0f, 0.38f,
            new Color(0.24f, 0.38f, 1f) * 0.8f);

        for (int i = 0; i < 7; i++)
        {
            float along = -13f + i * 4.3f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 position = new Vector3(side * 14.15f, 0f, along + (side < 0 ? 0f : 1.5f));
                float height = 3.1f + (i % 3) * 0.35f;
                CreatePrimitive("Mystic Tree Trunk", PrimitiveType.Cylinder, parent,
                    position + Vector3.up * (height * 0.37f), new Vector3(0.34f, height * 0.37f, 0.34f), bark);
                CreatePrimitive("Mystic Tree Canopy", PrimitiveType.Sphere, parent,
                    position + Vector3.up * (height * 0.94f), new Vector3(2.4f, 2.25f, 2.1f), i % 2 == 0 ? canopy : canopyLight);
                CreatePrimitive("Mystic Canopy Highlight", PrimitiveType.Sphere, parent,
                    position + new Vector3(-0.43f, height * 0.89f, -0.32f), new Vector3(1.05f, 0.84f, 0.92f), canopyLight);
            }
        }

        for (int i = 0; i < 12; i++)
        {
            float along = -11.5f + (i % 6) * 4.6f;
            float z = i < 6 ? -13.4f : 13.4f;
            Vector3 pos = new Vector3(along + ((i % 2) * 0.45f), 0f, z);
            float size = 0.55f + (i % 3) * 0.15f;
            CreatePrimitive("Mystic Mushroom Stem", PrimitiveType.Cylinder, parent,
                pos + Vector3.up * (0.28f * size), new Vector3(0.2f * size, 0.28f * size, 0.2f * size), mushroomStem);
            CreatePrimitive("Glowing Mystic Mushroom", PrimitiveType.Sphere, parent,
                pos + Vector3.up * (0.6f * size), new Vector3(0.72f * size, 0.42f * size, 0.72f * size), mushroomCap);
            CreatePrimitive("Mystic Mushroom Spot", PrimitiveType.Sphere, parent,
                pos + new Vector3(0.13f * size, 0.72f * size, -0.23f * size), Vector3.one * (0.13f * size), flower);
        }

        for (int i = 0; i < 10; i++)
        {
            float z = -11.7f + i * 2.6f;
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 pos = new Vector3(side * 13.7f, 0.22f, z);
            CreatePrimitive("Mystic Forest Stone", PrimitiveType.Sphere, parent, pos,
                new Vector3(0.8f + (i % 3) * 0.15f, 0.48f, 0.66f), stone,
                Quaternion.Euler(0f, i * 27f, side * 7f));
        }

        for (int i = 0; i < 10; i++)
        {
            float x = i % 2 == 0 ? -12.4f : 12.4f;
            float z = -10.8f + i * 2.35f;
            float height = 0.65f + (i % 3) * 0.18f;
            CreatePrimitive("Luminous Forest Plant", PrimitiveType.Capsule, parent,
                new Vector3(x, height * 0.46f, z), new Vector3(0.11f, height * 0.46f, 0.11f), glowPlant,
                Quaternion.Euler(0f, 0f, (i % 2 == 0 ? -1f : 1f) * 10f));
            CreatePrimitive("Luminous Plant Tip", PrimitiveType.Sphere, parent,
                new Vector3(x, height, z), new Vector3(0.3f, 0.23f, 0.3f), flower);
        }
    }

    private static void BuildVolcano(Transform parent, VisualPalette palette)
    {
        Material rock = VisualMaterials.Create("Obsidian Rock", new Color(0.14f, 0.12f, 0.20f), 0.08f, 0.36f);
        Material rockLight = VisualMaterials.Create("Volcano Ridge", new Color(0.24f, 0.16f, 0.24f), 0.05f, 0.33f);
        Material lava = VisualMaterials.Create("Lava Glow", new Color(1f, 0.19f, 0.025f), 0.05f, 0.28f, new Color(1f, 0.12f, 0.015f) * 2.1f);
        Material crystal = VisualMaterials.Create("Amethyst Crystal", new Color(0.52f, 0.22f, 0.88f), 0.16f, 0.5f, new Color(0.32f, 0.08f, 0.72f) * 0.7f);
        Material smoke = VisualMaterials.Create("Volcanic Smoke", new Color(0.22f, 0.18f, 0.27f, 0.5f), 0f, 0.08f, Color.black, true);

        Vector3[] mountains = {
            new Vector3(-12.2f, 0f, -14.1f), new Vector3(-4.3f, 0f, 14.15f),
            new Vector3(5.7f, 0f, -14.15f), new Vector3(12.8f, 0f, 14.15f)
        };
        for (int i = 0; i < mountains.Length; i++)
        {
            float height = 3.8f + (i % 2) * 1.1f;
            CreateCone(parent, "Volcano Peak", mountains[i], 3.2f + (i % 2) * 0.4f, height, i % 2 == 0 ? rock : rockLight);
            CreatePrimitive("Lava Flow", PrimitiveType.Capsule, parent,
                mountains[i] + new Vector3(0.4f, 0.8f, -0.15f), new Vector3(0.08f, 0.7f, 0.08f), lava,
                Quaternion.Euler(0f, 0f, -10f));
            for (int puff = 0; puff < 3; puff++)
            {
                CreatePrimitive("Smoke Puff", PrimitiveType.Sphere, parent,
                    mountains[i] + new Vector3((puff - 1) * 0.34f, height + 0.8f + puff * 0.35f, 0f),
                    new Vector3(0.52f, 0.38f, 0.46f) * (1f - puff * 0.1f), smoke);
            }
        }

        for (int i = 0; i < 14; i++)
        {
            float x = -12f + (i % 7) * 4f;
            float z = i < 7 ? -12.9f : 12.9f;
            CreateCrystal(parent, new Vector3(x, 0f, z), 0.55f + (i % 3) * 0.2f, crystal);
            if (i % 2 == 0)
            {
                CreatePrimitive("Obsidian Boulder", PrimitiveType.Sphere, parent,
                    new Vector3(x + 0.8f, 0.25f, z + 0.35f), new Vector3(0.9f, 0.5f, 0.72f), rockLight,
                    Quaternion.Euler(0f, i * 27f, 9f));
            }
        }

        Vector3[] crackStarts = {
            new Vector3(-13.4f, 0.035f, -10f), new Vector3(-13.4f, 0.035f, 1f),
            new Vector3(13.4f, 0.035f, -8f), new Vector3(13.4f, 0.035f, 3f),
            new Vector3(-9f, 0.035f, -13.3f), new Vector3(3f, 0.035f, -13.3f),
            new Vector3(-7f, 0.035f, 13.3f), new Vector3(5f, 0.035f, 13.3f)
        };
        for (int i = 0; i < crackStarts.Length; i++)
        {
            Vector3 end = crackStarts[i] + (i < 4 ? new Vector3((i % 2 == 0 ? 1 : -1) * 1.4f, 0f, 3.4f) : new Vector3(3.4f, 0f, (i % 2 == 0 ? 1 : -1) * 1.3f));
            CreateGroundSeam(parent, crackStarts[i], end, lava, 0.13f);
        }
    }

    private static GameObject CreateCone(Transform parent, string name, Vector3 position, float radius, float height, Material material)
    {
        const int sides = 7;
        Vector3[] vertices = new Vector3[sides + 1];
        int[] triangles = new int[sides * 6];
        vertices[0] = new Vector3(0f, height, 0f);
        for (int i = 0; i < sides; i++)
        {
            float angle = Mathf.PI * 2f * i / sides;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            int t = i * 6;
            int current = i + 1;
            int next = ((i + 1) % sides) + 1;
            triangles[t] = 0;
            triangles[t + 1] = next;
            triangles[t + 2] = current;
            triangles[t + 3] = sides + 1;
            triangles[t + 4] = current;
            triangles[t + 5] = next;
        }
        // The base is intentionally omitted; these are distant background silhouettes.
        int[] sideTriangles = new int[sides * 3];
        for (int i = 0; i < sides; i++)
        {
            sideTriangles[i * 3] = 0;
            sideTriangles[i * 3 + 1] = ((i + 1) % sides) + 1;
            sideTriangles[i * 3 + 2] = i + 1;
        }
        Mesh mesh = new Mesh { name = "Low Poly Volcano Mesh" };
        mesh.vertices = vertices;
        mesh.triangles = sideTriangles;
        mesh.RecalculateNormals();
        GameObject peak = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        peak.transform.SetParent(parent, false);
        peak.transform.position = position;
        peak.GetComponent<MeshFilter>().sharedMesh = mesh;
        peak.GetComponent<MeshRenderer>().sharedMaterial = material;
        return peak;
    }

    private static void CreateCrystal(Transform parent, Vector3 position, float height, Material material)
    {
        Vector3[] vertices = {
            new Vector3(0f, 1f, 0f), new Vector3(0f, -0.72f, 0f),
            new Vector3(0.36f, 0f, 0f), new Vector3(0f, 0f, 0.36f),
            new Vector3(-0.36f, 0f, 0f), new Vector3(0f, 0f, -0.36f)
        };
        int[] triangles = {
            0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 2,
            1, 3, 2, 1, 4, 3, 1, 5, 4, 1, 2, 5
        };
        Mesh mesh = new Mesh { name = "Crystal Octahedron" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GameObject obj = new GameObject("Glowing Crystal", typeof(MeshFilter), typeof(MeshRenderer));
        obj.transform.SetParent(parent, false);
        obj.transform.position = position + Vector3.up * (height * 0.48f);
        obj.transform.localScale = new Vector3(height * 0.4f, height, height * 0.4f);
        obj.GetComponent<MeshFilter>().sharedMesh = mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void CreateGroundSeam(Transform parent, Vector3 start, Vector3 end, Material material, float width)
    {
        Vector3 delta = end - start;
        GameObject seam = CreatePrimitive("Glowing Lava Crack", PrimitiveType.Cylinder, parent,
            (start + end) * 0.5f, new Vector3(width, delta.magnitude * 0.5f, width), material,
            Quaternion.FromToRotation(Vector3.up, delta.normalized));
        seam.transform.position = new Vector3(seam.transform.position.x, 0.035f, seam.transform.position.z);
    }

    private static void AddPlayerVisual(GameObject player, VisualPalette palette)
    {
        if (player != null)
        {
            PlayerCharacterVisual.CreateForPlayer(player, PlayerPreferences.SelectedCharacter, palette.Accent);
        }
    }

    private static void AddMonsterVisuals(int level, VisualPalette palette)
    {
        GameObject prefab = Resources.Load<GameObject>("Visuals/MonsterVisual");
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        for (int i = 0; i < obstacles.Length; i++)
        {
            GameObject obstacle = obstacles[i];
            Renderer renderer = obstacle.GetComponent<Renderer>();
            if (renderer == null)
            {
                continue;
            }

            renderer.forceRenderingOff = true;
            if (obstacle.GetComponentInChildren<MonsterVisual>(true) != null)
            {
                continue;
            }

            GameObject visual = prefab != null
                ? Instantiate(prefab, obstacle.transform)
                : new GameObject("Monster Visual");
            visual.name = "Monster Visual";
            if (prefab == null)
            {
                visual.transform.SetParent(obstacle.transform, false);
            }
            MonsterVisual monster = visual.GetComponent<MonsterVisual>();
            if (monster == null)
            {
                monster = visual.AddComponent<MonsterVisual>();
            }
            monster.Configure(level, i, palette);
        }
    }

    private static void AddCoinVisuals()
    {
        GameObject[] coins = GameObject.FindGameObjectsWithTag("Untagged");
        Material gold = VisualMaterials.Create("Polished Collectible Gold", new Color(1f, 0.68f, 0.08f), 0.72f, 0.82f,
            new Color(0.35f, 0.16f, 0.01f));
        Material goldLight = VisualMaterials.Create("Coin Highlight Gold", new Color(1f, 0.86f, 0.31f), 0.62f, 0.9f,
            new Color(0.28f, 0.17f, 0.025f));
        foreach (GameObject obj in coins)
        {
            if (obj.name != "Coin" && !obj.name.StartsWith("Coin ("))
            {
                continue;
            }
            if (obj.GetComponent<CoinVisual>() == null)
            {
                CoinVisual coin = obj.AddComponent<CoinVisual>();
                coin.Build(gold, goldLight);
            }
        }
    }

    private static void StyleHud(int level)
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        VisualPalette palette = VisualPalette.ForLevel(level);
        AddHudPanel(canvas.transform, "Hud Left Panel", new Vector2(18f, -16f), new Vector2(390f, 138f), new Vector2(0f, 1f), new Vector2(0f, 1f), palette.Panel);
        AddHudPanel(canvas.transform, "Hud Timer Panel", new Vector2(0f, -16f), new Vector2(210f, 64f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), palette.Panel);
        AddHudPanel(canvas.transform, "Hud Health Panel", new Vector2(-18f, -16f), new Vector2(230f, 64f), new Vector2(1f, 1f), new Vector2(1f, 1f), palette.Panel);
        PresentationStyler.AddHudIcons(canvas);

        LevelDifficultyProfile difficulty = LevelDifficultyProfiles.ForLevel(level, PlayerPreferences.Difficulty);
        StyleHudText(canvas.transform.Find("LevelText")?.GetComponent<TMP_Text>(), new Vector2(32f, -27f), new Vector2(350f, 30f), TextAlignmentOptions.Left, palette.Accent, 16f, new Vector2(0f, 1f));
        TMP_Text levelText = canvas.transform.Find("LevelText")?.GetComponent<TMP_Text>();
        if (levelText != null)
        {
            string title = CampaignLevelCatalog.LevelName(level);
            levelText.text = "WORLD " + CampaignLevelCatalog.WorldNumber(level) + "  •  LEVEL " + level +
                "  •  " + title + "  •  " + difficulty.Difficulty.ToString().ToUpperInvariant();
            levelText.enableAutoSizing = true;
            levelText.fontSizeMin = 9f;
            levelText.fontSizeMax = 16f;
        }
        StyleHudText(canvas.transform.Find("ScoreText")?.GetComponent<TMP_Text>(), new Vector2(55f, -67f), new Vector2(150f, 30f), TextAlignmentOptions.Left, new Color(1f, 0.89f, 0.58f), 20f, new Vector2(0f, 1f));
        StyleHudText(canvas.transform.Find("HighScoreText")?.GetComponent<TMP_Text>(), new Vector2(242f, -67f), new Vector2(138f, 30f), TextAlignmentOptions.Left, new Color(1f, 0.86f, 0.45f), 19f, new Vector2(0f, 1f));
        StyleHudText(canvas.transform.Find("TimerText")?.GetComponent<TMP_Text>(), new Vector2(16f, -26f), new Vector2(125f, 48f), TextAlignmentOptions.Left, Color.white, 21f, new Vector2(0.5f, 1f));
        StyleHudText(canvas.transform.Find("HealthText")?.GetComponent<TMP_Text>(), new Vector2(-28f, -26f), new Vector2(200f, 48f), TextAlignmentOptions.Center, Color.white, 29f, new Vector2(1f, 1f));
        StyleHudText(canvas.transform.Find("PowerUpStatusText")?.GetComponent<TMP_Text>(), new Vector2(0f, 20f),
            new Vector2(430f, 90f), TextAlignmentOptions.Center, new Color(1f, 0.91f, 0.55f), 20f, new Vector2(0.5f, 0f));
    }

    private static void AddHudPanel(Transform parent, string name, Vector2 position, Vector2 size, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        if (parent.Find(name) != null)
        {
            return;
        }
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.sprite = RuntimeUI.GetButtonSprite();
        image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = false;
        panel.transform.SetAsFirstSibling();
    }

    private static void StyleHudText(TMP_Text text, Vector2 position, Vector2 size, TextAlignmentOptions alignment, Color color, float fontSize, Vector2 anchor)
    {
        if (text == null)
        {
            return;
        }
        RectTransform rect = text.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        text.alignment = alignment;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.outlineWidth = 0.13f;
        text.outlineColor = new Color(0.02f, 0.04f, 0.06f, 0.85f);
    }

    private static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        if (rotation.HasValue)
        {
            obj.transform.rotation = rotation.Value;
        }
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null && material != null)
        {
            renderer.sharedMaterial = material;
        }
        return obj;
    }
}

public sealed class CoinVisual : MonoBehaviour
{
    private Renderer sourceRenderer;
    private Transform disc;
    private Renderer[] artRenderers;
    private Material goldMaterial;
    private Material highlightMaterial;
    private Color goldEmission;
    private Color highlightEmission;
    private float phase;

    public void Build(Material gold, Material highlight)
    {
        sourceRenderer = GetComponent<Renderer>();
        if (sourceRenderer != null)
        {
            sourceRenderer.forceRenderingOff = true;
        }
        phase = Random.Range(0f, 6.28f);
        goldMaterial = gold;
        highlightMaterial = highlight;
        goldEmission = gold != null && gold.HasProperty("_EmissionColor") ? gold.GetColor("_EmissionColor") : Color.black;
        highlightEmission = highlight != null && highlight.HasProperty("_EmissionColor") ? highlight.GetColor("_EmissionColor") : Color.black;
        disc = new GameObject("Shiny Coin Visual").transform;
        disc.SetParent(transform, false);
        disc.localRotation = Quaternion.Euler(90f, 0f, 0f);
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Gold Coin Disc";
        body.transform.SetParent(disc, false);
        body.transform.localScale = new Vector3(0.72f, 0.09f, 0.72f);
        DisableCollider(body);
        body.GetComponent<Renderer>().sharedMaterial = gold;
        GameObject inset = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        inset.name = "Coin Face";
        inset.transform.SetParent(disc, false);
        inset.transform.localPosition = new Vector3(0f, 0.092f, 0f);
        inset.transform.localScale = new Vector3(0.5f, 0.025f, 0.5f);
        DisableCollider(inset);
        inset.GetComponent<Renderer>().sharedMaterial = highlight;
        artRenderers = disc.GetComponentsInChildren<Renderer>(true);
    }

    public void SetNightGlow(float amount)
    {
        float strength = 1f + Mathf.Clamp01(amount) * 1.6f;
        if (goldMaterial != null && goldMaterial.HasProperty("_EmissionColor"))
        {
            goldMaterial.EnableKeyword("_EMISSION");
            goldMaterial.SetColor("_EmissionColor", goldEmission * strength);
        }
        if (highlightMaterial != null && highlightMaterial.HasProperty("_EmissionColor"))
        {
            highlightMaterial.EnableKeyword("_EMISSION");
            highlightMaterial.SetColor("_EmissionColor", highlightEmission * strength);
        }
    }

    private void Update()
    {
        if (disc == null)
        {
            return;
        }
        bool visible = sourceRenderer == null || sourceRenderer.enabled;
        foreach (Renderer renderer in artRenderers)
        {
            if (renderer != null && renderer.enabled != visible)
            {
                renderer.enabled = visible;
            }
        }
        disc.localPosition = new Vector3(0f, 0.12f + Mathf.Sin(Time.time * 2.6f + phase) * 0.12f, 0f);
        disc.localRotation = Quaternion.Euler(90f, Time.time * 96f + phase * Mathf.Rad2Deg, 0f);
    }

    private static void DisableCollider(GameObject obj)
    {
        Collider collider = obj.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
    }
}

public static class VisualMaterials
{
    private static Shader cachedShader;
    private static readonly System.Collections.Generic.Dictionary<string, Material> Materials =
        new System.Collections.Generic.Dictionary<string, Material>();

    public static Material Ground(VisualPalette palette)
    {
        Material material = Create("Ground " + palette.Level, Color.white, 0f, 0.15f);
        if (material.mainTexture == null)
        {
            material.mainTexture = MakeGroundTexture(palette);
        }
        material.mainTextureScale = new Vector2(5f, 5f);
        return material;
    }

    public static Material Create(string name, Color color, float metallic, float smoothness, Color? emission = null, bool transparent = false)
    {
        if (Materials.TryGetValue(name, out Material existing))
        {
            return existing;
        }
        if (cachedShader == null)
        {
            cachedShader = Shader.Find("Universal Render Pipeline/Lit");
            if (cachedShader == null)
            {
                cachedShader = Shader.Find("Standard");
            }
        }
        Material material = new Material(cachedShader) { name = name, color = color };
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        if (material.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", metallic);
        }
        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", smoothness);
        }
        if (emission.HasValue && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission.Value);
        }
        material.enableInstancing = true;
        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        Materials.Add(name, material);
        return material;
    }

    private static Texture2D MakeGroundTexture(VisualPalette palette)
    {
        const int size = 512;
        const int broadCells = 8;
        const int mediumCells = 24;
        const int fineCells = 72;
        const int grainCells = 144;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "Procedural " + palette.Name + " Ground Texture";
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Trilinear;
        texture.anisoLevel = 8;
        Color[] pixels = new Color[size * size];
        System.Random random = new System.Random(200 + palette.Level);
        float[] broadNoise = CreateTileableNoiseGrid(broadCells, random);
        float[] mediumNoise = CreateTileableNoiseGrid(mediumCells, random);
        float[] fineNoise = CreateTileableNoiseGrid(fineCells, random);
        float[] grainNoise = CreateTileableNoiseGrid(grainCells, random);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float broad = SampleTileableNoise(broadNoise, broadCells, u, v);
                float medium = SampleTileableNoise(mediumNoise, mediumCells, u, v);
                float fine = SampleTileableNoise(fineNoise, fineCells, u, v);
                float grain = SampleTileableNoise(grainNoise, grainCells, u, v);
                float factor = 0.75f + broad * 0.16f + medium * 0.09f + fine * 0.045f + grain * 0.025f;
                if (palette.Level == 2)
                {
                    float crack = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 10f +
                        Mathf.Sin(v * Mathf.PI * 12f) * 1.9f));
                    if (crack < 0.055f && broad > 0.42f)
                    {
                        pixels[y * size + x] = Color.Lerp(palette.Ground, palette.Lava, 0.44f);
                        continue;
                    }
                }
                pixels[y * size + x] = palette.Ground * factor;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(true, true);
        return texture;
    }

    private static float[] CreateTileableNoiseGrid(int cells, System.Random random)
    {
        float[] values = new float[cells * cells];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = (float)random.NextDouble();
        }
        return values;
    }

    private static float SampleTileableNoise(float[] values, int cells, float u, float v)
    {
        float x = u * cells;
        float y = v * cells;
        int x0 = Mathf.FloorToInt(x) % cells;
        int y0 = Mathf.FloorToInt(y) % cells;
        int x1 = (x0 + 1) % cells;
        int y1 = (y0 + 1) % cells;
        float tx = x - Mathf.Floor(x);
        float ty = y - Mathf.Floor(y);
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);

        float a = Mathf.Lerp(values[y0 * cells + x0], values[y0 * cells + x1], tx);
        float b = Mathf.Lerp(values[y1 * cells + x0], values[y1 * cells + x1], tx);
        return Mathf.Lerp(a, b, ty);
    }
}

public struct VisualPalette
{
    public int Level;
    public string Name;
    public Color Ground;
    public Color Sky;
    public Color Ambient;
    public Color Sunlight;
    public Color Accent;
    public Color Panel;
    public Color Lava;

    public static VisualPalette ForLevel(int level)
    {
        int world = CampaignLevelCatalog.WorldNumber(level);

        if (world == 2)
        {
            return new VisualPalette {
                Level = 2, Name = CampaignLevelCatalog.LevelName(level),
                Ground = new Color(0.2f, 0.105f, 0.105f),
                Sky = new Color(0.37f, 0.13f, 0.085f),
                Ambient = new Color(0.48f, 0.31f, 0.24f),
                Sunlight = new Color(1f, 0.7f, 0.42f),
                Accent = new Color(1f, 0.46f, 0.1f),
                Panel = new Color(0.16f, 0.055f, 0.045f, 0.94f),
                Lava = new Color(1f, 0.24f, 0.025f)
            };
        }
        if (world == 3)
        {
            return new VisualPalette {
                Level = 3, Name = CampaignLevelCatalog.LevelName(level),
                Ground = new Color(0.12f, 0.145f, 0.22f),
                Sky = new Color(0.045f, 0.06f, 0.16f),
                Ambient = new Color(0.39f, 0.43f, 0.61f),
                Sunlight = new Color(0.73f, 0.81f, 1f),
                Accent = new Color(0.48f, 0.72f, 1f),
                Panel = new Color(0.075f, 0.055f, 0.16f, 0.95f),
                Lava = new Color(0.21f, 0.46f, 0.96f)
            };
        }
        return new VisualPalette {
            Level = 1, Name = CampaignLevelCatalog.LevelName(level),
            Ground = new Color(0.2f, 0.43f, 0.19f),
            Sky = new Color(0.39f, 0.75f, 0.96f),
            Ambient = new Color(0.65f, 0.75f, 0.65f),
            Sunlight = new Color(1f, 0.92f, 0.72f),
            Accent = new Color(0.55f, 0.84f, 0.3f),
            Panel = new Color(0.035f, 0.12f, 0.09f, 0.91f),
            Lava = new Color(0.9f, 0.18f, 0.02f)
        };
    }
}
