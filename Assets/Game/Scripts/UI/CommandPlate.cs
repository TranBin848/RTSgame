using UnityEngine;
using UnityEngine.UI;

// A filled UI shape with circular corners, or one straight bevel per corner.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CommandPlate : MaskableGraphic
{
    public float Radius = 7;
    public bool Beveled;
    [Min(0)] public float GlowWidth;
    public Color GlowColor;
    public Sprite GlowSprite;
    public override Texture mainTexture => GlowSprite != null ? GlowSprite.texture : base.mainTexture;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = GetPixelAdjustedRect();
        float radius = Mathf.Min(Radius, Mathf.Min(r.width, r.height) * .5f);
        int steps = Beveled ? 1 : 5;
        int perimeter = 4 * (steps + 1);

        if (GlowWidth > 0 && GlowColor.a > 0)
        {
            if (GlowSprite != null)
            {
                Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(GlowSprite);
                mesh.AddVert(new Vector2(r.xMin - GlowWidth, r.yMin - GlowWidth), GlowColor, new Vector2(uv.x, uv.y));
                mesh.AddVert(new Vector2(r.xMax + GlowWidth, r.yMin - GlowWidth), GlowColor, new Vector2(uv.z, uv.y));
                mesh.AddVert(new Vector2(r.xMax + GlowWidth, r.yMax + GlowWidth), GlowColor, new Vector2(uv.z, uv.w));
                mesh.AddVert(new Vector2(r.xMin - GlowWidth, r.yMax + GlowWidth), GlowColor, new Vector2(uv.x, uv.w));
                mesh.AddTriangle(0, 1, 2);
                mesh.AddTriangle(0, 2, 3);
            }
            else AddBloom(mesh, r);
        }

        int center = mesh.currentVertCount;
        Vector2 fillUV = GlowSprite != null ? new Vector2(.5f, .5f) : Vector2.zero;
        mesh.AddVert(r.center, color, fillUV);
        AddPerimeter(mesh, r, radius, steps, color, fillUV);
        for (int i = 0; i < perimeter; i++)
            mesh.AddTriangle(center, center + 1 + (i + 1) % perimeter, center + 1 + i);
    }

    void AddBloom(VertexHelper mesh, Rect rect)
    {
        const int segments = 24;
        const int rings = 5;
        Vector2 radii = rect.size * .5f + Vector2.one * GlowWidth;
        mesh.AddVert(rect.center, GlowColor, Vector2.zero);
        for (int ring = 1; ring <= rings; ring++)
        {
            float t = (float)ring / rings;
            Color tint = GlowColor;
            float falloff = 1 - t * t;
            tint.a *= falloff * falloff;
            int start = mesh.currentVertCount;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * (2 * Mathf.PI / segments);
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(rect.center + Vector2.Scale(direction, radii) * t, tint, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                if (ring == 1) mesh.AddTriangle(0, start + next, start + i);
                else
                {
                    int inner = start - segments;
                    mesh.AddTriangle(inner + i, inner + next, start + next);
                    mesh.AddTriangle(inner + i, start + next, start + i);
                }
            }
        }
    }

    static void AddPerimeter(VertexHelper mesh, Rect r, float radius, int steps, Color color, Vector2 uv)
    {
        for (int corner = 0; corner < 4; corner++)
        {
            float x = corner == 0 || corner == 3 ? r.xMax - radius : r.xMin + radius;
            float y = corner < 2 ? r.yMax - radius : r.yMin + radius;
            for (int step = 0; step <= steps; step++)
            {
                float angle = (corner + step / (float)steps) * Mathf.PI / 2;
                mesh.AddVert(new Vector2(x + radius * Mathf.Cos(angle), y + radius * Mathf.Sin(angle)), color, uv);
            }
        }
    }
}
