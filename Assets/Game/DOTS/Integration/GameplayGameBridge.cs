using System.Collections.Generic;
using RTS.DOTS;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEngine;

public sealed partial class SwarmGameBridge
{
    static readonly ProfilerMarker TrainingCompleteMarker = new("RTS.TrainingComplete");
    static readonly ProfilerMarker DepositPopupMarker = new("RTS.DepositPopup");
    public GameplaySimulationSystem Gameplay { get; private set; }
    readonly Dictionary<Unit, Vector2> m_BodyOffsets = new();
    readonly Dictionary<MonoBehaviour, Entity> m_ResourceEntities = new();
    readonly List<KeyValuePair<Unit, Entity>> m_ViewSnapshot = new();
    readonly List<MonoBehaviour> m_DeletedResources = new();
    readonly Dictionary<int, TrainingView> m_TrainingViews = new();
    readonly List<int> m_RemovedTraining = new();
    readonly Dictionary<int, BuildingProcess> m_ConstructionViews = new();
    readonly Dictionary<Entity, BuildActionSo> m_SaveConstructionActions = new();
    int m_NextRequestId = 1;
    struct TrainingView
    {
        public ProductionBuilding Building;
        public GameObject Prefab;
        public ActionSO Action;
        public string UiId, Message;
    }

    public Unit ViewFor(Entity entity)
    {
        if (Gameplay != null && Gameplay.EntityManager.Exists(entity) && Gameplay.EntityManager.HasComponent<CombatBody>(entity))
        { var body = Gameplay.EntityManager.GetComponentData<CombatBody>(entity); if (m_UnitsById.TryGetValue(body.ExternalId, out var unit)) return unit; }
        return null;
    }
    public void MoveActor(Unit unit, Vector3 destination, bool playerCommand)
    {
        Vector2 offset = m_BodyOffsets.TryGetValue(unit, out var value) ? value : Vector2.zero;
        Gameplay.SetDestination(unit.DotsEntity, (Vector2)destination + offset, playerCommand);
    }

