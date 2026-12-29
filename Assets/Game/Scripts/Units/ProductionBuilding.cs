using UnityEngine;
using Unity.Entities;
using RTS.DOTS;

public abstract class ProductionBuilding : StructureUnit
{
    [Header("Production")]
    [SerializeField] private Transform m_SpawnPoint;
    [SerializeField] private float m_SpawnScatterRadius = 0.75f;
    [SerializeField] private float m_SpawnExitDistance = 1.5f;

    private readonly System.Collections.Generic.Queue<ProductionRequest> m_SpawnQueue = new();
    private ProductionRequest m_CurrentSpawn;
    private float m_CurrentSpawnTimer;
    private int m_SpawnSequence;
    readonly System.Collections.Generic.Dictionary<Unit, Vector3> m_ExitDestinations = new();
    int m_LastExitCleanupFrame = -1;
    readonly System.Collections.Generic.List<Unit> m_ReleasedExits = new();
    public int SaveSpawnSequence => m_SpawnSequence;
    public void RestoreSpawnSequence(int value) { m_SpawnSequence = value; }
    public abstract bool TryGetTrainingDefinition(ActionSO action, out GameObject prefab, out string message);
    private int m_LastQueuedFrame = -1;
    private GameManager m_ProductionGame;
    private SwarmGameBridge m_ProductionBridge;
    public bool IsProductionInitialized { get; private set; }

    public void InitializeProduction(GameManager game, SwarmGameBridge bridge)
    {
        if (game == null) throw new System.ArgumentNullException(nameof(game));
        if (game.gameObject.scene != gameObject.scene || (bridge == null && DotsEntity != Entity.Null))
            throw new System.ArgumentException("Production dependencies must belong to the building's scene.");
        if (bridge != null && (!bridge.IsInitialized || bridge.gameObject != game.gameObject
            || !bridge.Gameplay.EntityManager.Exists(DotsEntity) || !bridge.Gameplay.EntityManager.HasComponent<GameplayProducer>(DotsEntity)))
            throw new System.ArgumentException("Production requires its bound producer and scene bridge.");
        if (IsProductionInitialized && (m_ProductionGame != game || m_ProductionBridge != bridge))
            throw new System.InvalidOperationException("Production is already initialized with different dependencies.");
        m_ProductionGame = game; m_ProductionBridge = bridge;
        IsProductionInitialized = true;
    }

    public bool IsProductionOwner(GameManager game) => IsProductionInitialized && m_ProductionGame == game;

    internal void UnbindProduction(SwarmGameBridge bridge)
    {
        if (m_ProductionBridge != bridge) return;
        if (m_ProductionGame != null)
        {
            if (m_CurrentSpawn != null) m_ProductionGame.CompleteActionUI(m_CurrentSpawn.QueueUiId);
            foreach (var request in m_SpawnQueue) m_ProductionGame.CompleteActionUI(request.QueueUiId);
        }
        m_SpawnQueue.Clear(); m_CurrentSpawn = null; m_CurrentSpawnTimer = 0;
        m_ExitDestinations.Clear();
        m_ReleasedExits.Clear();
        m_LastQueuedFrame = -1; m_SpawnSequence = 0;
        m_ProductionGame = null; m_ProductionBridge = null; IsProductionInitialized = false;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (IsProductionInitialized) UnbindProduction(m_ProductionBridge);
    }

    protected bool EnqueueProduction(ActionSO action, GameObject unitPrefab, float trainDuration, string completionMessage)
    {
        if (!IsProductionInitialized || m_ProductionGame == null || CurrentState == UnitState.Dead
            || ProceduralMapRuntime.IsCompositionBlocked || Time.timeScale <= 0
            || action == null || unitPrefab == null || trainDuration <= 0 || float.IsNaN(trainDuration) || float.IsInfinity(trainDuration))
        {
            return false;
        }
        if (m_ProductionBridge != null && (!m_ProductionBridge.IsSceneBound || !m_ProductionBridge.CanUsePrefab(unitPrefab))) return false;

        if (m_LastQueuedFrame == Time.frameCount)
        {
            return false;
        }

        if (m_ProductionBridge != null)
        {
            if (!m_ProductionBridge.EnqueueTraining(this, action, unitPrefab, trainDuration, completionMessage)) return false;
        }
        else
        {
            string queueUiId = m_ProductionGame.EnqueueActionUI(action, this);
            m_SpawnQueue.Enqueue(new ProductionRequest(unitPrefab, trainDuration, queueUiId, completionMessage));
        }
        m_LastQueuedFrame = Time.frameCount;
        CrownAudio.Play("Stake", .14f);
        return true;
    }

