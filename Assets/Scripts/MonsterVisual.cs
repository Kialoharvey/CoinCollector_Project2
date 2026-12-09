using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable, collision-free monster art layered over an existing obstacle root.
/// </summary>
public sealed class MonsterVisual : MonoBehaviour
{
    private Transform art;
    private Transform leftArm;
    private Transform rightArm;
    private Renderer obstacleRenderer;
    private Renderer[] artRenderers;
    private Material eyeMaterial;
    private Color eyeGlowColor;
    private int visualLevel;
    private bool built;

    public void Configure(int level, int variant, VisualPalette palette)
    {
        if (built)
        {
            return;
        }
        built = true;
        visualLevel = CampaignLevelCatalog.WorldNumber(level);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        obstacleRenderer = transform.parent != null ? transform.parent.GetComponent<Renderer>() : null;

        Color bodyColor;
        Color accentColor;
        Color eyeColor;
        if (visualLevel == 2)
        {
            bodyColor = variant % 2 == 0 ? new Color(0.72f, 0.22f, 0.12f) : new Color(0.48f, 0.19f, 0.15f);
            accentColor = variant % 2 == 0 ? new Color(1f, 0.53f, 0.08f) : new Color(1f, 0.31f, 0.035f);
            eyeColor = variant % 2 == 0 ? new Color(1f, 0.89f, 0.31f) : new Color(1f, 0.67f, 0.17f);
        }
        else if (visualLevel == 3)
        {
            bodyColor = variant % 2 == 0 ? new Color(0.45f, 0.08f, 0.15f) : new Color(0.28f, 0.12f, 0.42f);
            accentColor = variant % 2 == 0 ? new Color(0.6f, 0.22f, 0.8f) : new Color(0.21f, 0.67f, 0.91f);
            eyeColor = variant % 2 == 0 ? new Color(1f, 0.25f, 0.08f) : new Color(0.43f, 0.86f, 1f);
        }
        else
        {
            bodyColor = variant % 2 == 0 ? new Color(0.84f, 0.22f, 0.2f) : new Color(0.24f, 0.59f, 0.23f);
            accentColor = variant % 2 == 0 ? new Color(0.39f, 0.72f, 0.21f) : new Color(1f, 0.45f, 0.16f);
            eyeColor = new Color(1f, 0.94f, 0.68f);
        }

        Material body = VisualMaterials.Create("Monster Body " + level + " " + variant, bodyColor, 0f, 0.38f);
        Material accent = VisualMaterials.Create("Monster Accent " + level + " " + variant, accentColor, 0f, 0.42f);
        eyeGlowColor = eyeColor;
        eyeMaterial = VisualMaterials.Create("Monster Eyes " + level + " " + variant, eyeColor, 0f, 0.55f,
            eyeGlowColor * 0.03f);
        Material eye = eyeMaterial;
        Material white = VisualMaterials.Create("Monster Eye Whites", new Color(1f, 0.97f, 0.86f), 0f, 0.45f);
        Material pupil = VisualMaterials.Create("Monster Pupils", new Color(0.07f, 0.045f, 0.055f), 0f, 0.42f);
        Material mouth = VisualMaterials.Create("Monster Mouth", new Color(0.16f, 0.035f, 0.045f), 0f, 0.3f);

        art = new GameObject("Animated Monster Art").transform;
        art.SetParent(transform, false);
        CreatePart("Rounded Monster Body", PrimitiveType.Sphere, art, new Vector3(0f, 0.06f, 0f), new Vector3(1.08f, 0.98f, 0.88f), body);
        CreatePart("Belly Patch", PrimitiveType.Sphere, art, new Vector3(0f, -0.12f, -0.31f), new Vector3(0.63f, 0.47f, 0.22f), accent);
        CreatePart("Left Eye White", PrimitiveType.Sphere, art, new Vector3(-0.2f, 0.21f, -0.49f), new Vector3(0.24f, 0.29f, 0.14f), white);
        CreatePart("Right Eye White", PrimitiveType.Sphere, art, new Vector3(0.2f, 0.21f, -0.49f), new Vector3(0.24f, 0.29f, 0.14f), white);
        CreatePart("Left Iris", PrimitiveType.Sphere, art, new Vector3(-0.17f, 0.2f, -0.59f), new Vector3(0.125f, 0.16f, 0.085f), eye);
        CreatePart("Right Iris", PrimitiveType.Sphere, art, new Vector3(0.23f, 0.2f, -0.59f), new Vector3(0.125f, 0.16f, 0.085f), eye);
        CreatePart("Left Pupil", PrimitiveType.Sphere, art, new Vector3(-0.15f, 0.19f, -0.66f), new Vector3(0.068f, 0.1f, 0.05f), pupil);
        CreatePart("Right Pupil", PrimitiveType.Sphere, art, new Vector3(0.25f, 0.19f, -0.66f), new Vector3(0.068f, 0.1f, 0.05f), pupil);
        CreatePart("Smile", PrimitiveType.Sphere, art, new Vector3(0.04f, -0.12f, -0.53f), new Vector3(0.22f, 0.045f, 0.04f), mouth);
        CreatePart("Left Tiny Tooth", PrimitiveType.Sphere, art, new Vector3(-0.045f, -0.165f, -0.573f),
            new Vector3(0.075f, 0.085f, 0.055f), white);
        CreatePart("Right Tiny Tooth", PrimitiveType.Sphere, art, new Vector3(0.125f, -0.165f, -0.573f),
            new Vector3(0.075f, 0.085f, 0.055f), white);

        leftArm = CreatePart("Left Wiggly Arm", PrimitiveType.Capsule, art,
            new Vector3(-0.57f, -0.04f, -0.02f), new Vector3(0.23f, 0.36f, 0.24f), body).transform;
        leftArm.localRotation = Quaternion.Euler(0f, 0f, 28f);
        rightArm = CreatePart("Right Wiggly Arm", PrimitiveType.Capsule, art,
            new Vector3(0.57f, -0.04f, -0.02f), new Vector3(0.23f, 0.36f, 0.24f), body).transform;
        rightArm.localRotation = Quaternion.Euler(0f, 0f, -28f);
        CreatePart("Left Little Foot", PrimitiveType.Sphere, art, new Vector3(-0.27f, -0.43f, 0f), new Vector3(0.31f, 0.2f, 0.38f), accent);
        CreatePart("Right Little Foot", PrimitiveType.Sphere, art, new Vector3(0.27f, -0.43f, 0f), new Vector3(0.31f, 0.2f, 0.38f), accent);
        CreateHorn(art, new Vector3(-0.31f, 0.48f, 0.02f), visualLevel == 3 ? eye : accent);
        CreateHorn(art, new Vector3(0.31f, 0.48f, 0.02f), visualLevel == 3 ? eye : accent);
        artRenderers = art.GetComponentsInChildren<Renderer>(true);
        SetNightGlow(visualLevel == 3 ? 0.56f : 0f);
    }