    public bool TryConvertEnemy(Unit unit)
    {
        if (unit is not EnemyUnit || unit.CurrentState == UnitState.Dead || !unit.gameObject.activeInHierarchy) return false;
        if (Simulation == null || !Simulation.IsConfigured) return false;
        if (!SpawnEnemy(unit.gameObject, unit.transform.position))
        {
            Debug.LogError($"Cannot create ECS enemy '{unit.name}' at {unit.transform.position}: invalid navigation position.", unit);
            // Do not leave an independently simulated legacy enemy in a DOTS gameplay scene.
            unit.DespawnToPool(); return true;
        }
        unit.DespawnToPool(); return true;
    }
    void RegisterGameplayUnit(Unit unit)
    {
        if (Gameplay == null || !Gameplay.IsConfigured || unit is EnemyUnit || (!unit.IsPlayer && unit is not SheepUnit)) return;
        var col = unit.Collider;
        Vector2 center = col != null ? (Vector2)col.bounds.center : (Vector2)unit.transform.position;
        Vector2 half = col != null ? (Vector2)col.bounds.extents : Vector2.one * 0.3f;
        var settings = unit.GetDotsSettings();
        Entity entity = unit.IsBuilding ? Simulation.CreateProxy(unit.GetInstanceID(), center, half, unit.CurrentHealth)
            : Simulation.CreateActorBody(unit.GetInstanceID(), center, settings.Radius, unit.CurrentHealth, unit.IsPlayer ? 0 : 2);
        m_Proxies.Add(unit, entity); m_UnitsById[unit.GetInstanceID()] = unit;
        m_BodyOffsets[unit] = center - (Vector2)unit.transform.position;
        var actor = new GameplayActor
        {
            Kind = unit is WorkerUnit ? GameplayKind.Worker : unit is SheepUnit ? GameplayKind.Sheep
                : unit is MonkUnit ? GameplayKind.Monk : unit is RangerUnit ? GameplayKind.Archer : unit is WarriorUnit ? GameplayKind.Soldier
                : unit is TowerUnit ? GameplayKind.Tower : unit is TownHall ? GameplayKind.TownHall : GameplayKind.Building,
            State = (GameplayState)unit.CurrentState, Task = (GameplayTask)unit.CurrentTask,
            Speed = unit.IsBuilding ? 0 : settings.Speed, Range = settings.AttackRange,
            Detection = settings.DetectionRange, Interval = settings.AttackInterval, Delay = settings.AttackDelay,
            MaxHealth = unit.MaxHealth, Damage = settings.Damage, Offensive = 1, ThinkTimer = (entity.Index % 11) * 0.02f
        };
        actor.WarriorCombo = (byte)(unit.GetType() == typeof(WarriorUnit) ? 1 : 0);
        actor.LancerThrust = (byte)(unit is LancerUnit ? 1 : 0);
        if (unit is MonkUnit monk)
        {
            actor.MonkHealingEnabled = (byte)(monk.HealingEnabled ? 1 : 0);
            actor.MonkImpactRadius = monk.SpellImpactRadius;
        }
        Projectile projectile = unit switch
        {
            RangerUnit ranger => ranger.DotsProjectilePrefab,
            TowerUnit tower => tower.DotsProjectilePrefab,
            TownHall hall => hall.DotsProjectilePrefab,
            _ => null
        };
        actor.Projectile = projectile != null ? ProjectileSettings(projectile) : EnemySpawnSettings.Default.Projectile;
        if (unit is RangerUnit archer)
        {
            actor.ProjectileOffset = (Vector2)archer.DotsProjectileSpawnPosition - center;
            if (actor.Kind == GameplayKind.Archer) actor.Delay = archer.ConfigureDotsArrowTiming(actor.Delay);
        }
        else if (unit is TowerUnit or TownHall) actor.ProjectileOffset = (Vector2)unit.transform.position - center;
        if (unit is SheepUnit sheep) sheep.ConfigureDotsActor(ref actor);
        Gameplay.AttachActor(entity, actor);
        if (unit is WorkerUnit worker) Gameplay.AttachWorker(entity, worker.GetDotsGatheringProfiles());
        if (unit is StructureUnit structure)
        {
            int mask = (structure.CanStoreWood ? 1 : 0) | (structure.CanStoreGold ? 2 : 0) | (structure.CanStoreMeat ? 4 : 0);
            Gameplay.AttachBuilding(entity, mask, unit is TownHall, unit is ProductionBuilding, (byte)(unit is ArcheryRange ? 1 : unit is TowerUnit ? 2 : 0));
        }
        if (unit is SheepUnit node)
        {
            Simulation.EntityManager.AddComponentData(entity, new GameplayResource { Position = center, Radius = node.InteractionRadius,
                Type = (int)node.ResourceType, Capacity = 1, ExternalId = node.GetInstanceID(), RequiresKill = 1 });
            m_ResourceEntities[node] = entity;
        }
        unit.BindDots(entity);
        if (unit is ProductionBuilding production) production.InitializeProduction(m_Game, this);
    }