    public Vector3 GetSpawnOrigin()
    {
        return m_SpawnPoint != null ? m_SpawnPoint.position : (transform.position + Vector3.right);
    }

    public Vector3 GetSpawnExitDestination()
    {
        Vector3 spawnOrigin = GetSpawnOrigin();
        Vector3 exitDirection = GetDefaultSpawnDirection();
        return spawnOrigin + (exitDirection * Mathf.Max(0f, m_SpawnExitDistance));
    }

    protected override void AfterConstructionUpdate()
    {
        base.AfterConstructionUpdate();
        if (!IsProductionInitialized) return;

        if (CurrentState == UnitState.Dead)
        {
            return;
        }

        if (m_CurrentSpawn == null)
        {
            TryStartNextSpawn();
        }

        if (m_CurrentSpawn == null)
        {
            return;
        }

        m_CurrentSpawnTimer += Time.deltaTime;
        m_ProductionGame?.UpdateActionUIProgress(m_CurrentSpawn.QueueUiId, m_CurrentSpawnTimer / m_CurrentSpawn.Duration);

        if (m_CurrentSpawnTimer < m_CurrentSpawn.Duration)
        {
            return;
        }

        SpawnUnit(m_CurrentSpawn.UnitPrefab);
        m_ProductionGame?.UpdateActionUIProgress(m_CurrentSpawn.QueueUiId, 1f);
        m_ProductionGame?.CompleteActionUI(m_CurrentSpawn.QueueUiId);

        if (!string.IsNullOrWhiteSpace(m_CurrentSpawn.CompletionMessage))
        {
            m_ProductionGame?.ShowTextPopup(m_CurrentSpawn.CompletionMessage, Color.green, transform.position, .65f);
        }

        m_CurrentSpawn = null;
        m_CurrentSpawnTimer = 0f;
        TryStartNextSpawn();
    }

    private void TryStartNextSpawn()
    {
        if (m_SpawnQueue.Count == 0)
        {
            return;
        }

        m_CurrentSpawn = m_SpawnQueue.Dequeue();
        m_CurrentSpawnTimer = 0f;
        m_ProductionGame?.UpdateActionUIProgress(m_CurrentSpawn.QueueUiId, 0f);
    }

    private void SpawnUnit(GameObject unitPrefab)
    {
        Vector3 spawnOrigin = GetSpawnOrigin();
        Vector3 spawnOffset = GetSpawnOffset();
        Vector3 spawnPos = spawnOrigin + spawnOffset;
        bool shelterAtBirth = this is TownHall && IsPlayer && m_ProductionGame.IsNight
            && unitPrefab.TryGetComponent<WorkerUnit>(out _);
        if (shelterAtBirth) spawnPos = spawnOrigin;
        else if (UsesDoorExit)
            m_ProductionGame.TryResolveProductionExit(GetSpawnExitDestination(), out spawnPos);
        var go = m_ProductionBridge != null ? m_ProductionBridge.SpawnGameplay(unitPrefab, spawnPos, Quaternion.identity)
            : Instantiate(unitPrefab, spawnPos, Quaternion.identity);
        if (go == null) return;
        if (shelterAtBirth && go.TryGetComponent<WorkerUnit>(out var recruit)
            && recruit.TryShelterNewRecruit((TownHall)this))
        {
            m_ProductionGame.PrepareSpawnPresentation(recruit);
            return;
        }
        Vector3 doorDestination = spawnPos;
        if (UsesDoorExit && go.TryGetComponent<Unit>(out var spawnedUnit))
            doorDestination = ChooseDoorDestination(spawnedUnit, spawnPos);
        OnUnitSpawned();
        if (UsesDoorExit)
        {
            m_ProductionGame.PrepareSpawnPresentation(go.GetComponent<Unit>());
            var exit = go.GetComponent<ProductionSpawnExit>();
            if (exit == null) exit = go.AddComponent<ProductionSpawnExit>();
            exit.Play(spawnOrigin);
        }

        if (m_ProductionBridge != null && go.TryGetComponent<Unit>(out var unit))
        {
            Vector3 direction = spawnOffset.sqrMagnitude > 0.0001f ? spawnOffset.normalized : GetDefaultSpawnDirection();
            m_ProductionBridge.MoveActor(unit, UsesDoorExit ? doorDestination
                : spawnOrigin + direction * Mathf.Max(0f, m_SpawnExitDistance), false);
            return;
        }
        AIPawn aiPawn = go.GetComponent<AIPawn>();
        if (aiPawn != null)
        {
            Vector3 exitDirection = spawnOffset.sqrMagnitude > 0.0001f ? spawnOffset.normalized : GetDefaultSpawnDirection();
            Vector3 exitDestination = UsesDoorExit ? doorDestination
                : spawnOrigin + (exitDirection * Mathf.Max(0f, m_SpawnExitDistance));
            aiPawn.SetDestination(exitDestination);
        }
    }

