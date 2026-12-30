using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MinimapFogUI : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    [SerializeField] private FogOfWarManager m_FogOfWarManager;
    [SerializeField] private bool m_SmoothMap;
    [SerializeField] private MinimapSettingsDefinition m_Settings;
    [SerializeField] private RawImage m_MinimapImage;
    [SerializeField] private RectTransform m_CameraViewportRect;

    // Terrain is fixed for this map. Fog, resources, buildings and enemy markers are dynamic.
    enum Terrain : byte { Empty, Ground, Water, Blocked }
    Terrain[] m_Terrain;
    Vector3Int m_TerrainOrigin;
    private Texture2D m_MinimapTexture;
    private TilemapManager m_TilemapManager;
    private CameraController m_CameraController;
    private Camera m_MainCamera;
    private SwarmGameBridge m_Bridge;
    private ProceduralMapPresentation m_MapPresentation;
    public void InitializeLandmarks(ProceduralMapPresentation presentation)
    {
        if(presentation==null||!presentation.IsInitialized||presentation.gameObject.scene!=gameObject.scene)
            throw new System.ArgumentException("Minimap requires its initialized scene presentation.");
        if(m_MapPresentation!=null&&m_MapPresentation!=presentation)throw new System.InvalidOperationException("Minimap already has another map presentation.");
        m_MapPresentation=presentation;
    }

    bool m_IsInitialized;
    public void Initialize(FogOfWarManager fog, TilemapManager map, CameraController camera, Camera viewCamera, SwarmGameBridge bridge)
    {
        if (fog == null || map == null || camera == null || viewCamera == null || bridge == null) throw new System.ArgumentException("Presentation dependencies are required.");
        if (m_IsInitialized)
        {
            if (m_FogOfWarManager != fog || m_TilemapManager != map || m_CameraController != camera || m_MainCamera != viewCamera || m_Bridge != bridge) throw new System.InvalidOperationException("Presentation already initialized with different dependencies.");
            return;
        }
        m_FogOfWarManager = fog; m_TilemapManager = map; m_CameraController = camera; m_MainCamera = viewCamera; m_Bridge = bridge;
        m_FogOfWarManager.OnFogUpdated += RefreshMinimap;
        InitializeTextureIfNeeded();
        RefreshMinimap();
        m_IsInitialized = true;
    }

    void Update()
    {
        UpdateCameraViewportRect();
    }

    void OnDestroy()
    {
        if (m_FogOfWarManager != null)
        {
            m_FogOfWarManager.OnFogUpdated -= RefreshMinimap;
        }
        if (m_MinimapTexture != null) Destroy(m_MinimapTexture);
    }

    void InitializeTextureIfNeeded()
    {
        if (m_FogOfWarManager == null || !m_FogOfWarManager.IsInitialized)
        {
            return;
        }

        BoundsInt bounds = m_FogOfWarManager.Bounds;
        if (bounds.size.x <= 0 || bounds.size.y <= 0)
        {
            return;
        }

        if (m_MinimapTexture != null
            && m_TerrainOrigin == bounds.min
            && m_MinimapTexture.width == bounds.size.x
            && m_MinimapTexture.height == bounds.size.y)
        {
            return;
        }

        if (m_MinimapTexture != null) Destroy(m_MinimapTexture);
        m_MinimapTexture = new Texture2D(bounds.size.x, bounds.size.y, TextureFormat.RGBA32, false);
        m_TerrainOrigin = bounds.min;
        m_Terrain = new Terrain[bounds.size.x * bounds.size.y];
        for (int y = 0; y < bounds.size.y; y++)
        for (int x = 0; x < bounds.size.x; x++)
        {
            var cell = new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0);
            m_Terrain[y * bounds.size.x + x] = !m_TilemapManager.HasAnyMapTile(cell) ? Terrain.Empty
                : m_TilemapManager.HasWaterTile(cell) ? Terrain.Water
                : m_TilemapManager.HasUnreachableTile(cell) ? Terrain.Blocked : Terrain.Ground;
        }
        m_MinimapTexture.filterMode = m_SmoothMap ? FilterMode.Bilinear : FilterMode.Point;
        m_MinimapTexture.wrapMode = TextureWrapMode.Clamp;

        if (m_MinimapImage != null)
        {
            m_MinimapImage.texture = m_MinimapTexture;
            m_MinimapImage.color = Color.white;
        }
    }

    void RefreshMinimap()
    {
        if (m_FogOfWarManager == null || !m_FogOfWarManager.IsInitialized)
        {
            return;
        }

        InitializeTextureIfNeeded();
        if (m_MinimapTexture == null)
        {
            return;
        }

        BoundsInt bounds = m_FogOfWarManager.Bounds;
        var pixels = m_MinimapTexture.GetRawTextureData<Color32>();
        Color32 unknown = GetUnexploredColor();
        int index = 0;
        for (int y = 0; y < bounds.size.y; y++)
        {
            for (int x = 0; x < bounds.size.x; x++)
            {
                Vector3Int cellPosition = new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0);
                pixels[index] = ResolveCellColor(cellPosition, m_Terrain[index], unknown);
                index++;
            }
        }

        m_MapPresentation?.DrawMinimapMarkers(m_MinimapTexture,bounds);
        var bridge = m_Bridge;
        if (bridge != null && bridge.Simulation != null)
        {
            var entities = bridge.Simulation.RenderData;
            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (entity.Projectile != 0 || entity.State == RTS.DOTS.SwarmState.Dead) continue;
                var cell = m_TilemapManager.WalkableTilemap.WorldToCell(new Vector3(entity.Position.x, entity.Position.y));
                int x = cell.x - bounds.xMin, y = cell.y - bounds.yMin;
                if (x >= 0 && y >= 0 && x < bounds.size.x && y < bounds.size.y
                    && (m_FogOfWarManager.IsDisabled || (m_FogOfWarManager.TryGetCellState(cell, out var state, out _) && state == FogCellState.Visible)))
                    m_MinimapTexture.SetPixel(x, y, Color.red);
            }
        }
        m_MinimapTexture.Apply();
    }

    Color32 ResolveCellColor(Vector3Int cellPosition, Terrain terrain, Color32 unknown)
    {
        if (terrain == Terrain.Empty)
        {
            return new Color(0f, 0f, 0f, 0f);
        }

        if (!m_FogOfWarManager.TryGetCellState(cellPosition, out var cellState, out float visibilityStrength))
        {
            return unknown;
        }

        if (cellState == FogCellState.Unexplored)
        {
            return unknown;
        }

        if (terrain == Terrain.Water)
        {
            return cellState == FogCellState.Visible
                ? Color.Lerp(GetExploredWaterColor(), GetVisibleWaterColor(), Mathf.Clamp01(visibilityStrength))
                : GetExploredWaterColor();
        }

        if (terrain == Terrain.Blocked)
        {
            return GetUnwalkableColor();
        }

        return cellState switch
        {
            FogCellState.Visible => Color.Lerp(GetExploredGroundColor(), GetVisibleGroundColor(), Mathf.Clamp01(visibilityStrength)),
            FogCellState.Explored => GetExploredGroundColor(),
            _ => GetUnexploredColor()
        };
    }

    void UpdateCameraViewportRect()
    {
        if (m_CameraViewportRect == null || m_MinimapImage == null || m_FogOfWarManager == null || !m_FogOfWarManager.IsInitialized)
        {
            return;
        }

        if (m_MainCamera == null || !m_MainCamera.orthographic)
        {
            return;
        }

        BoundsInt bounds = m_FogOfWarManager.Bounds;
        RectTransform minimapRect = m_MinimapImage.rectTransform;
        Rect rect = minimapRect.rect;
        float worldWidth = Mathf.Max(0.01f, bounds.size.x);
        float worldHeight = Mathf.Max(0.01f, bounds.size.y);
        float cameraWorldHeight = m_MainCamera.orthographicSize * 2f;
        float cameraWorldWidth = cameraWorldHeight * m_MainCamera.aspect;

        if (rect.width <= 0 || rect.height <= 0) return;
        float padding = Mathf.Clamp(GetViewportPadding(), 1, Mathf.Min(rect.width, rect.height) * .25f);
        float width = Mathf.Min(rect.width - 2 * padding, Mathf.Max(4, rect.width * cameraWorldWidth / worldWidth * GetViewportWidthScale()));
        float height = Mathf.Min(rect.height - 2 * padding, Mathf.Max(4, rect.height * cameraWorldHeight / worldHeight * GetViewportHeightScale()));
        EnsureViewportBorder();

        m_CameraViewportRect.anchorMin = new Vector2(0.5f, 0.5f);
        m_CameraViewportRect.anchorMax = new Vector2(0.5f, 0.5f);
        m_CameraViewportRect.pivot = new Vector2(0.5f, 0.5f);
        m_CameraViewportRect.sizeDelta = new Vector2(width, height);

        Vector3 center = m_MainCamera.transform.position;
        Vector2 normalizedCameraPosition = new((center.x - bounds.xMin) / worldWidth, (center.y - bounds.yMin) / worldHeight);
        float anchoredX = (normalizedCameraPosition.x - 0.5f) * rect.width;
        float anchoredY = (normalizedCameraPosition.y - 0.5f) * rect.height;
        float halfViewportWidth = (m_CameraViewportRect.sizeDelta.x * 0.5f) + padding;
        float halfViewportHeight = (m_CameraViewportRect.sizeDelta.y * 0.5f) + padding;
        anchoredX = Mathf.Clamp(anchoredX, (-rect.width * 0.5f) + halfViewportWidth, (rect.width * 0.5f) - halfViewportWidth);
        anchoredY = Mathf.Clamp(anchoredY, (-rect.height * 0.5f) + halfViewportHeight, (rect.height * 0.5f) - halfViewportHeight);
        m_CameraViewportRect.anchoredPosition = new Vector2(anchoredX, anchoredY);
    }

    bool m_ViewportBorderReady;

    void EnsureViewportBorder()
    {
        if (m_ViewportBorderReady) return;
        m_ViewportBorderReady = true;
        var old = m_CameraViewportRect.GetComponent<Image>();
        var color = old != null ? old.color : Color.red;
        if (old != null) old.enabled = false;
        m_CameraViewportRect.SetAsLastSibling();
        AddEdge("Top", new Vector2(0, 1), Vector2.one, new Vector2(0, 1), new Vector2(0, 1.6f));
        AddEdge("Bottom", Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 1.6f));
        AddEdge("Left", Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(1.6f, 0));
        AddEdge("Right", new Vector2(1, 0), Vector2.one, new Vector2(1, 0), new Vector2(1.6f, 0));

        void AddEdge(string edge, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
        {
            var go = new GameObject(edge, typeof(RectTransform), typeof(Image));
            go.layer = m_CameraViewportRect.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(m_CameraViewportRect, false);
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot;
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color; image.raycastTarget = false;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        MoveCameraFromPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        MoveCameraFromPointer(eventData);
    }

    void MoveCameraFromPointer(PointerEventData eventData)
    {
        if (m_MinimapImage == null || m_FogOfWarManager == null || !m_FogOfWarManager.IsInitialized)
        {
            return;
        }

        if (m_CameraController == null)
        {
            return;
        }

        RectTransform minimapRect = m_MinimapImage.rectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(minimapRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
        {
            return;
        }

        Rect rect = minimapRect.rect;
        float normalizedX = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
        float normalizedY = Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y);
        Vector3 worldPosition = GetWorldPositionFromNormalized(new Vector2(normalizedX, normalizedY));
        m_CameraController.FocusWorldPosition(worldPosition);
        if (!eventData.dragging) CrownAudio.Play("Splash", .13f);
        UpdateCameraViewportRect();
    }

    Vector3 GetWorldPositionFromNormalized(Vector2 normalizedPosition)
    {
        BoundsInt bounds = m_FogOfWarManager.Bounds;
        float worldX = Mathf.Lerp(bounds.xMin, bounds.xMin + bounds.size.x, Mathf.Clamp01(normalizedPosition.x));
        float worldY = Mathf.Lerp(bounds.yMin, bounds.yMin + bounds.size.y, Mathf.Clamp01(normalizedPosition.y));
        float currentZ = m_MainCamera != null ? m_MainCamera.transform.position.z : -10f;
        return new Vector3(worldX, worldY, currentZ);
    }

    Color GetUnexploredColor()
    {
        return m_Settings != null ? m_Settings.UnexploredColor : Color.black;
    }

    Color GetExploredWaterColor()
    {
        return m_Settings != null ? m_Settings.ExploredWaterColor : new Color(0.08f, 0.18f, 0.32f, 1f);
    }

    Color GetVisibleWaterColor()
    {
        return m_Settings != null ? m_Settings.VisibleWaterColor : new Color(0.18f, 0.42f, 0.72f, 1f);
    }

    Color GetExploredGroundColor()
    {
        return m_Settings != null ? m_Settings.ExploredGroundColor : new Color(0.18f, 0.18f, 0.2f, 1f);
    }

    Color GetVisibleGroundColor()
    {
        return m_Settings != null ? m_Settings.VisibleGroundColor : new Color(0.55f, 0.6f, 0.45f, 1f);
    }

    Color GetUnwalkableColor()
    {
        return m_Settings != null ? m_Settings.UnwalkableColor : new Color(0.1f, 0.1f, 0.12f, 1f);
    }

    float GetViewportWidthScale()
    {
        return m_Settings != null ? m_Settings.ViewportWidthScale : 1f;
    }

    float GetViewportHeightScale()
    {
        return m_Settings != null ? m_Settings.ViewportHeightScale : 1f;
    }

    float GetViewportPadding()
    {
        return m_Settings != null ? m_Settings.ViewportPadding : 0f;
    }
}