    public Entity RegisterResource(ResourceNodeBase node)
    {
        if (node == null || Gameplay == null) return Entity.Null;
        node.Initialize(this, m_Map);
        if (m_ResourceEntities.TryGetValue(node, out var known) && Gameplay.EntityManager.Exists(known)) return known;
        Entity entity = Gameplay.CreateResource(new GameplayResource { Position = (Vector2)node.DotsCenter,
            Radius = node.DotsRadius, Type = (int)node.ResourceType, Capacity = node.MaxWorkers, ExternalId = node.GetInstanceID() });
        m_ResourceEntities[node] = entity; return entity;
    }
    void RedistributeWorker(WorkerUnit worker, GameplayEvent exhausted)
    {
        if (Gameplay.IsMatchOver || !m_Map.CanServePathfindingRequests() ||
            !Gameplay.TryGetWorker(worker.DotsEntity, out var state) || state.Phase != WorkPhase.None) return;
        Vector3 previous = (Vector2)exhausted.Position;
        Vector3 start = worker.transform.position;
        ResourceNodeBase best = null;
        float bestDistance = float.PositiveInfinity;
        bool Safe(Vector3 point)
        {
            if (Outposts == null) return true;
            for (int index = 0; index < Outposts.CampCount; index++)
                if (Outposts.TryCamp(index, out var camp) && (point - camp).sqrMagnitude < 64) return false;
            return true;
        }

        foreach (var pair in m_ResourceEntities)
        {
            if (pair.Key is not ResourceNodeBase node || !node ||
                !Gameplay.TryGetResource(pair.Value, out var resource) || resource.Type != exhausted.ResourceType ||
                resource.IsDepleted || resource.Claims >= resource.Capacity) continue;
            Vector3 point = node.DotsCenter;
            if ((point - previous).sqrMagnitude > 64 || !Safe(point) ||
                Fog != null && !Fog.IsDisabled && !Fog.IsWorldPositionExplored(point)) continue;
            for (int side = 0; side < 8; side++)
            {
                float angle = side * Mathf.PI / 4;
                Vector3 approach = point + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (resource.Radius + .4f);
                var path = m_Map.FindPath(start, approach);
                if (path.Count == 0 || (path[path.Count - 1] - approach).sqrMagnitude > .8f) continue;
                float length = 0;
                bool safe = true;
                Vector3 from = start;
                foreach (var step in path)
                {
                    float segment = Vector3.Distance(from, step);
                    length += segment;
                    int samples = Mathf.Max(1, Mathf.CeilToInt(segment));
                    for (int sample = 1; sample <= samples && safe; sample++)
                        safe = Safe(Vector3.Lerp(from, step, (float)sample / samples));
                    if (!safe || length >= bestDistance) break;
                    from = step;
                }
                if (!safe || length >= bestDistance || length > 32) continue;
                best = node;
                bestDistance = length;
            }
        }

        if (best != null) worker.TryAssignResourceNode(best);
        else if (m_Game.TryFindClosestTownHall(start, out var townHall))
        {
            Vector3 entrance = townHall.transform.position +
                (start - townHall.transform.position).normalized * 2.5f;
            Gameplay.SetDestination(worker.DotsEntity, (Vector2)entrance);
        }
    }

    public Entity ResourceEntity(IResourceNode node)
    {
        if (node is ResourceNodeBase resource) return RegisterResource(resource);
        if (node is Unit unit) return ProxyFor(unit);
        return Entity.Null;
    }
    public void UnregisterResource(MonoBehaviour node)
    {
        if (Gameplay != null && Gameplay.World != null && Gameplay.World.IsCreated && m_ResourceEntities.TryGetValue(node, out var entity)) Gameplay.Remove(entity);
        m_ResourceEntities.Remove(node);
        if (node is ResourceNodeBase resource) resource.Unbind(this);
    }
    public bool AssignResource(WorkerUnit worker, IResourceNode node)
    {
        Entity entity = ResourceEntity(node);
        bool assigned = Gameplay.AssignResource(ProxyFor(worker), entity);
        SynchronizeResourceClaims(); // Collider state must match before the next navigation capture.
        return assigned;
    }
    public void FlashWorkerResource(WorkerUnit worker)
    {
        if (Gameplay == null || !Gameplay.TryGetWorker(worker.DotsEntity, out var data)
            || data.Phase != WorkPhase.Gathering || data.Node == Entity.Null) return;
        FlashResource(data.Node);
    }

    public void ApplyGatherImpact(WorkerUnit worker, int resourceType)
    {
        if (ProceduralMapRuntime.IsCompositionBlocked || Time.timeScale <= 0f ||
            !Gameplay.TryGatherAtImpact(worker.DotsEntity, resourceType, out var gather)) return;

        FlashResource(gather.ResourceNode);
        m_Game.ShowGatherPopup(gather.Amount, (ResourceType)gather.ResourceType,
            new Vector3(gather.Position.x, gather.Position.y), worker);
    }

    private void FlashResource(Entity node)
    {
        foreach (var pair in m_ResourceEntities)
            if (pair.Value == node && pair.Key != null && pair.Key is IResourceNode visual) { visual.Hit(); break; }
    }
    public bool TryResourceClaimState(IResourceNode node, out GameplayResource resource)
    { resource = default; return Gameplay != null && Gameplay.TryGetResource(ResourceEntity(node), out resource); }
    public bool ClaimResource(IResourceNode node)
    { bool claimed = Gameplay.TryClaim(ResourceEntity(node)); SynchronizeResourceClaims(); return claimed; }
    public void ReleaseResource(IResourceNode node)
    { Gameplay.Release(ResourceEntity(node)); SynchronizeResourceClaims(); }

