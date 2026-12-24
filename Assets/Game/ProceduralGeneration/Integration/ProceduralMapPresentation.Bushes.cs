using System;
using System.Collections.Generic;
using RTS.ProceduralGeneration;
using UnityEngine;

public sealed partial class ProceduralMapPresentation
{
    [Header("Animated bush decoration")]
    [SerializeField] GameObject[] m_BushPrefabs;
    [SerializeField, Range(0, 512)] int m_BushCount = 160;
    readonly List<SpriteRenderer> m_PrefabBushes = new();
    readonly Dictionary<SpriteRenderer, Rect> m_BushFootprints = new();
    readonly List<Rect> m_BuildingRectangles = new();
    GameManager m_BushGame;
    bool m_BushesInitialized;
    float m_NextBushRefresh;
    public IReadOnlyList<SpriteRenderer> BushDecorations => m_PrefabBushes;

    public void InitializeBushDecor(GameManager game)
    {
        if (!IsInitialized || game == null || game.gameObject.scene != gameObject.scene)
            throw new ArgumentException("Bush decoration requires its initialized map and scene GameManager.");
        if (m_BushesInitialized)
        {
            if (m_BushGame != game) throw new InvalidOperationException("Bush decoration already has another owner.");
            return;
        }
        if (m_BushCount > 0 && (m_BushPrefabs == null || m_BushPrefabs.Length != 4))
            throw new InvalidOperationException("Assign the four animated Bush prefabs.");
        if (m_BushCount > 0)
            foreach (var prefab in m_BushPrefabs)
                if (prefab == null || prefab.GetComponent<SpriteRenderer>()?.sprite == null || prefab.GetComponent<Animator>() == null)
                    throw new InvalidOperationException("Bush prefabs require SpriteRenderer and Animator.");
        m_BushGame = game;
        CacheBuildingRectangles();
        var random = new DeterministicRandom(m_Map.Seed ^ m_PresentationSeed, 0x42555348);
        int wanted = Mathf.Clamp(m_BushCount, 0, 512);
        var occupied = new HashSet<int>();
        // Inside the start reservation the painted trail is narrower than the route mask.
        // Keep the full animation frame clear of the four exits and the stone border.
        var home = new DeterministicRandom(m_Map.Seed, 0x484F4D45);
        for (int i = 0; i < 4 && m_PrefabBushes.Count < wanted && m_CourtyardRadius > 0; i++)
        {
            var prefab = m_BushPrefabs[home.NextInt(0, m_BushPrefabs.Length)];
            float scale = 1.02f + home.NextFloat() * .17f;
            var sprite = prefab.GetComponent<SpriteRenderer>().sprite;
            Vector2 size = sprite.rect.size / sprite.pixelsPerUnit * scale;
            Vector2 offset = new Vector2(2.38f + home.NextFloat() * .16f, 1.48f + home.NextFloat() * .38f);
            if ((offset + size * .5f).magnitude > m_CourtyardRadius - .15f || offset.y - size.y * .5f < .68f) continue;
            Vector2 center = m_Courtyard + Vector2.Scale(offset, new Vector2(i % 2 == 0 ? -1 : 1, i < 2 ? -1 : 1));
            var footprint = new Rect(center - size * .5f, size);
            if (CanPlaceBush(footprint, occupied, true))
                PlaceBush(prefab, center, scale, footprint, home.NextFloat(), occupied);
        }
        for (int attempt = 0; attempt < 4096 && m_PrefabBushes.Count < wanted; attempt++)
        {
            int cx = random.NextInt(0, m_Map.Width), cy = random.NextInt(0, m_Map.Height);
            int members = random.NextInt(3, 7);
            for (int member = 0; member < members && m_PrefabBushes.Count < wanted; member++)
            {
                int x = cx + random.NextInt(-3, 4), y = cy + random.NextInt(-3, 4);
                var prefab = m_BushPrefabs[random.NextInt(0, m_BushPrefabs.Length)];
                float scale = 1.4f + random.NextFloat() * .5f;
                var sprite = prefab.GetComponent<SpriteRenderer>().sprite;
                // Reserve the whole sliced frame, including transparent margins and every animation frame.
                Vector2 size = sprite.rect.size / sprite.pixelsPerUnit * scale;
                Vector2 center = CellWorld(x, y);
                var footprint = new Rect(center - size * .5f - Vector2.one * .15f, size + Vector2.one * .3f);
                if (!CanPlaceBush(footprint, occupied)) continue;
                PlaceBush(prefab, center, scale, footprint, random.NextFloat(), occupied);
            }
        }
        m_BushesInitialized = true;
        RefreshBushVisibility();
    }

