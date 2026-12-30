using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace RTS.DOTS
{
    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
    [UpdateBefore(typeof(SwarmSimulationSystem))]
    public partial class GameplaySimulationSystem : SystemBase
    {
        EntityQuery m_Actors, m_Workers, m_Buildings, m_Depots, m_Resources, m_Bodies;
        NativeParallelHashMap<Entity, TargetSnapshot> m_Targets;
        NativeParallelMultiHashMap<int2, TargetSnapshot> m_Spatial;
        NativeQueue<GameplayEvent> m_Events;
        NativeQueue<DamageEvent> m_Damage;
        NativeQueue<ProjectileRequest> m_Shots;
        NativeQueue<MonkHealRequest> m_MonkHeals;
        NativeArray<byte> m_Walkable;
        NativeArray<int> m_Costs, m_Parents, m_Heap, m_Positions, m_Stamps, m_Field;
        NativeArray<GameplayPathStats> m_PathStats;
#if UNITY_EDITOR
        // Experiment controls for Tools/NavBench.cs. Neither option ships in a player.
        public bool BenchmarkFullReset, BenchmarkNoField;
#endif
        public GameplayPathStats LastPathStats => m_PathStats.IsCreated ? m_PathStats[0] : default;
        float2 m_Origin;
        int2 m_Size;
        float m_CellSize;
        int m_PathCursor;
        public int ResearchDay { get; set; } = 1;
        public int ResearchPhase { get; set; }
        NativeList<Entity> m_MarkedTargets;
        SwarmSimulationSystem m_Combat;
        public Entity WalletEntity { get; private set; }
        public bool IsConfigured => m_Walkable.IsCreated;
        public int ActorCount => m_Actors.CalculateEntityCount();
        public long TickCount { get; private set; }
        public int PathBudget { get; set; } = 16;
        public bool GatherOnImpact { get; set; }
        public PlayerWallet Wallet => EntityManager.GetComponentData<PlayerWallet>(WalletEntity);

        protected override void OnCreate()
        {
            m_Actors = GetEntityQuery(typeof(GameplayActor), typeof(CombatBody), typeof(GameplayWaypoint));
            m_Workers = GetEntityQuery(typeof(GameplayWorker), typeof(GameplayActor));
            m_Buildings = GetEntityQuery(typeof(GameplayConstruction), typeof(GameplayActor));
            m_Depots = GetEntityQuery(typeof(GameplayDepot), typeof(CombatBody));
            m_Resources = GetEntityQuery(typeof(GameplayResource));
            m_Bodies = GetEntityQuery(typeof(CombatBody));
            m_Targets = new NativeParallelHashMap<Entity, TargetSnapshot>(16384, Allocator.Persistent);
            m_Spatial = new NativeParallelMultiHashMap<int2, TargetSnapshot>(65536, Allocator.Persistent);
            m_Events = new NativeQueue<GameplayEvent>(Allocator.Persistent);
            m_Damage = new NativeQueue<DamageEvent>(Allocator.Persistent);
            m_MarkedTargets = new NativeList<Entity>(Allocator.Persistent);
            m_Shots = new NativeQueue<ProjectileRequest>(Allocator.Persistent);
            m_MonkHeals = new NativeQueue<MonkHealRequest>(Allocator.Persistent);
            WalletEntity = EntityManager.CreateEntity(typeof(PlayerWallet), typeof(PlayerResearch), typeof(MatchStatistics));
        }

        public void ConfigureGrid(float2 origin, int2 size, float cellSize, byte[] walkable)
        { RequireSnapshotMutable();
            if (size.x <= 0 || size.y <= 0 || cellSize <= 0 || walkable == null || walkable.Length != size.x * size.y)
                throw new ArgumentException("Invalid gameplay navigation grid.");
            Dependency.Complete(); DisposeGrid();
            m_Origin = origin; m_Size = size; m_CellSize = cellSize;
            m_Walkable = new NativeArray<byte>(walkable, Allocator.Persistent);
            m_Costs = new NativeArray<int>(walkable.Length, Allocator.Persistent);
            m_Parents = new NativeArray<int>(walkable.Length, Allocator.Persistent);
            m_Heap = new NativeArray<int>(walkable.Length, Allocator.Persistent);
            m_Positions = new NativeArray<int>(walkable.Length, Allocator.Persistent);
            m_Stamps = new NativeArray<int>(walkable.Length, Allocator.Persistent);
            m_Field = new NativeArray<int>(checked(2 * walkable.Length), Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            m_PathStats = new NativeArray<GameplayPathStats>(1, Allocator.Persistent);
            foreach (var actor in SystemAPI.Query<RefRW<GameplayActor>>())
                if (actor.ValueRO.Moving != 0) actor.ValueRW.PathDirty = 1;
        }

        public void AttachActor(Entity entity, GameplayActor actor)
        { RequireSnapshotMutable();
            World.GetOrCreateSystemManaged<SwarmSimulationSystem>().EnsureSaveIdentity(entity);
            actor.RandomSeed = entity.Index; // Persist the original seed so remapping Entity does not change sheep RNG.
            actor.Interval = math.max(0.1f, actor.Interval); actor.Delay = math.max(0, actor.Delay);
            actor.Windup = -1; actor.Facing = new float2(1, 0);
            if (actor.Kind is GameplayKind.Worker or GameplayKind.Soldier or GameplayKind.Archer or GameplayKind.Monk)
            {
                var body = EntityManager.GetComponentData<CombatBody>(entity);
                body.HealCapacity = actor.MaxHealth > 0 ? actor.MaxHealth : (int)math.ceil(body.Health);
                EntityManager.SetComponentData(entity, body);
            }
            EntityManager.AddComponentData(entity, actor);
            EntityManager.AddBuffer<GameplayWaypoint>(entity);
        }
        public void AttachWorker(Entity entity, GatheringProfileData[] profiles)
        { RequireSnapshotMutable();
            EntityManager.AddComponentData(entity, new GameplayWorker());
            var buffer = EntityManager.AddBuffer<GatheringProfileData>(entity);
            if (profiles != null) foreach (var profile in profiles) buffer.Add(profile);
        }
        public void AttachBuilding(Entity entity, int resourceMask, bool townHall, bool producer, byte requiredTechnology = 0)
        { RequireSnapshotMutable();
            EntityManager.AddComponentData(entity, new GameplayConstruction { RequiredTechnology = requiredTechnology });
            EntityManager.AddComponentData(entity, new GameplayDepot { ResourceMask = resourceMask, TownHall = (byte)(townHall ? 1 : 0) });
            if (producer) { EntityManager.AddComponentData(entity, new GameplayProducer { RequiresArchery = (byte)(requiredTechnology == 1 ? 1 : 0) }); EntityManager.AddBuffer<TrainingRequest>(entity); }
        }
        public Entity CreateResource(GameplayResource resource)
        { RequireSnapshotMutable();
            Entity entity = EntityManager.CreateEntity(typeof(GameplayResource), typeof(SaveIdentity));
            World.GetOrCreateSystemManaged<SwarmSimulationSystem>().EnsureSaveIdentity(entity);
            EntityManager.SetComponentData(entity, resource); return entity;
        }
        public bool TryGetActor(Entity entity, out GameplayActor actor, out CombatBody body)
        {
            actor = default; body = default;
            if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<GameplayActor>(entity)) return false;
            actor = EntityManager.GetComponentData<GameplayActor>(entity); body = EntityManager.GetComponentData<CombatBody>(entity); return true;
        }
        public bool TryGetWorker(Entity entity, out GameplayWorker worker)
        {
            worker = default; if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<GameplayWorker>(entity)) return false;
            worker = EntityManager.GetComponentData<GameplayWorker>(entity); return true;
        }
        public bool TryGetResource(Entity entity, out GameplayResource resource)
        {
            resource = default; if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<GameplayResource>(entity)) return false;
            resource = EntityManager.GetComponentData<GameplayResource>(entity); return true;
        }
        public bool TryClaim(Entity entity)
        { RequireSnapshotMutable();
            if (IsMatchOver) return false;
            if (!TryGetResource(entity, out var resource) || resource.IsDepleted || resource.Claims >= resource.Capacity) return false;
            resource.Claims++; EntityManager.SetComponentData(entity, resource); return true;
        }
        public void Release(Entity entity)
        { RequireSnapshotMutable(); if (TryGetResource(entity, out var resource)) { resource.Claims = math.max(0, resource.Claims - 1); EntityManager.SetComponentData(entity, resource); } }
        public void CancelWork(Entity entity)
        { RequireSnapshotMutable();
            if (!TryGetWorker(entity, out var worker)) return;
            bool wasSheltered = worker.Phase == WorkPhase.Sheltered;
            bool wasBuilding = worker.Phase == WorkPhase.Constructing;
            Release(worker.Node);
            if (EntityManager.Exists(worker.Structure) && EntityManager.HasComponent<GameplayConstruction>(worker.Structure))
            {
                var build = EntityManager.GetComponentData<GameplayConstruction>(worker.Structure);
                if (build.Worker == entity) { build.Worker = Entity.Null; EntityManager.SetComponentData(worker.Structure, build); }
            }
            worker.Node = worker.Depot = worker.Structure = worker.Shelter = Entity.Null; worker.Timer = 0; worker.Phase = WorkPhase.None;
            EntityManager.SetComponentData(entity, worker);
            var body = EntityManager.GetComponentData<CombatBody>(entity); if (body.Health > 0) body.Targetable = 1;
            if ((wasSheltered || wasBuilding) && IsConfigured) body.Position = body.PreviousPosition = GameplayMath.NearestWalkable(body.Position, body.Radius, m_Origin, m_CellSize, m_Size, m_Walkable);
            EntityManager.SetComponentData(entity, body);
            var actor = EntityManager.GetComponentData<GameplayActor>(entity); actor.Target = Entity.Null; actor.Task = GameplayTask.None; actor.State = GameplayState.Idle; actor.Moving = 0; actor.PathDirty = 0; actor.Windup = -1;
            EntityManager.SetComponentData(entity, actor); EntityManager.GetBuffer<GameplayWaypoint>(entity).Clear();
        }
        public bool AssignResource(Entity entity, Entity node)
        { RequireSnapshotMutable();
            if (IsMatchOver) return false;
            if (!TryGetWorker(entity, out var worker) || !TryGetResource(node, out var resource)) return false;
            if (resource.IsDepleted) return false;
            if (worker.Node == node) return true;
            // The first claim opens the collider. Only back off after both route attempts failed.
            if (worker.WaitingForRoute(node, World.Time.ElapsedTime)) return false;
            bool supported = false;
            foreach (var profile in EntityManager.GetBuffer<GatheringProfileData>(entity)) if (profile.ResourceType == resource.Type) { supported = true; break; }
            if (!supported || resource.Claims >= resource.Capacity) return false;
            bool deliverPreviousCargo = worker.Carried > 0 && worker.ResourceType != resource.Type;
            CancelWork(entity); TryClaim(node); worker = EntityManager.GetComponentData<GameplayWorker>(entity);
            // Several fixed ticks can run before the bridge sees the first claim.
            // Block the retry immediately, even before the collider changes the map version.
            if (UsesClaimColliders && resource.Type == 0 && resource.Claims == 0)
                NavigationPending = true;
            worker.Node = node;
            if (!deliverPreviousCargo) worker.ResourceType = resource.Type;
            worker.Phase = deliverPreviousCargo ? WorkPhase.Depositing : WorkPhase.Gathering;
            EntityManager.SetComponentData(entity, worker); return true;
        }

        public bool TryGatherAtImpact(Entity entity, int resourceType, out GameplayEvent gather)
        {
            gather = default;
            if (!GatherOnImpact || !IsConfigured || IsMatchOver || SnapshotFenced || m_Combat == null || m_Combat.Paused
                || !TryGetWorker(entity, out var worker) || worker.Phase != WorkPhase.Gathering
                || worker.ResourceType != resourceType || !TryGetResource(worker.Node, out var node) || node.Type != resourceType || node.IsDepleted
                || !TryGetActor(entity, out var actor, out var body) || body.Health <= 0)
                return false;

            bool hasBody = EntityManager.HasComponent<CombatBody>(worker.Node);
            var targetBody = hasBody ? EntityManager.GetComponentData<CombatBody>(worker.Node) : default;
            if (node.RequiresKill != 0 && hasBody && targetBody.Health > 0)
            {
                // A live knife contact deals damage but never collects meat on the same frame.
                if (actor.Target == worker.Node && actor.State == GameplayState.Attacking
                    && GameplayMath.DistanceToBody(body.Position, targetBody) <= actor.Range)
                {
                    m_Combat.QueueDamage(worker.Node, actor.Damage, entity);
                    m_Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.AttackImpact,
                        Entity = entity, Position = body.Position, AttackCue = GameplayAttackCue.Sword });
                }
                return false;
            }
            var point = hasBody ? targetBody.Position : node.Position;
            float2 contact = AxeContact(body, node, point, m_Origin, m_CellSize, m_Size, m_Walkable);
            if (!IsGatherInRange(body, node, contact, true))
                return false;

            foreach (var candidate in EntityManager.GetBuffer<GatheringProfileData>(entity))
            {
                var profile = candidate;
                if (profile.ResourceType != resourceType || actor.State != profile.State || actor.Task != profile.Task) continue;
                float woodMultiplier = (Research.Unlocked != 0 ? m_ResearchDefinition.WoodMultiplier : 1) * RegionalWoodFactor;
                using var trees = Upgrades.Has(Evolution.GiantAxe) && node.Type == 0
                    ? m_Resources.ToEntityArray(Allocator.Temp) : default;
                var extra = GameplayEconomyJob.HarvestBonus(Upgrades, worker.Node, ref node, ref profile,
                    trees, GetComponentLookup<GameplayResource>(), m_Events, entity);
                gather = CollectResource(entity, ref worker, ref actor, ref node, profile, point, woodMultiplier, CargoMultiplier,
                    Upgrades, trees, GetComponentLookup<GameplayResource>(), m_Events);
                EntityManager.SetComponentData(worker.Node, node);
                if (extra > 0 && gather.Amount > 0) AddResources(0, extra, 0);
                EntityManager.SetComponentData(entity, worker);
                EntityManager.SetComponentData(entity, actor);
                if (gather.Amount <= 0) return false;
                m_Events.Enqueue(gather);
                return true;
            }
            return false;
        }

        internal static float GatherContactRadius(CombatBody body, GameplayResource node)
            => node.Radius + body.Radius * (node.RequiresKill != 0 || node.Type > 1 ? 1f : .55f);

        internal static float2 ChopStand(float2 trunk, float treeRadius, float workerRadius, float side, int index)
        {
            float reach = index < 2 ? treeRadius : index < 4 ? treeRadius + workerRadius * .55f - .025f : treeRadius * .83f;
            return trunk + new float2(reach * (index % 2 == 0 ? side : -side), 0);
        }

        public void AddChopApproaches(CombatBody body, GameplayResource tree, System.Collections.Generic.List<float2> positions)
        {
            float2 trunk = GatherOnImpact
                ? AxeContact(body, tree, tree.Position, m_Origin, m_CellSize, m_Size, m_Walkable)
                : tree.Position;
            for (int i = 0; i < 6; i++) positions.Add(ChopStand(trunk, tree.Radius, body.Radius, 1, i));
        }

        internal static float2 AxeContact(CombatBody body, GameplayResource node, float2 point,
            float2 origin, float cellSize, int2 size, NativeArray<byte> walkable)
        {
            if (node.Type != 0 || node.RequiresKill != 0) return point;
            // The trunk starts 22 px above the pivot, and the axe lands below the worker's centre.
            float lift = math.min(.55f, body.Radius * 1.28f);
            for (int i = 0; i < 3; i++)
            {
                // A dense grove can block the lower corners of the normal pose across the tile boundary.
                float height = i == 0 ? lift : i == 1 ? lift * .5f : lift + .22f;
                float2 target = point + new float2(0, height);
                float2 side = new float2(node.Radius, 0);
                if (SwarmMath.Fits(target + side, body.Radius, origin, cellSize, size, walkable) ||
                    SwarmMath.Fits(target - side, body.Radius, origin, cellSize, size, walkable)) return target;
            }
            return point;
        }

        internal static bool IsGatherInRange(CombatBody body, GameplayResource node, float2 point, bool animated)
        {
            float2 gap = math.abs(body.Position - point);
            // The axe swings horizontally. A worker directly below the tree misses the trunk.
            if (node.Type == 0 && node.RequiresKill == 0)
            {
                if (gap.y > math.min(.26f, gap.x + .08f)) return false;
                // Leave room for the animated axe rather than stopping inside the trunk on the way to a side.
                if (animated && (gap.x < node.Radius * .72f || gap.y > .11f)) return false;
            }
            return math.length(gap) <= GatherContactRadius(body, node) + .08f;
        }

        internal static GameplayEvent CollectResource(Entity entity, ref GameplayWorker worker, ref GameplayActor actor,
            ref GameplayResource node, GatheringProfileData profile, float2 point, float woodMultiplier,
            float cargoMultiplier, Evolution effects, NativeArray<Entity> trees, ComponentLookup<GameplayResource> resources,
            NativeQueue<GameplayEvent> events)
        {
            int amount = EffectiveGatherAmount(profile.Amount, profile.ResourceType == 0 ? woodMultiplier : 1);
            int capacity = EffectiveGatherAmount(profile.Capacity, cargoMultiplier);
            int previous = worker.Carried;
            int taken = math.min(amount, math.max(0, capacity - previous));
            if (node.InitialStock > 0)
            {
                taken = math.min(taken, node.RemainingStock);
                ReduceStock(ref node, taken, worker.Node, entity, events);
                if (taken > 0 && node.Type == 0 && effects.Has(Evolution.GiantAxe))
                {
                    foreach (var other in trees)
                    {
                        if (other == worker.Node) continue;
                        var tree = resources[other];
                        if (tree.Type != 0 || tree.InitialStock <= 0 || tree.IsDepleted ||
                            math.distancesq(node.Position, tree.Position) > 6.25f) continue;
                        int bonus = math.min(taken, math.min(tree.RemainingStock, capacity - previous - taken));
                        if (bonus == 0) break;
                        tree.Harvests++;
                        ReduceStock(ref tree, bonus, other, entity, events);
                        resources[other] = tree;
                        events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.ExtraTree,
                            Entity = entity, ResourceNode = other });
                        taken += bonus;
                        break;
                    }
                }
            }
            worker.Carried += taken;
            if (worker.Carried >= capacity || node.IsDepleted && worker.Carried > 0)
            {
                worker.Phase = WorkPhase.Depositing;
                worker.Timer = 0f;
                actor.Task = GameplayTask.ReturnResource;
                actor.State = GameplayState.Idle;
            }
            return new GameplayEvent { Kind = GameplayEventKind.Gather, Entity = entity, ResourceNode = worker.Node,
                Amount = worker.Carried - previous, Position = point, ResourceType = worker.ResourceType };
        }
        static void ReduceStock(ref GameplayResource node, int taken, Entity resource, Entity worker,
            NativeQueue<GameplayEvent> events)
        {
            int previous = node.RemainingStock;
            node.RemainingStock -= taken;
            if (taken == 0 || node.RemainingStock > node.InitialStock / 5) return;
            bool depleted = node.IsDepleted;
            if (!depleted && previous <= node.InitialStock / 5) return;
            events.Enqueue(new GameplayEvent
            {
                Kind = depleted ? GameplayEventKind.ResourceDepleted : GameplayEventKind.ResourceLow,
                ResourceNode = resource, Entity = worker, ResourceType = node.Type, Position = node.Position
            });
        }

        public void SetDestination(Entity entity, float2 destination, bool playerCommand = false)
        { RequireSnapshotMutable();
            if (IsMatchOver) return;
            if (!TryGetActor(entity, out var actor, out var body) || body.Health <= 0 || actor.Speed <= 0) return;
            if (playerCommand) { CancelWork(entity); actor = EntityManager.GetComponentData<GameplayActor>(entity); actor.Target = Entity.Null; actor.Task = GameplayTask.None; actor.Windup = -1; actor.SuppressAcquire = 1; }
            actor.Pursuing = 0;
            if (actor.Moving != 0 && math.distancesq(actor.Destination, destination) < 0.01f) return;
            actor.LancerBackdash = actor.RangedBackdash = 0;
            actor.Destination = destination; actor.Moving = 1; actor.PathDirty = 1; actor.State = GameplayState.Moving;
            EntityManager.SetComponentData(entity, actor); EntityManager.GetBuffer<GameplayWaypoint>(entity).Clear();
        }
        public void Stop(Entity entity)
        { RequireSnapshotMutable();
            if (IsMatchOver) return;
            if (!TryGetActor(entity, out var actor, out _)) return;
            if (actor.LancerBackdash > 0 || actor.RangedBackdash > 0) actor.State = GameplayState.Idle;
            actor.LancerBackdash = actor.RangedBackdash = 0;
            actor.Moving = 0; actor.PathDirty = 0; EntityManager.SetComponentData(entity, actor); EntityManager.GetBuffer<GameplayWaypoint>(entity).Clear();
        }
        public void Attack(Entity entity, Entity target)
        { RequireSnapshotMutable();
            if (IsMatchOver) return;
            if (!TryGetActor(entity, out var actor, out var body) || body.Health <= 0) return;
            CancelWork(entity); actor = EntityManager.GetComponentData<GameplayActor>(entity);
            actor.LancerBackdash = actor.RangedBackdash = 0;
            actor.Pursuing = 0;
            actor.Target = target; actor.Task = target == Entity.Null ? GameplayTask.None : GameplayTask.Attack; actor.Windup = -1; actor.SuppressAcquire = 0;
            EntityManager.SetComponentData(entity, actor);
        }
        public void SetStance(Entity entity, bool offensive)
        { RequireSnapshotMutable();
            if (IsMatchOver) return;
            if (!TryGetActor(entity, out var actor, out _)) return;
            actor.Offensive = (byte)(offensive ? 1 : 0);
            if (!offensive) { actor.Pursuing = 0; actor.Target = Entity.Null; actor.Windup = -1; actor.LancerBackdash = actor.RangedBackdash = 0; actor.Moving = 0; actor.State = GameplayState.Idle; actor.Task = GameplayTask.None; }
            EntityManager.SetComponentData(entity, actor);
        }
        public void AssignConstruction(Entity entity, Entity structure)
        { RequireSnapshotMutable();
            if (IsMatchOver) return;
            if (!TryGetWorker(entity, out _)) return;
            CancelWork(entity); var worker = EntityManager.GetComponentData<GameplayWorker>(entity); worker.Structure = structure; worker.Phase = WorkPhase.Constructing;
            EntityManager.SetComponentData(entity, worker);
            var actor = EntityManager.GetComponentData<GameplayActor>(entity); actor.Task = GameplayTask.Build; EntityManager.SetComponentData(entity, actor);
        }
        public void SetDepot(Entity entity, Entity depot)
        { RequireSnapshotMutable();
            if (IsMatchOver) return;
            if (!TryGetWorker(entity, out var worker) || worker.Carried <= 0) return;
            worker.Depot = depot; worker.Phase = WorkPhase.Depositing; EntityManager.SetComponentData(entity, worker);
        }
        public void Shelter(Entity entity, Entity hall)
        { RequireSnapshotMutable();
            if (RecallRoute(entity, hall, out var entrance, out _) != GroupCommandResult.Accepted) return;
            CancelWork(entity);
            var worker = EntityManager.GetComponentData<GameplayWorker>(entity);
            worker.Shelter = hall;
            worker.Phase = WorkPhase.ReturningToShelter;
            EntityManager.SetComponentData(entity, worker);
            SetDestination(entity, entrance);
        }
        public bool ShelterNewWorker(Entity entity, Entity hall)
        {
            RequireSnapshotMutable();
            if (IsMatchOver || !TryGetWorker(entity, out _) ||
                !TryGetActor(entity, out _, out var body) || body.Health <= 0 ||
                !TryGetActor(hall, out var hallActor, out var hallBody) || hallBody.Health <= 0 ||
                hallActor.Kind != GameplayKind.TownHall || hallBody.Faction != body.Faction) return false;

            CancelWork(entity);
            var worker = EntityManager.GetComponentData<GameplayWorker>(entity);
            worker.Shelter = hall;
            worker.Phase = WorkPhase.Sheltered;
            body.Position = body.PreviousPosition = hallBody.Position;
            body.Targetable = 0;
            EntityManager.SetComponentData(entity, worker);
            EntityManager.SetComponentData(entity, body);
            return true;
        }

        public void LeaveShelter(Entity entity, float2 origin, float2 exit)
        { RequireSnapshotMutable();
            if (IsMatchOver) return;
            if (!TryGetWorker(entity, out var sheltered) || sheltered.Phase != WorkPhase.Sheltered) return;
            CancelWork(entity); var body = EntityManager.GetComponentData<CombatBody>(entity);
            body.Position = body.PreviousPosition = GameplayMath.NearestWalkable(origin, body.Radius, m_Origin, m_CellSize, m_Size, m_Walkable); body.Targetable = 1;
            EntityManager.SetComponentData(entity, body); SetDestination(entity, exit);
        }
        public bool BeginConstruction(Entity entity, float duration, int requestId)
        { RequireSnapshotMutable();
            if (IsMatchOver) return false;
            if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<GameplayConstruction>(entity)) return false;
            byte required = EntityManager.GetComponentData<GameplayConstruction>(entity).RequiredTechnology;
            if ((required == 1 && !CanUseArchery) || (required == 2 && !CanUseTowers)) return false;
            EntityManager.SetComponentData(entity, new GameplayConstruction { RequiredTechnology = required, Active = 1, Duration = math.max(0.01f, duration), RequestId = requestId }); return true;
        }
        public bool EnqueueTraining(Entity entity, int requestId, float duration)
        { RequireSnapshotMutable();
            if (IsMatchOver) return false;
            if (duration <= 0 || float.IsNaN(duration) || float.IsInfinity(duration)) return false;
            if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<GameplayProducer>(entity)) return false;
            if (!EntityManager.HasComponent<CombatBody>(entity) || EntityManager.GetComponentData<CombatBody>(entity).Health <= 0) return false;
            if (EntityManager.GetComponentData<GameplayProducer>(entity).RequiresArchery != 0 && !CanUseArchery) return false;
            EntityManager.GetBuffer<TrainingRequest>(entity).Add(new TrainingRequest { RequestId = requestId, Duration = math.max(0.01f, duration * TrainingMultiplier) }); return true;
        }
        public void AddResources(int wood, int gold, int meat)
        { RequireSnapshotMutable();
            if (IsMatchOver) return;
            var wallet = Wallet; wallet.Wood += wood; wallet.Gold += gold; wallet.Meat += meat;
            EntityManager.SetComponentData(WalletEntity, wallet);
            RecordWalletAdjustment(wood, gold, meat);
        }
        public bool TryTakeEvent(out GameplayEvent value) => m_Events.TryDequeue(out value);
        public void Remove(Entity entity)
        { RequireSnapshotMutable();
            if (!EntityManager.Exists(entity)) return;
            CancelWork(entity); EntityManager.DestroyEntity(entity);
        }
        public void ResetGameplay()
        { RequireSnapshotMutable();
            Dependency.Complete(); EntityManager.DestroyEntity(m_Actors); EntityManager.DestroyEntity(m_Resources);
            EntityManager.SetComponentData(WalletEntity, new PlayerWallet()); m_Events.Clear(); m_Damage.Clear(); m_Shots.Clear(); m_MonkHeals.Clear(); TickCount = 0;
            EntityManager.SetComponentData(WalletEntity, new PlayerResearch()); m_ResearchConfigured = false;
            EntityManager.SetComponentData(WalletEntity, new MatchStatistics());
            Outcome = MatchOutcome.Running; SurvivalNights = OutpostCount = RemainingOutposts = 0;
        }

        void GuardTrees(float dt, NativeArray<Entity> depots)
        {
            using var resources = m_Resources.ToEntityArray(Allocator.Temp);
            int active = 0;
            foreach (var entity in resources)
            {
                var tree = EntityManager.GetComponentData<GameplayResource>(entity);
                if (tree.Type != 0 || tree.Harvests == 0) continue;
                if (tree.GuardianDay != ResearchDay)
                {
                    if (math.hash(new int2(tree.Harvests, ResearchDay) + (int2)math.round(tree.Position * 10)) % 100 >= 65) continue;
                    bool nearBase = false;
                    foreach (var depot in depots)
                    {
                        var body = EntityManager.GetComponentData<CombatBody>(depot);
                        if (body.Health > 0 && math.distancesq(tree.Position, body.Position) <= 225) { nearBase = true; break; }
                    }
                    if (!nearBase) continue;
                    tree.GuardianDay = ResearchDay;
                    tree.GuardianCooldown = 0;
                }
                tree.GuardianCooldown -= dt;
                if (tree.GuardianCooldown <= 0)
                {
                    var enemy = EvolutionTargets.Nearest(m_Spatial, tree.Position, 6, default, out _);
                    tree.GuardianCooldown = enemy.Entity == Entity.Null ? .25f : 1.4f;
                    if (enemy.Entity != Entity.Null)
                        m_Shots.Enqueue(new ProjectileRequest { Position = tree.Position, Aim = enemy.Body.Position,
                            Target = enemy.Entity, Speed = 8, VisualId = MonkSpellVisuals.Bolt, Damage = 14, MonkImpactRadius = .7f });
                }
                EntityManager.SetComponentData(entity, tree);
                if (++active >= 3) break;
            }
        }

        public bool UsesClaimColliders { get; set; }
        public bool NavigationPending { get; set; }

        protected override void OnUpdate()
        {
            if (!IsConfigured || IsMatchOver || SnapshotFenced) return;
            m_Combat ??= World.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            if (m_Combat.Paused) return;
            float dt = math.min(SystemAPI.Time.DeltaTime, 0.05f);
            TickResearch(dt);
            Evolution effects = Upgrades;
            var beforeEconomy = Wallet;
            using var workers = m_Workers.ToEntityArray(Allocator.TempJob);
            using var buildings = m_Buildings.ToEntityArray(Allocator.TempJob);
            using var depots = m_Depots.ToEntityArray(Allocator.TempJob);
            using var trees = !GatherOnImpact && effects.Has(Evolution.GiantAxe)
                ? m_Resources.ToEntityArray(Allocator.TempJob) : new NativeArray<Entity>(0, Allocator.TempJob);
            Dependency = new GameplayEconomyJob
            {
                RouteRetryDelta = NavigationPending ? 0 : dt, Now = SystemAPI.Time.ElapsedTime, Effects = effects, Trees = trees, Workers = workers, Buildings = buildings, Depots = depots,
                Actors = GetComponentLookup<GameplayActor>(), WorkerData = GetComponentLookup<GameplayWorker>(),
                Resources = GetComponentLookup<GameplayResource>(), Bodies = GetComponentLookup<CombatBody>(),
                Construction = GetComponentLookup<GameplayConstruction>(), Producers = GetComponentLookup<GameplayProducer>(),
                Wallets = GetComponentLookup<PlayerWallet>(), DepotData = GetComponentLookup<GameplayDepot>(),
                Day = ResearchDay, Phase = ResearchPhase, Supplies = IsTechnologyUnlocked("expansion_supply"),
                Meals = IsTechnologyUnlocked("combo_rations"), LateShift = IsTechnologyUnlocked("economy_dusk"),
                Profiles = GetBufferLookup<GatheringProfileData>(true), Requests = GetBufferLookup<TrainingRequest>(),
                Events = m_Events, Wallet = WalletEntity, DeltaTime = dt, Walkable = m_Walkable, Origin = m_Origin, CellSize = m_CellSize, Size = m_Size,
                WoodMultiplier = (Research.Unlocked != 0 ? m_ResearchDefinition.WoodMultiplier : 1) * RegionalWoodFactor,
                CargoMultiplier = CargoMultiplier, ConstructionSpeed = RegionalConstructionSpeed,
                GatherOnImpact = GatherOnImpact
            }.Schedule(Dependency);
            Dependency.Complete();

            // This completed single-writer job only credits deposits; research/commands run outside this bracket.
            var deposited = Wallet;
            if (deposited.Wood != beforeEconomy.Wood || deposited.Gold != beforeEconomy.Gold || deposited.Meat != beforeEconomy.Meat)
            {
                var stats = Statistics;
                stats.Deposited.Wood += (long)deposited.Wood - beforeEconomy.Wood;
                stats.Deposited.Gold += (long)deposited.Gold - beforeEconomy.Gold;
                stats.Deposited.Meat += (long)deposited.Meat - beforeEconomy.Meat;
                EntityManager.SetComponentData(WalletEntity, stats);
            }

            using var actors = m_Actors.ToEntityArray(Allocator.TempJob);
            if (IsTechnologyUnlocked("expansion_supply") || IsTechnologyUnlocked("combo_rations"))
                ServiceDepots(depots, actors);
            m_MarkedTargets.Clear();
            if (IsTechnologyUnlocked("combo_focus"))
                foreach (var building in buildings)
                {
                    var tower = EntityManager.GetComponentData<GameplayActor>(building);
                    if (tower.Kind == GameplayKind.Tower && tower.MarkSeconds > 0 && tower.Target != Entity.Null
                        && EntityManager.GetComponentData<CombatBody>(building).Health > 0) m_MarkedTargets.Add(tower.Target);
                }

            int bodies = m_Bodies.CalculateEntityCount();
            if (m_Targets.Capacity < bodies + 16) m_Targets.Capacity = math.ceilpow2(bodies + 16);
            if (m_Spatial.Capacity < bodies * 32 + 65536) m_Spatial.Capacity = bodies * 32 + 65536;
            m_Targets.Clear(); m_Spatial.Clear();
            Dependency = new BuildSwarmSpatialJob
            {
                Targets = m_Targets.AsParallelWriter(), Grid = m_Spatial.AsParallelWriter(),
                Agents = GetComponentLookup<SwarmAgent>(true), PassiveOutpostMask = m_Combat.PassiveOutpostMask
            }.ScheduleParallel(Dependency);
            Dependency = new GameplayActorJob
            {
                Hunters = GetComponentLookup<GameplayWorker>(true),
                GatherOnImpact = GatherOnImpact,
                Effects = effects, Events = m_Events.AsParallelWriter(), TowerMultiplier = TowerMultiplier, MarkedTargets = m_MarkedTargets.AsArray(),
                Road = IsTechnologyUnlocked("economy_road"), Hold = IsTechnologyUnlocked("military_hold"),
                Volley = IsTechnologyUnlocked("military_volley"), Beacon = IsTechnologyUnlocked("expansion_beacon"),
                Targets = m_Targets, Grid = m_Spatial, Resources = GetComponentLookup<GameplayResource>(true),
                Construction = GetComponentLookup<GameplayConstruction>(true), Walkable = m_Walkable,
                Damage = m_Damage.AsParallelWriter(), Shots = m_Shots.AsParallelWriter(), MonkHeals = m_MonkHeals.AsParallelWriter(),
                DeltaTime = dt, CellSize = m_CellSize, Origin = m_Origin, Size = m_Size
            }.ScheduleParallel(Dependency);
            Dependency.Complete();
            if (effects.Has(Evolution.NaturesWrath) && ResearchPhase == 2)
                GuardTrees(dt, depots);
            Dependency = new GameplayPathJob
            {
                Entities = actors, Bodies = GetComponentLookup<CombatBody>(true), Actors = GetComponentLookup<GameplayActor>(), Paths = GetBufferLookup<GameplayWaypoint>(),
                Workers = GetComponentLookup<GameplayWorker>(true), Resources = GetComponentLookup<GameplayResource>(true),
#if UNITY_EDITOR
                BenchmarkFullReset = BenchmarkFullReset, BenchmarkNoField = BenchmarkNoField || BenchmarkFullReset,
#endif
                Stamps = m_Stamps, Field = m_Field, Stats = m_PathStats,
                GatherOnImpact = GatherOnImpact, Walkable = m_Walkable, Costs = m_Costs, Parents = m_Parents, Heap = m_Heap, HeapPositions = m_Positions,
                Origin = m_Origin, CellSize = m_CellSize, Size = m_Size, StartIndex = m_PathCursor, Budget = math.max(1, PathBudget)
            }.Schedule(Dependency);
            Dependency.Complete();
            m_PathCursor = actors.Length > 0 ? (m_PathCursor + math.max(1, PathBudget)) % actors.Length : 0;
            while (m_Damage.TryDequeue(out var damage)) m_Combat.QueueDamage(damage);
            while (m_MonkHeals.TryDequeue(out var heal))
            {
                if (!EntityManager.Exists(heal.Target) || !EntityManager.Exists(heal.Caster)) continue;
                var recipient = EntityManager.GetComponentData<CombatBody>(heal.Target);
                var caster = EntityManager.GetComponentData<GameplayActor>(heal.Caster);
                if (recipient.Health <= 0 || recipient.Health >= recipient.HealCapacity || recipient.Targetable == 0) continue;
                int amount = (int)math.ceil(math.min(MonkSpellVisuals.HealAmount, recipient.HealCapacity - recipient.Health));
                recipient.Health = math.min(recipient.HealCapacity, recipient.Health + MonkSpellVisuals.HealAmount);
                EntityManager.SetComponentData(heal.Target, recipient);
                caster.MonkHealNext = 0;
                EntityManager.SetComponentData(heal.Caster, caster);
                m_Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.MonkHeal, Entity = heal.Target,
                    Source = heal.Caster, Position = recipient.Position, Amount = amount });
            }
            int supplyArrows = 0;
            while (m_Shots.TryDequeue(out var shot)) { m_Combat.SpawnProjectile(shot); supplyArrows += shot.SupplyArrow; }
            if (supplyArrows > 0)
            {
                var stats = Statistics; stats.SupplyArrows += supplyArrows;
                EntityManager.SetComponentData(WalletEntity, stats);
            }
            TickCount++;
        }
        void DisposeGrid()
        {
            if (m_Walkable.IsCreated) m_Walkable.Dispose();
            if (m_Costs.IsCreated) m_Costs.Dispose(); if (m_Parents.IsCreated) m_Parents.Dispose();
            if (m_Stamps.IsCreated) m_Stamps.Dispose();
            if (m_Field.IsCreated) m_Field.Dispose();
            if (m_PathStats.IsCreated) m_PathStats.Dispose();
            if (m_Heap.IsCreated) m_Heap.Dispose(); if (m_Positions.IsCreated) m_Positions.Dispose();
        }
        protected override void OnDestroy()
        { Dependency.Complete(); DisposeGrid(); m_Targets.Dispose(); m_Spatial.Dispose(); m_Events.Dispose(); m_Damage.Dispose(); m_Shots.Dispose(); m_MarkedTargets.Dispose(); m_MonkHeals.Dispose(); }
    }
}