    void SynchronizeResourceClaims()
    {
        int guardians = 0;
        m_DeletedResources.Clear();
        foreach (var pair in m_ResourceEntities)
        {
            if (pair.Key == null) { m_DeletedResources.Add(pair.Key); continue; }
            if (pair.Key is ResourceNodeBase resource && Gameplay.TryGetResource(pair.Value, out var data))
            {
                resource.ApplyDotsClaims(data.Claims, data.IsDepleted);
                if (guardians < 3 && Gameplay.ResearchPhase == 2 && data.GuardianDay > 0 && data.GuardianDay == Gameplay.ResearchDay)
                    ShowTreeSpirit(guardians++, resource.transform.position);
            }
        }
        for (int i = guardians; i < m_TreeSpirits.Length; i++)
            if (m_TreeSpirits[i] != null) m_TreeSpirits[i].enabled = false;
        foreach (var deleted in m_DeletedResources) UnregisterResource(deleted);
    }
    public event System.Action<GameplayEvent> PresentationEvent;
    internal event System.Action<StructureUnit> ConstructionStarted;
    internal event System.Action<ProductionBuilding> TrainingStarted;
    void SynchronizeGameplay()
    {
        if (Gameplay == null || Gameplay.World == null || !Gameplay.World.IsCreated) return;
        SynchronizeResourceClaims();
        m_ViewSnapshot.Clear();
        foreach (var pair in m_Proxies) m_ViewSnapshot.Add(pair);
        foreach (var pair in m_ViewSnapshot)
        {
            if (pair.Key == null)
            {
                Gameplay.Remove(pair.Value); m_Proxies.Remove(pair.Key); m_BodyOffsets.Remove(pair.Key);
                continue;
            }
            if (Gameplay.TryGetActor(pair.Value, out var actor, out var body))
                pair.Key.ApplyDotsSnapshot(actor, body, m_BodyOffsets[pair.Key]);
        }
        while (Gameplay.TryTakeEvent(out var evt))
        {
            PresentationEvent?.Invoke(evt);
            if (evt.Kind == GameplayEventKind.ResourceExhausted && ViewFor(evt.Entity) is WorkerUnit reassigned)
                RedistributeWorker(reassigned, evt);
            if (evt.Kind == GameplayEventKind.ExtraTree) FlashResource(evt.ResourceNode);
            if (evt.Kind == GameplayEventKind.Treasure && ViewFor(evt.Entity) is WorkerUnit finder)
                m_Game.ShowGatherPopup(evt.Amount, ResourceType.Gold, new Vector3(evt.Position.x, evt.Position.y), finder);
            if (evt.Kind == GameplayEventKind.MonkHeal && ViewFor(evt.Source) is MonkUnit monk && ViewFor(evt.Entity) is Unit recipient)
                monk.PlayHealEffect(recipient);
            else if (evt.Kind == GameplayEventKind.TrainComplete && m_TrainingViews.Remove(evt.RequestId, out var request))
            {
                using var sample = TrainingCompleteMarker.Auto();
                if (request.Building != null && request.Building.CurrentState != UnitState.Dead)
                {
                    request.Building.SpawnDotsView(request.Prefab);
                    if (!string.IsNullOrWhiteSpace(request.Message)) m_Game.ShowTextPopup(request.Message, Color.green, request.Building.transform.position, .65f);
                }
                m_Game.CompleteActionUI(request.UiId);
            }
            else if ((evt.Kind == GameplayEventKind.ConstructionMiddle || evt.Kind == GameplayEventKind.ConstructionComplete)
                && m_ConstructionViews.TryGetValue(evt.RequestId, out var process))
            {
                process.ApplyDotsStage(evt.Kind == GameplayEventKind.ConstructionComplete);
                if (evt.Kind == GameplayEventKind.ConstructionComplete) m_ConstructionViews.Remove(evt.RequestId);
            }
            else if (evt.Kind == GameplayEventKind.Deposit && Gameplay.TryGetActor(evt.Entity, out _, out var body))
            {
                using var sample = DepositPopupMarker.Auto();
                m_UnitsById.TryGetValue(body.ExternalId, out var worker);
                var position = new Vector3(body.Position.x, body.Position.y);
                m_Game.ShowDepositPopup((ResourceType)evt.ResourceType, evt.Amount, new Vector3(evt.Position.x, evt.Position.y),
                    worker, Color.yellow, position + Vector3.up * 0.5f);
            }
        }
        foreach (var pair in m_TrainingViews)
        {
            var building = pair.Value.Building;
            if (building == null || !Gameplay.TryGetActor(building.DotsEntity, out _, out var body))
            { m_RemovedTraining.Add(pair.Key); continue; }
            if (body.Health <= 0)
            {
                if (!string.IsNullOrEmpty(pair.Value.UiId)) m_Game.CompleteActionUI(pair.Value.UiId);
                continue; // Retain the context until the native producer and its queue are removed.
            }
            var producer = Gameplay.EntityManager.GetComponentData<GameplayProducer>(building.DotsEntity);
            var queue = Gameplay.EntityManager.GetBuffer<TrainingRequest>(building.DotsEntity);
            if (queue.Length > 0 && producer.CurrentRequest == pair.Key) m_Game.UpdateActionUIProgress(pair.Value.UiId, producer.Elapsed / queue[0].Duration);
        }
        foreach (int id in m_RemovedTraining)
        {
            if (m_Game != null) m_Game.CompleteActionUI(m_TrainingViews[id].UiId);
            m_TrainingViews.Remove(id);
        }
        m_RemovedTraining.Clear();
        m_Game?.RefreshDotsWallet(Gameplay.Wallet);
    }