    void PlaceBush(GameObject prefab, Vector2 center, float scale, Rect footprint, float phase, HashSet<int> occupied)
    {
        var view = Instantiate(prefab, center, Quaternion.identity, transform);
        view.name = prefab.name + " decor";
        view.transform.localScale = Vector3.one * scale;
        var renderer = view.GetComponent<SpriteRenderer>();
        renderer.sortingOrder = 12;
        view.GetComponent<Animator>().Play(0, 0, phase);
        m_PrefabBushes.Add(renderer); m_BushFootprints.Add(renderer, footprint); m_Decor.Add(renderer);
        GetBushCells(footprint, out var min, out var max);
        for (int py = min.y; py <= max.y; py++) for (int px = min.x; px <= max.x; px++)
            occupied.Add(m_Map.Index(px - m_Origin.x, py - m_Origin.y));
    }

    void GetBushCells(Rect footprint, out Vector3Int min, out Vector3Int max)
    {
        min = m_Ground.WorldToCell(new Vector3(footprint.xMin, footprint.yMin));
        max = m_Ground.WorldToCell(new Vector3(footprint.xMax - .001f, footprint.yMax - .001f));
    }

    bool CanPlaceBush(Rect footprint, HashSet<int> occupied, bool courtyard = false)
    {
        foreach (var building in m_BuildingRectangles) if (building.Overlaps(footprint)) return false;
        GetBushCells(footprint, out var min, out var max);
        for (int py = min.y; py <= max.y; py++) for (int px = min.x; px <= max.x; px++)
        {
            int x = px - m_Origin.x, y = py - m_Origin.y;
            if (!CanDecorate(x, y, courtyard) || !m_Ground.HasTile(new Vector3Int(px, py, 0))) return false;
            int index = m_Map.Index(x, y);
            if (occupied.Contains(index) || m_DetailCells.Contains(index)) return false;
        }
        return true;
    }

    void CacheBuildingRectangles()
    {
        m_BuildingRectangles.Clear();
        foreach (var building in m_BushGame.GetPlayerStructures())
        {
            if (building == null || !building.gameObject.activeInHierarchy || building.SpriteRenderer == null) continue;
            var bounds = building.SpriteRenderer.bounds;
            m_BuildingRectangles.Add(Rect.MinMaxRect(bounds.min.x - .3f, bounds.min.y - .3f, bounds.max.x + .3f, bounds.max.y + .3f));
        }
    }

    void RefreshBushVisibility()
    {
        if (!m_BushesInitialized) return;
        CacheBuildingRectangles();
        foreach (var renderer in m_PrefabBushes)
        {
            if (renderer == null) continue;
            var footprint = m_BushFootprints[renderer];
            bool show = m_Fog.IsInitialized;
            foreach (var building in m_BuildingRectangles) if (building.Overlaps(footprint)) { show = false; break; }
            GetBushCells(footprint, out var min, out var max);
            bool visible = true;
            for (int y = min.y; y <= max.y && show; y++) for (int x = min.x; x <= max.x; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (!m_Map.IsGrass(x - m_Origin.x, y - m_Origin.y) || !m_Ground.HasTile(cell)) { show = false; break; }
                if (m_Fog.IsDisabled) continue;
                if (!m_Fog.TryGetCellState(cell, out var state, out _) || state == FogCellState.Unexplored) { show = false; break; }
                if (state != FogCellState.Visible) visible = false;
            }
            renderer.enabled = show;
            renderer.color = new Color(1, 1, 1, visible ? 1 : .5f);
        }
    }

    void UpdateBushVisibility()
    {
        if (!m_BushesInitialized || Time.unscaledTime < m_NextBushRefresh) return;
        m_NextBushRefresh = Time.unscaledTime + .25f;
        RefreshBushVisibility();
    }
}
