using System;
using Unity.Entities;
using UnityEngine;

[DefaultExecutionOrder(-250)]
[DisallowMultipleComponent]
public sealed class GameSceneCompositionRoot : MonoBehaviour
{
    [SerializeField] GameManager m_Game;
    [SerializeField] TilemapManager m_Map;
    [SerializeField] ProceduralMapAuthoring m_Generator;
    [SerializeField] FogOfWarManager m_Fog;
    [SerializeField] DayNightCycleManager m_DayNight;
    [SerializeField] EnemyWaveManager m_Waves;
    [SerializeField] CameraController m_Camera;
    [SerializeField] EconomyResearchDefinition m_ResearchDefinition;
    [SerializeField] ResearchPanel m_ResearchPanel;
    [SerializeField] ResearchTreePanel m_ResearchTree;
    [SerializeField] ProceduralMapPresentation m_MapPresentation;
    [SerializeField] EnvironmentPresentationDefinition m_EnvironmentPresentation;
    [SerializeField] MinimapFogUI m_Minimap;
    [SerializeField] MatchSession m_Match;
    [Header("HUD visibility")]
    [SerializeField] bool m_ShowResearchButton;
    [SerializeField] bool m_ShowReportButton;
    [SerializeField] bool m_ShowExpansionHud;
    [SerializeField] bool m_ShowObjective;
    public IResearchService Research { get; private set; }
    public StructureNightLighting NightLighting { get; private set; }
    public DuskWarningPresentation DuskWarning { get; private set; }
    public GameplaySilhouetteShadows SilhouetteShadows { get; private set; }
    public WorldDepthPresentation DepthPresentation { get; private set; }
    public ActionFeedbackPresentation ActionFeedback { get; private set; }
    public MatchReportService Reports { get; private set; }
    public DawnReportPresentation DawnReport { get; private set; }
    public ExpansionCommandService Expansion { get; private set; }
    public ExpansionHud ExpansionView { get; private set; }
    public MatchCaptureService SaveCapture { get; private set; }
    internal TutorialDirector Guide { get; private set; }
    internal RivalDiplomacyView RivalDiplomacy { get; private set; }
    bool m_FinalizeLoad, m_RecoverLoad;
    SwarmGameBridge m_Bridge;
    SceneResourceNodeLocator m_Nodes;
    SceneResourceDepotLocator m_Depots;
    [SerializeField] bool m_SurvivalMode;
    [Tooltip("Start the two-rival playtest on the Four Frontiers map.")]
    [SerializeField] bool m_FourRivalsPreview;
    [Tooltip("Start the four-rival campaign on the Four Frontiers map.")]
    [SerializeField] bool m_FourRivalsCampaign;
    internal bool UsesSurvivalRules => m_SurvivalMode;
    bool m_Conquest;
    public bool IsInitialized { get; private set; }
    public bool IsReady { get; private set; }
    public string LastError { get; private set; }
    public double InitializeMilliseconds { get; private set; }
    public double BindMilliseconds { get; private set; }
    public double ReadyRealtime { get; private set; }

    void Awake()
    {
        ProceduralMapRuntime.BeginComposition();
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try { if (ProceduralMapRuntime.HasFailed) throw new InvalidOperationException(ProceduralMapRuntime.LastError); Initialize(); InitializeMilliseconds = timer.Elapsed.TotalMilliseconds; }
        catch (Exception error) { Fail(error); }
    }