    void RemoveTrainingFor(ProductionBuilding building)
    {
        foreach (var pair in m_TrainingViews)
            if (pair.Value.Building == building) m_RemovedTraining.Add(pair.Key);
        foreach (int id in m_RemovedTraining)
        {
            if (m_Game != null) m_Game.CompleteActionUI(m_TrainingViews[id].UiId);
            m_TrainingViews.Remove(id);
        }
        m_RemovedTraining.Clear();
    }

    public bool EnqueueTraining(ProductionBuilding building, ActionSO action, GameObject prefab, float duration, string message)
    {
        if (!IsSceneBound || building == null || !building.IsProductionOwner(m_Game) || action == null
            || Simulation.Paused || !CanUsePrefab(prefab)) return false;
        int id = m_NextRequestId++;
        if (!Gameplay.EnqueueTraining(building.DotsEntity, id, duration)) return false;
        TrainingStarted?.Invoke(building);
        m_TrainingViews[id] = new TrainingView { Building = building, Prefab = prefab, Action = action, UiId = m_Game.EnqueueActionUI(action, building), Message = message };
        return true;
    }
    public void BeginConstruction(StructureUnit structure, BuildingProcess process, float duration)
    {
        int id = m_NextRequestId++;
        if (Gameplay.BeginConstruction(ProxyFor(structure), duration, id))
        {
            m_ConstructionViews[id] = process;
            m_SaveConstructionActions[structure.DotsEntity] = process.SaveAction;
            ConstructionStarted?.Invoke(structure);
        }
    }
    public bool CanUsePrefab(GameObject prefab)
    {
        if (prefab == null || Gameplay == null || Gameplay.IsMatchOver) return false;
        if (prefab.GetComponent<EnemyUnit>() != null) return true;
        if ((prefab.GetComponent<ArcheryRange>() != null || prefab.GetComponent<RangerUnit>() != null) && !Gameplay.CanUseArchery) return false;
        return prefab.GetComponent<TowerUnit>() == null || Gameplay.CanUseTowers;
    }
    public GameObject SpawnGameplay(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (!CanUsePrefab(prefab)) return null;
        if (prefab.TryGetComponent<EnemyUnit>(out _)) { SpawnEnemy(prefab, position); return null; }
        var view = Instantiate(prefab, position, rotation, parent);
        if (view.TryGetComponent<Unit>(out var unit)) Register(unit);
        if (view.TryGetComponent<ResourceNodeBase>(out var resource)) RegisterResource(resource);
        return view;
    }
}
