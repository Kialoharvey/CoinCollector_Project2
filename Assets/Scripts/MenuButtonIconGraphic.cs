using UnityEngine;
using UnityEngine.UI;

public enum MenuButtonIconKind
{
    Play,
    Continue,
    Settings,
    Quit
}

/// <summary>
/// Resolution-independent white UI icons drawn as small, clean vector meshes.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MenuButtonIconGraphic : MaskableGraphic
{
    public MenuButtonIconKind iconKind;

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();
        Vector2 center = rectTransform.rect.center;
        float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.39f;
        Color shadow = new Color(0.015f, 0.035f, 0.055f, 0.78f);

        DrawIcon(vertexHelper, center + new Vector2(0f, -2f), radius, shadow);
        DrawIcon(vertexHelper, center, radius, color);
    }

    private void DrawIcon(VertexHelper vh, Vector2 center, float radius, Color iconColor)
    {
        switch (iconKind)
        {
            case MenuButtonIconKind.Play:
                AddTriangle(vh,
                    center + new Vector2(-radius * 0.55f, -radius * 0.82f),
                    center + new Vector2(-radius * 0.55f, radius * 0.82f),
                    center + new Vector2(radius * 0.9f, 0f), iconColor);
                break;

            case MenuButtonIconKind.Continue:
                DrawRing(vh, center, radius * 0.78f, radius * 0.2f, 38f, 322f, 28, iconColor);
                DrawArrowHead(vh, center, radius * 0.78f, 322f, radius * 0.38f, iconColor);
                break;

            case MenuButtonIconKind.Settings:
                DrawGear(vh, center, radius * 0.9f, iconColor);
                break;

            case MenuButtonIconKind.Quit:
                DrawRing(vh, center, radius * 0.82f, radius * 0.19f, 44f, 316f, 28, iconColor);
                AddQuad(vh,
                    center + new Vector2(-radius * 0.12f, radius * 0.12f),
                    center + new Vector2(radius * 0.12f, radius * 0.12f),
                    center + new Vector2(radius * 0.12f, radius * 1.06f),
                    center + new Vector2(-radius * 0.12f, radius * 1.06f), iconColor);
                break;
        }
    }

    private static void DrawGear(VertexHelper vh, Vector2 center, float radius, Color iconColor)
    {
        const int teeth = 8;
        const int points = teeth * 4;
        float innerRadius = radius * 0.42f;
        Vector2[] outer = new Vector2[points];
        Vector2[] inner = new Vector2[points];
        for (int i = 0; i < points; i++)
        {
            int toothStep = i % 4;
            float toothScale = toothStep == 1 || toothStep == 2 ? 1f : 0.78f;
            float angle = (Mathf.PI * 2f * i / points) - Mathf.PI * 0.5f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            outer[i] = center + direction * radius * toothScale;
            inner[i] = center + direction * innerRadius;
        }

        for (int i = 0; i < points; i++)
        {
            int next = (i + 1) % points;
            AddQuad(vh, outer[i], outer[next], inner[next], inner[i], iconColor);
        }
    }

    private static void DrawRing(VertexHelper vh, Vector2 center, float radius, float thickness,
        float startDegrees, float endDegrees, int segments, Color iconColor)
    {
        for (int i = 0; i < segments; i++)
        {
            float angleA = Mathf.Lerp(startDegrees, endDegrees, i / (float)segments) * Mathf.Deg2Rad;
            float angleB = Mathf.Lerp(startDegrees, endDegrees, (i + 1) / (float)segments) * Mathf.Deg2Rad;
            Vector2 outerA = center + new Vector2(Mathf.Cos(angleA), Mathf.Sin(angleA)) * radius;
            Vector2 outerB = center + new Vector2(Mathf.Cos(angleB), Mathf.Sin(angleB)) * radius;
            Vector2 innerA = center + new Vector2(Mathf.Cos(angleA), Mathf.Sin(angleA)) * (radius - thickness);
            Vector2 innerB = center + new Vector2(Mathf.Cos(angleB), Mathf.Sin(angleB)) * (radius - thickness);
            AddQuad(vh, outerA, outerB, innerB, innerA, iconColor);
        }
    }

    private static void DrawArrowHead(VertexHelper vh, Vector2 center, float radius, float angleDegrees,
        float size, Color iconColor)
    {
        float angle = angleDegrees * Mathf.Deg2Rad;
        Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        Vector2 tangent = new Vector2(-radial.y, radial.x);
        Vector2 tip = center + radial * radius;
        Vector2 baseCenter = tip - tangent * size;
        AddTriangle(vh, tip, baseCenter + radial * size * 0.55f, baseCenter - radial * size * 0.55f, iconColor);
    }

    private static void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color vertexColor)
    {
        int start = vh.currentVertCount;
        AddVertex(vh, a, vertexColor);
        AddVertex(vh, b, vertexColor);
        AddVertex(vh, c, vertexColor);
        vh.AddTriangle(start, start + 1, start + 2);
    }

    private static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color vertexColor)
    {
        int start = vh.currentVertCount;
        AddVertex(vh, a, vertexColor);
        AddVertex(vh, b, vertexColor);
        AddVertex(vh, c, vertexColor);
        AddVertex(vh, d, vertexColor);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }

    private static void AddVertex(VertexHelper vh, Vector2 position, Color vertexColor)
    {
        vh.AddVert(position, vertexColor, Vector2.zero);
    }
}
