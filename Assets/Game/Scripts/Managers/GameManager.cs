using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour, IPlayerResourceWallet
{
    static readonly ProfilerMarker ActionQueueCompleteMarker = new("RTS.ActionQueueComplete");
    [Header("UI")]
    [SerializeField] private PointToClick m_PointToClickPrefab;
    [SerializeField] private SharedActionBar m_SharedActionBar;
    [SerializeField] private TextPopupController m_TextPopupController;
    [SerializeField] private ResourcesDataUI m_ResourcesDataUI;
    [SerializeField] private DayNightCycleManager m_DayNightCycleManager;
    [SerializeField] private FogOfWarManager m_FogOfWarManager;
    [Header("Selection")]
    [SerializeField] private SelectionSettingsDefinition m_SelectionSettings;

    [Header("Resources")]
    [SerializeField] private Transform m_TreeContainer;
    [SerializeField] private Transform m_GoldStoneContainer;
    [SerializeField] private Transform m_SheepContainer;
    private PlacementProcess m_PlacementProcess;
    [SerializeField, Range(2, 8)] private int m_PlacementGridRadius = 5;
    private int m_Gold = 0;
    private int m_Wood = 0;
    private int m_Meat = 0;
    private SwarmGameBridge m_Bridge;
    private TilemapManager m_Map;
    private GameSceneCompositionRoot m_Composition;
    private bool m_HasStartedGameplay;
    public bool SnapshotFenced { get; set; }
    internal bool WorldInputBlocked { get; set; }
    internal bool TutorialReading { get; set; }
    public bool IsInitialized { get; private set; }
    public Transform[] ResourceContainers => new[] { m_TreeContainer, m_GoldStoneContainer, m_SheepContainer };
    public void Initialize(SwarmGameBridge bridge, TilemapManager map, CameraController camera,
        FogOfWarManager fog, DayNightCycleManager dayNight, IResourceNodeLocator nodes, IResourceDepotLocator depots)
    {
        if (bridge == null || !bridge.IsInitialized || map == null || camera == null || nodes == null || depots == null)
            throw new System.ArgumentException("GameManager requires an initialized bridge, map, camera and resource locators.");
        if (IsInitialized)
        {
            if (m_Bridge != bridge || m_Map != map || m_CameraController != camera || m_FogOfWarManager != fog
                || m_DayNightCycleManager != dayNight || m_ResourceNodeLocator != nodes || m_ResourceDepotLocator != depots)
                throw new System.InvalidOperationException("GameManager already has different dependencies.");
            return;
        }
        m_Bridge = bridge; m_Map = map; m_CameraController = camera;
        m_FogOfWarManager = fog; m_DayNightCycleManager = dayNight;
        m_ResourceNodeLocator = nodes; m_ResourceDepotLocator = depots;
        IsInitialized = true;
    }
    public int Gold => m_Bridge?.Gameplay != null ? m_Bridge.Gameplay.Wallet.Gold : m_Gold;
    public int Wood => m_Bridge?.Gameplay != null ? m_Bridge.Gameplay.Wallet.Wood : m_Wood;
    public int Meat => m_Bridge?.Gameplay != null ? m_Bridge.Gameplay.Wallet.Meat : m_Meat;
    Camera ViewCamera => m_CameraController != null ? m_CameraController.ViewCamera : null;
    Vector2 m_PlacementTouchStart;
#if UNITY_WEBGL && !UNITY_EDITOR
    GameUtils.WorldTap m_WebSelectionTap, m_WebPlacementTap;
#endif
    public bool IsPlacingStructure => m_PlacementProcess != null;
    public Unit ActiveUnit;
    public IReadOnlyList<Unit> SelectedUnits => m_SelectedUnits;
    private List<Unit> m_PlayerUnits = new();
    private List<Unit> m_EnemyUnits = new();
    private List<StructureUnit> m_PlayerStructures = new();
    sealed class CommandProgress
    {
        public ActionSO Action;
        public Unit Owner;
        public float Progress;
    }
    readonly Dictionary<string, CommandProgress> m_CommandProgress = new();
    readonly List<string> m_RemovedCommands = new();
    int m_NextCommandId;
    private readonly List<Unit> m_SelectedUnits = new();
    private CameraController m_CameraController;
    private IResourceNodeLocator m_ResourceNodeLocator;
    private IResourceDepotLocator m_ResourceDepotLocator;
    public bool HasActiveUnit => ActiveUnit != null;

    public bool TrySpawnProjectile(Projectile prefab, Unit owner, Unit target, int damage, Vector3 position)
    {
        if (prefab == null || owner == null || target == null || damage <= 0
            || !owner.isActiveAndEnabled || !target.isActiveAndEnabled || !owner.IsTargetable || !target.IsTargetable
            || owner.gameObject.scene != gameObject.scene || target.gameObject.scene != gameObject.scene
            || ProceduralMapRuntime.IsCompositionBlocked || Time.timeScale <= 0) return false;
        if (m_Bridge != null) return m_Bridge.TrySpawnProjectile(owner, target, damage, position, prefab);
        // A missing DOTS dependency must not start a second, legacy damage writer.
        if (owner.IsDotsControlled || target.IsDotsControlled) return false;
        var projectile = RuntimeObjectPool.Spawn(prefab, position, Quaternion.identity, gameObject.scene);
        projectile.Initialize(owner, target, damage, position);
        return true;
    }

    public UnityAction<IReadOnlyList<Unit>> OnSelectionChanged = delegate { };
    private bool m_IsSelectionPointerDown;
    private bool m_IsSelectionDragging;
    private Vector2 m_SelectionStartScreenPosition;
    private Vector2 m_SelectionCurrentScreenPosition;
    private float m_SelectionPointerDownTime;
    private Texture2D m_SelectionTexture;

    void Awake()
    {
        m_Composition = GetComponent<GameSceneCompositionRoot>();
        m_SelectionTexture = new Texture2D(1, 1);
        m_SelectionTexture.SetPixel(0, 0, Color.white);
        m_SelectionTexture.Apply();
    }

    void Start()
    {
        if (m_Composition != null) return;
        if (!IsInitialized) throw new System.InvalidOperationException("Initialize gameplay from scene composition before Start.");
        BeginGameplay();
    }

    internal bool CanUseSharedBar => !TutorialReading && IsInitialized && !SnapshotFenced && !IsMatchOver && Time.timeScale > 0
        && (m_Composition == null || m_Composition.IsReady) && ResearchTree?.BlocksGameplayInput != true;

    public void BeginGameplay(bool grantStartingResources = true)
    {
        if (m_HasStartedGameplay) return;
        if (m_Composition != null && (!IsInitialized || m_Bridge == null || !m_Bridge.IsSceneBound))
            throw new System.InvalidOperationException("Gameplay must begin after scene dependencies and actors are bound.");
        m_SharedActionBar?.Bind(this);
        CrownAudio.Attach(gameObject, m_DayNightCycleManager, ViewCamera);
        if (grantStartingResources) AddResources(100, 100, 100);
        if (m_DayNightCycleManager != null)
            m_DayNightCycleManager.OnPhaseChanged += HandleDayNightPhaseChanged;
        m_HasStartedGameplay = true;
    }
    public void RestoreLoadedSelection(IEnumerable<Unit> units) { SetSelectedUnits(new List<Unit>(units)); }
    void OnDestroy()
    {
        m_PlacementProcess?.CleanUp();
        if (m_DayNightCycleManager != null)
        {
            m_DayNightCycleManager.OnPhaseChanged -= HandleDayNightPhaseChanged;
        }
    }
    [SerializeField] private GameObject m_HUDCanvas;

    public bool IsMatchOver => m_Bridge != null && m_Bridge.Gameplay.IsMatchOver;
    public ResearchTreePanel ResearchTree { get; private set; }
    public void InitializeResearchTree(ResearchTreePanel tree)
    {
        if (tree == null || tree.gameObject.scene != gameObject.scene) throw new System.ArgumentException("Research tree must belong to this scene.");
        if (ResearchTree != null && ResearchTree != tree) throw new System.InvalidOperationException("Research tree already assigned.");
        ResearchTree = tree;
    }
    public void ResetSelectionGesture()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        m_WebSelectionTap = default;
#endif
        m_IsSelectionPointerDown = false;
        m_IsSelectionDragging = false;
    }

    void Update()
    {
        if (KingdomLoading.Active || SnapshotFenced || TutorialReading) return;
        if (IsMatchOver || (m_Composition != null && !m_Composition.IsReady) || ResearchTree?.BlocksGameplayInput == true) return;
        if (Input.GetKeyDown(KeyCode.F1))
        {
            ToggleHUD();
        }

        if (m_PlacementProcess != null) return;
        HandleSelectionCancelInput();
        if (WorldInputBlocked)
        {
            ResetSelectionGesture();
            return;
        }
        if (Input.GetKeyDown(KeyCode.H) && Time.timeScale > 0 && ViewCamera != null
            && TryFindClosestTownHall(ViewCamera.transform.position, out var home))
            m_CameraController.FocusWorldPosition(home.transform.position);
        UpdateSelectionInput();
    }

    void LateUpdate()
    {
        if (TutorialReading || m_PlacementProcess == null || SnapshotFenced || IsMatchOver
            || (m_Composition != null && !m_Composition.IsReady) || ResearchTree?.BlocksGameplayInput == true)
            return;

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            CancelBuildProcess();
            return;
        }

        m_PlacementProcess.Update(ViewCamera);
        if (GameUtils.TryGetShortClickPosition(ref m_PlacementTouchStart, out Vector2 inputPosition))
            TryPlaceCurrentBuild(inputPosition);
    }
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Input.touchCount > 0)
        {
            if (m_WebPlacementTap.Read(out var tap)) TryPlaceCurrentBuild(tap);
            return;
        }
        m_WebPlacementTap = default;
