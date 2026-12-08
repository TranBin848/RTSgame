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

    [SerializeField] TilemapManager m_Map;
    [SerializeField] CameraController m_Camera;
    [SerializeField] FogOfWarManager m_Fog;
    [SerializeField] DayNightCycleManager m_Clock;
    [SerializeField] EnvironmentPresentationDefinition m_Palette;
    [SerializeField] Canvas m_FeedbackCanvas;
    [SerializeField] TownHall m_Hall;
    [SerializeField] EnemyUnit m_Skull, m_Gnoll;

    GameManager m_Game;
    SwarmGameBridge m_Bridge;
    bool m_Paint, m_Painting, m_UseGnoll;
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
        gameObject.AddComponent<WorldDepthPresentation>().Initialize(m_Game, m_Clock, m_Fog, camera,
            m_Palette, renderer, m_Map.transform, Array.Empty<SpriteRenderer>());
        gameObject.AddComponent<ActionFeedbackPresentation>().Initialize(m_Bridge, m_Game, m_Fog, camera,
            new ResearchService(m_Bridge), m_Palette, m_FeedbackCanvas, renderer);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) m_Paint = false;
        if (Input.GetKeyDown(KeyCode.Alpha2)) m_Paint = true;
        if (Input.GetKeyDown(KeyCode.Space)) ToggleEnemyAttack();
        var mouse = Input.mousePosition;
        bool overPanel = Panel.Contains(new Vector2(mouse.x, Screen.height - mouse.y) / PanelScale);
        m_Game.WorldInputBlocked = m_Paint || overPanel;

        if (!m_Paint || overPanel || !Application.isFocused || !Input.GetMouseButton(0)
            || !GameUtils.IsScreenPositionInBounds(mouse))
        {
            m_Painting = false;
            return;
        }

        Vector2 world = m_Camera.ViewCamera.ScreenToWorldPoint(mouse);
        if (Input.GetMouseButtonDown(0)) BeginStroke(world);
        else if (m_Painting) ContinueStroke(world);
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
        for (int i = 0; i < steps && m_Bridge.Simulation.AgentCount < EnemyLimit; i++)
        {
            m_LastSample += step;
            PaintAt(m_LastSample);
        }
    }

    void PaintAt(Vector2 point)
    {
        if (!m_Bridge.IsSceneBound || m_Bridge.Simulation.AgentCount >= EnemyLimit) return;
        var cell = m_Map.WalkableTilemap.WorldToCell(point);
        if (!m_Map.CanPlaceTiles(cell) || !m_StrokeCells.Add(cell) || m_Bridge.TryFindEnemy(point, .65f, out _)) return;
        m_Bridge.SpawnEnemy((m_UseGnoll ? m_Gnoll : m_Skull).gameObject, point);
    }

    void ToggleEnemyAttack() => m_Bridge.Simulation.EnemiesHoldPosition = !m_Bridge.Simulation.EnemiesHoldPosition;

    void ClearEnemies()
    {
        m_Painting = false;
        m_Bridge.Simulation.ResetSimulation();
        m_Bridge.Simulation.EnemiesHoldPosition = true;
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
    Rect Panel => new(Screen.width / PanelScale - 346, 14, 332, 251);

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
        GUI.Label(new Rect(14, 42, 304, 22),
            $"Town Hall  {health} HP     ·     Quái  {m_Bridge.Simulation.AgentCount}/{EnemyLimit}     ·     Chọn  {m_Game.SelectedUnits.Count}", m_Label);
        if (Button(14, 70, 147, "Chọn quân  [1]", !m_Paint)) m_Paint = false;
        if (Button(171, 70, 147, "Rải quái  [2]", m_Paint)) m_Paint = true;
        if (Button(14, 106, 147, "Skull", !m_UseGnoll)) m_UseGnoll = false;
        if (Button(171, 106, 147, "Gnoll", m_UseGnoll)) m_UseGnoll = true;
        bool holding = m_Bridge.Simulation.EnemiesHoldPosition;
        if (Button(14, 142, 304, holding ? "Cho quái tấn công  [Space]" : "Giữ quái đứng  [Space]", !holding))
            ToggleEnemyAttack();
        if (Button(14, 178, 147, "Dọn quái")) ClearEnemies();
        bool reset = Button(171, 178, 147, "Làm lại");
        GUI.Label(new Rect(14, 215, 304, 24),
            m_Paint ? "Giữ chuột trái và rê trên cỏ để rải quái." : "Kéo chọn quân. Bấm đất để đi, bấm quái để đánh.", m_Label);
        GUI.EndGroup();
        GUI.matrix = matrix;
        GUI.color = color;
        GUI.backgroundColor = background;
        if (reset) ResetArena();
    }

    bool Button(float x, float y, float width, string text, bool selected = false)
    {
        GUI.backgroundColor = selected ? new Color(.28f, .77f, .69f) : new Color(.36f, .48f, .67f);
        return GUI.Button(new Rect(x, y, width, 30), text, m_Button);
    }
}
