using UnityEngine;
using UnityEngine.UI;

// UI mesh glow keeps the overlay independent of camera bloom and the world render pipeline.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ResearchTreeGraphic : MaskableGraphic
{
    public enum Shape { Link, Backdrop, MouseDrag, MouseScroll }
    public Shape Form;
    public RectTransform Source, Destination;
    [System.NonSerialized] public Vector2 From, To;

    public void RefreshEndpoints()
    {
        if (!Source || !Destination) return;
        Vector2 from = Source.anchoredPosition, to = Destination.anchoredPosition;
        if (From == from && To == to) return;
        From = from;
        To = to;
        SetVerticesDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        RefreshEndpoints();
    }
    bool m_Flowing;
    public bool Flowing
    {
        set { if (m_Flowing != value) { m_Flowing = value; SetVerticesDirty(); } }
    }

    static readonly string[] MousePixels =
    {
        "    ####    ",
        "  ##....##  ",
        " #....#...# ",
        " #....#...# ",
        " #....#...# ",
        " #....#...# ",
        " #........# ",
        " ########## ",
        " #oooooooo# ",
        " #oooooooo# ",
        " #oooooooo# ",
        " #oooooooo# ",
        "  #oooooo#  ",
        "   ##oo##   ",
        "     ##     "
    };
    static readonly Color MouseOutline = new(.27f, .34f, .42f);
    static readonly Color MouseButton = new(.73f, .79f, .82f);
    static readonly Color MouseBody = new(.87f, .91f, .92f);
    static readonly Color MouseAccent = new(1, .65f, .25f);
    static readonly Color MouseAccentEdge = new(.74f, .37f, .12f);

    void LateUpdate()
    {
        if (Form == Shape.Link) RefreshEndpoints();
        if (Form == Shape.Backdrop || m_Flowing) SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        if (Form == Shape.Link)
        {
            Stroke(mesh, From, To, 23, Alpha(color, .05f));
            Stroke(mesh, From, To, 15, Alpha(color, .14f));
            Stroke(mesh, From, To, 10, Alpha(color, .34f));
            Stroke(mesh, From, To, 5.8f, color);
            if (m_Flowing)
            {
                float t = Mathf.Repeat(Time.unscaledTime * .8f, 1);
                Vector2 point = Vector2.Lerp(From, To, t);
                Halo(mesh, point, 28, new Color(1, .78f, .28f, .7f));
                Stroke(mesh, Vector2.Lerp(From, To, t - .09f), point, 8, Color.white);
            }
            return;
        }
        if (Form == Shape.Backdrop)
        {
            Halo(mesh, Vector2.zero, 450, new Color(.14f, .42f, .44f, .11f));
            for (int i = 0; i < 110; i++)
            {
                float x = Mathf.Repeat(i * 367.7f + 91, rect.width);
                float y = Mathf.Repeat(i * 231.3f + 53, rect.height);
                Vector2 p = new(rect.xMin + x, rect.yMin + y);
                float a = .08f + (i % 4) * .025f;
                Stroke(mesh, p - Vector2.right * 1.2f, p + Vector2.right * 1.2f, 1, new Color(.6f, .8f, .85f, a));
            }
            DrawEmbers(mesh, rect, Time.unscaledTime);
            return;
        }
        DrawMouse(mesh, rect, Form == Shape.MouseScroll);
    }

    void DrawMouse(VertexHelper mesh, Rect rect, bool scroll)
    {
        int columns = MousePixels[0].Length;
        int rows = MousePixels.Length;
        float scale = rectTransform.TransformVector(Vector3.right).magnitude;
        int screenCell = Mathf.FloorToInt(Mathf.Min(rect.width / columns, rect.height / rows) * scale + .001f);
        if (screenCell < 1) return;
        float cell = screenCell / scale;
        // Snap the grid origin as well as its cell size to keep the orange edge on physical pixels.
        Vector2 center = RectTransformUtility.WorldToScreenPoint(null, rectTransform.TransformPoint(rect.center));
        float left = rect.center.x + (Mathf.Round(center.x - columns * screenCell * .5f) - center.x) / scale;
        float top = rect.center.y + (Mathf.Round(center.y + rows * screenCell * .5f) - center.y) / scale;
        for (int row = 0; row < MousePixels.Length; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                char pixel = MousePixels[row][col];
                if (pixel == ' ') continue;
                Color tint = pixel == '#' ? MouseOutline : pixel == '.' ? MouseButton : MouseBody;
                if (row >= 2 && row <= 5)
                {
                    if (scroll && (col == 4 || col == 7)) tint = MouseOutline;
                    if (scroll && (col == 5 || col == 6)) tint = row == 5 ? MouseAccentEdge : MouseAccent;
                    if (!scroll && col >= 2 && col <= 5) tint = row == 5 || col == 5 ? MouseAccentEdge : MouseAccent;
                }
                var point = new Vector2(left + (col + .5f) * cell, top - (row + .5f) * cell);
                Stroke(mesh, point - Vector2.right * cell * .5f, point + Vector2.right * cell * .5f, cell, tint);
            }
        }
    }

    static void DrawEmbers(VertexHelper mesh, Rect rect, float time)
    {
        Color orange = new(1, .30f, .06f);
        Color gold = new(1, .78f, .23f);
        for (int i = 0; i < 23; i++)
        {
            float variation = EmberSeed(i, 0);
            float life = Mathf.Repeat(EmberSeed(i, 1) + time * Mathf.Lerp(34, 86, variation) / (rect.height + 30), 1);
            float fade = Mathf.SmoothStep(0, 1, Mathf.Min(life, 1 - life) * 9);
            float sway = Mathf.Sin(time * (.55f + variation) + i * 2.4f);
            float x = Mathf.Repeat(EmberSeed(i, 2) + life * (.025f + .05f * variation), 1);
            var point = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, x) + sway * 18, rect.yMax + 15 - life * (rect.height + 30));
            float size = (1.1f + variation * 2.7f) * (1 - life * .45f);
            float flicker = .72f + .28f * Mathf.Sin(time * (3.4f + variation * 5) + i * 1.4f);
            Color tint = Color.Lerp(orange, gold, EmberSeed(i, 3));
            tint.a = fade * flicker * (.30f + .55f * variation);
            Halo(mesh, point, size * 2.15f, Alpha(tint, .33f), 8);
            var axis = new Vector2(Mathf.Cos(sway * .65f), Mathf.Sin(sway * .65f));
            Stroke(mesh, point - axis * size * .5f, point + axis * size * .5f, size, tint);
        }
    }

    static float EmberSeed(int index, int channel)
    {
        // Decorrelate each ember's position, fall phase, size, and color without touching gameplay RNG.
        uint bits = unchecked((uint)(index + 1) * 747796405u + (uint)channel * 2891336453u);
        bits ^= bits >> 16;
        bits = unchecked(bits * 0x7feb352du);
        bits ^= bits >> 15;
        return (bits & 0xffffu) / 65536f;
    }

    static Color Alpha(Color c, float factor) => new(c.r, c.g, c.b, c.a * factor);
    static void Halo(VertexHelper m, Vector2 c, float radius, Color tint, int segments = 48)
    {
        int start = m.currentVertCount;
        m.AddVert(c, tint, Vector2.zero);
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * (2 * Mathf.PI / segments);
            m.AddVert(c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, Alpha(tint, 0), Vector2.zero);
            if (i > 0) m.AddTriangle(start, start + i, start + i + 1);
        }
    }
    static void Stroke(VertexHelper m, Vector2 a, Vector2 b, float width, Color tint)
    {
        Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * (width * .5f);
        int i = m.currentVertCount;
        m.AddVert(a - n, tint, Vector2.zero); m.AddVert(a + n, tint, Vector2.zero);
        m.AddVert(b + n, tint, Vector2.zero); m.AddVert(b - n, tint, Vector2.zero);
        m.AddTriangle(i, i + 1, i + 2); m.AddTriangle(i + 2, i + 3, i);
    }
}