    public void SpawnDotsView(GameObject prefab) { if (IsProductionInitialized) SpawnUnit(prefab); }

    protected virtual void OnUnitSpawned() { }
    protected virtual bool UsesDoorExit => false;

    void ClearVacatedExits()
    {
        // Views still show the shelter until the next bridge sync. Keep this batch's reservations.
        if (m_LastExitCleanupFrame == Time.frameCount) return;
        m_LastExitCleanupFrame = Time.frameCount;
        foreach (var entry in m_ExitDestinations)
            if (entry.Key == null || !entry.Key.isActiveAndEnabled || entry.Key.CurrentState == UnitState.Dead
                || (entry.Key.CurrentState != UnitState.Moving
                    && Vector3.Distance(entry.Key.transform.position, entry.Value) > 1.5f))
                m_ReleasedExits.Add(entry.Key);
        foreach (var released in m_ReleasedExits) m_ExitDestinations.Remove(released);
        m_ReleasedExits.Clear();
    }

    internal Vector3 ChooseDoorDestination(Unit unit, Vector3 fallback)
    {
        if (!IsProductionInitialized) return fallback;
        ClearVacatedExits();
        m_ExitDestinations.Remove(unit);
        // Sample the open half around the doorway, with a different phase for each unit.
        int sequence = m_SpawnSequence++;
        Vector3 forward = GetDefaultSpawnDirection();
        Vector3 side = new(-forward.y, forward.x, 0);
        for (int i = 0; i < 40; i++)
        {
            float phase = Mathf.Repeat((sequence * 17 + i) * .61803399f, 1);
            float angle = Mathf.Lerp(-85, 85, phase) * Mathf.Deg2Rad;
            float radius = 3.5f + Mathf.Repeat((sequence * 13 + i) * .41421356f, 1) * 3;
            Vector3 requested = transform.position + (forward * Mathf.Cos(angle) + side * Mathf.Sin(angle)) * radius;
            if (!m_ProductionGame.TryResolveProductionExit(requested, out var candidate)
                || !m_ProductionGame.IsProductionExitFree(candidate, unit)) continue;
            bool reserved = false;
            foreach (var destination in m_ExitDestinations.Values)
                if ((destination - candidate).sqrMagnitude < 1.44f) { reserved = true; break; }
            if (reserved) continue;
            m_ExitDestinations[unit] = candidate;
            return candidate;
        }
        return fallback;
    }

    private Vector3 GetSpawnOffset()
    {
        if (m_SpawnScatterRadius <= 0f)
        {
            return Vector3.zero;
        }

        float angle = m_SpawnSequence * 137.5f * Mathf.Deg2Rad;
        float radius = Mathf.Sqrt((m_SpawnSequence % 6) + 1) / Mathf.Sqrt(6f) * m_SpawnScatterRadius;
        m_SpawnSequence++;
        return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
    }

    private Vector3 GetDefaultSpawnDirection()
    {
        if (m_SpawnPoint != null)
        {
            Vector3 pointDirection = m_SpawnPoint.right;
            if (pointDirection.sqrMagnitude > 0.0001f)
            {
                return pointDirection.normalized;
            }
        }

        return Vector3.right;
    }

    private sealed class ProductionRequest
    {
        public GameObject UnitPrefab { get; }
        public float Duration { get; }
        public string QueueUiId { get; }
        public string CompletionMessage { get; }

        public ProductionRequest(GameObject unitPrefab, float duration, string queueUiId, string completionMessage)
        {
            UnitPrefab = unitPrefab;
            Duration = duration;
            QueueUiId = queueUiId;
            CompletionMessage = completionMessage;
        }
    }
}
