using UnityEngine;

/// <summary>A temporary ability pickup dropped by a marked red monster.</summary>
[DisallowMultipleComponent]
public sealed class PowerUpPickup : MonoBehaviour
{
    private PowerUpType type;
    private Transform visual;
    private Vector3 startPosition;
    private float phase;
    private bool collected;

    public PowerUpType Type => type;

    public static PowerUpPickup Spawn(PowerUpType type, Vector3 position)
    {
        GameObject pickupObject = new GameObject("PowerUp " + DisplayName(type));
        pickupObject.transform.position = position;
        SphereCollider trigger = pickupObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.72f;
        PowerUpPickup pickup = pickupObject.AddComponent<PowerUpPickup>();
        pickup.Initialize(type);
        return pickup;
    }

    private void Initialize(PowerUpType powerUpType)
    {
        type = powerUpType;
        startPosition = transform.position;
        phase = Random.Range(0f, Mathf.PI * 2f);
        visual = new GameObject("Power-Up Icon").transform;
        visual.SetParent(transform, false);
        BuildVisual(type, visual);
    }

    private void Update()
    {
        transform.position = startPosition + Vector3.up * (Mathf.Sin(Time.time * 2.7f + phase) * 0.13f);
        if (visual != null)
        {
            visual.Rotate(Vector3.up, 70f * Time.deltaTime, Space.Self);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
        {
            return;
        }

        PlayerPowerUps player = other.GetComponent<PlayerPowerUps>();
        if (player == null)
        {
            player = other.GetComponentInParent<PlayerPowerUps>();
        }
        if (player == null)
        {
            return;
        }

        collected = true;
        player.Activate(type);
        PlayerMetaProgress.RecordPowerUpCollected(type);
        GameAudioFeedback.PlayPowerUp();
        Destroy(gameObject);
    }

    private static void BuildVisual(PowerUpType type, Transform parent)
    {
        Material green = VisualMaterials.Create("Power-Up Emerald", new Color(0.16f, 0.92f, 0.34f), 0.25f, 0.68f,
            new Color(0.04f, 0.78f, 0.13f) * 1.15f);
        Material gold = VisualMaterials.Create("Power-Up Gold", new Color(1f, 0.68f, 0.12f), 0.48f, 0.72f,
            new Color(1f, 0.32f, 0.04f) * 0.9f);
        Material blue = VisualMaterials.Create("Power-Up Magnet Blue", new Color(0.1f, 0.62f, 1f), 0.42f, 0.8f,
            new Color(0.04f, 0.28f, 1f) * 1.25f);
        Material red = VisualMaterials.Create("Power-Up Magnet Red", new Color(1f, 0.17f, 0.17f), 0.28f, 0.68f,
            new Color(1f, 0.04f, 0.03f) * 0.8f);
        Material pale = VisualMaterials.Create("Power-Up Light", new Color(1f, 0.93f, 0.55f), 0.12f, 0.68f,
            new Color(1f, 0.74f, 0.2f) * 0.7f);
        Material damage = VisualMaterials.Create("Power-Up Double Damage", new Color(1f, 0.24f, 0.11f), 0.2f, 0.72f,
            new Color(1f, 0.1f, 0.025f) * 1.2f);
        Material shield = VisualMaterials.Create("Power-Up Invincibility Shield", new Color(0.27f, 0.74f, 1f), 0.3f, 0.8f,
            new Color(0.08f, 0.44f, 1f) * 1.1f);
        Material health = VisualMaterials.Create("Power-Up Health Boost", new Color(1f, 0.27f, 0.48f), 0.1f, 0.66f,
            new Color(1f, 0.08f, 0.2f) * 0.85f);

        if (type == PowerUpType.SpeedBoost)
        {
            CreatePart("Speed Emerald", PrimitiveType.Sphere, parent, new Vector3(0f, 0.1f, 0f),
                new Vector3(0.48f, 0.62f, 0.3f), green);
            CreatePart("Speed Trail Left", PrimitiveType.Capsule, parent, new Vector3(-0.36f, 0f, 0f),
                new Vector3(0.1f, 0.48f, 0.1f), pale, Quaternion.Euler(0f, 0f, -35f));
            CreatePart("Speed Trail Right", PrimitiveType.Capsule, parent, new Vector3(0.36f, 0f, 0f),
                new Vector3(0.1f, 0.48f, 0.1f), pale, Quaternion.Euler(0f, 0f, 35f));
        }
        else if (type == PowerUpType.RapidFire)
        {
            CreatePart("Rapid Fire Core", PrimitiveType.Sphere, parent, new Vector3(0f, 0.03f, 0f),
                new Vector3(0.46f, 0.5f, 0.34f), gold);
            CreatePart("Rapid Fire Flame Left", PrimitiveType.Capsule, parent, new Vector3(-0.2f, 0.47f, 0f),
                new Vector3(0.14f, 0.4f, 0.14f), pale, Quaternion.Euler(0f, 0f, -25f));
            CreatePart("Rapid Fire Flame Center", PrimitiveType.Capsule, parent, new Vector3(0f, 0.55f, 0f),
                new Vector3(0.14f, 0.48f, 0.14f), gold);
            CreatePart("Rapid Fire Flame Right", PrimitiveType.Capsule, parent, new Vector3(0.2f, 0.47f, 0f),
                new Vector3(0.14f, 0.4f, 0.14f), pale, Quaternion.Euler(0f, 0f, 25f));
        }
        else if (type == PowerUpType.CoinMagnet)
        {
            CreatePart("Magnet Left Arm", PrimitiveType.Cylinder, parent, new Vector3(-0.25f, 0.12f, 0f),
                new Vector3(0.18f, 0.34f, 0.18f), blue);
            CreatePart("Magnet Right Arm", PrimitiveType.Cylinder, parent, new Vector3(0.25f, 0.12f, 0f),
                new Vector3(0.18f, 0.34f, 0.18f), red);
            CreatePart("Magnet Base", PrimitiveType.Cube, parent, new Vector3(0f, -0.22f, 0f),
                new Vector3(0.58f, 0.17f, 0.2f), blue);
            CreatePart("Magnet Left Tip", PrimitiveType.Sphere, parent, new Vector3(-0.25f, 0.48f, 0f),
                new Vector3(0.2f, 0.13f, 0.21f), red);
            CreatePart("Magnet Right Tip", PrimitiveType.Sphere, parent, new Vector3(0.25f, 0.48f, 0f),
                new Vector3(0.2f, 0.13f, 0.21f), blue);
        }
        else if (type == PowerUpType.DoubleDamage)
        {
            CreatePart("Double Damage Core", PrimitiveType.Sphere, parent, new Vector3(0f, 0.04f, 0f),
                new Vector3(0.5f, 0.48f, 0.4f), damage);
            CreatePart("Double Damage Blade", PrimitiveType.Cube, parent, new Vector3(0f, 0.48f, 0f),
                new Vector3(0.16f, 0.5f, 0.16f), pale, Quaternion.Euler(0f, 0f, 45f));
            CreatePart("Double Damage Wings", PrimitiveType.Cube, parent, new Vector3(0f, -0.32f, 0f),
                new Vector3(0.72f, 0.14f, 0.14f), damage);
        }
        else if (type == PowerUpType.InvincibilityShield)
        {
            CreatePart("Shield Core", PrimitiveType.Sphere, parent, Vector3.zero,
                new Vector3(0.52f, 0.58f, 0.32f), shield);
            CreatePart("Shield Crest", PrimitiveType.Cube, parent, new Vector3(0f, 0.39f, 0f),
                new Vector3(0.19f, 0.3f, 0.13f), pale, Quaternion.Euler(0f, 0f, 45f));
            CreatePart("Shield Wing Left", PrimitiveType.Cube, parent, new Vector3(-0.31f, 0.02f, 0f),
                new Vector3(0.18f, 0.44f, 0.15f), shield, Quaternion.Euler(0f, 0f, -28f));
            CreatePart("Shield Wing Right", PrimitiveType.Cube, parent, new Vector3(0.31f, 0.02f, 0f),
                new Vector3(0.18f, 0.44f, 0.15f), shield, Quaternion.Euler(0f, 0f, 28f));
        }
        else
        {
            CreatePart("Health Boost Heart", PrimitiveType.Sphere, parent, new Vector3(0f, 0.08f, 0f),
                new Vector3(0.52f, 0.48f, 0.36f), health);
            CreatePart("Health Cross Vertical", PrimitiveType.Cube, parent, new Vector3(0f, 0.08f, -0.21f),
                new Vector3(0.16f, 0.42f, 0.12f), pale);
            CreatePart("Health Cross Horizontal", PrimitiveType.Cube, parent, new Vector3(0f, 0.08f, -0.22f),
                new Vector3(0.4f, 0.15f, 0.12f), pale);
        }
    }

    private static GameObject CreatePart(string name, PrimitiveType primitive, Transform parent, Vector3 position,
        Vector3 scale, Material material, Quaternion? rotation = null)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        if (rotation.HasValue)
        {
            part.transform.localRotation = rotation.Value;
        }
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    private static string DisplayName(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.SpeedBoost:
                return "Speed Boost";
            case PowerUpType.RapidFire:
                return "Rapid Fire";
            case PowerUpType.CoinMagnet:
                return "Coin Magnet";
            case PowerUpType.DoubleDamage:
                return "Double Damage";
            case PowerUpType.InvincibilityShield:
                return "Invincibility Shield";
            default:
                return "Health Boost";
        }
    }
}
