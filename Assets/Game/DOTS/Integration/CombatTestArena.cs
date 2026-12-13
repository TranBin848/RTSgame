using System;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-250)]
[RequireComponent(typeof(GameManager))]
public sealed class CombatTestArena : MonoBehaviour
{
    const float BrushSpacing = 1.25f;
    const int EnemyLimit = 256;
    const int ArmyLimit = 128;
    enum Tool { Select, Enemies, Allies }

    [SerializeField] TilemapManager m_Map;
    [SerializeField] CameraController m_Camera;
    [SerializeField] FogOfWarManager m_Fog;
    [SerializeField] DayNightCycleManager m_Clock;
    [SerializeField] EnvironmentPresentationDefinition m_Palette;
    [SerializeField] Canvas m_FeedbackCanvas;
    [SerializeField] TownHall m_Hall;
    [SerializeField] EnemyUnit m_Skull, m_Gnoll, m_EnemyLancer, m_Shaman, m_Minotaur;
    [SerializeField] GameObject m_Warrior, m_Archer, m_Lancer, m_Monk;

    GameManager m_Game;
    SwarmGameBridge m_Bridge;
    WorldDepthPresentation m_Depth;
    Tool m_Tool;
    int m_Ally;
    int m_Enemy;
    bool m_Painting;
    bool m_LightingApplied;
    float m_Hour = 12;
    float? m_BloomOverride;
    Vector2 m_LastSample;
    readonly HashSet<Vector3Int> m_StrokeCells = new();
    GUIStyle m_Title, m_Label, m_Button;

    void Awake()
    {
        m_Game = GetComponent<GameManager>();
        var camera = m_Camera.GetComponent<Camera>();
        m_Camera.Initialize(camera);
        m_Clock.InitializePresentation(m_Palette, camera);
        m_Clock.SnapshotFenced = true;
        m_Fog.Initialize(m_Game, m_Map);

        m_Bridge = GetComponent<SwarmGameBridge>();
        if (m_Bridge == null) m_Bridge = gameObject.AddComponent<SwarmGameBridge>();
        m_Bridge.Initialize(World.DefaultGameObjectInjectionWorld, m_Game, m_Map, m_Fog, m_Clock);
        m_Bridge.Simulation.EnemiesHoldPosition = true;
        m_Game.Initialize(m_Bridge, m_Map, m_Camera, m_Fog, m_Clock,
            new SceneResourceNodeLocator(m_Game.ResourceContainers),
            new SceneResourceDepotLocator(() => m_Game.GetPlayerStructures()));
    }

    void Start()
    {
        Physics2D.SyncTransforms();
        m_Bridge.BindScene();
        m_Game.BeginGameplay(false);
        var renderer = GetComponent<RTS.DOTS.SwarmInstancedRenderer>();
        var camera = m_Camera.ViewCamera;
        m_Depth = gameObject.AddComponent<WorldDepthPresentation>();
        m_Depth.Initialize(m_Game, m_Clock, m_Fog, camera,
            m_Palette, renderer, m_Map.transform, Array.Empty<SpriteRenderer>());
        gameObject.AddComponent<StructureNightLighting>().Initialize(m_Game, m_Clock, m_Fog, m_Map, camera, m_Palette, renderer);
        gameObject.AddComponent<ActionFeedbackPresentation>().Initialize(m_Bridge, m_Game, m_Fog, camera,
            new ResearchService(m_Bridge), m_Palette, m_FeedbackCanvas, renderer);
    }