#endif

    private void ToggleHUD()
    {
        if (m_HUDCanvas != null)
        {
            m_HUDCanvas.SetActive(!m_HUDCanvas.activeSelf);
        }
    }
    public void RegisterUnit(Unit unit)
    {
        if (m_Composition != null && !IsInitialized) return;
        m_Bridge?.Register(unit);
        if (m_PlayerUnits.Contains(unit) || m_PlayerStructures.Contains(unit as StructureUnit) || m_EnemyUnits.Contains(unit)) return;
        if (unit is WorkerUnit worker)
        {
            worker.Inject(m_ResourceNodeLocator, m_ResourceDepotLocator, this);
        }

        if (unit.IsPlayer)
        {
            if (unit.IsBuilding)
            {
                m_PlayerStructures.Add((StructureUnit)unit);
            }
            else
            {
                m_PlayerUnits.Add(unit);
            }

            if (unit is WorkerUnit workerUnit
                && m_DayNightCycleManager != null
                && m_DayNightCycleManager.CurrentPhase == DayNightPhase.Night)
            {
                RecallAtNight(workerUnit);
            }
        }
        else
        {
            m_EnemyUnits.Add(unit);
        }
        //Debug.Log($"Registered {(unit.IsPlayer ? "Player" : "Enemy")} Unit: {unit.name}");
    }
    public void UnregisterUnit(Unit unit)
    {
        m_Bridge?.Unregister(unit);
        foreach (var entry in m_CommandProgress)
            if (entry.Value.Owner == unit) m_RemovedCommands.Add(entry.Key);
        foreach (string id in m_RemovedCommands) m_CommandProgress.Remove(id);
        m_RemovedCommands.Clear();
        if (unit.IsPlayer)
        {
            if (m_PlacementProcess != null)
            {
                CancelBuildProcess();
            }
            if (ActiveUnit == unit)
            {
                DeselectUnit(unit);
                ActiveUnit = null;
            }
            else
            {
                DeselectUnit(unit);
            }
            unit.StopMovement();
            if (unit.IsBuilding)
            {
                m_PlayerStructures.Remove((StructureUnit)unit);
            }
            else
            {
                m_PlayerUnits.Remove(unit);
            }

        }
        else
        {
            m_EnemyUnits.Remove(unit);
        }
    }
    public void AddResources(int gold, int wood, int meat)
    {
        if (m_Bridge?.Gameplay != null)
        { m_Bridge.Gameplay.AddResources(wood, gold, meat); RefreshDotsWallet(m_Bridge.Gameplay.Wallet); return; }
        m_Gold += gold;
        m_Wood += wood;
        m_Meat += meat; // Assuming you have a similar variable for meat

        m_ResourcesDataUI.UpdateResourcesData(m_Gold, m_Wood, m_Meat);
    }

    public void RefreshDotsWallet(RTS.DOTS.PlayerWallet wallet, bool resetPresentation = false)
    {
        if (!resetPresentation && wallet.Gold == m_Gold && wallet.Wood == m_Wood && wallet.Meat == m_Meat) return;
        m_Gold = wallet.Gold; m_Wood = wallet.Wood; m_Meat = wallet.Meat;
        m_ResourcesDataUI?.UpdateResourcesData(m_Gold, m_Wood, m_Meat, resetPresentation);
    }

    public void AddResource(ResourceType resourceType, int amount)
    {
        switch (resourceType)
        {
            case ResourceType.Gold:
                AddResources(amount, 0, 0);
                break;
            case ResourceType.Wood:
                AddResources(0, amount, 0);
                break;
            case ResourceType.Meat:
                AddResources(0, 0, amount);
                break;
        }
    }

    public void ShowTextPopup(string text, Color color, Vector3 position, float sizeScale = 1f)
    {
        m_TextPopupController.Spam(text, color, position, sizeScale);
    }

    internal bool TryResolveProductionExit(Vector3 requested, out Vector3 position)
    {
        position = requested;
        return m_Map != null && m_Map.TryResolveWalkableDestination(requested, out position);
    }

    internal bool IsProductionExitFree(Vector3 position, Unit spawned)
    {
        foreach (var unit in m_PlayerUnits)
            if (unit != null && unit != spawned && unit.isActiveAndEnabled && unit.CurrentState != UnitState.Dead
                && (unit.transform.position - position).sqrMagnitude < 1.44f) return false;
        return true;
    }

    internal bool IsNight => m_DayNightCycleManager != null && m_DayNightCycleManager.CurrentPhase == DayNightPhase.Night;

    internal void PrepareSpawnPresentation(Unit unit) => m_Composition?.DepthPresentation?.RegisterSpawnedUnit(unit);

    public void ShowAmountPopup(int amount, Color color, Vector3 position, Vector3 sourcePosition, Unit source,
        float sizeScale = 1f)
    {
        m_TextPopupController.ShowAmount(amount, color, position, sourcePosition,
            source != null && source.isTargeted, ViewCamera, m_FogOfWarManager, sizeScale: sizeScale);
    }

    internal void UpdateGatherers(Sprite portrait, int gold, int wood, int meat) =>
        m_ResourcesDataUI?.UpdateGatherers(portrait, gold, wood, meat);

    internal void ShowDeposit(StructureUnit depot, int amount, ResourceType resource)
    {
        if (depot is TownHall hall) hall.PlayDeposit();
        if (!GameFlowMenu.GatherNumbers || !m_TextPopupController) return;
        var point = depot.transform.position;
        if (depot.SpriteRenderer && depot.SpriteRenderer.sprite)
        {
            var bounds = depot.SpriteRenderer.bounds;
            float lane = resource == ResourceType.Gold ? -.38f : resource == ResourceType.Meat ? .38f : 0;
            point = bounds.center + Vector3.right * (lane * bounds.size.x);
            point.y = Mathf.Lerp(bounds.min.y, bounds.max.y, .56f);
        }
        m_TextPopupController.ShowAmount(amount, new Color32(255, 235, 155, 255), point,
            depot.transform.position, true, ViewCamera, m_FogOfWarManager, showPlus: true,
            sizeScale: .86f, icon: m_ResourcesDataUI?.Icon(resource));
    }

    public void ShowGatherPopup(int amount, ResourceType resource, Vector3 position, Unit worker)
    {
        if (!GameFlowMenu.GatherNumbers || amount <= 0) return;
        Color color;
        switch (resource)
        {
            case ResourceType.Wood: color = new Color32(185, 224, 132, 255); break;
            case ResourceType.Gold: color = new Color32(255, 210, 100, 255); break;
            case ResourceType.Meat: color = new Color32(255, 151, 142, 255); break;
            default: return;
        }
        // Use the worker's visible cell for this feedback. The number still rises from the resource.
        var visiblePosition = worker != null ? worker.transform.position : position;
        m_TextPopupController.ShowAmount(amount, color, position + Vector3.up * 0.50f, visiblePosition,
            worker != null && worker.isTargeted, ViewCamera, m_FogOfWarManager, showPlus: true);
    }

    public string EnqueueActionUI(ActionSO action, Unit owner = null)
    {
        if (action == null) return string.Empty;
        string id = $"command_{m_NextCommandId++}";
        m_CommandProgress.Add(id, new CommandProgress { Action = action, Owner = owner });
        return id;
    }

    public void UpdateActionUIProgress(string queueId, float normalizedProgress)
    {
        if (queueId != null && m_CommandProgress.TryGetValue(queueId, out var entry))
            entry.Progress = Mathf.Clamp01(normalizedProgress);
    }

    public void CompleteActionUI(string queueId)
    {
        using var sample = ActionQueueCompleteMarker.Auto();
        if (queueId != null) m_CommandProgress.Remove(queueId);
    }

    public bool TryGetCommandProgress(ActionSO action, out float progress)
    {
        bool found = false;
        progress = 0;
        foreach (var entry in m_CommandProgress.Values)
        {
            if (entry.Action != action || entry.Owner == null || !entry.Owner.isActiveAndEnabled
                || entry.Owner.CurrentState == UnitState.Dead) continue;
            found = true;
            progress = Mathf.Max(progress, entry.Progress);
        }
        return found;
    }

    public bool IsConstructionBusy(BuildActionSo action)
    {
        if (action == null) return false;
        foreach (var structure in m_PlayerStructures)
            if (structure != null && structure.isActiveAndEnabled && structure.CurrentState != UnitState.Dead
                && structure.ConstructionAction != null
                && structure.ConstructionAction.StructureUnitPrefab == action.StructureUnitPrefab)
                return true;
        return false;
    }

    public (int Gold, int Wood) QuoteConstruction(BuildActionSo action)
    {
        if (m_Bridge?.Gameplay?.UsesCampaignPricing != true) return (action.GoldCost, action.WoodCost);
        string definition = action.StructureUnitPrefab.GetComponent<SaveDefinitionTag>()?.DefinitionId;
        int count = 0;
        foreach (var structure in m_PlayerStructures)
        {
            if (!structure || !structure.isActiveAndEnabled || structure.CurrentState == UnitState.Dead
                || structure.CurrentHealth <= 0) continue;
            if (definition != null && structure.GetComponent<SaveDefinitionTag>()?.DefinitionId == definition) count++;
        }
        double factor = System.Math.Pow(action.StructureUnitPrefab is TowerUnit ? 1.5 : 1.35, count)
            * m_Bridge.Gameplay.RegionalBuildFactor;
        int Price(int cost) => cost == 0 ? 0 : (int)System.Math.Min(int.MaxValue,
            System.Math.Round(cost * factor, System.MidpointRounding.AwayFromZero));
        return (Price(action.GoldCost), Price(action.WoodCost));
    }
    public Unit FindClosetUnit(Vector3 originPosition, float maxDistance, bool isPlayer)
    {
        List<Unit> units = isPlayer ? m_PlayerUnits : m_EnemyUnits;
        float maxDistanceSqr = maxDistance * maxDistance;
        Unit closestUnit = null;
        float closestDistanceSqr = float.MaxValue;

        foreach (var unit in units)
        {
            if (unit == null || !unit.IsTargetable)
            {
                continue;
            }
            float distance = (unit.transform.position - originPosition).sqrMagnitude;
            //Debug.Log($"Checking unit {unit.name} at distance {Mathf.Sqrt(distance)} (sqr: {distance}) against max distance {maxDistance} (sqr: {maxDistanceSqr})");
            if (distance <= maxDistanceSqr && distance <= closestDistanceSqr)
            {
                closestDistanceSqr = distance;
                closestUnit = unit;
            }
        }
        return closestUnit;
    }
    public List<Unit> GetFriendlyUnits(bool isPlayer)
    {
        return isPlayer ? m_PlayerUnits : m_EnemyUnits;
    }

    public IReadOnlyList<StructureUnit> GetPlayerStructures()
    {
        return m_PlayerStructures;
    }

    public List<WorkerUnit> GetIdleWorkers()
    {
        var idleWorkers = new List<WorkerUnit>();
        foreach (var unit in m_PlayerUnits)
        {
            if (unit is WorkerUnit worker && worker.IsIdleWorker)
            {
                idleWorkers.Add(worker);
            }
        }

        return idleWorkers;
    }

    public bool TryFindClosestTownHall(Vector3 originPosition, out TownHall townHall)
    {
        townHall = null;
        float closestDistanceSqr = float.MaxValue;

        foreach (var structure in m_PlayerStructures)
        {
            if (structure == null || structure.CurrentState == UnitState.Dead)
            {
                continue;
            }

            if (structure is not TownHall currentTownHall)
            {
                continue;
            }

            float distanceSqr = (currentTownHall.transform.position - originPosition).sqrMagnitude;
            if (distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr = distanceSqr;
                townHall = currentTownHall;
            }
        }

        return townHall != null;
    }

    public bool CanBuild(BuildActionSo action) => !IsMatchOver && action != null && action.StructureUnitPrefab != null
        && (m_Bridge?.Gameplay?.UsesCampaignPricing == true || !IsConstructionBusy(action))
        && (m_Bridge == null || m_Bridge.CanUsePrefab(action.StructureUnitPrefab.gameObject));
    public bool CanTrainArchers => !IsMatchOver && (m_Bridge == null || m_Bridge.Gameplay.CanUseArchery);
    public void StartBuildProcess(BuildActionSo buildAction)
    {
        if (IsMatchOver || (m_Composition != null && !m_Composition.IsReady)) return;
        if (!CanBuild(buildAction))
        {
            ShowTextPopup(IsConstructionBusy(buildAction) ? "Already building this structure" : "Research required",
                Color.red, ActiveUnit != null ? ActiveUnit.transform.position : Vector3.zero);
            return;
        }
        if (m_PlacementProcess != null)
        {
            return;
        }
        var tilemapManager = m_Map;
        Vector3 startPosition = ActiveUnit != null ? ActiveUnit.transform.position + Vector3.right : Vector3.zero;
        m_PlacementProcess = new PlacementProcess(buildAction, tilemapManager, startPosition,
            m_FogOfWarManager, m_PlacementGridRadius, this);
        m_PlacementProcess.ShowPlacementOutline();
    }
    readonly List<RaycastHit2D> m_OverlappingTargets = new();

    internal RaycastHit2D PickWorldTarget(Vector2 point)
    {
        var first = Physics2D.Raycast(point, Vector2.zero);
        if (first.collider == null || first.collider.GetComponentInParent<Tree>() == null) return first;

        var filter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };
        filter.SetLayerMask(Physics2D.DefaultRaycastLayers);
        Physics2D.Raycast(point, Vector2.zero, filter, m_OverlappingTargets);
        foreach (var hit in m_OverlappingTargets)
        {
            var sheep = hit.collider.GetComponentInParent<SheepUnit>();
            if (sheep != null && (m_FogOfWarManager == null || m_FogOfWarManager.IsWorldPositionVisible(sheep.transform.position)))
                return hit;
        }
        return first;
    }

    void DetectClick(Vector2 inputPosition)
    {
        if (ViewCamera == null || GameUtils.iSPointOverUIElelement() || !GameUtils.IsScreenPositionInBounds(inputPosition))
        {
            return;
        }

        Vector2 worldPoint = ViewCamera.ScreenToWorldPoint(inputPosition);
        RaycastHit2D hit = PickWorldTarget(worldPoint);
        bool isExploredPoint = m_FogOfWarManager == null || m_FogOfWarManager.IsWorldPositionExplored(worldPoint);

        if (isExploredPoint && TryGetClickedResourceNode(hit, out var resourceNode))
        {
            if (resourceNode is Component target)
            {
                var art = target.GetComponentInChildren<SpriteRenderer>();
                if (art != null)
                {
                    if (!art.TryGetComponent<SpriteHitFlash>(out var flash)) flash = art.gameObject.AddComponent<SpriteHitFlash>();
                    flash.PlaySelection();
                }
            }
            bool hasWorker = false;
            foreach (var selectedUnit in m_SelectedUnits)
            {
                if (selectedUnit is WorkerUnit worker)
                {
                    worker.TryAssignResourceNode(resourceNode);
                    hasWorker = true;
                }
            }

            if (hasWorker || resourceNode is ResourceNodeBase || resourceNode is SheepUnit { CurrentState: UnitState.Dead }) return;
        }

        if (isExploredPoint && (!HasClickedOnUnit(hit, out var legacyClicked) || !legacyClicked.IsPlayer)
            && TryOrderDotsAttack(worldPoint)) return;

        if (isExploredPoint && HasClickedOnUnit(hit, out var unit))
        {
            if (unit.IsPlayer)
            {
                handleClickOnPlayerUnit(unit);
            }
            else
            {
                handleClickOnEnemyUnit(unit);
            }
        }
        else
        {
            handleClickOnGround(worldPoint);
        }
    }

    internal void IssueCombatOrder(Vector2 screenPoint)
    {
        if (TutorialReading || ViewCamera == null || WorldInputBlocked || SnapshotFenced || IsMatchOver || m_SelectedUnits.Count == 0
            || !GameUtils.IsScreenPositionInBounds(screenPoint)) return;
        Vector2 worldPoint = ViewCamera.ScreenToWorldPoint(screenPoint);
        if (!TryOrderDotsAttack(worldPoint)) handleClickOnGround(worldPoint);
    }

    bool TryOrderDotsAttack(Vector2 worldPoint)
    {
        if (m_Bridge == null || !m_Bridge.TryFindEnemy(worldPoint, 0.65f, out var enemy)) return false;
        int entryDay = m_Bridge.Outposts?.NeutralRivalEntryDay(enemy) ?? 0;
        if (entryDay > 0)
        {
            ShowTextPopup($"This rival enters the war on Day {entryDay}", Color.yellow, worldPoint);
            return true;
        }
        if (m_Bridge.Outposts?.IsProtectedStronghold(enemy) == true)
        {
            var progress = m_Bridge.Gameplay.ConquestResearch;
            string shield = progress.StrongholdSupplyProtected
                ? "Destroy the Relic Shrine to lower the shield"
                : progress.CampaignResearchRequired
                ? $"Reach Siege II: {progress.Completed}/{RTS.DOTS.ConquestResearchProgress.CampaignStrongholdTechnologies} technologies"
                : $"Stronghold shield: research {RTS.DOTS.ConquestResearchProgress.StrongholdTechnologies} technologies including 1 synergy";
            ShowTextPopup(shield, Color.cyan, worldPoint);
            return true;
        }
        string rival = m_Bridge.Outposts?.NeutralRivalName(enemy);
        if (rival != null)
            ShowTextPopup($"Attacking will start a war with {rival}", Color.yellow, worldPoint);
        else if (m_Bridge.Outposts?.SupplyTargetName(enemy) is string supply)
            ShowTextPopup(supply, Color.yellow, worldPoint);
        foreach (var selected in m_SelectedUnits)
            if (selected != null && selected.IsSelectable) selected.SetDotsTarget(enemy);
        CrownAudio.Play("Attack");
        DisplayClickEffect(worldPoint);
        return true;
    }

    bool TryGetClickedResourceNode(RaycastHit2D hit, out IResourceNode resourceNode)
    {
        resourceNode = null;
        return m_ResourceNodeLocator != null && m_ResourceNodeLocator.TryGetNodeFromHit(hit, out resourceNode);
    }

    bool HasClickedOnUnit(RaycastHit2D hit, out Unit unit)
    {
        if (hit.collider != null && hit.collider.TryGetComponent<Unit>(out var clickedUnit))
        {
            if (!clickedUnit.IsSelectable)
            {
                unit = null;
                return false;
            }

            unit = clickedUnit;
            return true;
        }
        unit = null;
        return false;
    }
    void handleClickOnGround(Vector2 worldPoint)
    {
        if (!TryResolveGroundDestination(worldPoint, out Vector3 resolvedDestination))
        {
            return;
        }

        if (m_SelectedUnits.Count > 1)
        {
            MoveSelectedUnits(resolvedDestination);
            CrownAudio.Play("Move");
            DisplayClickEffect(resolvedDestination);
            return;
        }

        if (HasActiveUnit && isHumanUnit(ActiveUnit))
        {
            DisplayClickEffect(resolvedDestination);
            ActiveUnit.MoveTo(resolvedDestination, DestinationSource.PlayerClick);
            CrownAudio.Play("Move");
        }
    }
    void handleClickOnPlayerUnit(Unit unit)
    {
        if (isClickedOnActiveUnit(unit))
        {
            cancelActiveUnit();
            return;
        }
        else if (HasExactlyOneUnitSelected() && ActiveUnit is WorkerUnit worker)
        {
            if (WorkerClickedOnUnfinishedBuilding(unit))
            {
                worker.SendToBuild((StructureUnit)unit);
                return;
            }
            else if (WorkerClickedOnValidDepot(worker, unit))
            {
                var closetPoint = unit.Collider.ClosestPoint(worker.transform.position);
                worker.MoveTo(closetPoint);
                worker.SetTask(UnitTask.ReturnResource);
                worker.SetWoodStorage((StructureUnit)unit);
                return;
            }
        }
        SelectNewUnit(unit);
    }
    bool WorkerClickedOnValidDepot(WorkerUnit worker, Unit clickedUnit)
    {
        if (clickedUnit is StructureUnit structure && worker.TryGetCurrentCarryType(out var carryType))
        {
            return structure.CanStore(carryType);
        }
        return false;
    }
    void handleClickOnEnemyUnit(Unit unit)
    {
        if (unit == null || !unit.IsTargetable)
        {
            return;
        }

        if (m_SelectedUnits.Count > 1)
        {
            bool hasIssuedAttack = false;
            foreach (var selectedUnit in m_SelectedUnits)
            {
                if (selectedUnit == null || !selectedUnit.IsSelectable || selectedUnit.IsBuilding)
                {
                    continue;
                }

                selectedUnit.SetTarget(unit);
                selectedUnit.SetTask(UnitTask.Attack);
                hasIssuedAttack = true;
            }

            if (hasIssuedAttack)
            {
                DisplayClickEffect(unit.GetTopPosition());
            }

            return;
        }

        if (HasActiveUnit)
        {
            ActiveUnit.SetTarget(unit);
            ActiveUnit.SetTask(UnitTask.Attack);
            DisplayClickEffect(unit.GetTopPosition());
        }
    }
    bool WorkerClickedOnUnfinishedBuilding(Unit clickedUnit)
    {
        return
            ActiveUnit is WorkerUnit worker
            && clickedUnit is StructureUnit structure
            && structure.isUnderConstruction;
    }
    internal void SelectNewUnit(Unit unit)
    {
        if (!unit.IsSelectable)
        {
            return;
        }
        SetSelectedUnits(new List<Unit> { unit });
    }
    bool isClickedOnActiveUnit(Unit unit)
    {
        return HasActiveUnit && unit == ActiveUnit;
    }
    bool isHumanUnit(Unit unit)
    {
        return unit is HumanoidUnit;
    }
    void cancelActiveUnit()
    {
        DeselectAllUnits();
    }
    PointToClick m_ClickMarker;
    void DisplayClickEffect(Vector2 worldPoint)
    {
        if (!m_ClickMarker) m_ClickMarker = Instantiate(m_PointToClickPrefab);
        m_ClickMarker.Play(worldPoint);
    }

    void UpdateSelectionInput()
    {
        if (ViewCamera == null)
        {
            return;
        }

        if (GameUtils.isLeftClickOrTapDown)
        {
            m_IsSelectionPointerDown = !GameUtils.iSPointOverUIElelement();
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Input.touchCount > 0)
        {
            m_IsSelectionPointerDown = m_IsSelectionDragging = false;
            if (m_WebSelectionTap.Read(out var tap)) DetectClick(tap);
            return;
        }
        m_WebSelectionTap = default;
#endif
            m_IsSelectionDragging = false;
            m_SelectionStartScreenPosition = GameUtils.InputPosition;
            m_SelectionCurrentScreenPosition = m_SelectionStartScreenPosition;
            m_SelectionPointerDownTime = Time.time;
        }

        if (!m_IsSelectionPointerDown)
        {
            return;
        }

        if (Input.GetMouseButton(0) || Input.touchCount > 0)
        {
            m_SelectionCurrentScreenPosition = GameUtils.InputPosition;
            if (!m_IsSelectionDragging
                && Time.time - m_SelectionPointerDownTime >= GetSelectionDragMinHoldTime()
                && Vector2.Distance(m_SelectionStartScreenPosition, m_SelectionCurrentScreenPosition) >= GetSelectionDragThreshold())
            {
                m_IsSelectionDragging = true;
            }
        }

        if (!GameUtils.isLeftClickOrTapUp)
        {
            return;
        }

        Vector2 releasePosition = GameUtils.InputPosition;
        bool wasDragging = m_IsSelectionDragging;
        m_IsSelectionPointerDown = false;
        m_IsSelectionDragging = false;
        m_SelectionCurrentScreenPosition = releasePosition;

        if (wasDragging)
        {
            SelectUnitsInRectangle(GetScreenSelectionRect(m_SelectionStartScreenPosition, releasePosition));
            return;
        }

        if (GameUtils.IsScreenPositionInBounds(releasePosition))
        {
            DetectClick(releasePosition);
        }
    }

    void HandleSelectionCancelInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            DeselectAllUnits();
        }
    }

    void SelectUnitsInRectangle(Rect selectionRect)
    {
        if (ViewCamera == null || selectionRect.width <= 0f || selectionRect.height <= 0f)
        {
            return;
        }

        var unitsToSelect = new List<Unit>();
        foreach (var unit in m_PlayerUnits)
        {
            if (unit == null || !unit.IsSelectable || unit.IsBuilding)
            {
                continue;
            }

            Vector3 screenPosition = ViewCamera.WorldToScreenPoint(unit.transform.position);
            if (screenPosition.z < 0f)
            {
                continue;
            }

            screenPosition.y = Screen.height - screenPosition.y;
            if (selectionRect.Contains(screenPosition))
            {
                unitsToSelect.Add(unit);
            }
        }

        SetSelectedUnits(unitsToSelect);
    }

    void SetSelectedUnits(List<Unit> units)
    {
        DeselectAllUnits();

        foreach (var unit in units)
        {
            if (unit == null || !unit.IsSelectable)
            {
                continue;
            }

            if (!m_SelectedUnits.Contains(unit))
            {
                m_SelectedUnits.Add(unit);
                if (!SnapshotFenced && Time.timeScale > 0) CrownAudio.Play(unit is ProductionBuilding ? "Stake" : "Select");
                unit.Select();
            }
        }

        ActiveUnit = m_SelectedUnits.Count > 0 ? m_SelectedUnits[0] : null;
        NotifySelectionChanged();
    }

    void DeselectAllUnits()
    {
        foreach (var unit in m_SelectedUnits)
        {
            unit?.Deselect();
        }

        m_SelectedUnits.Clear();
        ActiveUnit = null;

        NotifySelectionChanged();
    }

    void DeselectUnit(Unit unit)
    {
        if (unit == null)
        {
            return;
        }

        unit.Deselect();
        m_SelectedUnits.Remove(unit);
        ActiveUnit = m_SelectedUnits.Count > 0 ? m_SelectedUnits[0] : null;
        NotifySelectionChanged();
    }


    void NotifySelectionChanged()
    {
        OnSelectionChanged.Invoke(m_SelectedUnits);
    }

    void RecallAtNight(WorkerUnit worker)
    {
        if (worker.IsDotsControlled) worker.TryRecallNearestShelter();
        else if (TryFindClosestTownHall(worker.transform.position, out var hall)) worker.ReturnToTownHall(hall);
    }

    void HandleDayNightPhaseChanged(DayNightPhase phase)
    {
        if (phase == DayNightPhase.Night)
        {
            DeselectAllUnits();

            foreach (var unit in m_PlayerUnits)
            {
                if (unit is WorkerUnit worker) RecallAtNight(worker);
            }

            return;
        }

        if (phase != DayNightPhase.Day)
        {
            return;
        }

        foreach (var unit in m_PlayerUnits)
        {
            if (unit is WorkerUnit worker && (worker.IsSheltered || worker.IsReturningToShelter))
            {
                worker.LeaveTownHallAtDaybreak();
            }
        }
    }

    bool HasExactlyOneUnitSelected()
    {
        return m_SelectedUnits.Count == 1 && ActiveUnit != null;
    }

    void MoveSelectedUnits(Vector2 centerPoint)
    {
        var movableUnits = new List<Unit>();
        foreach (var selectedUnit in m_SelectedUnits)
        {
            if (selectedUnit != null && selectedUnit.IsSelectable && !selectedUnit.IsBuilding && isHumanUnit(selectedUnit))
            {
                movableUnits.Add(selectedUnit);
            }
        }

        if (movableUnits.Count == 0)
        {
            return;
        }

        int columns = Mathf.CeilToInt(Mathf.Sqrt(movableUnits.Count));
        for (int i = 0; i < movableUnits.Count; i++)
        {
            int row = i / columns;
            int column = i % columns;
            Vector2 offset = new Vector2(
                (column - (columns - 1) * 0.5f) * GetGroupMoveSpacing(),
                -(row * GetGroupMoveSpacing())
            );

            movableUnits[i].MoveTo(centerPoint + offset, DestinationSource.PlayerClick);
        }
    }

    bool TryResolveGroundDestination(Vector2 requestedPoint, out Vector3 resolvedDestination)
    {
        resolvedDestination = requestedPoint;
        TilemapManager tilemapManager = m_Map;
        if (tilemapManager == null)
        {
            return true;
        }

        if (tilemapManager.TryResolveWalkableDestination(requestedPoint, out resolvedDestination))
        {
            return true;
        }

        return false;
    }

    Rect GetScreenSelectionRect(Vector2 startScreenPosition, Vector2 endScreenPosition)
    {
        Vector2 startGui = ToGuiPoint(startScreenPosition);
        Vector2 endGui = ToGuiPoint(endScreenPosition);

        float xMin = Mathf.Min(startGui.x, endGui.x);
        float yMin = Mathf.Min(startGui.y, endGui.y);
        float xMax = Mathf.Max(startGui.x, endGui.x);
        float yMax = Mathf.Max(startGui.y, endGui.y);
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    Vector2 ToGuiPoint(Vector2 screenPoint)
    {
        return new Vector2(screenPoint.x, Screen.height - screenPoint.y);
    }

    void DrawSelectionRectangle()
    {
        if (!m_IsSelectionDragging || m_SelectionTexture == null)
        {
            return;
        }

        Rect selectionRect = GetScreenSelectionRect(m_SelectionStartScreenPosition, m_SelectionCurrentScreenPosition);
        if (selectionRect.width <= 0f || selectionRect.height <= 0f)
        {
            return;
        }

        Color previousColor = GUI.color;
        GUI.color = GetSelectionFillColor();
        GUI.DrawTexture(selectionRect, m_SelectionTexture);

        GUI.color = GetSelectionBorderColor();
        GUI.DrawTexture(new Rect(selectionRect.xMin, selectionRect.yMin, selectionRect.width, 2f), m_SelectionTexture);
        GUI.DrawTexture(new Rect(selectionRect.xMin, selectionRect.yMax - 2f, selectionRect.width, 2f), m_SelectionTexture);
        GUI.DrawTexture(new Rect(selectionRect.xMin, selectionRect.yMin, 2f, selectionRect.height), m_SelectionTexture);
        GUI.DrawTexture(new Rect(selectionRect.xMax - 2f, selectionRect.yMin, 2f, selectionRect.height), m_SelectionTexture);
        GUI.color = previousColor;
    }

    float GetSelectionDragThreshold()
    {
        return m_SelectionSettings != null ? m_SelectionSettings.SelectionDragThreshold : 12f;
    }

    float GetSelectionDragMinHoldTime()
    {
        return m_SelectionSettings != null ? m_SelectionSettings.SelectionDragMinHoldTime : 0.08f;
    }

    float GetGroupMoveSpacing()
    {
        return m_SelectionSettings != null ? m_SelectionSettings.GroupMoveSpacing : 0.9f;
    }

    Color GetSelectionFillColor()
    {
        return m_SelectionSettings != null
            ? m_SelectionSettings.SelectionFillColor
            : new Color(0.2f, 0.8f, 0.2f, 0.15f);
    }

    Color GetSelectionBorderColor()
    {
        return m_SelectionSettings != null
            ? m_SelectionSettings.SelectionBorderColor
            : new Color(0.2f, 1f, 0.2f, 0.9f);
    }

    public PlacementProcess CurrentPlacement => m_PlacementProcess;
    public void CancelBuildProcess()
    {
        if (m_PlacementProcess == null)
        {
            return;
        }
        m_PlacementProcess.CleanUp();
        m_PlacementProcess = null;
        Debug.Log("Build Process Canceled");
    }

    void TryPlaceCurrentBuild(Vector2 inputPosition)
    {
        if (ViewCamera == null || GameUtils.iSPointOverUIElelement() || !GameUtils.IsScreenPositionInBounds(inputPosition))
        {
            return;
        }

        if (m_PlacementProcess == null)
        {
            return;
        }
        if (!CanBuild(m_PlacementProcess.BuildAction)) return;
        if (ActiveUnit is not WorkerUnit worker || worker.CurrentState == UnitState.Dead) return;
        if (m_Bridge != null && !m_Bridge.Gameplay.TryGetWorker(worker.DotsEntity, out _)) return;

        if (!m_PlacementProcess.TryGetPlacementPosition(out Vector3 buildPosition))
        {
            CrownAudio.Play("Deny");
            m_PlacementProcess.Shake();
            return;
        }

        if (!TryStartConstruction(m_PlacementProcess.BuildAction, buildPosition, worker))
        {
            CrownAudio.Play("Deny");
            m_PlacementProcess.Shake();
            ShowTextPopup("Not enough wood or gold", Color.red, buildPosition);
            return;
        }

        m_PlacementProcess.CleanUp();
        CrownAudio.Play("Stake");
        m_PlacementProcess = null;
    }

    internal bool TryStartConstruction(BuildActionSo action, Vector3 position, WorkerUnit worker)
    {
        if (!CanBuild(action) || !worker || worker.CurrentState == UnitState.Dead
            || worker.gameObject.scene != gameObject.scene
            || m_Bridge != null && !m_Bridge.Gameplay.TryGetWorker(worker.DotsEntity, out _)) return false;
        var quote = QuoteConstruction(action);
        if (Gold < quote.Gold || Wood < quote.Wood) return false;
        new BuildingProcess(action, position, worker, this, m_Bridge);
        AddResources(-quote.Gold, -quote.Wood, 0);
        return true;
    }
    bool TryDeductResources(int goldCost, int woodCost)
    {
        if (Gold >= goldCost && Wood >= woodCost)
        {
            AddResources(-goldCost, -woodCost, 0); // Update the UI with the new resource values
            return true;
        }
        return false;
    }
    void OnGUI()
    {
        bool isHudActive = m_HUDCanvas == null || m_HUDCanvas.activeSelf;
        if (!isHudActive || ResearchTree?.BlocksGameplayInput == true)
        {
            return;
        }

        DrawSelectionRectangle();

        if (ActiveUnit != null && m_Composition == null && GetComponent<CombatTestArena>() == null)
        {
            GUI.Label(new Rect(10, 120, 200, 20), "State: " + ActiveUnit.CurrentState.ToString(), new GUIStyle { fontSize = 30 });
            GUI.Label(new Rect(10, 160, 200, 20), "Task: " + ActiveUnit.CurrentTask.ToString(), new GUIStyle { fontSize = 30 });
            GUI.Label(new Rect(10, 200, 200, 20), "Stance: " + ActiveUnit.CurrentStance.ToString(), new GUIStyle { fontSize = 30 });
            GUI.Label(new Rect(10, 240, 260, 20), "Selected: " + m_SelectedUnits.Count, new GUIStyle { fontSize = 30 });
        }
    }

    public void ClearResourceNodeCache()
    {
        m_ResourceNodeLocator?.ClearCache();

        foreach (var unit in m_PlayerUnits)
        {
            if (unit is WorkerUnit worker)
            {
                worker.CancelActiveWork();
            }
        }
    }
}