    public void SetNightGlow(float amount)
    {
        if (eyeMaterial == null || !eyeMaterial.HasProperty("_EmissionColor"))
        {
            return;
        }
        float levelBoost = visualLevel == 3 ? 1.12f : visualLevel == 2 ? 0.85f : 0.68f;
        eyeMaterial.EnableKeyword("_EMISSION");
        eyeMaterial.SetColor("_EmissionColor", eyeGlowColor * (0.025f + Mathf.Clamp01(amount) * levelBoost));
    }

    public void SetEnemyType(MonsterEnemyType type)
    {
        if (art == null)
        {
            return;
        }

        Transform oldDetails = art.Find("Enemy Type Details");
        if (oldDetails != null) Destroy(oldDetails.gameObject);
        Transform details = new GameObject("Enemy Type Details").transform;
        details.SetParent(art, false);

        Color bodyColor;
        Color accentColor;
        Color eyeColor;
        switch (type)
        {
            case MonsterEnemyType.FastChaser:
                bodyColor = new Color(0.92f, 0.27f, 0.16f);
                accentColor = new Color(1f, 0.68f, 0.16f);
                eyeColor = new Color(1f, 0.95f, 0.36f);
                art.localScale = Vector3.one * 0.87f;
                CreatePart("Fast Tail Fin Left", PrimitiveType.Capsule, details, new Vector3(-0.24f, -0.02f, 0.56f),
                    new Vector3(0.15f, 0.4f, 0.15f), accentColor);
                CreatePart("Fast Tail Fin Right", PrimitiveType.Capsule, details, new Vector3(0.24f, -0.02f, 0.56f),
                    new Vector3(0.15f, 0.4f, 0.15f), accentColor);
                break;
            case MonsterEnemyType.FlyingRaider:
                bodyColor = new Color(0.12f, 0.55f, 0.82f);
                accentColor = new Color(0.3f, 0.88f, 1f);
                eyeColor = new Color(0.92f, 1f, 0.62f);
                art.localScale = Vector3.one * 0.98f;
                CreatePart("Flying Wing Left", PrimitiveType.Sphere, details, new Vector3(-0.72f, 0.18f, 0.06f),
                    new Vector3(0.58f, 0.23f, 0.16f), accentColor);
                CreatePart("Flying Wing Right", PrimitiveType.Sphere, details, new Vector3(0.72f, 0.18f, 0.06f),
                    new Vector3(0.58f, 0.23f, 0.16f), accentColor);
                break;
            case MonsterEnemyType.ArmoredGuard:
                bodyColor = new Color(0.34f, 0.39f, 0.48f);
                accentColor = new Color(0.7f, 0.78f, 0.83f);
                eyeColor = new Color(1f, 0.53f, 0.16f);
                art.localScale = Vector3.one * 1.13f;
                CreatePart("Armored Shoulder Left", PrimitiveType.Cube, details, new Vector3(-0.55f, 0.35f, 0.02f),
                    new Vector3(0.5f, 0.35f, 0.34f), accentColor, Quaternion.Euler(0f, 0f, -16f));
                CreatePart("Armored Shoulder Right", PrimitiveType.Cube, details, new Vector3(0.55f, 0.35f, 0.02f),
                    new Vector3(0.5f, 0.35f, 0.34f), accentColor, Quaternion.Euler(0f, 0f, 16f));
                CreatePart("Armored Chest Plate", PrimitiveType.Cube, details, new Vector3(0f, -0.02f, -0.48f),
                    new Vector3(0.55f, 0.46f, 0.14f), accentColor);
                break;
            case MonsterEnemyType.Exploder:
                bodyColor = new Color(0.83f, 0.26f, 0.075f);
                accentColor = new Color(1f, 0.55f, 0.055f);
                eyeColor = new Color(1f, 0.92f, 0.3f);
                art.localScale = Vector3.one;
                CreatePart("Explosive Core", PrimitiveType.Sphere, details, new Vector3(0f, -0.02f, -0.47f),
                    new Vector3(0.46f, 0.43f, 0.14f), accentColor);
                CreatePart("Explosive Spark Top", PrimitiveType.Capsule, details, new Vector3(0f, 0.66f, 0f),
                    new Vector3(0.12f, 0.38f, 0.12f), accentColor, Quaternion.Euler(0f, 0f, -18f));
                break;
            case MonsterEnemyType.RangedSpitter:
                bodyColor = new Color(0.41f, 0.2f, 0.69f);
                accentColor = new Color(0.78f, 0.44f, 0.98f);
                eyeColor = new Color(0.65f, 1f, 0.7f);
                art.localScale = Vector3.one * 0.97f;
                CreatePart("Spitter Mouthpiece", PrimitiveType.Cylinder, details, new Vector3(0f, -0.09f, -0.57f),
                    new Vector3(0.24f, 0.23f, 0.24f), accentColor, Quaternion.Euler(90f, 0f, 0f));
                break;
            default:
                bodyColor = new Color(0.16f, 0.22f, 0.31f);
                accentColor = new Color(1f, 0.72f, 0.18f);
                eyeColor = new Color(1f, 0.21f, 0.2f);
                art.localScale = Vector3.one * 1.08f;
                CreatePart("Elite Crown Center", PrimitiveType.Sphere, details, new Vector3(0f, 0.74f, 0f),
                    new Vector3(0.28f, 0.22f, 0.24f), accentColor);
                CreatePart("Elite Crown Left", PrimitiveType.Cube, details, new Vector3(-0.28f, 0.62f, 0f),
                    new Vector3(0.14f, 0.38f, 0.13f), accentColor, Quaternion.Euler(0f, 0f, -24f));
                CreatePart("Elite Crown Right", PrimitiveType.Cube, details, new Vector3(0.28f, 0.62f, 0f),
                    new Vector3(0.14f, 0.38f, 0.13f), accentColor, Quaternion.Euler(0f, 0f, 24f));
                break;
        }

        Renderer bodyRenderer = art.Find("Rounded Monster Body")?.GetComponent<Renderer>();
        if (bodyRenderer != null)
        {
            bodyRenderer.sharedMaterial = VisualMaterials.Create("Monster Type Body " + type, bodyColor, 0.02f, 0.48f,
                type == MonsterEnemyType.Elite ? new Color(0.65f, 0.26f, 0.045f) : Color.black);
        }
        Renderer bellyRenderer = art.Find("Belly Patch")?.GetComponent<Renderer>();
        if (bellyRenderer != null)
        {
            bellyRenderer.sharedMaterial = VisualMaterials.Create("Monster Type Accent " + type, accentColor, 0.08f, 0.58f,
                type == MonsterEnemyType.Elite ? accentColor * 0.7f : Color.black);
        }

        eyeGlowColor = eyeColor;
        eyeMaterial = VisualMaterials.Create("Monster Type Eyes " + type, eyeColor, 0.04f, 0.65f, eyeColor * 0.48f);
        Transform leftIris = art.Find("Left Iris");
        Transform rightIris = art.Find("Right Iris");
        if (leftIris != null) leftIris.GetComponent<Renderer>().sharedMaterial = eyeMaterial;
        if (rightIris != null) rightIris.GetComponent<Renderer>().sharedMaterial = eyeMaterial;
        artRenderers = art.GetComponentsInChildren<Renderer>(true);
        SetNightGlow(visualLevel == 3 ? 0.56f : 0f);
    }

