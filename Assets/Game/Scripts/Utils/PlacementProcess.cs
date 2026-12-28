using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class PlacementProcess
{
    private const float RefreshInterval = 0.12f;
    private const float SlideTime = 0.05f;
    private const float ShakeDuration = 0.15f;
    private static readonly Color OpenColor = new Color(0.60f, 0.83f, 1f);
    private static readonly Color BlockedColor = new Color(1f, 0.43f, 0.35f);

    private readonly TilemapManager m_Map;
    private readonly FogOfWarManager m_Fog;
    private readonly int m_Radius;
    private readonly GameManager m_Game;
    private readonly Tile[,] m_MarkerTiles = new Tile[2, 3];
    private Dictionary<Vector3Int, Tile> m_Visible;
    private Dictionary<Vector3Int, Tile> m_Next;
    private SpriteRenderer m_Ghost;
    private SpriteRenderer m_Footprint;
    private Texture2D m_FootprintTexture;
    private Texture2D m_MarkerTexture;
    private Sprite m_MarkerSprite;
    private Vector3Int m_Anchor;
    private Vector3 m_VisualPosition, m_VisualVelocity;
    private float m_NextRefresh, m_ShakeTime;

    public BuildActionSo BuildAction { get; }
    public Vector3 PreviewPosition => m_Anchor;
    public bool PreviewAreaValid { get; private set; }
    public int GoldCost => m_Game != null ? m_Game.QuoteConstruction(BuildAction).Gold : BuildAction.GoldCost;
    public int WoodCost => m_Game != null ? m_Game.QuoteConstruction(BuildAction).Wood : BuildAction.WoodCost;

    public PlacementProcess(BuildActionSo buildAction, TilemapManager map, Vector3 initialPosition,
        FogOfWarManager fog = null, int radius = 5, GameManager game = null)
    {
        BuildAction = buildAction;
        m_Map = map;
        m_Fog = fog;
        m_Game = game;
        m_Radius = Mathf.Clamp(radius, 2, 8);
        m_Anchor = SnapToGrid(initialPosition);
        int diameter = m_Radius * 2 + 1;
        int capacity = diameter * diameter + buildAction.BuildingSize.x * buildAction.BuildingSize.y;
        m_Visible = new Dictionary<Vector3Int, Tile>(capacity);
        m_Next = new Dictionary<Vector3Int, Tile>(capacity);
    }

    public void ShowPlacementOutline()
    {
        var outline = new GameObject("PlacementOutline");
        m_Ghost = outline.AddComponent<SpriteRenderer>();
        m_Ghost.sortingOrder = 999;
        m_Ghost.sprite = BuildAction.PlacementSprite;
        m_VisualPosition = m_Anchor;
        outline.transform.position = m_VisualPosition;
        CreateTiles();
        CreateFootprint();
        RefreshGrid();
    }

    public void Update(Camera camera)
    {
        if (m_Ghost == null || GameUtils.iSPointOverUIElelement()
            || !GameUtils.IsScreenPositionInBounds(GameUtils.InputPosition))
            return;

        if (!GameUtils.TryGetPointerWorldPosition(camera, out var worldPosition)) return;
        var next = SnapToGrid(worldPosition);
        if (next != m_Anchor || Time.unscaledTime >= m_NextRefresh)
        {
            m_Anchor = next;
            RefreshGrid();
        }

        float dt = Time.unscaledDeltaTime;
        m_VisualPosition = Vector3.SmoothDamp(m_VisualPosition, PreviewPosition,
            ref m_VisualVelocity, SlideTime, Mathf.Infinity, dt);
        // Keep the picture close to the selected cell even during rapid cursor or camera motion.
        m_VisualPosition = PreviewPosition + Vector3.ClampMagnitude(m_VisualPosition - PreviewPosition, 0.5f);
        m_ShakeTime = Mathf.Max(0, m_ShakeTime - dt);
        float shake = Mathf.Sin(m_ShakeTime * 110f) * (0.12f * m_ShakeTime / ShakeDuration);
        m_Ghost.transform.position = m_VisualPosition + Vector3.right * shake;
    }

    public bool TryGetPlacementPosition(out Vector3 placementPosition)
    {
        placementPosition = PreviewPosition;
        var min = m_Anchor + BuildAction.OriginalOffset;
        var size = BuildAction.BuildingSize;
        if (size.x <= 0 || size.y <= 0) return false;
        for (int y = 0; y < size.y; y++)
        for (int x = 0; x < size.x; x++)
            if (!m_Map.CanPlaceTiles(min + new Vector3Int(x, y, 0))) return false;
        return true;
    }

    public bool TryFinalizePlacement(out Vector3 placementPosition)
    {
        if (!TryGetPlacementPosition(out placementPosition)) return false;
        CleanUp();
        return true;
    }

    public void Shake()
    {
        m_ShakeTime = ShakeDuration;
        m_NextRefresh = 0f;
    }

    public void CleanUp()
    {
        if (m_MarkerTexture == null) return;
        foreach (var cell in m_Visible.Keys)
            if (m_Map != null) m_Map.SetTileOverlay(cell, null);
        m_Visible.Clear();
        m_Next.Clear();
        if (m_Ghost != null) Object.Destroy(m_Ghost.gameObject);
        m_Ghost = null;
        if (m_Footprint != null)
        {
            Object.Destroy(m_Footprint.sprite);
            Object.Destroy(m_Footprint.gameObject);
            m_Footprint = null;
        }
        Object.Destroy(m_FootprintTexture);
        m_FootprintTexture = null;
        foreach (var tile in m_MarkerTiles) Object.Destroy(tile);
        Object.Destroy(m_MarkerSprite);
        Object.Destroy(m_MarkerTexture);
        m_MarkerTexture = null;
    }

    private static Vector3Int SnapToGrid(Vector3 position) =>
        new Vector3Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.y), 0);

    private void CreateTiles()
    {
        const int pixels = 16;
        m_MarkerTexture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var texels = new Color32[pixels * pixels];
        var outline = new Color32(0, 0, 0, 180);
        for (int y = 5; y <= 10; y++)
        for (int x = 5; x <= 10; x++)
        {
            if (x != 7 && x != 8 && y != 7 && y != 8) continue;
            texels[x - 1 + y * pixels] = outline;
            texels[x + 1 + y * pixels] = outline;
            texels[x + (y - 1) * pixels] = outline;
            texels[x + (y + 1) * pixels] = outline;
        }
        for (int y = 5; y <= 10; y++)
        for (int x = 5; x <= 10; x++)
            if (x == 7 || x == 8 || y == 7 || y == 8) texels[x + y * pixels] = Color.white;
        m_MarkerTexture.SetPixels32(texels);
        m_MarkerTexture.Apply(false, true);
        m_MarkerSprite = Sprite.Create(m_MarkerTexture, new Rect(0, 0, pixels, pixels),
            new Vector2(0.5f, 0.5f), pixels);
        for (int state = 0; state < 2; state++)
        {
            var color = state == 0 ? OpenColor : BlockedColor;
            m_MarkerTiles[state, 0] = CreateTile(m_MarkerSprite, color, 0.8f);
            m_MarkerTiles[state, 1] = CreateTile(m_MarkerSprite, color, 0.48f);
            m_MarkerTiles[state, 2] = CreateTile(m_MarkerSprite, color, 0.22f);
        }
    }

    private void CreateFootprint()
    {
        var size = BuildAction.BuildingSize;
        if (size.x <= 0 || size.y <= 0) return;

        const int pixelsPerCell = 32;
        const int lineWidth = 2;
        int width = size.x * pixelsPerCell;
        int height = size.y * pixelsPerCell;
        var texels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if (x < lineWidth || x >= width - lineWidth || y < lineWidth || y >= height - lineWidth)
                texels[x + y * width] = Color.white;

        m_FootprintTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        m_FootprintTexture.SetPixels32(texels);
        m_FootprintTexture.Apply(false, true);
        m_Footprint = new GameObject("PlacementFootprint").AddComponent<SpriteRenderer>();
        m_Footprint.sortingOrder = m_Ghost.sortingOrder - 1;
        m_Footprint.sprite = Sprite.Create(m_FootprintTexture, new Rect(0, 0, width, height),
            Vector2.zero, pixelsPerCell, 0, SpriteMeshType.FullRect);
    }

    private static Tile CreateTile(Sprite sprite, Color color, float alpha)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        color.a = alpha;
        tile.color = color;
        tile.colliderType = Tile.ColliderType.None;
        return tile;
    }

    private void RefreshGrid()
    {
        m_NextRefresh = Time.unscaledTime + RefreshInterval;
        var min = m_Anchor + BuildAction.OriginalOffset;
        var size = BuildAction.BuildingSize;
        var center = min + new Vector3Int(size.x / 2, size.y / 2, 0);
        var tilemap = m_Map.WalkableTilemap;
        bool knownFootprint = true;
        bool valid = size.x > 0 && size.y > 0;
        m_Next.Clear();

        for (int y = -m_Radius; y <= m_Radius; y++)
        for (int x = -m_Radius; x <= m_Radius; x++)
        {
            var cell = center + new Vector3Int(x, y, 0);
            if (IsExplored(cell))
            {
                int edge = m_Radius - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                m_Next.Add(cell, m_MarkerTiles[m_Map.CanPlaceTiles(cell) ? 0 : 1, Mathf.Max(0, 2 - edge)]);
            }
        }

        for (int y = 0; y < size.y; y++)
        for (int x = 0; x < size.x; x++)
        {
            var cell = min + new Vector3Int(x, y, 0);
            valid &= m_Map.CanPlaceTiles(cell);
            knownFootprint &= IsExplored(cell);
        }

        foreach (var cell in m_Visible.Keys)
            if (!m_Next.ContainsKey(cell)) m_Map.SetTileOverlay(cell, null);
        foreach (var pair in m_Next)
            if (!m_Visible.TryGetValue(pair.Key, out var previous) || previous != pair.Value)
                m_Map.SetTileOverlay(pair.Key, pair.Value);
        (m_Visible, m_Next) = (m_Next, m_Visible);

        PreviewAreaValid = valid;
        if (m_Footprint != null)
        {
            var origin = tilemap.CellToWorld(min);
            var extent = tilemap.CellToWorld(min + new Vector3Int(size.x, size.y, 0)) - origin;
            m_Footprint.transform.position = origin;
            m_Footprint.transform.localScale = new Vector3(extent.x / size.x, extent.y / size.y, 1f);
            m_Footprint.enabled = knownFootprint;
        }

        var tint = !knownFootprint ? Color.white : valid ? new Color(0.61f, 1f, 0.43f) : BlockedColor;
        tint.a = 0.80f;
        m_Ghost.color = tint;

        bool IsExplored(Vector3Int cell) => m_Fog == null || m_Fog.IsWorldPositionExplored(tilemap.GetCellCenterWorld(cell));
    }
}
