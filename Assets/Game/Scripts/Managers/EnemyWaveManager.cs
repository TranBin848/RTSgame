using Unity.Profiling;
using UnityEngine;
using UnityEngine.Events;

public partial class EnemyWaveManager : MonoBehaviour
{
    public struct WaveSpawnRecord
    {
        public int Day, Wave, Ordinal, PrefabSlot, RequestedGateway, ActualGateway;
        public Vector3 Position;
    }
    public TacticalNightPlan TacticalPlan { get; private set; }
    public event System.Action<WaveSpawnRecord> Spawned;
    public int FailedSpawnAttempts { get; private set; }
    public int FallbackSpawnCount { get; private set; }
    public string TacticalBriefing => Conquest ? "Destroy the enemy outposts" : TacticalPlan != null ? TacticalPlan.ForDay(GetCurrentDay()).Title : "";
    public void InitializeTacticalPlan(TacticalNightPlan plan)
    {
        if (plan == null) throw new System.ArgumentNullException(nameof(plan));
        plan.Validate();
        if (TacticalPlan != null && TacticalPlan != plan) throw new System.InvalidOperationException("Wave plan already configured.");
        TacticalPlan = plan;
    }
    public int WaveCountForDay(int day) => TacticalPlan != null ? TacticalPlan.ForDay(day).Counts.Length : m_Definition.GetWaveCountForDay(day);
    public int EnemyCountForWave(int day, int wave) => TacticalPlan != null ? TacticalPlan.ForDay(day).Counts[Mathf.Clamp(wave, 0, WaveCountForDay(day) - 1)] : m_Definition.GetEnemyCountForWave(day, wave);
    public float SpawnIntervalForDay(int day) => TacticalPlan != null ? TacticalPlan.ForDay(day).SpawnInterval : m_Definition.GetSpawnIntervalForDay(day);
    public float DelayForDay(int day) => TacticalPlan != null ? TacticalPlan.ForDay(day).Delay : m_Definition.DelayBetweenWaves;
    static readonly ProfilerMarker NightTransitionMarker = new("RTS.NightTransition");
    static readonly ProfilerMarker WaveStartedMarker = new("RTS.WaveStarted");
    [SerializeField] private EnemyWaveDefinition m_Definition;
    [SerializeField] private DayNightCycleManager m_DayNightCycleManager;
    [SerializeField] private TownHall m_TownHall;
    [SerializeField] private LineRenderer m_TownHallRangeRenderer;
    [SerializeField] private LineRenderer m_EnemySpawnRangeRenderer;

    private GameManager m_GameManager;
    private TilemapManager m_TilemapManager;
    private SwarmGameBridge m_Bridge;
    private ProceduralMapAuthoring m_Generator;
    public bool IsInitialized { get; private set; }
    private float m_CurrentTownHallRange;
    private float? m_ProceduralStartingRange;
    private float m_SpawnTimer;
    public bool SnapshotFenced { get; set; }
    internal bool TutorialHold { get; set; }
    public void RestoreSavedSchedule(RTS.SaveLoad.WaveSaveData state)
    {
        m_TownHall = null; m_CurrentTownHallRange = state.CurrentTownHallRange; m_ProceduralStartingRange = state.ProceduralStartingRange;
        m_SpawnTimer = state.SpawnTimer; m_WaveDelayTimer = state.DelayTimer; m_CurrentWaveIndex = state.WaveIndex;
        m_SpawnedInCurrentWave = state.SpawnedInWave; m_StartedWaveCount = state.StartedWaveCount;
        FailedSpawnAttempts = state.FailedSpawnAttempts; FallbackSpawnCount = state.FallbackSpawnCount;
        m_RivalHostileMask = state.RivalHostileMask;
        m_TributeOfferedDay = state.TributeOfferedDay;
        m_TruceUntilDay = state.TruceUntilDay;
        UpdateRangeVisual(IsNightWaveActive);
        OnWaveScheduleChanged.Invoke();
    }
    public RTS.SaveLoad.WaveSaveData CaptureSaveState() => new()
    {
        OutpostCount = Conquest ? m_Camps.Length : 0, CurrentTownHallRange = m_CurrentTownHallRange, ProceduralStartingRange = m_ProceduralStartingRange ?? 0,
        RivalHostileMask = m_RivalHostileMask | Swarm.ProvokedOutpostMask,
        TributeOfferedDay = m_TributeOfferedDay, TruceUntilDay = (Swarm.ProvokedOutpostMask & TributeRivalBit) != 0 ? 0 : m_TruceUntilDay,
        RivalScouting = CaptureScouting(),
        RivalAmbushes = CaptureAmbushes(),
        RivalCampaign = Campaign,
        RivalJournal = m_CampaignJournal.ToArray(),
        RivalSupplies = CaptureSupplies(),
        RivalRewardChoices = Campaign ? m_Bridge.Gameplay.RegionalChoices : 0,
        SpawnTimer = m_SpawnTimer, DelayTimer = m_WaveDelayTimer, WaveIndex = m_CurrentWaveIndex,
        SpawnedInWave = m_SpawnedInCurrentWave, StartedWaveCount = m_StartedWaveCount,
        FailedSpawnAttempts = FailedSpawnAttempts, FallbackSpawnCount = FallbackSpawnCount, WaveSeed = TacticalPlan != null ? TacticalPlan.WaveSeed : 0
    };
    private float m_WaveDelayTimer;
    private int m_CurrentWaveIndex;
    private int m_SpawnedInCurrentWave;
    private int m_StartedWaveCount;

