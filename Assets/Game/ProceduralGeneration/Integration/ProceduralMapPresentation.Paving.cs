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

    SpriteRenderer m_Paving;
    Vector2 m_Courtyard;
    float m_CourtyardRadius;

    void PaintTrails(Vector2 hallCell)
    {
        int density = GroundPixelsPerCell;
        int width = m_Map.Width * density, height = m_Map.Height * density;
        // Keep the distance to the nearest track until all branches meet.
        // 255 is the centre, zero is outside the widest verge.
        var proximity = new byte[width * height];
        float seed = (uint)m_Map.Seed % 1021 * .137f;
        var start = new Vector2(m_Map.StartX + .5f, m_Map.StartY + .5f);
        int clearing = m_Map.Layout.Regions[0].Radius;

        foreach (var edge in m_Map.Layout.Connections)
        {
            var to = m_Map.Layout.Regions[edge.To];
            Vector2 destination = new Vector2(to.X + .5f, to.Y + .5f);
            // StrategicLayout routes turn along X first. Ease the lateral jitter of
            // north/south destinations out of the clearing instead of under the door.
            if (Mathf.Abs(destination.y - start.y) > Mathf.Abs(destination.x - start.x))
            {
                int steps = Mathf.CeilToInt(Mathf.Abs(destination.y - start.y) * 8);
                for (int i = 0; i <= steps; i++)
                {
                    float y = Mathf.Lerp(start.y, destination.y, i / (float)steps);
                    float t = Mathf.InverseLerp(3.5f, clearing + 1, Mathf.Abs(y - start.y));
                    Stamp(new Vector2(Mathf.SmoothStep(start.x, destination.x, t), y));
                }
            }
            else DrawTrail(start, destination);
            foreach (var gate in m_Map.Layout.Gateways)
                if (gate.Region == edge.To)
                    DrawTrail(new Vector2(to.X + .5f, to.Y + .5f), new Vector2(gate.X + .5f, gate.Y + .5f));
        }

        var pixels = new Color32[proximity.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            if (proximity[i] == 0) continue;
            int x = i % width, y = i / width;
            float distance = 1 - proximity[i] / 255f;
            float patch = Mathf.PerlinNoise(seed + x * .063f, y * .057f);
            float clump = Mathf.PerlinNoise(x * .19f, seed + y * .19f);
            uint grain = GroundGrain(x, y, m_Map.Seed);
            float chip = (grain & 255) / 255f - .5f;
            float wear = .52f + (patch - .5f) * .54f + (clump - .5f) * .42f + chip * .13f - distance;
            if (wear < -.17f) continue;

            // Let the original meadow show through between intermittent wheel marks.
            float traffic = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.6f, 4,
                Vector2.Distance(new Vector2(x + .5f, y + .5f) / density, hallCell)));
            float rut = Mathf.Abs(distance - .24f - (clump - .5f) * .14f);
            float grass = Mathf.Clamp01((.16f - distance) * 8) * traffic
                * Mathf.InverseLerp(.42f, .68f, Mathf.PerlinNoise(seed + x * .042f, 31 + y * .045f) + chip * .14f);
            float earth = Mathf.InverseLerp(-.16f, .15f, wear) * (1 - grass);
            if (earth < .18f) continue;
            // Small, two-tone chips in the shoulder, aligned to the map's pixel grid.
            if (distance > .32f && earth > .48f && GroundGrain(x / 2, y / 2, m_Map.Seed) % 39 == 0)
            {
                pixels[i] = (y & 1) == 0 ? new Color32(124, 97, 66, 206) : new Color32(221, 192, 139, 222);
                continue;
            }
            int tone = Mathf.RoundToInt((clump - .5f) * 24 + (patch - .5f) * 18 + chip * 9);
            if (rut < .09f) tone -= Mathf.RoundToInt(traffic * 14 * (1 - rut / .09f));
            tone = Mathf.RoundToInt(tone / 7f) * 7;
            if (GroundGrain(x / 2, y, m_Map.Seed) % 63 == 0) tone += 25;
            pixels[i] = new Color32((byte)(191 + tone), (byte)(146 + tone), (byte)(94 + tone),
                (byte)(Mathf.RoundToInt(earth * 5) * 48));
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
            float offset = (Mathf.PerlinNoise(seed + position.x * .19f, position.y * .18f) - .5f) * 1.75f;
            float radius = Vector2.Distance(position, start);
            float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3.5f, clearing + 1, radius));
            position += (hallCell - start) * (1 - blend) + new Vector2(offset, -offset * .75f)
                * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 6, radius));
            Vector2 center = position * density;
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - 21)), maxX = Mathf.Min(width - 1, Mathf.CeilToInt(center.x + 21));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - 21)), maxY = Mathf.Min(height - 1, Mathf.CeilToInt(center.y + 21));
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                int cell = m_Map.Index(x / density, y / density);
                bool inClearing = Mathf.Abs(x / density - m_Map.StartX) <= clearing && Mathf.Abs(y / density - m_Map.StartY) <= clearing;
                if ((!inClearing && m_Map.Layout.Routes[cell] == 0) || m_Map.Terrain[cell] != (byte)TerrainCell.Grass) continue;
                float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), center) / density;
                byte weight = (byte)Mathf.RoundToInt(Mathf.Clamp01(1 - distance) * 255);
                int pixel = y * width + x;
                if (weight > proximity[pixel]) proximity[pixel] = weight;
            }
        }
    }

    internal void PaintTownHallPaving(Vector2 center, float visionCells)
    {
        if (m_Map?.Layout == null) return;
        float cellSize = m_Ground.layoutGrid.cellSize.x * m_Ground.transform.lossyScale.x;
        float density = GroundPixelsPerCell / cellSize;
        m_Courtyard = center;
        m_CourtyardRadius = visionCells * cellSize;
        PaintTrails((center - (Vector2)m_Ground.CellToWorld(m_Origin)) / cellSize);
        if (visionCells <= 0) return;
        int half = Mathf.CeilToInt((m_CourtyardRadius + 1.25f) * density);
        int size = half * 2;
        Vector2 origin = center - Vector2.one * (half / density);
        var pixels = new Color32[size * size];
        var random = new DeterministicRandom(m_Map.Seed, 0x50415645);
        float phase = random.NextFloat() * 2 * Mathf.PI;
        int count = Mathf.CeilToInt(2 * Mathf.PI * m_CourtyardRadius / .44f);
        for (int i = 0; i < count; i++)
        {
            float angle = phase + i * 2 * Mathf.PI / count;
            var normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float radius = m_CourtyardRadius + Mathf.Sin(angle * 5 + phase) * .09f + (random.NextFloat() - .5f) * .14f;
            var point = center + normal * radius;
            if (random.NextFloat() < .06f) continue;
            Stone(point, angle + Mathf.PI * .5f, 2.35f, 1.65f);
            if (random.NextFloat() < .28f)
                Stone(point - normal * .32f, angle + .8f, 1.15f, .85f);
        }
        m_Paving = AddGroundOverlay("Town Hall stone paving", pixels, size, size, origin, 2);
        UpdatePavingLight();
        void Stone(Vector2 point, float angle, float length, float depth)
        {
            Vector3Int cell = m_Ground.WorldToCell(point) - m_Origin;
            if (!m_Map.IsGrass(cell.x, cell.y)) return;
            int x0 = Mathf.RoundToInt((point.x - origin.x) * density);
            int y0 = Mathf.RoundToInt((point.y - origin.y) * density);
            Vector2 tangent = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float a = length + random.NextFloat() * .95f, b = depth + random.NextFloat() * .7f;
            int shade = random.NextInt(0, 3) * 9;
            for (int y = -5; y <= 5; y++)
            for (int x = -5; x <= 5; x++)
            {
                int px = x0 + x, py = y0 + y;
                if (px < 0 || px >= size || py < 0 || py >= size) continue;
                float u = Mathf.Abs(x * tangent.x + y * tangent.y) / a;
                float v = Mathf.Abs(y * tangent.x - x * tangent.y) / b;
                if (u > 1 || v > 1 || u + v > 1.53f) continue;
                float edge = Mathf.Max(Mathf.Max(u, v), (u + v) / 1.53f);
                pixels[py * size + px] = edge > .74f && y <= 0 ? new Color32(72, 86, 102, 255)
                    : edge > .62f && y > 0 ? new Color32(255, 248, 215, 255)
                    : y < 0 ? new Color32(144, 163, 179, 255)
                    : new Color32((byte)(211 + shade), (byte)(216 + shade), (byte)(214 + shade), 255);
            }
        }
    }

    void UpdatePavingLight()
    {
        if (m_Paving == null || m_DetailClock == null) return;
        float night = StructureNightLighting.EvaluateStrength(m_DetailClock.CurrentPhase, m_DetailClock.CurrentPhaseProgress, .08f);
        m_Paving.color = Color.Lerp(new Color(.76f, .8f, .85f), new Color(1, .96f, .82f), night);
    }

    SpriteRenderer AddGroundOverlay(string label, Color32[] pixels, int width, int height, Vector3 origin, int order)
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
        return renderer;
    }

    static uint GroundGrain(int x, int y, int seed)
    {
        uint n = unchecked((uint)x * 0x9e3779b9u ^ (uint)y * 0x85ebca6bu ^ (uint)seed);
        n = unchecked((n ^ (n >> 16)) * 0x7feb352du);
        return n ^ (n >> 15);
    }
}
