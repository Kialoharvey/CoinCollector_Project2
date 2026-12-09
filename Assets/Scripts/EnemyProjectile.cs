using UnityEngine;

/// <summary>Lightweight homing shot used by flying, ranged, and elite monsters.</summary>
[DisallowMultipleComponent]
public sealed class EnemyProjectile : MonoBehaviour
{
    private Transform target;
    private Vector3 direction;
    private float speed;
    private float homing;
    private float damage;
    private float lifetime;

    public static void Spawn(Vector3 origin, Transform target, Color color, float moveSpeed, float hitDamage,
        float speedScale = 1f)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "Monster Energy Bolt";
        orb.transform.position = origin;
        orb.transform.localScale = Vector3.one * 0.38f;
        Collider collider = orb.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        Renderer renderer = orb.GetComponent<Renderer>();
        renderer.sharedMaterial = VisualMaterials.Create("Monster Energy Bolt", color, 0.22f, 0.8f, color * 1.4f);
        EnemyProjectile projectile = orb.AddComponent<EnemyProjectile>();
        projectile.Initialize(target, moveSpeed * Mathf.Clamp(speedScale, 1f, 1.8f), hitDamage);
    }

    private void Initialize(Transform aimTarget, float projectileSpeed, float hitDamage)
    {
        target = aimTarget;
        speed = projectileSpeed;
        damage = hitDamage;
        homing = 0.65f;
        lifetime = 5f;
        if (target != null)
        {
            direction = (target.position + Vector3.up * 0.5f - transform.position).normalized;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        lifetime -= Time.deltaTime;
        if (lifetime <= 0f || target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 targetPoint = target.position + Vector3.up * 0.5f;
        Vector3 desired = (targetPoint - transform.position).normalized;
        direction = Vector3.Slerp(direction, desired, homing * Time.deltaTime).normalized;
        Vector3 nextPosition = transform.position + direction * speed * Time.deltaTime;
        float hitDistance = Mathf.Max(0.42f, speed * Time.deltaTime * 0.8f);
        if ((targetPoint - nextPosition).sqrMagnitude <= hitDistance * hitDistance)
        {
            PlayerHealth healthComponent = target.GetComponent<PlayerHealth>();
            if (healthComponent != null) healthComponent.TakeDamage();
            Destroy(gameObject);
            return;
        }

        transform.position = nextPosition;
        transform.Rotate(Vector3.up, 170f * Time.deltaTime, Space.Self);
    }
}