    public UnityAction OnWaveScheduleChanged = delegate { };
    public UnityAction<int> OnWaveStarted = delegate { };
    public bool IsNightWaveActive => m_DayNightCycleManager != null
        && m_DayNightCycleManager.CurrentPhase == DayNightPhase.Night;
    public float NightProgress => IsNightWaveActive ? m_DayNightCycleManager.CurrentPhaseProgress : 0f;
    public int CurrentWaveIndex => m_CurrentWaveIndex;
    public EnemyWaveDefinition Definition => m_Definition;
    public int StartedWaveCount => m_StartedWaveCount;
    public int CurrentWaveCount => Conquest ? 1 : m_Definition != null ? WaveCountForDay(GetCurrentDay()) : 0;

    // Read-only HUD estimates from the actual spawn/delay state; spawning logic remains authoritative.
    int UpcomingWaveIndex => m_StartedWaveCount > m_CurrentWaveIndex ? m_CurrentWaveIndex + 1 : m_CurrentWaveIndex;
    public bool HasUpcomingWave => Conquest ? !IsNightWaveActive : m_Definition != null && (!IsNightWaveActive || UpcomingWaveIndex < CurrentWaveCount);
    public float SecondsUntilNextWave
    {
        get
        {
            if (m_Definition == null || m_DayNightCycleManager?.Definition == null) return 0;
            var clock = m_DayNightCycleManager;
            if (clock.CurrentPhase == DayNightPhase.Day) return Mathf.Max(0, clock.Definition.DayDuration - clock.SavePhaseElapsed) + clock.Definition.DuskDuration;
            if (clock.CurrentPhase == DayNightPhase.Dusk) return Mathf.Max(0, clock.Definition.DuskDuration - clock.SavePhaseElapsed);
            if (!HasUpcomingWave) return 0;
            if (m_StartedWaveCount <= m_CurrentWaveIndex) return Mathf.Max(0, m_WaveDelayTimer) + Mathf.Max(0, m_SpawnTimer);
            int remaining = Mathf.Max(0, EnemyCountForWave(GetCurrentDay(), m_CurrentWaveIndex) - m_SpawnedInCurrentWave);
            return DelayForDay(GetCurrentDay()) + (remaining > 0 ? Mathf.Max(0, m_SpawnTimer) + (remaining - 1) * SpawnIntervalForDay(GetCurrentDay()) : 0);
        }
    }
    public float NextWaveCountdownWindow
    {
        get
        {
            if (m_DayNightCycleManager?.Definition == null || m_Definition == null) return 1;
            if (!IsNightWaveActive) return m_DayNightCycleManager.Definition.DayDuration + m_DayNightCycleManager.Definition.DuskDuration;
            int next = UpcomingWaveIndex;
            return next > 0 && next < CurrentWaveCount ? Mathf.Max(.01f, GetWaveStartTime(GetCurrentDay(), next) - GetWaveStartTime(GetCurrentDay(), next - 1)) : 1;
        }
    }

