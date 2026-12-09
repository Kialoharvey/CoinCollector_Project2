using UnityEngine;

/// <summary>A separate heart collectible that grants one additional life.</summary>
[DisallowMultipleComponent]
public sealed class ExtraLifePickup : MonoBehaviour
{
    private Transform visual;
    private Vector3 startPosition;
    private float phase;
    private bool collected;

    public static ExtraLifePickup Spawn(Vector3 position)
    {
        GameObject heartObject = new GameObject("Extra Life Heart");
        heartObject.transform.position = position;
        SphereCollider trigger = heartObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.63f;
        ExtraLifePickup heart = heartObject.AddComponent<ExtraLifePickup>();
        heart.BuildVisual();
        return heart;
    }

    private void BuildVisual()
    {
        startPosition = transform.position;
        phase = Random.Range(0f, Mathf.PI * 2f);
        visual = new GameObject("Heart Icon").transform;
        visual.SetParent(transform, false);

        GameObject heartMesh = new GameObject("Faceted Heart", typeof(MeshFilter), typeof(MeshRenderer));
        heartMesh.transform.SetParent(visual, false);
        heartMesh.GetComponent<MeshFilter>().sharedMesh = CreateHeartMesh();
        heartMesh.GetComponent<MeshRenderer>().sharedMaterial = VisualMaterials.Create(
            "Extra Life Ruby", new Color(1f, 0.13f, 0.3f), 0.18f, 0.58f,
            new Color(1f, 0.03f, 0.14f) * 0.8f);

        GameObject highlight = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        highlight.name = "Heart Shine";
        highlight.transform.SetParent(visual, false);
        highlight.transform.localPosition = new Vector3(-0.19f, 0.22f, -0.16f);
        highlight.transform.localScale = new Vector3(0.12f, 0.1f, 0.06f);
        Collider collider = highlight.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
        highlight.GetComponent<Renderer>().sharedMaterial = VisualMaterials.Create(
            "Extra Life Heart Glint", new Color(1f, 0.82f, 0.88f), 0f, 0.8f);
    }

    private void Update()
    {
        transform.position = startPosition + Vector3.up * (Mathf.Sin(Time.time * 2.4f + phase) * 0.11f);
        Camera mainCamera = Camera.main;
        if (visual != null && mainCamera != null)
        {
            Vector3 towardCamera = mainCamera.transform.position - visual.position;
            towardCamera.y = 0f;
            if (towardCamera.sqrMagnitude > 0.001f)
            {
                visual.rotation = Quaternion.LookRotation(towardCamera, Vector3.up);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
        {
            return;
        }

        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health == null)
        {
            health = other.GetComponentInParent<PlayerHealth>();
        }
        Collect(health);
    }

    public bool Collect(PlayerHealth health)
    {
        if (collected || health == null)
        {
            return false;
        }

        if (!health.AddExtraLife())
        {
            return false;
        }

        collected = true;
        GameAudioFeedback.PlayHeartPickup();
        Destroy(gameObject);
        return true;
    }

    private static Mesh CreateHeartMesh()
    {
        const int segments = 40;
        const float scale = 0.035f;
        const float thickness = 0.11f;
        Vector3[] vertices = new Vector3[segments * 2 + 2];
        int frontCenter = segments * 2;
        int backCenter = frontCenter + 1;

        for (int i = 0; i < segments; i++)
        {
            float angle = Mathf.PI * 2f * i / segments;
            float sin = Mathf.Sin(angle);
            float cos = Mathf.Cos(angle);
            float x = 16f * sin * sin * sin;
            float y = 13f * cos - 5f * Mathf.Cos(2f * angle) - 2f * Mathf.Cos(3f * angle) - Mathf.Cos(4f * angle);
            Vector3 point = new Vector3(x * scale, y * scale, 0f);
            vertices[i] = point + Vector3.forward * thickness;
            vertices[segments + i] = point - Vector3.forward * thickness;
        }

        vertices[frontCenter] = new Vector3(0f, 0.08f, thickness);
        vertices[backCenter] = new Vector3(0f, 0.08f, -thickness);
        int[] triangles = new int[segments * 12];
        int triangle = 0;
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;
            triangles[triangle++] = frontCenter;
            triangles[triangle++] = i;
            triangles[triangle++] = next;

            triangles[triangle++] = backCenter;
            triangles[triangle++] = segments + next;
            triangles[triangle++] = segments + i;

            triangles[triangle++] = i;
            triangles[triangle++] = segments + i;
            triangles[triangle++] = segments + next;
            triangles[triangle++] = i;
            triangles[triangle++] = segments + next;
            triangles[triangle++] = next;
        }

        Mesh mesh = new Mesh { name = "Extra Life Heart Mesh" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
