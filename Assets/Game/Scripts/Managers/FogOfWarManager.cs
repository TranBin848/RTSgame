using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Events;
using System.Collections.Generic;

public enum FogCellState
{
    Unexplored,
    Explored,
    Visible
}

public class FogOfWarManager : MonoBehaviour
{
    [SerializeField] private FogOfWarDefinition m_Definition;
    [SerializeField] private Tilemap m_FogTilemap;
    [SerializeField] private TileBase m_FogTile;
    [SerializeField] private bool m_RevealPlayerStructures = true;

    private TilemapManager m_TilemapManager;
    private GameManager m_GameManager;
    private BoundsInt m_Bounds;
    private bool[,] m_Explored;
    private int[,] m_VisibilityCounts;
    private float[,] m_VisibilityStrengths;
    private Texture2D m_FogColors;
    private Color32[] m_FogPixels;
    private Material m_FogMaterial;
    private float m_NextRefreshTime;
    private bool m_IsInitialized;
    private bool m_HasStarted;
    bool m_RestoringExplored;
    private List<FogOfWarAffectable> m_Affectables = new();
    public UnityAction OnFogUpdated = delegate { };
    public bool IsInitialized => m_IsInitialized;
    internal void ShowCinematicArea(Vector2 center, float radius) =>
        m_FogMaterial?.SetVector("_CinematicArea", new Vector4(center.x, center.y, radius, radius > 0 ? 1 : 0));
    public float StructureVisionMidpoint => m_Definition.StructureVisionRadius
        - .5f * Mathf.Min(m_Definition.SoftEdgeSize, m_Definition.StructureVisionRadius);
    public void RestoreExplored(byte[] mask)
    {
        if (!m_IsInitialized || mask == null || mask.Length != m_Bounds.size.x * m_Bounds.size.y) throw new System.ArgumentException("Invalid explored mask.");
        ExploredCellCount = 0;
        for (int y = 0; y < m_Bounds.size.y; y++) for (int x = 0; x < m_Bounds.size.x; x++)
        { bool explored = mask[y * m_Bounds.size.x + x] != 0; m_Explored[x, y] = explored; if (explored) ExploredCellCount++; }
        m_RestoringExplored = true;
        try { RefreshFog(); } finally { m_RestoringExplored = false; }
    }
    public byte[] CaptureExplored(BoundsInt bounds)
    {
        if (!m_IsInitialized || bounds != m_Bounds) throw new System.InvalidOperationException("Fog/map snapshot bounds differ.");
        var mask = new byte[bounds.size.x * bounds.size.y];
        for (int y = 0; y < bounds.size.y; y++) for (int x = 0; x < bounds.size.x; x++)
            mask[y * bounds.size.x + x] = (byte)(m_Explored[x, y] ? 1 : 0);
        return mask;
    }
    public int ExploredCellCount { get; private set; }
    public BoundsInt Bounds => m_Bounds;
    public Tilemap FogTilemap => m_FogTilemap;

    void Start()
    {
        m_HasStarted = true;
        if (MatchLoadBootstrap.IsLoading) return;
        RefreshFog();
    }

    [SerializeField] private bool m_FogOfWarDisabled;
    public bool IsDisabled => m_FogOfWarDisabled;

    void Update()
    {
        if (ProceduralMapRuntime.IsCompositionBlocked || MatchLoadBootstrap.IsLoading) return;
        if (Input.GetKeyDown(KeyCode.O))
        {
            ToggleFogOfWar();
        }

        if (!m_IsInitialized || m_Definition == null)
        {
            return;
        }

        if (Time.time < m_NextRefreshTime)
        {
            return;
        }

        RefreshFog();
    }

    private void ToggleFogOfWar()
    {
        m_FogOfWarDisabled = !m_FogOfWarDisabled;

        if (m_FogTilemap != null)
        {
            var renderer = m_FogTilemap.GetComponent<TilemapRenderer>();
            if (renderer != null)
            {
                renderer.enabled = !m_FogOfWarDisabled;
            }
        }

        ApplyAffectableVisibility();
        OnFogUpdated.Invoke();
        Debug.Log($"[FogOfWar] Fog of War toggled: {(m_FogOfWarDisabled ? "DISABLED" : "ENABLED")}");
    }