    void Awake()
    {
        EnsureRangeRenderer();
    }

    public void Initialize(GameManager game, TilemapManager map, DayNightCycleManager dayNight,
        SwarmGameBridge bridge, ProceduralMapAuthoring generator = null)
    {
        if (game == null || map == null || dayNight == null || bridge == null || !bridge.IsInitialized)
            throw new System.ArgumentException("Wave initialization requires game, map, day/night and an initialized bridge.");
        if (IsInitialized)
        {
            if (m_GameManager != game || m_TilemapManager != map || m_DayNightCycleManager != dayNight || m_Bridge != bridge || m_Generator != generator)
                throw new System.InvalidOperationException("Waves are already initialized with different dependencies.");
            return;
        }
        m_GameManager = game;
        m_TilemapManager = map;
        m_DayNightCycleManager = dayNight;
        m_Bridge = bridge;
        m_Generator = generator;
        IsInitialized = true;
        m_DayNightCycleManager.OnPhaseChanged += HandlePhaseChanged;
        if (!MatchLoadBootstrap.IsLoading) HandlePhaseChanged(m_DayNightCycleManager.CurrentPhase);
    }

    public void CaptureProceduralStartingRange()
    {
        if (m_ProceduralStartingRange.HasValue || m_Generator == null || m_Generator.GatewayCount == 0) return;
        if (!m_Bridge.IsSceneBound)
            throw new System.InvalidOperationException("Bind starting structures before capturing the wave range.");
        if (TryGetTownHall(out var hall))
            m_ProceduralStartingRange = CalculateTownHallRange(hall);
    }

