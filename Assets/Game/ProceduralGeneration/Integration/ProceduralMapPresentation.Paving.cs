using System.Collections.Generic;
using RTS.ProceduralGeneration;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

public sealed partial class ProceduralMapPresentation
{
    const int GroundPixelsPerCell = 16;
    readonly List<Texture2D> m_GroundTextures = new();
    SortingGroup m_GroundOverlayGroup;
    internal Vector3 StartPosition => CellWorld(m_Map.StartX, m_Map.StartY);

    void PaintTrails()
    {
        int density = GroundPixelsPerCell;
        int width = m_Map.Width * density, height = m_Map.Height * density;
        var coverage = new byte[width * height];
        float seed = (uint)m_Map.Seed % 1021 * .137f;

        foreach (var edge in m_Map.Layout.Connections)
        {
            var from = m_Map.Layout.Regions[edge.From];
            var to = m_Map.Layout.Regions[edge.To];
            DrawTrail(new Vector2(from.X + .5f, from.Y + .5f), new Vector2(to.X + .5f, to.Y + .5f));
            foreach (var gate in m_Map.Layout.Gateways)
                if (gate.Region == edge.To)
                    DrawTrail(new Vector2(to.X + .5f, to.Y + .5f), new Vector2(gate.X + .5f, gate.Y + .5f));
        }

        var pixels = new Color32[coverage.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            if (coverage[i] == 0) continue;
            int x = i % width, y = i / width;
            uint grain = GroundGrain(x, y, m_Map.Seed);
            float broad = Mathf.PerlinNoise(seed + x * .022f, y * .027f);
            int speckle = (int)(grain % 17) - 8;
            float core = coverage[i] / 255f;
            if (core < .65f && (grain >> 16 & 255) < (1 - core) * 115) continue;
            int tone = speckle + Mathf.RoundToInt((broad - .5f) * 24);
            if (core > .63f && grain % 89 == 0) tone += 20;
            pixels[i] = new Color32((byte)(122 + tone), (byte)(105 + tone), (byte)(74 + tone), (byte)(coverage[i] * .92f));
        }
        AddGroundOverlay("Four Frontiers dirt trails", pixels, width, height, m_Ground.CellToWorld(m_Origin), 1);

        void DrawTrail(Vector2 from, Vector2 to)
        {
            if (Mathf.Approximately(from.x, to.x) || Mathf.Approximately(from.y, to.y))
            {
                Line(from, to);
                return;
            }
            var corner = new Vector2(to.x, from.y);
            var enter = corner + (from - corner).normalized * Mathf.Min(Vector2.Distance(from, corner), 1.7f);
            var exit = corner + (to - corner).normalized * Mathf.Min(Vector2.Distance(corner, to), 1.7f);
            Line(from, enter);
            if (enter != corner && exit != corner)
            {
                for (int i = 1; i < 14; i++)
                {
                    float t = i / 14f;
                    Stamp(Vector2.Lerp(Vector2.Lerp(enter, corner, t), Vector2.Lerp(corner, exit, t), t));
                }
            }
            else Stamp(corner);
            Line(exit, to);
        }
        void Line(Vector2 from, Vector2 to)
        {
            int samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) * 7));
            for (int i = 0; i <= samples; i++) Stamp(Vector2.Lerp(from, to, i / (float)samples));
        }
        void Stamp(Vector2 position)
        {
            float offset = (Mathf.PerlinNoise(seed + position.x * .28f, position.y * .26f) - .5f) * 1.15f;
            position += new Vector2(offset, -offset * .75f);
            float halfWidth = Mathf.Lerp(.55f, 1.0f, Mathf.PerlinNoise(position.x * .19f, seed + position.y * .21f));
            Vector2 center = position * density;
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - 21)), maxX = Mathf.Min(width - 1, Mathf.CeilToInt(center.x + 21));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - 21)), maxY = Mathf.Min(height - 1, Mathf.CeilToInt(center.y + 21));
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                int cell = m_Map.Index(x / density, y / density);
                if (m_Map.Layout.Routes[cell] == 0 || m_Map.Terrain[cell] != (byte)TerrainCell.Grass) continue;
                float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), center) / density;
                float edge = (Mathf.PerlinNoise(seed + x * .15f, y * .14f) - .5f) * .34f;
                byte opacity = (byte)Mathf.RoundToInt(Mathf.Clamp01((halfWidth + edge - distance) / .31f) * 255);
                int pixel = y * width + x;
                if (opacity > coverage[pixel]) coverage[pixel] = opacity;
            }
        }
    }

    internal void PaintTownHallPaving(Vector2 center, float attackRange, float territoryRadius)
    {
        if (m_Map?.Layout == null || territoryRadius <= 0) return;
        float cellSize = m_Ground.layoutGrid.cellSize.x * m_Ground.transform.lossyScale.x;
        float density = GroundPixelsPerCell / cellSize;
        int half = Mathf.CeilToInt((Mathf.Max(attackRange, territoryRadius) + 1.25f) * density);
        int size = half * 2;
        Vector2 origin = center - Vector2.one * (half / density);
        var pixels = new Color32[size * size];
        var random = new DeterministicRandom(m_Map.Seed, 0x50415645);
        float phase = random.NextFloat() * 2 * Mathf.PI;
        Ring(territoryRadius, false);
        if (attackRange > .5f) Ring(attackRange, true);
        AddGroundOverlay("Town Hall stone paving", pixels, size, size, origin, 2);

        void Ring(float radius, bool inner)
        {
            int count = Mathf.CeilToInt(2 * Mathf.PI * radius / (inner ? .45f : .29f));
            for (int i = 0; i < count; i++)
            {
                float angle = phase + i * 2 * Mathf.PI / count + (random.NextFloat() - .5f) * .022f;
                float wear = Mathf.Sin(angle * 9 + phase) + Mathf.Sin(angle * 17 - phase) * .5f;
                if (random.NextFloat() < (inner ? .54f : .07f + Mathf.Max(0, wear) * .16f)) continue;
                Vector2 normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float jitter = (random.NextFloat() - .5f) * (inner ? .18f : .32f);
                float uneven = inner ? 0 : Mathf.Sin(angle * 3 + phase) * .24f + Mathf.Sin(angle * 7) * .14f;
                Vector2 point = center + normal * (radius + jitter + uneven);
                Stone(point, angle + Mathf.PI * .5f, inner ? 2.0f : 2.4f, inner ? .9f : 1.45f);
                if (!inner && random.NextFloat() > .62f)
                    Stone(point + normal * (.24f + random.NextFloat() * .28f), angle + .8f, 1.3f, 1.0f);
            }
        }
        void Stone(Vector2 point, float angle, float length, float depth)
        {
            Vector3Int cell = m_Ground.WorldToCell(point) - m_Origin;
            if (!m_Map.IsGrass(cell.x, cell.y)) return;
            int x0 = Mathf.RoundToInt((point.x - origin.x) * density);
            int y0 = Mathf.RoundToInt((point.y - origin.y) * density);
            Vector2 tangent = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float a = length + random.NextFloat() * .95f, b = depth + random.NextFloat() * .7f;
            int shade = 116 + random.NextInt(0, 32);
            for (int y = -5; y <= 5; y++)
            for (int x = -5; x <= 5; x++)
            {
                int px = x0 + x, py = y0 + y;
                if (px < 0 || px >= size || py < 0 || py >= size) continue;
                float u = Mathf.Abs(x * tangent.x + y * tangent.y) / a;
                float v = Mathf.Abs(y * tangent.x - x * tangent.y) / b;
                if (u > 1 || v > 1 || u + v > 1.53f) continue;
                int tone = shade + (y > 0 ? 12 : y < 0 && u + v > 1.08f ? -23 : 0);
                pixels[py * size + px] = new Color32((byte)(tone - 4), (byte)tone, (byte)(tone - 8), 245);
            }
        }
    }

    void AddGroundOverlay(string label, Color32[] pixels, int width, int height, Vector3 origin, int order)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        { name = label, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        m_GroundTextures.Add(texture);
        float cellSize = m_Ground.layoutGrid.cellSize.x * m_Ground.transform.lossyScale.x;
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.zero,
            GroundPixelsPerCell / cellSize, 0, SpriteMeshType.FullRect);
        m_Sprites.Add(sprite);
        if (m_GroundOverlayGroup == null)
        {
            var groundRenderer = m_Ground.GetComponent<TilemapRenderer>();
            m_GroundOverlayGroup = new GameObject("Ground paving layers").AddComponent<SortingGroup>();
            m_GroundOverlayGroup.transform.SetParent(transform, false);
            m_GroundOverlayGroup.sortingLayerID = groundRenderer.sortingLayerID;
            m_GroundOverlayGroup.sortingOrder = groundRenderer.sortingOrder + 1;
        }
        var view = new GameObject(label);
        view.transform.SetParent(m_GroundOverlayGroup.transform, false);
        view.transform.position = origin;
        var renderer = view.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = m_WorldMaterial;
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
    }

    static uint GroundGrain(int x, int y, int seed)
    {
        uint n = unchecked((uint)x * 0x9e3779b9u ^ (uint)y * 0x85ebca6bu ^ (uint)seed);
        n = unchecked((n ^ (n >> 16)) * 0x7feb352du);
        return n ^ (n >> 15);
    }
}