    void Update()
    {
        if (!m_LightingApplied) RefreshLighting();
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetTool(Tool.Select);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetTool(Tool.Enemies);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetTool(Tool.Allies);
        if (Input.GetKeyDown(KeyCode.Space)) ToggleEnemyAttack();
        var mouse = Input.mousePosition;
        bool overPanel = Panel.Contains(new Vector2(mouse.x, Screen.height - mouse.y) / PanelScale);
        m_Game.WorldInputBlocked = m_Tool != Tool.Select || overPanel;

        if (m_Tool == Tool.Select && !overPanel && Application.isFocused && Input.GetMouseButtonDown(1))
            m_Game.IssueCombatOrder(mouse);

        if (m_Tool == Tool.Select || overPanel || !Application.isFocused || !Input.GetMouseButton(0)
            || !GameUtils.IsScreenPositionInBounds(mouse))
        {
            m_Painting = false;
            return;
        }

        Vector2 world = m_Camera.ViewCamera.ScreenToWorldPoint(mouse);
        if (Input.GetMouseButtonDown(0)) BeginStroke(world);
        else if (m_Painting) ContinueStroke(world);
    }

    void SetTool(Tool tool)
    {
        if (m_Tool == tool) return;
        m_Tool = tool;
        m_Painting = false;
        m_Game.ResetSelectionGesture();
    }

    void BeginStroke(Vector2 world)
    {
        m_StrokeCells.Clear();
        m_Painting = true;
        m_LastSample = world;
        PaintAt(world);
    }

    void ContinueStroke(Vector2 world)
    {
        Vector2 delta = world - m_LastSample;
        int steps = Mathf.FloorToInt(delta.magnitude / BrushSpacing);
        if (steps == 0) return;
        Vector2 step = delta.normalized * BrushSpacing;
        for (int i = 0; i < steps && HasBrushCapacity(); i++)
        {
            m_LastSample += step;
            PaintAt(m_LastSample);
        }
    }

    bool HasBrushCapacity() => m_Tool == Tool.Allies
        ? m_Game.GetFriendlyUnits(true).Count < ArmyLimit
        : m_Bridge.Simulation.AgentCount < EnemyLimit;

    void PaintAt(Vector2 point)
    {
        if (!m_Bridge.IsSceneBound || !HasBrushCapacity()) return;
        var cell = m_Map.WalkableTilemap.WorldToCell(point);
        if (!m_Map.CanPlaceTiles(cell) || !m_StrokeCells.Add(cell) || m_Bridge.TryFindEnemy(point, .65f, out _)) return;
        if (m_Tool == Tool.Allies)
        {
            var prefab = m_Ally switch { 1 => m_Archer, 2 => m_Lancer, 3 => m_Monk, _ => m_Warrior };
            var view = m_Bridge.SpawnGameplay(prefab, point, Quaternion.identity);
            if (view != null) m_Depth.RegisterSpawnedUnit(view.GetComponent<Unit>());
            return;
        }
        var enemy = m_Enemy switch
        {
            1 => m_Gnoll,
            2 => m_EnemyLancer,
            3 => m_Shaman,
            4 => m_Minotaur,
            _ => m_Skull
        };
        if (enemy != null) m_Bridge.SpawnEnemy(enemy.gameObject, point);
    }

    void ToggleEnemyAttack() => m_Bridge.Simulation.EnemiesHoldPosition = !m_Bridge.Simulation.EnemiesHoldPosition;

    void ClearEnemies()
    {
        m_Painting = false;
        m_Bridge.Simulation.ClearEnemyAgents();
        m_Bridge.Simulation.ClearProjectilesFromFaction(1);
        m_Bridge.Simulation.EnemiesHoldPosition = true;
    }

    void ClearArmy()
    {
        m_Painting = false;
        foreach (var unit in m_Game.GetFriendlyUnits(true).ToArray())
            if (unit != null) unit.DespawnToPool();
        m_Bridge.Simulation.ClearProjectilesFromFaction(0);
    }

    void SetPreviewHour(float hour)
    {
        m_Hour = Mathf.Clamp(hour, 0, 23.999f);
        m_BloomOverride = null;
        RefreshLighting();
    }

    void RefreshLighting()
    {
        var (phase, progress) = EnvironmentPresentationDefinition.PhaseAtHour(m_Hour);
        m_Clock.PreviewPhase(phase, progress, m_BloomOverride);
        m_LightingApplied = true;
    }

