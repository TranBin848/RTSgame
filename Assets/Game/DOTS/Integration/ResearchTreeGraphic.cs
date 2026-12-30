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
    readonly Vector2[] m_Path = new Vector2[8];
    int m_Count;
    float m_Length, m_SweepStart = float.NegativeInfinity;
    internal const float SweepTime = .78f;
    Color m_Flash;
    bool m_Animating;
    public bool Sweeping => m_Animating && Time.unscaledTime < m_SweepStart + SweepTime;

    public void Sweep(float delay, Color tint)
    {
        m_SweepStart = Time.unscaledTime + delay;
        m_Flash = tint;
        m_Animating = true;
        SetVerticesDirty();
    }

    protected override void OnDisable()
    {
        m_Animating = false;
        m_SweepStart = float.NegativeInfinity;
        base.OnDisable();
    }

    public void RouteSynergy()
    {
        if (From.y < 0) { Route(-594); return; }
        float lane = Mathf.Round(From.x / 900) * 900;
        float bend = From.y > 200 ? 112 : -165;
        SetPath(From, new Vector2(From.x, bend), new Vector2(lane, bend),
            new Vector2(lane, -594), new Vector2(To.x, -594), To);
    }

    public void Route(float y) => SetPath(From, new Vector2(From.x, y), new Vector2(To.x, y), To);

    public void RouteOutside(float x, float y, float bend) =>
        SetPath(From, new Vector2(x, y), new Vector2(x, bend), new Vector2(To.x, bend), To);

    public void RouteGroup(float trunk, float group)
    {
        float turn = Mathf.Abs(group) > 500 ? 156 : 50;
        SetPath(From, new Vector2(From.x, turn), new Vector2(trunk, turn),
            new Vector2(trunk, -146), new Vector2(group, -146),
            new Vector2(group, -301), new Vector2(To.x, -301), To);
    }

    void SetPath(params Vector2[] points)
    {
        m_Length = 0;
        m_Count = 0;
        foreach (var point in points)
        {
            if (m_Count > 0)
            {
                float distance = Vector2.Distance(m_Path[m_Count - 1], point);
                if (distance < .01f) continue;
                m_Length += distance;
            }
            m_Path[m_Count++] = point;
        }
        SetVerticesDirty();
    }

    // Reserve the label rows in the panel's design space. Horizontal runs use the gutters.
    // Each band stores top, bottom and the range of absolute X coordinates with text.
    static readonly Vector4[] CaptionBands =
    {
        new(866,820,0,160), new(792,722,0,1450), new(536,482,0,1450), new(243,193,0,1770),
        new(-59,-138,790,1730), new(-192,-244,300,600), new(-192,-244,1200,1500),
        new(-487,-568,40,860), new(-487,-568,940,1760), new(-613,-669,0,320)
    };

    static void Track(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
    {
        if (a.y > b.y)
        {
            float x = Mathf.Abs(a.x);
            foreach (var band in CaptionBands)
            {
                if (x < band.z || x > band.w || a.y <= band.y || b.y >= band.x) continue;
                if (a.y > band.x) Stroke(mesh, a, new Vector2(a.x, band.x), width, tint);
                a.y = band.y;
                if (a.y <= b.y) return;
            }
        }
        Stroke(mesh, a, b, width, tint);
    }

    void DrawPath(VertexHelper mesh)
    {
        float elapsed = Time.unscaledTime - m_SweepStart;
        bool flash = elapsed >= 0 && elapsed < SweepTime;
        float progress = flash ? Mathf.SmoothStep(0, 1, elapsed / SweepTime) : m_Flowing ? Mathf.Repeat(Time.unscaledTime * .28f, 1) : -1;
        float head = progress * m_Length;
        float start = 0;
        for (int i = 1; i < m_Count; i++)
        {
            Vector2 a = m_Path[i-1], b = m_Path[i];
            float len = Vector2.Distance(a,b);
            float end = start + len;
            Track(mesh, a, b, 14, Alpha(color, .13f));
            Track(mesh, a, b, 5, color);
            if (head >= start && head - 105 < end)
            {
                Vector2 high = Vector2.Lerp(a,b,(head-start)/len);
                Vector2 low = Vector2.Lerp(a,b,(head-start-105)/len);
                float glow = Mathf.SmoothStep(0, 1, Mathf.Min(progress, 1 - progress) * 7);
                var light = Color.Lerp(flash ? m_Flash : color, new Color(1, .78f, .42f), .32f);
                Stroke(mesh, low, high, 20, Alpha(light, .29f * glow));
                Stroke(mesh, low, high, 6, Alpha(Color.Lerp(light, new Color(1, .93f, .73f), .62f), glow));
                if (head < end) Halo(mesh, high, 32, Alpha(light, .72f * glow), 16);
            }
            start = end;
        }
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
        if (Form == Shape.Backdrop || m_Flowing || m_Animating) SetVerticesDirty();
        if (m_Animating && !Sweeping) m_Animating = false;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        if (Form == Shape.Link)
        {
            if (m_Count < 2) Stroke(mesh, From, To, 5, color);
            else DrawPath(mesh);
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
        for (int i = 0; i < 32; i++)
        {
            float variation = EmberSeed(i, 0);
            float life = Mathf.Repeat(EmberSeed(i, 1) + time * Mathf.Lerp(14, 42, variation) / (rect.height + 30), 1);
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
