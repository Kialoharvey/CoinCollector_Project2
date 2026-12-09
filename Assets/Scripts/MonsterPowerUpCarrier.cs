using UnityEngine;

/// <summary>Marks one obstacle-based monster as a one-time power-up carrier.</summary>
[DisallowMultipleComponent]
public sealed class MonsterPowerUpCarrier : MonoBehaviour
{
    private PowerUpType dropType;
    private Renderer obstacleRenderer;
    private Renderer[] crestRenderers;
    private bool configured;
    private bool alreadyDropped;

    public PowerUpType DropType => dropType;
    public bool HasDropped => alreadyDropped;

    public void Configure(PowerUpType type)
    {
        if (configured)
        {
            return;
        }

        configured = true;
        dropType = type;
        obstacleRenderer = GetComponent<Renderer>();
        MonsterVisual monster = GetComponentInChildren<MonsterVisual>(true);
        if (monster == null)
        {
            return;
        }

        Transform art = monster.transform.Find("Animated Monster Art");
        if (art == null)
        {
            art = monster.transform;
        }

        Transform body = art.Find("Rounded Monster Body");
        if (body != null)
        {
            Renderer bodyRenderer = body.GetComponent<Renderer>();
            if (bodyRenderer != null)
            {
                bodyRenderer.sharedMaterial = VisualMaterials.Create(
                    "Power-Up Carrier Crimson", new Color(0.9f, 0.1f, 0.14f), 0.05f, 0.48f,
                    new Color(0.72f, 0.025f, 0.035f) * 0.35f);
            }
        }

        Material gold = VisualMaterials.Create("Power-Up Carrier Crown Gold", new Color(1f, 0.74f, 0.17f),
            0.58f, 0.78f, new Color(1f, 0.52f, 0.04f) * 0.8f);
        Material ruby = VisualMaterials.Create("Power-Up Carrier Crown Ruby", new Color(1f, 0.13f, 0.18f),
            0.24f, 0.75f, new Color(1f, 0.025f, 0.05f) * 1.1f);
        CreateCrestPart("Reward Crown Center", PrimitiveType.Sphere, art, new Vector3(0f, 0.78f, -0.02f),
            new Vector3(0.24f, 0.24f, 0.2f), gold);
        CreateCrestPart("Reward Crown Left", PrimitiveType.Sphere, art, new Vector3(-0.2f, 0.67f, -0.01f),
            new Vector3(0.16f, 0.2f, 0.14f), ruby);
        CreateCrestPart("Reward Crown Right", PrimitiveType.Sphere, art, new Vector3(0.2f, 0.67f, -0.01f),
            new Vector3(0.16f, 0.2f, 0.14f), ruby);
        crestRenderers = art.GetComponentsInChildren<Renderer>(true);
    }

    public void TryDropPowerUp()
    {
        if (!configured || alreadyDropped)
        {
            return;
        }

        alreadyDropped = true;
        PowerUpPickup.Spawn(dropType, transform.position + Vector3.up * 0.9f);
    }

    private void LateUpdate()
    {
        if (crestRenderers == null)
        {
            return;
        }

        bool visible = !alreadyDropped && (obstacleRenderer == null || obstacleRenderer.enabled);
        for (int i = 0; i < crestRenderers.Length; i++)
        {
            Renderer renderer = crestRenderers[i];
            if (renderer != null && renderer.name.StartsWith("Reward Crown") && renderer.enabled != visible)
            {
                renderer.enabled = visible;
            }
        }
    }

    private static GameObject CreateCrestPart(string name, PrimitiveType type, Transform parent, Vector3 position,
        Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }
}