    void ResetArena()
    {
        var path = gameObject.scene.path;
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(path);
#endif
    }

    float PanelScale => Mathf.Clamp(Screen.height / 800f, .66f, 1.45f);
    Rect Panel => new(Screen.width / PanelScale - 370, 14, 356, 542);

    void OnGUI()
    {
        if (m_Bridge == null || !m_Bridge.IsSceneBound) return;
        if (m_Title == null)
        {
            m_Title = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold };
            m_Label = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            m_Button = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold };
            m_Title.normal.textColor = Color.white;
            m_Label.normal.textColor = new Color(.79f, .85f, .93f);
            m_Button.normal.textColor = m_Button.hover.textColor = m_Button.active.textColor = Color.white;
        }
        var matrix = GUI.matrix;
        var color = GUI.color;
        var background = GUI.backgroundColor;
        GUI.matrix = Matrix4x4.Scale(Vector3.one * PanelScale);
        Rect panel = Panel;
        GUI.color = new Color(.055f, .09f, .14f, .96f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = new Color(.34f, .8f, .72f);
        GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.BeginGroup(panel);
        GUI.Label(new Rect(14, 8, 304, 32), "Sân thử combat", m_Title);
        int health = m_Hall != null ? m_Hall.CurrentHealth : 0;
        GUI.Label(new Rect(14, 42, 328, 22),
            $"Hall {health} HP  ·  Quân {m_Game.GetFriendlyUnits(true).Count}/{ArmyLimit}  ·  Quái {m_Bridge.Simulation.AgentCount}/{EnemyLimit}", m_Label);
        if (Button(14, 70, 104, "Chọn quân [1]", m_Tool == Tool.Select)) SetTool(Tool.Select);
        if (Button(126, 70, 104, "Rải quái [2]", m_Tool == Tool.Enemies)) SetTool(Tool.Enemies);
        if (Button(238, 70, 104, "Rải quân [3]", m_Tool == Tool.Allies)) SetTool(Tool.Allies);
        if (m_Tool == Tool.Enemies)
        {
            if (Button(14, 106, 51, "Skull", m_Enemy == 0)) m_Enemy = 0;
            if (Button(69, 106, 51, "Gnoll", m_Enemy == 1)) m_Enemy = 1;
            if (m_EnemyLancer != null && Button(124, 106, 70, "Sentinel", m_Enemy == 2)) m_Enemy = 2;
            if (m_Shaman != null && Button(198, 106, 66, "Shaman", m_Enemy == 3)) m_Enemy = 3;
            if (m_Minotaur != null && Button(268, 106, 74, "Minotaur", m_Enemy == 4)) m_Enemy = 4;
        }
        else if (m_Tool == Tool.Allies)
        {
            if (Button(14, 106, 76, "Warrior", m_Ally == 0)) m_Ally = 0;
            if (Button(98, 106, 76, "Archer", m_Ally == 1)) m_Ally = 1;
            if (Button(182, 106, 76, "Lancer", m_Ally == 2)) m_Ally = 2;
            if (Button(266, 106, 76, "Monk", m_Ally == 3)) m_Ally = 3;
        }
        else GUI.Label(new Rect(14, 108, 328, 24), "Bấm quân để chọn. Kéo trái để chọn nhiều quân.", m_Label);
        bool holding = m_Bridge.Simulation.EnemiesHoldPosition;
        if (Button(14, 142, 328, holding ? "Cho quái tấn công  [Space]" : "Giữ quái đứng  [Space]", !holding))
            ToggleEnemyAttack();
        if (Button(14, 178, 104, "Dọn quái")) ClearEnemies();
        if (Button(126, 178, 104, "Dọn quân")) ClearArmy();
        bool reset = Button(238, 178, 104, "Làm lại");
        GUI.Label(new Rect(14, 214, 328, 24), m_Tool == Tool.Select
            ? "Bấm đất để đi. Bấm quái để đánh. Hỗ trợ chuột phải."
            : "Bấm để đặt một đơn vị hoặc giữ và rê để rải.", m_Label);
        DrawSelectionStats();
        DrawLightingControls();
        GUI.EndGroup();
        GUI.matrix = matrix;
        GUI.color = color;
        GUI.backgroundColor = background;
        if (reset) ResetArena();
    }

    void DrawLightingControls()
    {
        int minutes = Mathf.FloorToInt(m_Hour * 60);
        GUI.Label(new Rect(14, 377, 328, 24), $"Ánh sáng  ·  {minutes / 60:00}:{minutes % 60:00}", m_Label);
        float hour = GUI.HorizontalSlider(new Rect(14, 404, 328, 18), m_Hour, 0, 23.999f);
        if (!Mathf.Approximately(hour, m_Hour)) SetPreviewHour(hour);
        if (Button(14, 424, 76, "Sáng")) SetPreviewHour(7);
        if (Button(98, 424, 76, "Trưa")) SetPreviewHour(12);
        if (Button(182, 424, 76, "Chiều")) SetPreviewHour(18);
        if (Button(266, 424, 76, "Đêm")) SetPreviewHour(22);

        float bloom = m_BloomOverride ?? m_Palette.Evaluate(m_Clock.CurrentPhase, m_Clock.CurrentPhaseProgress).BloomIntensity;
        GUI.Label(new Rect(14, 457, 122, 22), $"Bloom  {bloom:0.00}", m_Label);
        float intensity = GUI.HorizontalSlider(new Rect(105, 463, 237, 18), bloom, 0, 3);
        if (!Mathf.Approximately(intensity, bloom))
        {
            m_BloomOverride = intensity;
            RefreshLighting();
        }
        if (Button(14, 490, 160, m_Depth.SpriteGlowEnabled ? "Glow sprite: Bật" : "Glow sprite: Tắt", m_Depth.SpriteGlowEnabled))
            m_Depth.SpriteGlowEnabled = !m_Depth.SpriteGlowEnabled;
        if (Button(182, 490, 160, "Bloom theo giờ", !m_BloomOverride.HasValue))
        {
            m_BloomOverride = null;
            RefreshLighting();
        }
    }

    void DrawSelectionStats()
    {
        var unit = m_Game.ActiveUnit;
        if (unit == null || !m_Bridge.Gameplay.TryGetActor(unit.DotsEntity, out var actor, out var body))
        {
            GUI.Label(new Rect(14, 250, 328, 26), "Chọn một quân để xem thông số.", m_Label);
            return;
        }

        string name = unit switch
        {
            LancerUnit => "Lancer",
            TownHall => "Town Hall",
            _ => actor.Kind == RTS.DOTS.GameplayKind.Soldier ? "Warrior" : actor.Kind.ToString()
        };
        GUI.Label(new Rect(14, 243, 328, 28), $"{name}  ·  Đang chọn {m_Game.SelectedUnits.Count}", m_Label);
        GUI.Label(new Rect(14, 272, 328, 22), $"HP  {Mathf.CeilToInt(body.Health)} / {unit.MaxHealth}  ·  {actor.State}", m_Label);
        GUI.Label(new Rect(14, 298, 328, 22), $"Sát thương  {actor.Damage}  ·  Tầm đánh  {actor.Range:0.##}", m_Label);
        GUI.Label(new Rect(14, 322, 328, 22), $"Tốc độ  {actor.Speed:0.##}  ·  Hồi đòn  {actor.Cooldown:0.0}s", m_Label);
        GUI.Label(new Rect(14, 346, 328, 22), $"Chu kỳ đánh  {actor.Interval:0.##}s  ·  Chuẩn bị  {actor.Delay:0.##}s", m_Label);
    }

    bool Button(float x, float y, float width, string text, bool selected = false)
    {
        GUI.backgroundColor = selected ? new Color(.28f, .77f, .69f) : new Color(.36f, .48f, .67f);
        return GUI.Button(new Rect(x, y, width, 30), text, m_Button);
    }
}