    public void Initialize(GameManager game, TilemapManager map)
    {
        if (game == null || map == null || game.gameObject.scene != gameObject.scene || map.gameObject.scene != gameObject.scene)
            throw new System.ArgumentException("Fog requires its scene game and map.");
        if (m_IsInitialized)
        {
            if (m_GameManager != game || m_TilemapManager != map) throw new System.InvalidOperationException("Fog already belongs to another scene context.");
            return;
        }
        m_GameManager = game;
        m_TilemapManager = map;

        if (m_Definition == null || m_FogTilemap == null || m_FogTile == null || m_TilemapManager == null || m_TilemapManager.PathfindingTilemap == null)
        {
            return;
        }

        m_Bounds = m_TilemapManager.GetWorldMapBounds();

        if (m_Bounds.size.x <= 0 || m_Bounds.size.y <= 0)
        {
            return;
        }

        m_Explored = new bool[m_Bounds.size.x, m_Bounds.size.y];
        ExploredCellCount = 0;
        m_VisibilityCounts = new int[m_Bounds.size.x, m_Bounds.size.y];
        m_VisibilityStrengths = new float[m_Bounds.size.x, m_Bounds.size.y];
        

        m_FogTilemap.ClearAllTiles();
        foreach (var position in m_Bounds.allPositionsWithin)
        {
            if (!m_TilemapManager.HasAnyMapTile(position))
            {
                continue;
            }

            m_FogTilemap.SetTile(position, m_FogTile);
            m_FogTilemap.SetTileFlags(position, TileFlags.None);
            m_FogTilemap.SetColor(position, m_Definition.UnexploredColor);
        }

        InitializeSoftFog();
        m_IsInitialized = true;
    }

    internal Texture2D SoftCoverage => m_FogColors;
    internal float ExploredOpacity => m_Definition.ExploredColor.a;

