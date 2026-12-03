using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class IdleWorkerBubble : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        const int segments = 64;
        float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
        Vector2 center = rectTransform.rect.center;
        mesh.AddVert(center, new Color(.08f, .10f, .12f, .8f), Vector2.zero);
        float[] radii = { radius - 2, radius, radius + 2, radius + 6 };
        Color[] colors = { new(.08f, .10f, .12f, .8f), Color.white, new(1, 1, 1, .15f), new(1, 1, 1, 0) };
        for (int ring = 0; ring < radii.Length; ring++)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radii[ring], colors[ring], Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                if (ring == 0) mesh.AddTriangle(0, start + i, start + next);
                else
                {
                    int inner = start - segments;
                    mesh.AddTriangle(inner + i, start + i, start + next);
                    mesh.AddTriangle(inner + i, start + next, inner + next);
                }
            }
        }
    }
}
