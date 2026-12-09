using UnityEngine;

public class ObstacleMovement : MonoBehaviour
{
    public float moveSpeed = 1f;
    public float changeDirectionTime = 3f;

    public float minX = -13f;
    public float maxX = 13f;
    public float minZ = -13f;
    public float maxZ = 13f;

    private Vector3 moveDirection;
    private float timer;
    private float authoredSpeed;
    private float baseY;
    private int variantSeed;
    private bool configured;
    private MonsterEnemyType enemyType;
    private Transform player;

    void Start()
    {
        if (!configured)
        {
            authoredSpeed = moveSpeed;
            baseY = transform.position.y;
        }
        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null) player = playerObject.transform;
        ChangeDirection();
    }

    public void ConfigureArchetype(MonsterEnemyType type, int seed, float waveSpeedScale = 1f)
    {
        if (!configured)
        {
            authoredSpeed = moveSpeed;
            baseY = transform.position.y;
        }
        configured = true;
        enemyType = type;
        variantSeed = seed;
        float archetypeScale = type == MonsterEnemyType.FastChaser ? 1.75f :
            type == MonsterEnemyType.FlyingRaider ? 1.12f :
            type == MonsterEnemyType.ArmoredGuard ? 0.62f :
            type == MonsterEnemyType.Exploder ? 1.24f :
            type == MonsterEnemyType.RangedSpitter ? 0.78f : 1.18f;
        moveSpeed = authoredSpeed * archetypeScale * Mathf.Clamp(waveSpeedScale, 1f, 1.8f);
    }

    void Update()
    {
        Renderer obstacleRenderer = GetComponent<Renderer>();
        if ((obstacleRenderer != null && !obstacleRenderer.enabled) || Time.timeScale <= 0f)
        {
            return;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");
            if (playerObject != null) player = playerObject.transform;
        }

        Vector3 position = transform.position;
        if (player != null)
        {
            Vector3 toPlayer = player.position - position;
            toPlayer.y = 0f;
            if (enemyType == MonsterEnemyType.FastChaser || enemyType == MonsterEnemyType.Elite)
            {
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    moveDirection = Vector3.MoveTowards(moveDirection, toPlayer.normalized,
                        (enemyType == MonsterEnemyType.Elite ? 0.85f : 1.45f) * Time.deltaTime).normalized;
                }
            }
            else if (enemyType == MonsterEnemyType.RangedSpitter)
            {
                float distance = toPlayer.magnitude;
                if (distance > 10f && distance > 0.01f)
                {
                    moveDirection = Vector3.MoveTowards(moveDirection, toPlayer.normalized, 0.8f * Time.deltaTime).normalized;
                }
                else if (distance < 6f && distance > 0.01f)
                {
                    moveDirection = Vector3.MoveTowards(moveDirection, -toPlayer.normalized, 1.1f * Time.deltaTime).normalized;
                }
                else if (distance < 10f && distance > 0.01f)
                {
                    Vector3 strafe = Vector3.Cross(Vector3.up, toPlayer.normalized) * ((variantSeed % 2 == 0) ? 1f : -1f);
                    moveDirection = Vector3.MoveTowards(moveDirection, strafe, 0.45f * Time.deltaTime).normalized;
                }
            }
        }

        position += moveDirection * moveSpeed * Time.deltaTime;

        float x = Mathf.Clamp(position.x, minX, maxX);
        float z = Mathf.Clamp(position.z, minZ, maxZ);
        float y = enemyType == MonsterEnemyType.FlyingRaider
            ? baseY + 0.55f + Mathf.Sin(Time.time * 2.3f + variantSeed) * 0.18f
            : baseY;

        transform.position = new Vector3(
            x,
            y,
            z
        );

        timer += Time.deltaTime;

        if (timer >= changeDirectionTime && enemyType != MonsterEnemyType.FastChaser &&
            enemyType != MonsterEnemyType.Elite && enemyType != MonsterEnemyType.RangedSpitter)
        {
            ChangeDirection();
        }
    }

    void ChangeDirection()
    {
        float randomX = Random.Range(-1f, 1f);
        float randomZ = Random.Range(-1f, 1f);

        moveDirection = new Vector3(randomX, 0, randomZ).normalized;

        timer = 0f;
    }
}