    void OnDestroy()
    {
        if (m_Bar != null) Destroy(m_Bar);
        if (m_CampArt != null) foreach (var sprite in m_CampArt) Destroy(sprite);
        if (IsInitialized && m_DayNightCycleManager != null)
        {
            m_DayNightCycleManager.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    void Update() => Tick(Time.deltaTime);

    void Tick(float deltaTime)
    {
        if (SnapshotFenced || TutorialHold) return;
        if (m_Bridge?.Simulation?.Paused == true) return;
        if (deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
        if (!IsInitialized || m_Bridge.Gameplay.IsMatchOver || ProceduralMapRuntime.IsCompositionBlocked || (ProceduralMapRuntime.IsActive && !ProceduralMapRuntime.IsReady))
        {
            return;
        }

        if (m_Definition == null || m_DayNightCycleManager == null)
        {
            return;
        }

        bool isNight = m_DayNightCycleManager.CurrentPhase == DayNightPhase.Night;
        UpdateRangeVisual(isNight);
        if (Conquest) { TickCamps(deltaTime); return; }

        if (!isNight)
        {
            return;
        }

        UpdateNightEnemySpawning(deltaTime);
    }

    void HandlePhaseChanged(DayNightPhase phase)
    {
        if (Conquest)
        {
            if (m_Camps != null) ChangeOrders(phase);
            OnWaveScheduleChanged.Invoke();
            return;
        }
        if (phase == DayNightPhase.Night)
        {
            using var sample = NightTransitionMarker.Auto();
            m_SpawnTimer = 0f;
            m_WaveDelayTimer = 0f;
            m_CurrentWaveIndex = 0;
            m_SpawnedInCurrentWave = 0;
            m_StartedWaveCount = 0;
            UpdateRangeVisual(true);
            OnWaveScheduleChanged.Invoke();
            return;
        }

        if (phase == DayNightPhase.Day)
        {
            RetreatActiveEnemiesToSpawnRing();
        }

        OnWaveScheduleChanged.Invoke();
        UpdateRangeVisual(false);
    }

    void UpdateNightEnemySpawning(float deltaTime)
    {
        // Dawn ends reinforcements; wave quotas are upper bounds within the night duration.
        if (!TryGetTownHall(out var townHall))
        {
            return;
        }

        int currentDay = GetCurrentDay();
        int waveCount = WaveCountForDay(currentDay);
        if (m_CurrentWaveIndex >= waveCount)
        {
            return;
        }

        int enemiesInCurrentWave = EnemyCountForWave(currentDay, m_CurrentWaveIndex);
        if (m_SpawnedInCurrentWave >= enemiesInCurrentWave)
        {
            m_CurrentWaveIndex++;
            m_SpawnedInCurrentWave = 0;
            m_SpawnTimer = 0f;
            m_WaveDelayTimer = DelayForDay(currentDay);
            return;
        }

        if (m_WaveDelayTimer > 0f)
        {
            m_WaveDelayTimer -= deltaTime;
            return;
        }

        m_SpawnTimer -= deltaTime;
        if (m_SpawnTimer > 0f)
        {
            return;
        }

        if (SpawnEnemy(townHall))
        {
            if (m_SpawnedInCurrentWave == 0)
            {
                MarkWaveStarted(m_CurrentWaveIndex);
            }

            m_SpawnedInCurrentWave++;
            m_SpawnTimer = SpawnIntervalForDay(currentDay);
            return;
        }

        m_SpawnTimer = 0.5f;
    }

    int GetCurrentDay()
    {
        return m_DayNightCycleManager != null ? m_DayNightCycleManager.CurrentDay : 1;
    }

    void MarkWaveStarted(int waveIndex)
    {
        if (waveIndex < m_StartedWaveCount)
        {
            return;
        }

        m_StartedWaveCount = waveIndex + 1;
        using var sample = WaveStartedMarker.Auto();
        OnWaveStarted.Invoke(waveIndex);
        CrownAudio.Play("Horn", .3f);
    }

    public float GetWaveStartNormalized(int waveIndex)
    {
        if (m_Definition == null)
        {
            return 0f;
        }

        int safeWaveIndex = Mathf.Max(0, waveIndex);
        float nightDuration = GetNightDurationForSchedule();
        if (nightDuration <= 0.0001f)
        {
            return 0f;
        }

        return Mathf.Clamp01(GetWaveStartTime(GetCurrentDay(), safeWaveIndex) / nightDuration);
    }

    float GetWaveStartTime(int day, int waveIndex)
    {
        float waveStartTime = 0f;
        float spawnInterval = SpawnIntervalForDay(day);

        for (int i = 0; i < waveIndex; i++)
        {
            int enemyCount = EnemyCountForWave(day, i);
            if (enemyCount > 0)
            {
                waveStartTime += Mathf.Max(0, enemyCount - 1) * spawnInterval;
            }

            waveStartTime += DelayForDay(day);
        }

        return waveStartTime;
    }

    float GetNightDurationForSchedule()
    {
        if (m_DayNightCycleManager != null && m_DayNightCycleManager.Definition != null)
        {
            return m_DayNightCycleManager.Definition.NightDuration;
        }

        int currentDay = GetCurrentDay();
        int waveCount = WaveCountForDay(currentDay);
        if (waveCount <= 0)
        {
            return 1f;
        }

        int lastWaveIndex = waveCount - 1;
        int lastEnemyCount = EnemyCountForWave(currentDay, lastWaveIndex);
        float lastWaveDuration = Mathf.Max(0, lastEnemyCount - 1) * SpawnIntervalForDay(currentDay);
        return Mathf.Max(1f, GetWaveStartTime(currentDay, lastWaveIndex) + lastWaveDuration);
    }

    public bool SpawnEnemy(TownHall townHall)
    {
        if (SnapshotFenced) return false;
        if (!IsInitialized || m_Bridge.Gameplay.IsMatchOver || ProceduralMapRuntime.IsCompositionBlocked || !m_Bridge.IsSceneBound || townHall == null || m_Definition == null) return false;
        m_CurrentTownHallRange = CalculateTownHallRange(townHall);
        int slot = TacticalPlan != null ? TacticalPlan.PrefabSlot(GetCurrentDay(), m_CurrentWaveIndex, m_SpawnedInCurrentWave) : -1;
        GameObject enemyPrefab = TacticalPlan != null ? TacticalPlan.PrefabForSlot(slot) : GetRandomEnemyPrefab();
        if (enemyPrefab == null)
        {
            return false;
        }

        if (m_Generator != null && m_Generator.GatewayCount > 0)
        {
            int expansion = 0;
            if (TacticalPlan != null)
            {
                var layout = m_Generator.GeneratedMap.Layout; float best = float.MaxValue;
                for (int i = 0; i < layout.Gateways.Length; i++)
                {
                    var gate = layout.Gateways[i];
                    float distance = (gate.X - layout.Landmark.X) * (gate.X - layout.Landmark.X) + (gate.Y - layout.Landmark.Y) * (gate.Y - layout.Landmark.Y);
                    if (distance < best) { best = distance; expansion = i; }
                }
            }
            int start = TacticalPlan != null ? TacticalPlan.Gateway(GetCurrentDay(), m_CurrentWaveIndex, m_SpawnedInCurrentWave,
                m_Generator.GeneratedMap.Seed, m_Generator.GatewayCount, expansion) : Random.Range(0, m_Generator.GatewayCount);
            for (int i = 0; i < m_Generator.GatewayCount; i++)
                if (m_Generator.TryGetGatewayApproachPosition((start + i) % m_Generator.GatewayCount,
                        townHall.transform.position, m_CurrentTownHallRange + m_Definition.SpawnExtraRange, out var gateway)
                    && m_Bridge.SpawnEnemy(enemyPrefab, gateway))
                {
                    if (i > 0) FallbackSpawnCount++;
                    Spawned?.Invoke(new WaveSpawnRecord { Day = GetCurrentDay(), Wave = m_CurrentWaveIndex, Ordinal = m_SpawnedInCurrentWave,
                        PrefabSlot = slot, RequestedGateway = start, ActualGateway = (start + i) % m_Generator.GatewayCount, Position = gateway });
                    return true;
                }
            FailedSpawnAttempts++;
            return false;
        }
        return TryGetEnemySpawnPosition(townHall.transform.position, out Vector3 spawnPosition)
            && m_Bridge.SpawnEnemy(enemyPrefab, spawnPosition);
    }

    void RetreatActiveEnemiesToSpawnRing()
    {
        if (m_Definition == null || m_GameManager == null || !TryGetTownHall(out var townHall))
        {
            return;
        }

        m_CurrentTownHallRange = CalculateTownHallRange(townHall);
        m_Bridge.Retreat(townHall.transform.position, m_CurrentTownHallRange + m_Definition.SpawnExtraRange);
        var enemyUnits = new System.Collections.Generic.List<Unit>(m_GameManager.GetFriendlyUnits(false));
        foreach (var unit in enemyUnits)
        {
            if (unit == null || unit.CurrentState == UnitState.Dead || unit is not EnemyUnit enemyUnit)
            {
                continue;
            }

            if (TryGetEnemyRetreatPosition(townHall.transform.position, enemyUnit.transform.position, out Vector3 retreatPosition))
            {
                enemyUnit.ReturnToSpawnRingAndDespawn(retreatPosition);
            }
            else
            {
                enemyUnit.DespawnToPool();
            }
        }
    }

    GameObject GetRandomEnemyPrefab()
    {
        GameObject[] enemyPrefabs = m_Definition.EnemyPrefabs;
        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            return null;
        }

        int startIndex = Random.Range(0, enemyPrefabs.Length);
        for (int offset = 0; offset < enemyPrefabs.Length; offset++)
        {
            GameObject candidate = enemyPrefabs[(startIndex + offset) % enemyPrefabs.Length];
            if (candidate != null)
            {
                return candidate;
            }
        }

        return null;
    }

    bool TryGetEnemySpawnPosition(Vector3 townHallPosition, out Vector3 spawnPosition)
    {
        spawnPosition = townHallPosition;
        float spawnRadius = m_CurrentTownHallRange + m_Definition.SpawnExtraRange;

        if (m_TilemapManager == null || m_TilemapManager.WalkableTilemap == null)
        {
            float fallbackAngle = Random.Range(0f, Mathf.PI * 2f);
            spawnPosition = GetPointOnSpawnRing(townHallPosition, spawnRadius, fallbackAngle);
            return true;
        }

        float startAngle = Random.Range(0f, Mathf.PI * 2f);
        return TryGetWalkablePointOnSpawnRingNearAngle(townHallPosition, spawnRadius, startAngle, out spawnPosition);
    }

    bool TryGetEnemyRetreatPosition(Vector3 townHallPosition, Vector3 enemyPosition, out Vector3 retreatPosition)
    {
        Vector3 direction = enemyPosition - townHallPosition;
        float angle = direction.sqrMagnitude <= 0.001f
            ? Random.Range(0f, Mathf.PI * 2f)
            : Mathf.Atan2(direction.y, direction.x);

        float spawnRadius = m_CurrentTownHallRange + m_Definition.SpawnExtraRange;
        if (m_TilemapManager == null || m_TilemapManager.WalkableTilemap == null)
        {
            retreatPosition = GetPointOnSpawnRing(townHallPosition, spawnRadius, angle);
            return true;
        }

        return TryGetWalkablePointOnSpawnRingNearAngle(townHallPosition, spawnRadius, angle, out retreatPosition);
    }

    bool TryGetWalkablePointOnSpawnRingNearAngle(Vector3 center, float radius, float startAngle, out Vector3 spawnPosition)
    {
        if (TryGetWalkablePointOnSpawnRing(center, radius, startAngle, out spawnPosition))
        {
            return true;
        }

        float angleStep = (Mathf.PI * 2f) / m_Definition.SpawnRingSearchSteps;
        for (int offsetIndex = 1; offsetIndex <= m_Definition.SpawnRingSearchSteps / 2; offsetIndex++)
        {
            float angleOffset = angleStep * offsetIndex;
            if (TryGetWalkablePointOnSpawnRing(center, radius, startAngle + angleOffset, out spawnPosition))
            {
                return true;
            }

            if (TryGetWalkablePointOnSpawnRing(center, radius, startAngle - angleOffset, out spawnPosition))
            {
                return true;
            }
        }

        return false;
    }

    bool TryGetWalkablePointOnSpawnRing(Vector3 center, float radius, float angle, out Vector3 spawnPosition)
    {
        spawnPosition = GetPointOnSpawnRing(center, radius, angle);
        Vector3Int spawnCell = m_TilemapManager.WalkableTilemap.WorldToCell(spawnPosition);
        return m_TilemapManager.CamWalkAtTile(spawnCell);
    }

    Vector3 GetPointOnSpawnRing(Vector3 center, float radius, float angle)
    {
        return center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
    }

    void UpdateRangeVisual(bool isNight)
    {
        if (m_Definition == null || m_TownHallRangeRenderer == null || !TryGetTownHall(out var townHall))
        {
            SetRangeRenderersVisible(false);
            return;
        }

        m_CurrentTownHallRange = CalculateTownHallRange(townHall);
        if (m_Generator != null && m_Generator.GeneratedMap?.Layout != null)
        {
            SetRangeRenderersVisible(false);
            return;
        }
        bool shouldShow = isNight || !m_Definition.ShowRangeOnlyAtNight;
        SetRangeRenderersVisible(shouldShow);
        if (!shouldShow)
        {
            return;
        }

        m_TownHallRangeRenderer.startColor = isNight ? m_Definition.NightRangeColor : m_Definition.DayRangeColor;
        m_TownHallRangeRenderer.endColor = m_TownHallRangeRenderer.startColor;
        m_TownHallRangeRenderer.startWidth = m_Definition.RangeLineWidth;
        m_TownHallRangeRenderer.endWidth = m_Definition.RangeLineWidth;
        DrawCircle(m_TownHallRangeRenderer, townHall.transform.position, m_CurrentTownHallRange);

        bool shouldShowSpawnRange = isNight && m_Definition.ShowEnemySpawnRange && (m_Generator == null || m_Generator.GatewayCount == 0);
        SetRendererVisible(m_EnemySpawnRangeRenderer, shouldShowSpawnRange);
        if (shouldShowSpawnRange)
        {
            m_EnemySpawnRangeRenderer.startColor = m_Definition.EnemySpawnRangeColor;
            m_EnemySpawnRangeRenderer.endColor = m_Definition.EnemySpawnRangeColor;
            m_EnemySpawnRangeRenderer.startWidth = m_Definition.SpawnRangeLineWidth;
            m_EnemySpawnRangeRenderer.endWidth = m_Definition.SpawnRangeLineWidth;
            DrawCircle(
                m_EnemySpawnRangeRenderer,
                townHall.transform.position,
                m_CurrentTownHallRange + m_Definition.SpawnExtraRange);
        }
    }

    float CalculateTownHallRange(TownHall townHall)
    {
        // A remote foundation must not move procedural waves away from the starting base.
        if (m_ProceduralStartingRange.HasValue) return m_ProceduralStartingRange.Value;
        float range = m_Definition.MinimumTownHallRange;
        if (m_GameManager == null)
        {
            return range;
        }

        foreach (var structure in m_GameManager.GetPlayerStructures())
        {
            if (structure == null || structure.CurrentState == UnitState.Dead)
            {
                continue;
            }

            float distance = Vector3.Distance(townHall.transform.position, structure.transform.position);
            range = Mathf.Max(range, distance + m_Definition.StructureRangePadding);
        }

        return range;
    }

    bool TryGetTownHall(out TownHall townHall)
    {
        if (m_TownHall != null && m_TownHall.CurrentState != UnitState.Dead)
        {
            townHall = m_TownHall;
            return true;
        }

        townHall = null;
        if (m_GameManager == null)
        {
            return false;
        }

        if (m_GameManager.TryFindClosestTownHall(Vector3.zero, out townHall))
        {
            m_TownHall = townHall;
            return true;
        }

        return false;
    }

    void EnsureRangeRenderer()
    {
        if (m_TownHallRangeRenderer != null)
        {
            ConfigureRangeRenderer(m_TownHallRangeRenderer);
        }
        else
        {
            m_TownHallRangeRenderer = CreateRangeRenderer("Town Hall Night Range");
        }

        if (m_EnemySpawnRangeRenderer != null)
        {
            ConfigureRangeRenderer(m_EnemySpawnRangeRenderer);
        }
        else
        {
            m_EnemySpawnRangeRenderer = CreateRangeRenderer("Enemy Spawn Night Range");
        }
    }

    LineRenderer CreateRangeRenderer(string rendererName)
    {
        var rangeObject = new GameObject(rendererName);
        rangeObject.transform.SetParent(transform, false);
        var rangeRenderer = rangeObject.AddComponent<LineRenderer>();
        ConfigureRangeRenderer(rangeRenderer);
        return rangeRenderer;
    }

    void ConfigureRangeRenderer(LineRenderer rangeRenderer)
    {
        // TutorialHold can defer the first draw indefinitely.
        rangeRenderer.enabled = false;
        rangeRenderer.positionCount = 0;
        rangeRenderer.useWorldSpace = true;
        rangeRenderer.loop = true;
        rangeRenderer.numCapVertices = 4;
        rangeRenderer.numCornerVertices = 4;
        rangeRenderer.sortingOrder = 100;

        if (rangeRenderer.sharedMaterial == null)
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                rangeRenderer.sharedMaterial = new Material(spriteShader);
            }
        }
    }

    void DrawCircle(LineRenderer rangeRenderer, Vector3 center, float radius)
    {
        int segments = m_Definition.RangeCircleSegments;
        rangeRenderer.positionCount = segments;

        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 position = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            rangeRenderer.SetPosition(i, position);
        }
    }

    void SetRangeRenderersVisible(bool isVisible)
    {
        SetRendererVisible(m_TownHallRangeRenderer, isVisible);
        SetRendererVisible(m_EnemySpawnRangeRenderer, isVisible && m_Definition != null && m_Definition.ShowEnemySpawnRange);
    }

    void SetRendererVisible(LineRenderer rangeRenderer, bool isVisible)
    {
        if (rangeRenderer != null && rangeRenderer.enabled != isVisible)
        {
            rangeRenderer.enabled = isVisible;
        }
    }
}
