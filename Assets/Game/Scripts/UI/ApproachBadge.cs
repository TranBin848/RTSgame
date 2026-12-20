using UnityEngine;
using UnityEngine.UI;

// The arrow rotates around the upright face. Its point follows the gateway bearing.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ApproachBadge : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Color32 edge = new Color32(57, 25, 32, 255);
        Color32 gold = new Color32(255, 202, 110, 255);
        Disc(mesh, 30, edge);
        Disc(mesh, 28, gold);
        Disc(mesh, 25, new Color32(138, 45, 40, 255));
        Disc(mesh, 21, new Color32(37, 27, 38, 255));
        Triangle(mesh, 13, 28, 47, edge);
        Triangle(mesh, 9, 30, 43, gold);
    }

    static void Disc(VertexHelper mesh, float radius, Color32 tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(Vector3.zero, tint, Vector2.zero);
        const int sides = 40;
        for (int i = 0; i <= sides; i++)
        {
            float angle = 2 * Mathf.PI * i / sides;
            mesh.AddVert(new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
            if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
        }
    }

    static void Triangle(VertexHelper mesh, float width, float bottom, float top, Color32 tint)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(new Vector3(-width, bottom), tint, Vector2.zero);
        mesh.AddVert(new Vector3(0, top), tint, Vector2.zero);
        mesh.AddVert(new Vector3(width, bottom), tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
    }
}
