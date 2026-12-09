using UnityEngine;

public enum MonsterEnemyType
{
    FastChaser,
    FlyingRaider,
    ArmoredGuard,
    Exploder,
    RangedSpitter,
    Elite
}

/// <summary>Level-specific enemy identity, hit points, and special attacks layered on existing monsters.</summary>
[DisallowMultipleComponent]
public sealed class MonsterCombatBehavior : MonoBehaviour
{
    private MonsterEnemyType enemyType;
    private float maximumHealth;
    private float health;
    private float nextAttackTime;
    private float waveSpeedScale = 1f;
    private Renderer bodyRenderer;
    private ObstacleMovement movement;
    private MonsterVisual visual;
    private Transform player;
    private bool awaitingRespawn;

    public MonsterEnemyType Type => enemyType;
    public float Health => health;
    public float MaximumHealth => maximumHealth;

    public void Configure(MonsterEnemyType type, int variantSeed, float waveScale = 1f)
    {
        enemyType = type;
        waveSpeedScale = Mathf.Clamp(waveScale, 1f, 1.8f);
        maximumHealth = type == MonsterEnemyType.ArmoredGuard ? 40f :
            type == MonsterEnemyType.Elite ? 60f : 20f;
        health = maximumHealth;
        nextAttackTime = Time.time + Random.Range(1f, 2f);
        bodyRenderer = GetComponent<Renderer>();
        movement = GetComponent<ObstacleMovement>();
        if (movement == null) movement = gameObject.AddComponent<ObstacleMovement>();
        movement.ConfigureArchetype(type, variantSeed, waveSpeedScale);
        visual = GetComponentInChildren<MonsterVisual>(true);
        if (visual != null) visual.SetEnemyType(type);
        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null) player = playerObject.transform;
        }
    }

    public bool TakeProjectileHit(float damage)
    {
        if (awaitingRespawn || health <= 0f)
        {
            return false;
        }

        health = Mathf.Max(0f, health - Mathf.Max(0f, damage));
        if (visual != null) visual.PlayHitEffect();
        if (health > 0f)
        {
            return false;
        }

        awaitingRespawn = true;
        if (enemyType == MonsterEnemyType.Exploder)
        {
            TriggerExplosion();
        }
        return true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        if (bodyRenderer != null && !bodyRenderer.enabled)
        {
            awaitingRespawn = true;
            return;
        }
        if (awaitingRespawn && bodyRenderer != null && bodyRenderer.enabled)
        {
            health = maximumHealth;
            awaitingRespawn = false;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null) player = playerObject.transform;
        }
        if (player == null || enemyType == MonsterEnemyType.FastChaser || enemyType == MonsterEnemyType.ArmoredGuard ||
            enemyType == MonsterEnemyType.Exploder)
        {
            return;
        }

        if (Time.time >= nextAttackTime)
        {
            FireAttack();
            float interval = enemyType == MonsterEnemyType.Elite ? 2.8f :
                enemyType == MonsterEnemyType.FlyingRaider ? 3.7f : 4.2f;
            nextAttackTime = Time.time + interval / waveSpeedScale;
        }
    }

    private void FireAttack()
    {
        if (player == null)
        {
            return;
        }

        bool fromAbove = enemyType == MonsterEnemyType.FlyingRaider;
        Vector3 origin = transform.position + Vector3.up * (fromAbove ? 1.25f : 0.75f);
        Color color = enemyType == MonsterEnemyType.FlyingRaider
            ? new Color(0.17f, 0.73f, 1f)
            : enemyType == MonsterEnemyType.Elite ? new Color(1f, 0.19f, 0.31f) : new Color(0.74f, 0.25f, 1f);
        EnemyProjectile.Spawn(origin, player, color, enemyType == MonsterEnemyType.Elite ? 13f : 10.5f,
            enemyType == MonsterEnemyType.Elite ? 4.5f : 5.5f, waveSpeedScale);
    }

    private void TriggerExplosion()
    {
        Transform target = player;
        if (target == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null) target = playerObject.transform;
        }

        SpawnExplosionVisual(transform.position + Vector3.up * 0.55f);
        if (target != null && Vector3.Distance(target.position, transform.position) <= 3.8f)
        {
            PlayerHealth healthComponent = target.GetComponent<PlayerHealth>();
            if (healthComponent != null) healthComponent.TakeDamage();
        }
    }

    private static void SpawnExplosionVisual(Vector3 position)
    {
        GameObject pulse = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pulse.name = "Monster Defeat Burst";
        pulse.transform.position = position;
        pulse.transform.localScale = Vector3.one * 0.4f;
        Collider collider = pulse.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        pulse.GetComponent<Renderer>().sharedMaterial = VisualMaterials.Create(
            "Monster Exploder Burst", new Color(1f, 0.25f, 0.055f), 0.1f, 0.65f,
            new Color(1f, 0.12f, 0.025f) * 1.5f);
        pulse.AddComponent<MonsterDefeatBurst>();
    }
}

public sealed class MonsterDefeatBurst : MonoBehaviour
{
    private float age;

    private void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / 0.38f);
        transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 4.3f, t);
        if (age >= 0.38f) Destroy(gameObject);
    }
}