    private void LateUpdate()
    {
        if (!built || art == null)
        {
            return;
        }
        bool visible = obstacleRenderer == null || obstacleRenderer.enabled;
        for (int i = 0; i < artRenderers.Length; i++)
        {
            if (artRenderers[i] != null && artRenderers[i].enabled != visible)
            {
                artRenderers[i].enabled = visible;
            }
        }
        float wave = Mathf.Sin(Time.time * 4.5f + transform.GetSiblingIndex()) * 0.07f;
        art.localPosition = new Vector3(0f, 0.07f + wave, 0f);
        if (leftArm != null)
        {
            leftArm.localRotation = Quaternion.Euler(0f, 0f, 28f + Mathf.Sin(Time.time * 5f) * 12f);
        }
        if (rightArm != null)
        {
            rightArm.localRotation = Quaternion.Euler(0f, 0f, -28f - Mathf.Sin(Time.time * 5f + 1f) * 12f);
        }
    }

    public void PlayHitEffect()
    {
        if (art == null)
        {
            return;
        }
        Material sparkMaterial = VisualMaterials.Create("Monster Hit Spark", new Color(1f, 0.83f, 0.27f), 0f, 0.35f,
            new Color(1f, 0.52f, 0.07f) * 1.5f);
        for (int i = 0; i < 6; i++)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "Monster Hit Spark";
            Collider collider = spark.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }
            spark.transform.position = transform.position + Vector3.up * 0.25f;
            spark.transform.localScale = Vector3.one * Random.Range(0.1f, 0.17f);
            spark.GetComponent<Renderer>().sharedMaterial = sparkMaterial;
            spark.AddComponent<MonsterSpark>().Initialize(Random.onUnitSphere * Random.Range(1.3f, 2.5f));
        }
    }

    private static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 position,
        Vector3 scale, Material material, Quaternion? rotation = null)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        if (rotation.HasValue) part.transform.localRotation = rotation.Value;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    private static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 position,
        Vector3 scale, Color color, Quaternion? rotation = null)
    {
        Material material = VisualMaterials.Create("Monster Detail " + name, color, 0.04f, 0.48f);
        return CreatePart(name, type, parent, position, scale, material, rotation);
    }

    private static void CreateHorn(Transform parent, Vector3 position, Material material)
    {
        GameObject horn = new GameObject("Tiny Horn", typeof(MeshFilter), typeof(MeshRenderer));
        horn.transform.SetParent(parent, false);
        horn.transform.localPosition = position;
        horn.transform.localScale = new Vector3(0.28f, 0.38f, 0.28f);
        Mesh mesh = new Mesh { name = "Tiny Horn Mesh" };
        mesh.vertices = new[] {
            new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
            new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0f, 1f, 0f)
        };
        mesh.triangles = new[] { 0, 4, 1, 1, 4, 2, 2, 4, 3, 3, 4, 0 };
        mesh.RecalculateNormals();
        horn.GetComponent<MeshFilter>().sharedMesh = mesh;
        horn.GetComponent<MeshRenderer>().sharedMaterial = material;
    }
}

public sealed class MonsterSpark : MonoBehaviour
{
    private Vector3 velocity;
    private float age;

    public void Initialize(Vector3 initialVelocity)
    {
        velocity = initialVelocity;
        Destroy(gameObject, 0.38f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        velocity += Vector3.down * 2.8f * Time.deltaTime;
        transform.localScale = Vector3.one * Mathf.Lerp(0.13f, 0.015f, Mathf.Clamp01(age / 0.38f));
    }
}
