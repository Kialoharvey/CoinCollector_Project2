using UnityEngine;

/// <summary>Slow, readable boss projectile that damages the player on contact.</summary>
public sealed class CampaignBossProjectile : MonoBehaviour
{
    private float lifetime = 5f;

    public static void Fire(Vector3 position, Vector3 direction, float speed, Color color)
    {
        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.name = "Boss Attack Projectile";
        projectile.transform.position = position;
        projectile.transform.localScale = Vector3.one * 0.52f;

        SphereCollider sphere = projectile.GetComponent<SphereCollider>();
        sphere.isTrigger = true;

        Rigidbody body = projectile.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.AddForce(direction.normalized * speed, ForceMode.VelocityChange);

        Renderer renderer = projectile.GetComponent<Renderer>();
        renderer.sharedMaterial = VisualMaterials.Create(
            "Campaign Boss Projectile " + color,
            color,
            0.1f,
            0.72f,
            color * 1.15f);
        projectile.AddComponent<CampaignBossProjectile>();
    }

    private void Awake()
    {
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null && other.gameObject.name == "Player")
        {
            health = other.GetComponent<PlayerHealth>();
        }

        if (health != null)
        {
            health.TakeDamage();
            Destroy(gameObject);
        }
    }
}
