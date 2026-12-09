using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float lifetime = 3f;
    public float damage = 20f;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        CampaignBossController boss = collision.gameObject.GetComponentInParent<CampaignBossController>();
        if (boss != null)
        {
            PlayerPowerUps powerUps = FindFirstObjectByType<PlayerPowerUps>();
            float multiplier = powerUps != null ? powerUps.ProjectileDamageMultiplier : 1f;
            boss.TakeDamage(Mathf.Max(0f, damage) * multiplier);
            Destroy(gameObject);
            return;
        }

        if (collision.gameObject.CompareTag("Obstacle"))
        {
            PlayerPowerUps powerUps = FindFirstObjectByType<PlayerPowerUps>();
            float hitDamage = Mathf.Max(0f, damage) * (powerUps != null ? powerUps.ProjectileDamageMultiplier : 1f);
            MonsterCombatBehavior behavior = collision.gameObject.GetComponent<MonsterCombatBehavior>();
            bool defeated = behavior == null || behavior.TakeProjectileHit(hitDamage);
            if (!defeated)
            {
                Destroy(gameObject);
                return;
            }

            MonsterPowerUpCarrier carrier = collision.gameObject.GetComponent<MonsterPowerUpCarrier>();
            if (carrier != null)
            {
                carrier.TryDropPowerUp();
            }

            MonsterVisual monster = collision.gameObject.GetComponentInChildren<MonsterVisual>(true);
            if (monster != null)
            {
                if (behavior == null) monster.PlayHitEffect();
                MonsterEnemyType type = behavior != null ? behavior.Type : MonsterEnemyType.FastChaser;
                PlayerMetaProgress.RecordMonsterDefeated(type);
                ScoreManager scoreManager = FindFirstObjectByType<ScoreManager>();
                if (scoreManager != null && SurvivalMode.IsActive)
                {
                    scoreManager.RegisterSurvivalKill();
                }
            }

            ObstacleRespawn obstacle =
                collision.gameObject.GetComponent<ObstacleRespawn>();

            if (obstacle != null)
            {
                obstacle.RespawnObstacle();
            }
        }

        Destroy(gameObject);
    }
}