    void InitializeSoftFog()
    {
        var renderer = m_FogTilemap.GetComponent<TilemapRenderer>();
        var shader = Resources.Load<Shader>("SoftFog");
        if (renderer == null || shader == null || !shader.isSupported) return;

        Vector2 origin = m_FogTilemap.CellToWorld(m_Bounds.min);
        Vector2 size = (Vector2)m_FogTilemap.CellToWorld(m_Bounds.max) - origin;
        if (size.x <= 0 || size.y <= 0) return;

        m_FogColors = new Texture2D(m_Bounds.size.x, m_Bounds.size.y, TextureFormat.RGBA32, false, true)
        {
            name = "Fog cell colors",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        m_FogPixels = new Color32[m_Bounds.size.x * m_Bounds.size.y];
        // R = currently visible, G = known (explored or currently visible).
        System.Array.Fill(m_FogPixels, new Color32(0, 0, 0, 255));
        UploadFogColors();
        m_FogMaterial = new Material(shader);
        m_FogMaterial.SetColor("_Unknown", m_Definition.UnexploredColor);
        m_FogMaterial.SetColor("_Known", m_Definition.ExploredColor);
        m_FogMaterial.SetColor("_Visible", m_Definition.VisibleColor);
        m_FogMaterial.SetTexture("_FogColors", m_FogColors);
        m_FogMaterial.SetVector("_FogArea", new Vector4(origin.x, origin.y, size.x, size.y));
        renderer.sharedMaterial = m_FogMaterial;
    }

    void UploadFogColors()
    {
        m_FogColors.SetPixels32(m_FogPixels);
        m_FogColors.Apply(false);
    }

    void OnDestroy()
    {
        if (m_FogMaterial != null) Destroy(m_FogMaterial);
        if (m_FogColors != null) Destroy(m_FogColors);
    }

    void RefreshFog()
    {
        if (!m_IsInitialized)
        {
            return;
        }

        ClearVisibility();
        RevealVisionSources();
        ApplyFogColors();
        m_NextRefreshTime = Time.time + m_Definition.RefreshInterval;
        OnFogUpdated.Invoke();
    }

    void ClearVisibility()
    {
        for (int x = 0; x < m_Bounds.size.x; x++)
        {
            for (int y = 0; y < m_Bounds.size.y; y++)
            {
            m_VisibilityCounts[x, y] = 0;
            m_VisibilityStrengths[x, y] = 0f;
        }
    }
    }

    void RevealVisionSources()
    {
        if (m_GameManager == null)
        {
            return;
        }

        var playerUnits = m_GameManager.GetFriendlyUnits(true);
        foreach (var unit in playerUnits)
        {
            if (unit == null || unit.CurrentState == UnitState.Dead || unit is WorkerUnit { IsSheltered: true })
            {
                continue;
            }

            RevealAroundWorldPosition(unit.transform.position, m_Definition.UnitVisionRadius);
        }

        if (!m_RevealPlayerStructures)
        {
            return;
        }

        foreach (var structure in m_GameManager.GetPlayerStructures())
        {
            if (structure == null || structure.CurrentState == UnitState.Dead)
            {
                continue;
            }

            RevealAroundWorldPosition(structure.transform.position, m_Definition.StructureVisionRadius);
        }
    }

    void RevealAroundWorldPosition(Vector3 worldPosition, int radius)
    {
        Vector3Int centerCell = m_TilemapManager.PathfindingTilemap.WorldToCell(worldPosition);
        int radiusSqr = radius * radius;

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                if (x * x + y * y > radiusSqr)
                {
                    continue;
                }

                Vector3Int cellPosition = new Vector3Int(centerCell.x + x, centerCell.y + y, 0);
                if (!TryGetFogIndices(cellPosition, out int fogX, out int fogY))
                {
                    continue;
                }

                m_VisibilityCounts[fogX, fogY]++;
                if (!m_RestoringExplored && !m_Explored[fogX, fogY]) { m_Explored[fogX, fogY] = true; ExploredCellCount++; }
                m_VisibilityStrengths[fogX, fogY] = Mathf.Max(m_VisibilityStrengths[fogX, fogY], CalculateVisibilityStrength(x, y, radius));
            }
        }
    }

    void ApplyFogColors()
    {
        foreach (var cellPosition in m_Bounds.allPositionsWithin)
        {
            int fogX = cellPosition.x - m_Bounds.xMin;
            int fogY = cellPosition.y - m_Bounds.yMin;

            if (m_FogColors != null)
            {
                byte visible = FogRenderCoverage(fogX, fogY, false);
                byte known = FogRenderCoverage(fogX, fogY, true);
                m_FogPixels[fogY * m_Bounds.size.x + fogX] = new Color32(
                    visible, System.Math.Max(visible, known), 0, 255);
                continue;
            }

            Color color = m_Definition.UnexploredColor;
            if (m_VisibilityCounts[fogX, fogY] > 0)
            {
                color = Color.Lerp(m_Definition.ExploredColor, m_Definition.VisibleColor, m_VisibilityStrengths[fogX, fogY]);
            }
            else if (m_Explored[fogX, fogY])
            {
                color = m_Definition.ExploredColor;
            }

            m_FogTilemap.SetColor(cellPosition, color);
        }

        if (m_FogColors != null) UploadFogColors();
        ApplyAffectableVisibility();
    }

    byte FogRenderCoverage(int x, int y, bool includeExplored)
    {
        if (!InFogRenderMask(x, y, includeExplored)) return 0;

        bool left = InFogRenderMask(x - 1, y, includeExplored);
        bool right = InFogRenderMask(x + 1, y, includeExplored);
        bool down = InFogRenderMask(x, y - 1, includeExplored);
        bool up = InFogRenderMask(x, y + 1, includeExplored);

        // Tuck a one-cell bump into its wide base without shortening a narrow corridor.
        if (!up && !down && left != right)
        {
            int baseX = left ? x - 1 : x + 1;
            if (InFogRenderMask(baseX, y - 1, includeExplored) && InFogRenderMask(baseX, y + 1, includeExplored))
                return 110;
        }
        if (!left && !right && up != down)
        {
            int baseY = down ? y - 1 : y + 1;
            if (InFogRenderMask(x - 1, baseY, includeExplored) && InFogRenderMask(x + 1, baseY, includeExplored))
                return 110;
        }
        return byte.MaxValue;
    }

    bool InFogRenderMask(int x, int y, bool includeExplored)
    {
        return (uint)x < (uint)m_Bounds.size.x && (uint)y < (uint)m_Bounds.size.y
            && (m_VisibilityCounts[x, y] > 0 || (includeExplored && m_Explored[x, y]));
    }

    bool TryGetFogIndices(Vector3Int cellPosition, out int fogX, out int fogY)
    {
        fogX = cellPosition.x - m_Bounds.xMin;
        fogY = cellPosition.y - m_Bounds.yMin;

        return fogX >= 0
            && fogX < m_Bounds.size.x
            && fogY >= 0
            && fogY < m_Bounds.size.y;
    }

    float CalculateVisibilityStrength(int offsetX, int offsetY, int radius)
    {
        if (m_Definition == null)
        {
            return 1f;
        }

        float distance = Mathf.Sqrt((offsetX * offsetX) + (offsetY * offsetY));
        float hardVisibleRadius = Mathf.Max(0f, radius - m_Definition.SoftEdgeSize);

        if (distance <= hardVisibleRadius)
        {
            return 1f;
        }

        if (m_Definition.SoftEdgeSize <= 0.001f)
        {
            return distance <= radius ? 1f : 0f;
        }

        float t = Mathf.InverseLerp(radius, hardVisibleRadius, distance);
        return Mathf.Clamp01(t);
    }

    void ApplyAffectableVisibility()
    {
        if (m_Affectables == null || m_TilemapManager == null || m_TilemapManager.PathfindingTilemap == null)
        {
            return;
        }

        for (int i = 0; i < m_Affectables.Count; i++)
        {
            ApplyVisibilityToAffectable(m_Affectables[i]);
        }
    }

    public void ApplyVisibilityToAffectable(FogOfWarAffectable affectable)
    {
        if (affectable == null)
        {
            return;
        }

        if (m_FogOfWarDisabled || affectable.AlwaysVisible)
        {
            affectable.ApplyVisibility(1f);
            return;
        }

        // Scene cloning/domain reload can retain the ready flag before runtime arrays are rebuilt in Start.
        if (!m_IsInitialized || m_TilemapManager == null || m_TilemapManager.PathfindingTilemap == null
            || m_VisibilityCounts == null || m_Explored == null) return;

        if (m_FogColors != null && affectable.TryUseWorldDepthFog()) return;

        Vector3Int cellPosition = m_TilemapManager.PathfindingTilemap.WorldToCell(affectable.transform.position);
        if (!TryGetFogIndices(cellPosition, out int fogX, out int fogY))
        {
            affectable.ApplyVisibility(1f);
            return;
        }

        if (m_VisibilityCounts[fogX, fogY] > 0)
        {
            affectable.ApplyVisibility(1f);
        }
        else if (m_Explored[fogX, fogY])
        {
            affectable.ApplyVisibility(affectable.ExploredAlpha);
        }
        else
        {
            affectable.ApplyVisibility(affectable.UnexploredAlpha);
        }
    }

    public void RegisterAffectable(FogOfWarAffectable affectable)
    {
        if (affectable != null && !m_Affectables.Contains(affectable))
        {
            m_Affectables.Add(affectable);
            if (m_IsInitialized && m_HasStarted)
            {
                ApplyVisibilityToAffectable(affectable);
            }
        }
    }

    public void UnregisterAffectable(FogOfWarAffectable affectable)
    {
        if (affectable != null)
        {
            m_Affectables.Remove(affectable);
        }
    }

    public bool TryGetCellState(Vector3Int cellPosition, out FogCellState cellState, out float visibilityStrength)
    {
        visibilityStrength = 0f;
        cellState = FogCellState.Unexplored;

        if (!m_IsInitialized || !TryGetFogIndices(cellPosition, out int fogX, out int fogY))
        {
            return false;
        }

        visibilityStrength = m_VisibilityStrengths[fogX, fogY];
        if (m_VisibilityCounts[fogX, fogY] > 0)
        {
            cellState = FogCellState.Visible;
        }
        else if (m_Explored[fogX, fogY])
        {
            cellState = FogCellState.Explored;
        }

        return true;
    }

    public bool IsWorldPositionVisible(Vector3 worldPosition)
    {
        if (m_FogOfWarDisabled) return true;
        if (!m_IsInitialized || m_TilemapManager == null || m_TilemapManager.PathfindingTilemap == null)
            return false;

        var cell = m_TilemapManager.PathfindingTilemap.WorldToCell(worldPosition);
        cell.z = 0;
        return TryGetCellState(cell, out var state, out _) && state == FogCellState.Visible;
    }

    public bool IsWorldPositionExplored(Vector3 worldPosition)
    {
        if (m_FogOfWarDisabled)
        {
            return true;
        }

        if (!m_IsInitialized || m_TilemapManager == null || m_TilemapManager.PathfindingTilemap == null)
        {
            return true;
        }

        Vector3Int cellPosition = m_TilemapManager.PathfindingTilemap.WorldToCell(worldPosition);
        return TryGetCellState(cellPosition, out var cellState, out _)
            && cellState != FogCellState.Unexplored;
    }
}
