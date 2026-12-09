using TMPro;
using UnityEngine;

/// <summary>Endless, escalating waves built from the level's existing monster objects.</summary>
[DisallowMultipleComponent]
public sealed class SurvivalWaveController : MonoBehaviour
{
    [SerializeField] private int maximumEnemyCount = 24;
    [SerializeField] private float firstWaveDelay = 24f;
    [SerializeField] private float waveInterval = 30f;

    private GameObject monsterTemplate;
    private Transform player;
    private TMP_Text waveText;
    private CampaignBossController currentBoss;
    private float nextWaveAt;
    private int wave = 1;

    private void Start()
    {
        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null) player = playerObject.transform;
        GameObject[] monsters = GameObject.FindGameObjectsWithTag("Obstacle");
        if (monsters.Length > 0) monsterTemplate = monsters[0];
        nextWaveAt = SurvivalMode.ElapsedSeconds + Mathf.Max(8f, firstWaveDelay);

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            waveText = RuntimeUI.CreateText(canvas.transform, "Survival Wave HUD", string.Empty,
                Vector2.zero, new Vector2(310f, 52f), 18f, TextAlignmentOptions.Right);
            RectTransform rect = waveText.rectTransform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-28f, 92f);
            waveText.fontStyle = FontStyles.Bold;
            waveText.color = new Color(1f, 0.88f, 0.48f);
            waveText.outlineWidth = 0.13f;
            waveText.outlineColor = new Color(0.02f, 0.035f, 0.05f, 0.95f);
        }
        RefreshHud();
    }

    private void Update()
    {
        if (!SurvivalMode.IsActive || Time.timeScale <= 0f)
        {
            return;
        }

        if (SurvivalMode.ElapsedSeconds >= nextWaveAt)
        {
            StartNextWave();
            nextWaveAt = SurvivalMode.ElapsedSeconds + Mathf.Max(15f, waveInterval);
        }
        RefreshHud();
    }

    private void StartNextWave()
    {
        wave++;
        SurvivalMode.SetWave(wave);
        SpawnWaveMonsters();

        if (wave % 5 == 0 && (currentBoss == null || currentBoss.IsDefeated))
        {
            int bossWorld = ((wave / 5 - 1) % CampaignLevelCatalog.WorldCount) + 1;
            int bossLevel = bossWorld * CampaignLevelCatalog.LevelsPerWorld;
            currentBoss = CampaignBossController.Spawn(bossLevel, VisualPalette.ForLevel(bossLevel));
        }

        GameAudioFeedback.PlayLevelComplete();
        RefreshHud();
    }

    private void SpawnWaveMonsters()
    {
        if (monsterTemplate == null || player == null)
        {
            return;
        }

        int existingCount = GameObject.FindGameObjectsWithTag("Obstacle").Length;
        int requestedCount = Mathf.Min(5, 2 + wave / 2);
        int spawnCount = Mathf.Min(requestedCount, Mathf.Max(0, maximumEnemyCount - existingCount));
        float waveScale = Mathf.Min(1.8f, 1f + (wave - 1) * 0.045f);

        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 spawnPosition = FindSpawnPosition(i);
            GameObject enemy = Instantiate(monsterTemplate, spawnPosition, monsterTemplate.transform.rotation);
            enemy.name = "Survival Wave " + wave + " Monster " + (i + 1);
            MonsterCombatBehavior behavior = enemy.GetComponent<MonsterCombatBehavior>();
            if (behavior == null) behavior = enemy.AddComponent<MonsterCombatBehavior>();
            MonsterEnemyType type = wave % 3 == 0
                ? MonsterEnemyType.Elite
                : (MonsterEnemyType)((wave + i - 1) % 6);
            behavior.Configure(type, wave * 13 + i, waveScale);
        }
    }

    private Vector3 FindSpawnPosition(int ordinal)
    {
        GameObject[] monsters = GameObject.FindGameObjectsWithTag("Obstacle");
        Vector3 best = player.position + Vector3.forward * 9f;
        float bestClearance = -1f;
        for (int attempt = 0; attempt < 24; attempt++)
        {
            float angle = (ordinal * 137.5f + wave * 49f + attempt * 31f) * Mathf.Deg2Rad;
            Vector3 candidate = player.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 9f;
            candidate.x = Mathf.Clamp(candidate.x, -11f, 11f);
            candidate.z = Mathf.Clamp(candidate.z, -11f, 11f);
            float clearance = Vector2.Distance(new Vector2(candidate.x, candidate.z),
                new Vector2(player.position.x, player.position.z));
            for (int i = 0; i < monsters.Length; i++)
            {
                if (monsters[i] == null) continue;
                float distance = Vector2.Distance(new Vector2(candidate.x, candidate.z),
                    new Vector2(monsters[i].transform.position.x, monsters[i].transform.position.z));
                clearance = Mathf.Min(clearance, distance);
            }
            if (clearance > bestClearance)
            {
                bestClearance = clearance;
                best = candidate;
            }
        }

        if (monsterTemplate != null)
        {
            best.y = monsterTemplate.transform.position.y;
        }
        return best;
    }

    private void RefreshHud()
    {
        if (waveText == null) return;
        waveText.text = "WAVE  " + SurvivalMode.WaveNumber + "\nDEFEATED  " + SurvivalMode.KillsThisRun;
    }
}