    void Start()
    {
        if (!IsInitialized) return;
        try
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            m_Bridge.BindScene(skipSceneEnemies: m_Conquest);
            if (MatchLoadBootstrap.IsLoading)
            {
                var saved = MatchLoadBootstrap.Pending;
                m_Game.BeginGameplay(false);
                m_Bridge.RestoreSnapshot(saved, Resources.Load<SaveContentCatalog>("ProceduralSaveCatalog"), m_Generator);
                m_Waves.RestoreSavedSchedule(saved.Wave);
                Reports.RestoreSavedReports(saved.Reports);
                SaveCapture.LastAutosavedNight = saved.Reports.LastAutosavedNight;
                m_Fog.RestoreExplored(saved.Map.Explored);
                m_Camera.RestoreLoadedView(saved.View);
                Time.timeScale = 0; m_Bridge.Simulation.Paused = true;
                m_Game.SnapshotFenced = m_DayNight.SnapshotFenced = m_Waves.SnapshotFenced = true;
                m_Match.ShowLoadedPause(m_Camera);
                m_FinalizeLoad = true;
            }
            else { m_Waves.CaptureProceduralStartingRange(); m_Game.BeginGameplay(); m_Bridge.Simulation.Paused = KingdomLoading.Active; }
            if (m_Conquest) m_Waves.InitializeOutposts(DepthPresentation, m_Fog,
                m_Waves.Campaign ? null : Resources.Load<Texture2D>("OutpostRuins"), MatchLoadBootstrap.IsLoading);
            var sequence = Resources.Load<TutorialSequence>("FirstDay");
            if (m_Waves.Preview)
            {
                var diplomacy = Resources.Load<GameObject>("UI/RivalDiplomacy");
                if (!diplomacy) throw new InvalidOperationException("Missing rival diplomacy HUD prefab.");
                if (m_Waves.Campaign && !sequence) throw new InvalidOperationException("Missing rival arrival dialog style.");
                RivalDiplomacy = Instantiate(diplomacy, m_Minimap.GetComponentInParent<Canvas>(true).transform)
                    .GetComponent<RivalDiplomacyView>();
                RivalDiplomacy.Bind(m_Waves, m_Game, m_Match.Menu, SaveCapture, m_Camera, m_Fog, m_Bridge, sequence);
            }
            bool hasHall = m_Game.TryFindClosestTownHall(m_MapPresentation.StartPosition, out var townHall);
            m_MapPresentation.PaintTownHallPaving(hasHall ? townHall.SpriteRenderer.bounds.center : m_MapPresentation.StartPosition,
                hasHall ? m_Fog.StructureVisionMidpoint : 0);
            m_MapPresentation.InitializeBushDecor(m_Game);
            var progress = MatchLoadBootstrap.IsLoading ? MatchLoadBootstrap.Pending.TutorialStep
                : GameFlowMenu.GuideRequested ? "Town" : "";
            GameFlowMenu.GuideRequested = false;
            if (sequence && sequence.Steps.Length > 0)
            {
                Guide = gameObject.AddComponent<TutorialDirector>();
                Guide.Initialize(sequence, progress, m_Game, m_Camera, m_DayNight, m_Waves, m_Bridge, m_Generator.GeneratedResourceRoot, m_Fog,
                    m_Minimap.GetComponentInParent<Canvas>(true));
            }
            BindMilliseconds = timer.Elapsed.TotalMilliseconds;
            if (!m_FinalizeLoad) PublishReady();
        }
        catch (Exception error) { Fail(error); }
    }

    void PublishReady()
    {
        IsReady = true;
        ProceduralMapRuntime.CompleteComposition();
        ReadyRealtime = Time.realtimeSinceStartupAsDouble;
        KingdomLoading.Ready(this, m_Generator, m_Bridge.Simulation);
    }

    void Fail(Exception error)
    {
        LastError = error.Message;
        IsReady = false;
        ProceduralMapRuntime.FailComposition(LastError);
        var world = World.DefaultGameObjectInjectionWorld;
        if (world != null && world.IsCreated && world.GetExistingSystemManaged<RTS.DOTS.SwarmSimulationSystem>() is { } simulation)
            simulation.Paused = true;
        if (MatchLoadBootstrap.IsLoading) { m_RecoverLoad = true; Time.timeScale = 0; }
        Debug.LogError($"Scene composition failed: {error}", this);
    }

    public void Initialize()
    {
        if (IsInitialized) return;
        if (m_Game == null || m_Game.gameObject != gameObject || m_Map == null || m_Generator == null || m_Camera == null || m_Waves == null || m_DayNight == null)
            throw new InvalidOperationException("Scene root requires its local GameManager, map, generator, camera, day/night and waves.");
        if (!m_Generator.IsReady || m_Map.WalkableTilemap == null)
            throw new InvalidOperationException("Generated map must be ready before scene composition.");
        if (m_ResearchDefinition == null) throw new InvalidOperationException("Economy research definition is required.");
        if(m_MapPresentation==null||m_Minimap==null)throw new InvalidOperationException("Procedural map presentation and minimap references are required.");
        m_Conquest = MatchLoadBootstrap.IsLoading ? MatchLoadBootstrap.Pending.Wave.OutpostCount > 0 : !m_SurvivalMode;
        if (m_Conquest)
        {
            int regions = m_Generator.GeneratedMap.Layout.Regions.Length;
            bool campaign = MatchLoadBootstrap.IsLoading ? MatchLoadBootstrap.Pending.Wave.RivalCampaign
                : m_FourRivalsCampaign && !m_FourRivalsPreview;
            bool preview = campaign || (MatchLoadBootstrap.IsLoading
                ? FourRivalsPreview.IsPreviewLayout(regions, MatchLoadBootstrap.Pending.Wave.OutpostCount)
                : m_FourRivalsPreview);
            if (preview)
            {
                if (regions != FourRivalsPreview.RegionCount)
                    throw new InvalidOperationException("The Four Rivals preview needs the Four Frontiers map.");
                m_Waves.Campaign = campaign;
                m_Waves.Preview = FourRivalsPreview.Load(campaign);
            }
            if (!MatchLoadBootstrap.IsLoading) m_Generator.PrepareOutpostResources();
            m_DayNight.UseConquestClock();
        }
        m_DayNight.InitializePresentation(m_EnvironmentPresentation, m_Camera.GetComponent<Camera>());
        if (MatchLoadBootstrap.IsLoading) m_DayNight.RestoreSavedClock(MatchLoadBootstrap.Pending.Clock);
        var researchData = m_ResearchDefinition.ToCatalog();
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
            throw new InvalidOperationException("Scene composition requires a live ECS World.");
        m_Bridge = GetComponent<SwarmGameBridge>();
        if (m_Bridge == null) m_Bridge = gameObject.AddComponent<SwarmGameBridge>();
        m_Bridge.Initialize(world, m_Game, m_Map, m_Fog, m_DayNight);
        m_Bridge.Simulation.Paused = true;
        m_Bridge.Gameplay.ConfigureResearchCatalog(researchData, m_Conquest, strongholdShield: !m_Waves.Campaign,
            campaignPricing: m_Waves.Campaign);
        if (m_Match == null) throw new InvalidOperationException("Match session is required.");
        m_Match.Initialize(m_Bridge.Gameplay, m_DayNight, m_Game, showObjective: m_ShowObjective);
        Research = new ResearchService(m_Bridge);
        if (m_ResearchTree != null)
        {
            m_ResearchTree.Initialize(Research, m_Game, m_Camera, showLauncher: m_ShowResearchButton);
            m_Game.InitializeResearchTree(m_ResearchTree);
        }
        else if (m_ResearchPanel != null)
            foreach (var panel in m_ResearchPanel.GetComponentsInChildren<ResearchPanel>(true)) panel.Initialize(Research, m_Game);
        m_Nodes = new SceneResourceNodeLocator(m_Game.ResourceContainers);
        m_Depots = new SceneResourceDepotLocator(() => m_Game.GetPlayerStructures());
        m_Game.Initialize(m_Bridge, m_Map, m_Camera, m_Fog, m_DayNight, m_Nodes, m_Depots);
        foreach (var spawner in m_Generator.LegacySpawners) spawner.Initialize(m_Game, m_Map, m_Bridge);
        var tacticalPlan = Resources.Load<TacticalNightPlan>("ProceduralNightPlan");
        if (tacticalPlan == null) throw new InvalidOperationException("ProceduralNightPlan resource is required.");
        m_Waves.Conquest = m_Conquest;
        m_Waves.InitializeTacticalPlan(tacticalPlan);
        m_Waves.Initialize(m_Game, m_Map, m_DayNight, m_Bridge, m_Generator);
        m_Match.InitializeBestiary(m_Waves);
        m_MapPresentation.InitializeDaytimeClock(m_DayNight);
        m_MapPresentation.Initialize(m_Generator.GeneratedMap,m_Map,m_Generator.OriginCell,m_Fog);
        m_Generator.DecorateCoast(m_Camera);
        m_Minimap.InitializeLandmarks(m_MapPresentation);
        ComposePresentation(m_Game, m_Map, m_Fog, m_DayNight, m_Waves, m_Camera, m_Bridge, m_Generator);
        Reports = new MatchReportService(m_Bridge.Gameplay, m_DayNight, m_Fog);
        Expansion = new ExpansionCommandService(m_Bridge, m_Game, m_Fog, m_Generator, m_DayNight);
        m_Match.InitializeReports(Reports);
        NightLighting = m_MapPresentation.gameObject.AddComponent<StructureNightLighting>();
        NightLighting.Initialize(m_Game, m_DayNight, m_Fog, m_Map, m_Camera.GetComponent<Camera>(), m_EnvironmentPresentation, m_Bridge.GetComponent<RTS.DOTS.SwarmInstancedRenderer>());
        DepthPresentation = m_MapPresentation.gameObject.AddComponent<WorldDepthPresentation>();
        DepthPresentation.Initialize(m_Game, m_DayNight, m_Fog, m_Camera.GetComponent<Camera>(), m_EnvironmentPresentation, m_Bridge.GetComponent<RTS.DOTS.SwarmInstancedRenderer>(), m_Generator.GeneratedResourceRoot, m_MapPresentation.Decorations);
        SilhouetteShadows = m_MapPresentation.gameObject.AddComponent<GameplaySilhouetteShadows>();
        SilhouetteShadows.Initialize(m_EnvironmentPresentation.SilhouetteShadows, DepthPresentation, NightLighting,
            m_Bridge.GetComponent<RTS.DOTS.SwarmInstancedRenderer>(), m_DayNight, m_Fog, m_Camera.GetComponent<Camera>(), m_Map, m_Generator);
        var hud = m_Minimap.GetComponentInParent<Canvas>(true);
        if (hud == null) throw new InvalidOperationException("Procedural minimap requires a HUD Canvas.");
        var clockUi = hud.GetComponentInChildren<DayNightClockUI>(true);
        if (clockUi != null && System.Array.Exists(hud.GetComponentsInChildren<WaveProgressUI>(true),
            panel => panel.isActiveAndEnabled && panel.ShowsCycleClock))
            clockUi.HideDial();

        DuskWarning = hud.gameObject.AddComponent<DuskWarningPresentation>();
        DuskWarning.Initialize(m_DayNight, m_Waves, m_Generator, m_Fog, m_Camera.GetComponent<Camera>(), hud,
            hud.GetComponentInChildren<SharedActionBar>(true));
        ActionFeedback = m_MapPresentation.gameObject.AddComponent<ActionFeedbackPresentation>();
        ActionFeedback.Initialize(m_Bridge, m_Game, m_Fog, m_Camera.GetComponent<Camera>(), Research, m_EnvironmentPresentation, hud, m_Bridge.GetComponent<RTS.DOTS.SwarmInstancedRenderer>());
        DawnReport = m_MapPresentation.gameObject.AddComponent<DawnReportPresentation>();
        DawnReport.Initialize(Reports, hud, showLauncher: m_ShowReportButton,
            actionBar: hud.GetComponentInChildren<SharedActionBar>(true));
        ExpansionView = m_MapPresentation.gameObject.AddComponent<ExpansionHud>();
        ExpansionView.Initialize(Expansion, m_Game, m_Camera.GetComponent<Camera>(), hud, showHud: m_ShowExpansionHud);
        var saveContent = Resources.Load<SaveContentCatalog>("ProceduralSaveCatalog");
        SaveCapture = gameObject.AddComponent<MatchCaptureService>();
        SaveCapture.Initialize(this, m_Bridge, m_Generator, m_Map, m_Game, m_DayNight, m_Waves, m_Fog, m_Camera, Reports, saveContent);
        m_Match.InitializeSaveMenu(SaveCapture, Reports, saveContent, m_Camera);
        IsInitialized = true;
    }

    internal MatchPauseState CapturePauseState() => m_Match.CapturePauseState(m_Camera);

    void LateUpdate()
    {
        if (m_RecoverLoad)
        {
            m_RecoverLoad = false;
            MatchLoadBootstrap.Recover(LastError);
            return;
        }
        if (!m_FinalizeLoad) return;
        m_FinalizeLoad = false;
        try
        {
            if (MatchLoadBootstrap.IsRestoringCheckpoint) m_Match.RestorePauseState(m_Camera, MatchLoadBootstrap.PreviousPause);
            m_Game.SnapshotFenced = m_DayNight.SnapshotFenced = m_Waves.SnapshotFenced = false;
            MatchLoadBootstrap.Complete();
            PublishReady();
        }
        catch (Exception error) { Fail(error); }
    }


    public static void ComposePresentation(GameManager game, TilemapManager map, FogOfWarManager fog,
        DayNightCycleManager day, EnemyWaveManager waves, CameraController camera, SwarmGameBridge bridge, ProceduralMapAuthoring generator = null)
    {
        if (game == null || map == null || fog == null || day == null || waves == null || camera == null || bridge == null)
            throw new ArgumentException("Scene presentation dependencies are required.");
        var viewCamera = camera.GetComponent<Camera>();
        if (viewCamera == null) viewCamera = Camera.main;
        if (viewCamera == null) throw new InvalidOperationException("Scene presentation requires a camera.");
        camera.Initialize(viewCamera);
        fog.Initialize(game, map);
        foreach (var sceneRoot in game.gameObject.scene.GetRootGameObjects())
        {
            foreach (var affectable in sceneRoot.GetComponentsInChildren<FogOfWarAffectable>(true)) affectable.Initialize(fog);
            foreach (var view in sceneRoot.GetComponentsInChildren<MonoBehaviour>(true))
                switch (view)
                {
                    case DayCounterUI ui: ui.Initialize(day); break;
                    case DayNightClockUI ui: ui.Initialize(day); break;
                    case WaveProgressUI ui: ui.Initialize(waves, day); break;
                    case SelectedUnitsInfoPanelUI ui: ui.Initialize(game); break;
                    case ResourceRequirementsDisplay ui: ui.Initialize(game); break;
                    case IdleWorkerPanelUI ui: ui.Initialize(game, camera); break;
                    case MinimapFogUI ui: ui.Initialize(fog, map, camera, viewCamera, bridge); break;
                    case CursorManager cursor: cursor.Initialize(game, bridge, viewCamera); break;
                    case GameFlowMenu menu: menu.InitializeResearchTree(game.ResearchTree); break;
                }
        }
    }

    void OnDestroy()
    {
        Reports?.Dispose();
        Expansion?.Dispose();
        IsReady = false;
        m_Nodes?.ClearCache();
        ProceduralMapRuntime.EndComposition();
    }
}
