using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Profiling;
using UnityEngine;
using Collider = Unity.Physics.Collider;

namespace RTS.DOTS
{
    public struct ExternalDamage
    {
        public int ExternalId, Amount;
        public Entity Source;
    }

    public struct PresentationImpact
    {
        public Entity Target;
        public float2 Position;
        public int Faction, Amount, ExternalId;
    }

    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
    public partial class SwarmSimulationSystem : SystemBase
    {
        NativeParallelMultiHashMap<int2, TargetSnapshot> m_Grid;
        NativeParallelHashMap<Entity, TargetSnapshot> m_Targets;
        NativeQueue<DamageEvent> m_Damage;
        NativeQueue<ProjectileRequest> m_Shots;
        NativeQueue<ExternalDamage> m_ExternalDamage;
        NativeQueue<float4> m_MonkImpactPositions;
        readonly List<SwarmRenderData> m_MonkImpacts = new(MonkImpactLimit);
        const int MonkImpactLimit = 128;
        NativeParallelHashMap<Entity, int> m_DamageTotals;
        NativeParallelHashMap<Entity, Entity> m_DamageSources;
        NativeParallelHashMap<Entity, float3> m_HitDirections;
        NativeList<SwarmRenderData> m_RenderData;
        NativeArray<byte> m_Walkable;
        NativeArray<float2> m_Flow;
        float2[] m_Outposts = System.Array.Empty<float2>();

        public void ConfigureOutpostRoutes(float2[] homes)
        {
            RequireSnapshotMutable();
            Dependency.Complete();
            m_Outposts = (float2[])homes.Clone();
            m_Flow.Dispose();
            m_Flow = new NativeArray<float2>(m_Walkable.Length * (homes.Length + 1), Allocator.Persistent);
            m_FlowDirty = true;
        }

        public Entity[] OutpostRoster()
        {
            using var agents = m_Agents.ToEntityArray(Allocator.Temp);
            return agents.ToArray();
        }
        NativeArray<int> m_Costs, m_FlowQueue;
        readonly Dictionary<float, BlobAssetReference<Collider>> m_Spheres = new();
        readonly Dictionary<Vector2, BlobAssetReference<Collider>> m_Boxes = new();
        BlobAssetReference<Collider> m_ProjectileShape;
        EntityArchetype m_AgentArchetype, m_ProjectileArchetype, m_ProxyArchetype;
        EntityQuery m_Agents, m_Projectiles, m_Bodies;
        float2 m_Origin, m_Goal;
        int2 m_Size, m_LastGoalCell;
        float m_CellSize;
        bool m_Configured, m_FlowDirty;
        Entity m_PrimaryTarget;
        static readonly ProfilerMarker TickMarker = new("RTS.DOTS.Tick");
        public bool Paused { get; set; }
        public bool EnemiesHoldPosition { get; set; }
        public int PassiveOutpostMask { get; set; }
        public int ProvokedOutpostMask { get; private set; }

        public int ConsumeOutpostProvocations()
        {
            int result = ProvokedOutpostMask;
            ProvokedOutpostMask = 0;
            return result;
        }
        readonly Queue<PresentationImpact> m_PresentationImpacts = new(256);
        public bool CapturePresentationImpacts { get; set; }
        public bool TryTakePresentationImpact(out PresentationImpact impact) => m_PresentationImpacts.TryDequeue(out impact);
        NativeQueue<SwarmCue> m_JobCues;
        readonly Queue<SwarmCue> m_PresentationCues = new(256);
        public bool TryTakeCue(out SwarmCue cue) => m_PresentationCues.TryDequeue(out cue);
        public void ClearPresentationImpacts()
        {
            m_PresentationImpacts.Clear();
            m_PresentationCues.Clear();
        }

        void RecordCue(SwarmCue cue)
        {
            if (CapturePresentationImpacts && m_PresentationCues.Count < 256) m_PresentationCues.Enqueue(cue);
        }
        bool MatchOver => World.GetExistingSystemManaged<GameplaySimulationSystem>()?.IsMatchOver == true;
        public double LastTickMilliseconds { get; private set; }
        public int AgentCount => m_Agents.CalculateEntityCount();
        public int ProjectileCount => m_Projectiles.CalculateEntityCount();
        public int TotalSpawned { get; private set; }
        public int TotalHits { get; private set; }
        public long TickCount { get; private set; }
        public int Generation { get; private set; }
        public bool IsConfigured => m_Configured;
        public NativeArray<SwarmRenderData> RenderData => m_RenderData.AsArray();
        public float2 Goal => m_Goal;

        public bool HasCurrentGoalRoute(float2 position)
        {
            if (!m_Configured || m_FlowDirty || !m_Flow.IsCreated) return false;
            var cell = (int2)math.floor((position - m_Origin) / m_CellSize);
            return SwarmMath.InBounds(cell, m_Size)
                && (math.all(cell == m_LastGoalCell) || math.any(m_Flow[SwarmMath.GridIndex(cell, m_Size)] != 0));
        }

        protected override void OnCreate()
        {
            m_Grid = new NativeParallelMultiHashMap<int2, TargetSnapshot>(65536, Allocator.Persistent);
            m_Targets = new NativeParallelHashMap<Entity, TargetSnapshot>(16384, Allocator.Persistent);
            m_DamageTotals = new NativeParallelHashMap<Entity, int>(16384, Allocator.Persistent);
            m_DamageSources = new NativeParallelHashMap<Entity, Entity>(16384, Allocator.Persistent);
            m_HitDirections = new NativeParallelHashMap<Entity, float3>(16384, Allocator.Persistent);
            m_Damage = new NativeQueue<DamageEvent>(Allocator.Persistent);
            m_JobCues = new NativeQueue<SwarmCue>(Allocator.Persistent);
            m_Shots = new NativeQueue<ProjectileRequest>(Allocator.Persistent);
            m_ExternalDamage = new NativeQueue<ExternalDamage>(Allocator.Persistent);
            m_MonkImpactPositions = new NativeQueue<float4>(Allocator.Persistent);
            m_RenderData = new NativeList<SwarmRenderData>(32768, Allocator.Persistent);
            m_AgentArchetype = EntityManager.CreateArchetype(typeof(CombatBody), typeof(SwarmAgent), typeof(SaveIdentity));
            m_ProjectileArchetype = EntityManager.CreateArchetype(typeof(SwarmProjectile), typeof(SaveIdentity));
            m_ProxyArchetype = EntityManager.CreateArchetype(typeof(CombatBody), typeof(SaveIdentity));
            m_Agents = GetEntityQuery(typeof(SwarmAgent), typeof(CombatBody));
            m_Projectiles = GetEntityQuery(typeof(SwarmProjectile));
            m_Bodies = GetEntityQuery(typeof(CombatBody));
            m_ProjectileShape = CreateSphere(0.08f);
        }

        public void ConfigureGrid(float2 origin, int2 size, float cellSize, byte[] walkable)
        { RequireSnapshotMutable();
            if (size.x <= 0 || size.y <= 0 || cellSize <= 0 || walkable == null || walkable.Length != size.x * size.y)
                throw new ArgumentException("Invalid swarm navigation grid.");
            Dependency.Complete();
            DisposeGrid();
            m_Origin = origin; m_Size = size; m_CellSize = cellSize;
            m_Walkable = new NativeArray<byte>(walkable, Allocator.Persistent);
            m_Flow = new NativeArray<float2>(walkable.Length * (1 + m_Outposts.Length), Allocator.Persistent);
            m_Costs = new NativeArray<int>(walkable.Length, Allocator.Persistent);
            m_FlowQueue = new NativeArray<int>(walkable.Length, Allocator.Persistent);
            m_FlowDirty = true; m_Configured = true;
        }

        public void SetGoal(float2 position, Entity primaryTarget = default)
        { RequireSnapshotMutable();
            m_Goal = position; m_PrimaryTarget = primaryTarget;
            int2 cell = (int2)math.floor((position - m_Origin) / math.max(0.01f, m_CellSize));
            if (!math.all(cell == m_LastGoalCell)) { m_FlowDirty = true; m_LastGoalCell = cell; }
        }

        public Entity SpawnEnemy(float2 position, EnemySpawnSettings settings)
        { RequireSnapshotMutable();
            if (MatchOver) return Entity.Null;
            if (!m_Configured || !SwarmMath.Fits(position, math.max(0.05f, settings.Radius), m_Origin, m_CellSize, m_Size, m_Walkable)) return Entity.Null;
            Entity entity = EntityManager.CreateEntity(m_AgentArchetype);
            EnsureSaveIdentity(entity);
            EntityManager.SetComponentData(entity, new CombatBody
            {
                Position = position, PreviousPosition = position, Radius = math.max(0.05f, settings.Radius),
                Health = math.max(1, settings.Health), Faction = 1, Targetable = 1,
                Collider = CreateSphere(math.max(0.05f, settings.Radius))
            });
            EntityManager.SetComponentData(entity, new SwarmAgent
            {
                Speed = math.clamp(settings.Speed, 0, 30), AttackRange = math.max(0.05f, settings.AttackRange),
                AttackInterval = math.max(0.1f, settings.AttackInterval), AttackDelay = math.max(0, settings.AttackDelay),
                DetectionRange = math.clamp(settings.DetectionRange, 1, 20), Damage = math.max(0, settings.Damage),
                VisualId = settings.VisualId, ProjectileVisualId = settings.ProjectileVisualId, RandomSeed = entity.Index,
                Ranged = (byte)(settings.Ranged ? 1 : 0), Windup = -1, Target = m_PrimaryTarget,
                VisualScale = settings.VisualScale > 0 ? settings.VisualScale : 1,
                Projectile = settings.Projectile,
                ThinkTimer = (entity.Index % 13) * 0.02f
            });
            TotalSpawned++;
            return entity;
        }

        public bool TryResolveSpawnPosition(float2 requested, float radius, out float2 resolved)
        {
            resolved = requested;
            if (!m_Configured) return false;
            radius = math.max(0.05f, radius);
            resolved = GameplayMath.NearestWalkable(requested, radius, m_Origin, m_CellSize, m_Size, m_Walkable);
            return SwarmMath.Fits(resolved, radius, m_Origin, m_CellSize, m_Size, m_Walkable);
        }

        public Entity CreateProxy(int externalId, float2 position, float2 halfSize, float health, int faction = 0)
        { RequireSnapshotMutable();
            Entity entity = faction < 0 ? EntityManager.CreateEntity(typeof(CombatBody)) : EntityManager.CreateEntity(m_ProxyArchetype);
            if (faction >= 0) EnsureSaveIdentity(entity);
            bool box = math.all(halfSize > 0);
            EntityManager.SetComponentData(entity, new CombatBody
            {
                ExternalId = externalId, Position = position, PreviousPosition = position,
                Radius = box ? math.length(halfSize) : 0.3f, Health = health, Faction = faction, Targetable = 1,
                Collider = box ? CreateBox(halfSize) : CreateSphere(0.3f)
            });
            return entity;
        }

        public Entity CreateActorBody(int externalId, float2 position, float radius, float health, int faction)
        { RequireSnapshotMutable();
            Entity entity = EntityManager.CreateEntity(m_ProxyArchetype);
            EnsureSaveIdentity(entity);
            EntityManager.SetComponentData(entity, new CombatBody { ExternalId = externalId, Position = position,
                PreviousPosition = position, Radius = math.max(0.05f, radius), Health = health, Faction = faction,
                Targetable = 1, Collider = CreateSphere(math.max(0.05f, radius)) });
            return entity;
        }

        public void UpdateProxy(Entity entity, float2 position, float health, bool targetable)
        { RequireSnapshotMutable();
            if (!EntityManager.Exists(entity)) return;
            var body = EntityManager.GetComponentData<CombatBody>(entity);
            body.PreviousPosition = math.distancesq(body.Position, position) > 64 ? position : body.Position;
            body.Position = position; body.Health = health; body.Targetable = (byte)(targetable ? 1 : 0);
            EntityManager.SetComponentData(entity, body);
        }

        public bool TryGetBody(Entity entity, out CombatBody body)
        {
            body = default;
            if (entity == Entity.Null || !EntityManager.Exists(entity) || !EntityManager.HasComponent<CombatBody>(entity)) return false;
            body = EntityManager.GetComponentData<CombatBody>(entity);
            return body.Health > 0 && body.Targetable != 0;
        }

        public bool TryFindEnemy(float2 position, float radius, out Entity entity)
        {
            entity = Entity.Null;
            float best = radius * radius;
            int2 min = SwarmMath.SpatialCell(position - radius), max = SwarmMath.SpatialCell(position + radius);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                if (!m_Grid.TryGetFirstValue(new int2(x, y), out var n, out var it)) continue;
                do
                {
                    if (n.Body.Faction != 1 || !TryGetBody(n.Entity, out var current)) continue;
                    float d = math.lengthsq(current.Position - position);
                    if (d <= best) { entity = n.Entity; best = d; }
                } while (m_Grid.TryGetNextValue(out n, ref it));
            }
            return entity != Entity.Null;
        }

        public void QueueDamage(Entity target, int amount, Entity source = default)
            => QueueDamage(new DamageEvent { Target = target, Source = source, Amount = amount });

        internal void QueueDamage(DamageEvent damage)
        { RequireSnapshotMutable();
            if (MatchOver) return;
            if (damage.Amount > 0 && TryGetBody(damage.Target, out _)) m_Damage.Enqueue(damage);
        }
        public bool TryTakeExternalDamage(out ExternalDamage damage) => m_ExternalDamage.TryDequeue(out damage);

        public Entity SpawnProjectile(ProjectileRequest request)
        { RequireSnapshotMutable();
            if (MatchOver) return Entity.Null;
            if (request.Target != Entity.Null && !TryGetBody(request.Target, out _)) return Entity.Null;
            Entity entity = EntityManager.CreateEntity(m_ProjectileArchetype);
            EnsureSaveIdentity(entity);
            float speed = math.clamp(request.Speed, 0.1f, 200);
            float distance = math.distance(request.Position, request.Aim);
            float duration = math.max(0.15f, distance / speed);
            if (request.Arc != 0 && request.DurationFactor > 0)
            {
                float minimum = math.max(0.01f, request.MinDuration);
                duration = math.clamp(distance * request.DurationFactor, minimum, math.max(minimum, request.MaxDuration));
            }
            EntityManager.SetComponentData(entity, new SwarmProjectile
            {
                Owner = request.Owner, Target = request.Target, Position = request.Position, PreviousPosition = request.Position,
                Start = request.Position, Aim = request.Aim, Damage = math.max(0, request.Damage), Faction = request.Faction,
                Speed = speed, Radius = 0.08f, Duration = duration,
                Lifetime = 12, Arc = request.Arc, ArcHeight = request.ArcHeight, VisualId = request.VisualId,
                VisualScale = request.VisualScale > 0 ? request.VisualScale : 1, Spinning = request.Spinning,
                Effects = request.Effects, Pierce = request.Pierce, Bounces = request.Bounces,
                PreviousHit = request.PreviousHit, EarlierHit = request.EarlierHit, FirstHit = request.FirstHit,
                MonkImpactRadius = request.MonkImpactRadius
            });
            const ShotEffect audible = ShotEffect.Lightning | ShotEffect.Frost | ShotEffect.Gravity | ShotEffect.Wave | ShotEffect.Rain;
            if ((request.Effects & audible) != 0)
                RecordCue(new SwarmCue { Kind = SwarmCueKind.Projectile, Position = request.Position,
                    VisualId = request.VisualId, Effects = request.Effects });
            return entity;
        }

        public void Retreat(float2 center, float radius)
        { RequireSnapshotMutable();
            foreach (var (agent, body) in SystemAPI.Query<RefRW<SwarmAgent>, RefRW<CombatBody>>())
            {
                if (body.ValueRO.Health <= 0) continue;
                agent.ValueRW.State = SwarmState.Retreating; agent.ValueRW.StateTimer = 0;
                agent.ValueRW.Windup = -1; agent.ValueRW.Target = Entity.Null;
                agent.ValueRW.RetreatGoal = center + math.normalizesafe(body.ValueRO.Position - center, new float2(1, 0)) * radius;
                body.ValueRW.Targetable = 0;
            }
        }

        public void Remove(Entity entity) { RequireSnapshotMutable(); if (EntityManager.Exists(entity)) EntityManager.DestroyEntity(entity); }
        public void ClearEnemyAgents()
        {
            RequireSnapshotMutable();
            EntityManager.DestroyEntity(m_Agents);
        }

        public void ClearProjectilesFromFaction(int faction)
        {
            RequireSnapshotMutable();
            using var entities = m_Projectiles.ToEntityArray(Allocator.Temp);
            using var projectiles = m_Projectiles.ToComponentDataArray<SwarmProjectile>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
                if (projectiles[i].Faction == faction) EntityManager.DestroyEntity(entities[i]);
        }

        public void ResetSimulation()
        { RequireSnapshotMutable();
            Dependency.Complete();
            EntityManager.DestroyEntity(m_Agents); EntityManager.DestroyEntity(m_Projectiles);
            m_RenderData.Clear(); m_Grid.Clear(); m_Targets.Clear(); m_Damage.Clear(); m_Shots.Clear(); m_ExternalDamage.Clear();
            ClearPresentationImpacts();
            m_JobCues.Clear();
            ClearMonkImpacts();
            TotalSpawned = 0; TotalHits = 0;
            TickCount = 0; Generation++;
            m_Outposts = System.Array.Empty<float2>();
            PassiveOutpostMask = ProvokedOutpostMask = 0;
        }

        protected override void OnUpdate()
        {
            if (!m_Configured || Paused || MatchOver || SnapshotFenced) return;
            using var marker = TickMarker.Auto();
            long started = Stopwatch.GetTimestamp();
            int bodyCount = m_Bodies.CalculateEntityCount(), projectileCount = ProjectileCount;
            int capacity = math.max(65536, bodyCount * 32 + 65536);
            if (m_Grid.Capacity < capacity) m_Grid.Capacity = capacity;
            if (m_Targets.Capacity < bodyCount + 16) m_Targets.Capacity = math.ceilpow2(bodyCount + 16);
            if (m_DamageTotals.Capacity < bodyCount + 16) m_DamageTotals.Capacity = math.ceilpow2(bodyCount + 16);
            if (m_DamageSources.Capacity < bodyCount + 16) m_DamageSources.Capacity = math.ceilpow2(bodyCount + 16);
            if (m_HitDirections.Capacity < bodyCount + 16) m_HitDirections.Capacity = math.ceilpow2(bodyCount + 16);
            if (m_RenderData.Capacity < bodyCount + projectileCount + 256) m_RenderData.Capacity = math.ceilpow2(bodyCount + projectileCount + 256);
            m_Grid.Clear(); m_Targets.Clear();
            JobHandle flowHandle = Dependency;
            if (m_FlowDirty)
            {
                flowHandle = new FlowFieldJob { Walkable = m_Walkable, Costs = m_Costs, Queue = m_FlowQueue,
                    Directions = m_Flow, Size = m_Size, Goal = m_LastGoalCell }.Schedule(Dependency);
                for (int i = 0; i < m_Outposts.Length; i++)
                    flowHandle = new FlowFieldJob { Walkable = m_Walkable, Costs = m_Costs, Queue = m_FlowQueue,
                        Directions = m_Flow, Offset = (i + 1) * m_Walkable.Length, Size = m_Size,
                        Goal = (int2)math.floor((m_Outposts[i] - m_Origin) / m_CellSize) }.Schedule(flowHandle);
                m_FlowDirty = false;
            }
            var spatialJob = new BuildSwarmSpatialJob
            {
                Grid = m_Grid.AsParallelWriter(), Targets = m_Targets.AsParallelWriter(),
                Agents = GetComponentLookup<SwarmAgent>(true)
            };
            var spatial = spatialJob.ScheduleParallel(Dependency);
            var gameplayClock = World.GetExistingSystemManaged<GameplaySimulationSystem>();
            var agents = new SwarmAgentJob
            {
                Grid = m_Grid, Targets = m_Targets, Walkable = m_Walkable, Flow = m_Flow,
                Workers = GetComponentLookup<GameplayWorker>(true),
                Depots = GetComponentLookup<GameplayDepot>(true),
                Damage = m_Damage.AsParallelWriter(), Shots = m_Shots.AsParallelWriter(),
                Cues = m_JobCues.AsParallelWriter(), CaptureCues = CapturePresentationImpacts,
                Origin = m_Origin, Size = m_Size, CellSize = m_CellSize, Goal = m_Goal,
                PrimaryTarget = m_PrimaryTarget, DeltaTime = math.min(SystemAPI.Time.DeltaTime, 0.05f),
                EnemiesHoldPosition = EnemiesHoldPosition,
                Campaign = gameplayClock?.UsesCampaignPricing == true,
                CampaignDay = gameplayClock?.ResearchDay ?? 1,
                PassiveOutpostMask = PassiveOutpostMask
            }.ScheduleParallel(JobHandle.CombineDependencies(spatial, flowHandle));
            agents.Complete(); // Snapshot boundary: queries below must see this tick's agent motion.
            while (m_JobCues.TryDequeue(out var cue)) RecordCue(cue);
            m_Grid.Clear(); m_Targets.Clear();
            spatial = spatialJob.ScheduleParallel(default(JobHandle));
            float deltaTime = math.min(SystemAPI.Time.DeltaTime, 0.05f);
            Dependency = new SwarmProjectileJob { Grid = m_Grid, Targets = m_Targets, Damage = m_Damage.AsParallelWriter(),
                FollowUps = m_Shots.AsParallelWriter(), SpellImpacts = m_MonkImpactPositions.AsParallelWriter(),
                CastShape = m_ProjectileShape, DeltaTime = deltaTime }.ScheduleParallel(spatial);
            Dependency.Complete();
            ApplyDamage();
            new CommitProxyMotionJob().ScheduleParallel(default(JobHandle)).Complete();
            while (m_Shots.TryDequeue(out var shot)) SpawnProjectile(shot);
            int renderCapacity = AgentCount + ProjectileCount + 16;
            if (m_RenderData.Capacity < renderCapacity) m_RenderData.Capacity = math.ceilpow2(renderCapacity);
            m_RenderData.Clear();
            Dependency = new AgentRenderJob { Output = m_RenderData.AsParallelWriter(), EnemiesHoldPosition = EnemiesHoldPosition }
                .ScheduleParallel(default(JobHandle));
            Dependency = new ProjectileRenderJob { Output = m_RenderData.AsParallelWriter() }.ScheduleParallel(Dependency);
            using var commands = new EntityCommandBuffer(Allocator.TempJob);
            var writer = commands.AsParallelWriter();
            Dependency = new CleanupAgentJob { Commands = writer }.ScheduleParallel(Dependency);
            Dependency = new CleanupProjectileJob { Commands = writer }.ScheduleParallel(Dependency);
            Dependency.Complete(); commands.Playback(EntityManager);
            AppendMonkImpacts(deltaTime);
            LastTickMilliseconds = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
            TickCount++;
        }

        void ClearMonkImpacts()
        {
            m_MonkImpactPositions.Clear();
            m_MonkImpacts.Clear();
        }

        void AppendMonkImpacts(float deltaTime)
        {
            for (int i = m_MonkImpacts.Count - 1; i >= 0; i--)
            {
                var impact = m_MonkImpacts[i];
                impact.Age += deltaTime;
                float duration = impact.VisualId == EnemyCombatVisuals.ShamanImpact
                    ? EnemyCombatVisuals.ShamanImpactDuration : MonkSpellVisuals.ImpactDuration;
                if (impact.Age >= duration) m_MonkImpacts.RemoveAt(i);
                else m_MonkImpacts[i] = impact;
            }
            while (m_MonkImpactPositions.TryDequeue(out var impact))
            {
                if (m_MonkImpacts.Count == MonkImpactLimit) continue;
                RecordCue(new SwarmCue { Kind = SwarmCueKind.SpellImpact, Position = impact.xy, VisualId = (int)impact.w });
                m_MonkImpacts.Add(new SwarmRenderData
                {
                    Position = impact.xy, VisualId = (int)impact.w, VisualScale = impact.z * 2,
                    State = SwarmState.Attacking, Projectile = 1
                });
            }
            foreach (var impact in m_MonkImpacts) m_RenderData.Add(impact);
        }

        void ApplyDamage()
        {
            var gameplay = World.GetExistingSystemManaged<GameplaySimulationSystem>();
            var research = gameplay?.ConquestResearch ?? default;
            int rank = research.Rank;
            int militaryProtection = research.ProtectionPercent;
            m_DamageTotals.Clear();
            m_DamageSources.Clear();
            m_HitDirections.Clear();
            while (m_Damage.TryDequeue(out var hit))
            {
                if (!TryGetBody(hit.Target, out var body) || body.Faction < 0) continue;
                if (body.Faction == 1 && EntityManager.HasComponent<SwarmAgent>(hit.Target))
                {
                    var enemy = EntityManager.GetComponentData<SwarmAgent>(hit.Target);
                    if (research.Campaign && enemy.OutpostId is > 0 and <= 4
                        && (PassiveOutpostMask & (1 << (enemy.OutpostId - 1))) != 0)
                        continue;
                    if (enemy.OutpostId == ConquestResearchProgress.StrongholdId && enemy.Order == OutpostOrder.Core && research.StrongholdProtected)
                        continue;
                    if (enemy.OutpostId is > 0 and <= 4 && hit.Amount > 0 && body.Targetable != 0 && body.Health > 0)
                        ProvokedOutpostMask |= PassiveOutpostMask & (1 << (enemy.OutpostId - 1));
                    if (enemy.OutpostId > 0 && hit.Amount > 0 && rank > 0)
                    {
                        int perRank = research.Campaign && RivalCombatBalance.HasGarrisonCombatBonus(enemy)
                            ? RivalCombatBalance.GarrisonSiegeDamagePercentPerRank
                            : ConquestResearchProgress.DamagePercentPerRank;
                        hit.Amount = RivalCombatBalance.AdjustDamage(hit.Amount, rank * perRank);
                    }
                    if (research.Campaign && enemy.OutpostId is > 0 and <= 4 && hit.Amount > 0)
                    {
                        if (enemy.Order is not (OutpostOrder.Core or OutpostOrder.Supply)
                            && TryGetBody(hit.Source, out var sourceBody) && sourceBody.Faction == 0
                            && EntityManager.HasComponent<GameplayActor>(hit.Source))
                        {
                            var sourceActor = EntityManager.GetComponentData<GameplayActor>(hit.Source);
                            if (RivalCombatBalance.Counters(sourceActor.Kind, sourceActor.LancerThrust != 0, enemy.VisualId))
                                hit.Amount = RivalCombatBalance.AdjustDamage(hit.Amount, RivalCombatBalance.CounterBonusPercent);
                        }
                        if (RivalCombatBalance.IsVanguard(enemy))
                        {
                            hit.Amount = RivalCombatBalance.AdjustDamage(hit.Amount, -RivalCombatBalance.VanguardProtectionPercent);
                            hit.KnockbackDistance *= RivalCombatBalance.VanguardKnockbackFactor;
                        }
                        else if (enemy.Order == OutpostOrder.Raid && m_PrimaryTarget != Entity.Null)
                        {
                            int protection = RivalCombatBalance.MarchProtection(enemy, math.distancesq(body.Position, m_Goal));
                            if (protection > 0) hit.Amount = RivalCombatBalance.AdjustDamage(hit.Amount, -protection);
                        }
                    }
                    if (hit.Amount > 0 && enemy.VisualId == EnemyCombatVisuals.Turtle && enemy.State == SwarmState.Attacking
                        && enemy.Windup >= 0 && enemy.StateTimer >= EnemyCombatVisuals.TurtleShellStart
                        && enemy.StateTimer < EnemyCombatVisuals.TurtleShellEnd)
                        hit.Amount = math.max(1, hit.Amount / 2);
                }
                bool enemySource = hit.EnemyAttack != 0 || body.Faction == 0 && EntityManager.HasComponent<SwarmAgent>(hit.Source);
                if (body.Faction == 0 && enemySource && hit.Amount > 0 && EntityManager.HasComponent<GameplayActor>(hit.Target))
                {
                    var kind = EntityManager.GetComponentData<GameplayActor>(hit.Target).Kind;
                    bool military = kind is GameplayKind.Soldier or GameplayKind.Archer or GameplayKind.Monk;
                    bool exposedWorker = kind == GameplayKind.Worker && body.Targetable != 0;
                    if (research.Campaign && (military || exposedWorker || kind == GameplayKind.TownHall)
                        && EntityManager.HasComponent<SwarmAgent>(hit.Source))
                    {
                        var attacker = EntityManager.GetComponentData<SwarmAgent>(hit.Source);
                        int bonus = kind switch
                        {
                            GameplayKind.TownHall => RivalCombatBalance.TownHallBonusPercent(attacker),
                            GameplayKind.Worker => RivalCombatBalance.WorkerRaidBonusPercent(attacker),
                            _ => RivalCombatBalance.MilitaryDamageBonusPercent(attacker)
                        };
                        if (bonus > 0) hit.Amount = RivalCombatBalance.AdjustDamage(hit.Amount, bonus);
                    }
                    if (military && militaryProtection > 0)
                        hit.Amount = RivalCombatBalance.AdjustDamage(hit.Amount, -militaryProtection);
                }
                if (CapturePresentationImpacts && hit.Amount > 0 && body.Health > 0 && body.Targetable != 0 && m_PresentationImpacts.Count < 256)
                    m_PresentationImpacts.Enqueue(new PresentationImpact { Target = hit.Target, Position = body.Position, Faction = body.Faction, Amount = hit.Amount, ExternalId = body.ExternalId });
                if ((hit.Chill > 0 || hit.Pull > 0) && EntityManager.HasComponent<SwarmAgent>(hit.Target))
                {
                    var affected = EntityManager.GetComponentData<SwarmAgent>(hit.Target);
                    affected.Chill = math.max(affected.Chill, hit.Chill);
                    if (hit.Pull > 0)
                    {
                        affected.PullTime = hit.Pull;
                        affected.PullCenter = hit.PullCenter;
                        affected.CollapseDamage = hit.CollapseDamage;
                        affected.HitTimeRemaining = 0;
                    }
                    EntityManager.SetComponentData(hit.Target, affected);
                    if (hit.Amount == 0) continue;
                }
                m_DamageTotals.TryGetValue(hit.Target, out int previous);
                m_DamageTotals[hit.Target] = previous + hit.Amount;
                m_DamageSources.TryAdd(hit.Target, hit.Source);
                if ((body.Faction == 1 || body.Faction == 0 && enemySource) && body.Health > 0 && hit.Amount > 0)
                {
                    float2 direction = hit.IncomingDirection;
                    if (math.lengthsq(direction) < 1e-8f && EntityManager.HasComponent<CombatBody>(hit.Source))
                        direction = body.Position - EntityManager.GetComponentData<CombatBody>(hit.Source).Position;
                    m_HitDirections.TryGetValue(hit.Target, out var sum);
                    direction = math.normalizesafe(direction);
                    // A strong thrust keeps its direction when a normal hit lands in the same tick.
                    if (hit.KnockbackDistance > sum.z) sum = new float3(direction, hit.KnockbackDistance);
                    else if (hit.KnockbackDistance == sum.z) sum.xy += direction;
                    m_HitDirections[hit.Target] = sum;
                }
                TotalHits++;
            }
            foreach (var entry in m_DamageTotals)
            {
                if (!TryGetBody(entry.Key, out var body)) continue;
                int amount = entry.Value;
                if (EntityManager.HasComponent<GameplayActor>(entry.Key))
                {
                    var defender = EntityManager.GetComponentData<GameplayActor>(entry.Key);
                    if (defender.Kind == GameplayKind.Soldier && defender.HoldSeconds >= 2 && defender.State == GameplayState.Attacking && defender.Moving == 0)
                        amount = (int)math.round(amount * .8f);
                }
                gameplay?.RecordCombatStatistics(entry.Key, body, amount);
                body.Health -= amount;
                EntityManager.SetComponentData(entry.Key, body);
                if (amount > 0 && m_HitDirections.TryGetValue(entry.Key, out var hitDirection) &&
                    EntityManager.HasComponent<SwarmAgent>(entry.Key))
                {
                    var agent = EntityManager.GetComponentData<SwarmAgent>(entry.Key);
                    if (agent.Order == OutpostOrder.Scout && agent.Target == Entity.Null && body.Health > 0
                        && m_DamageSources.TryGetValue(entry.Key, out var attacker)
                        && TryGetBody(attacker, out var enemyBody) && enemyBody.Faction == 0 && enemyBody.Targetable != 0)
                    {
                        agent.Target = attacker;
                        agent.ThinkTimer = 7;
                        agent.Windup = -1;
                    }
                    agent.HitDirection = math.lengthsq(hitDirection.xy) > .0001f ? math.normalize(hitDirection.xy) : float2.zero;
                    agent.HitDistance = agent.VisualId == EnemyCombatVisuals.Minotaur && hitDirection.z > 0
                        ? hitDirection.z * .3f : hitDirection.z;
                    agent.HitTimeRemaining = SwarmAgent.HitReactionSeconds;
                    EntityManager.SetComponentData(entry.Key, agent);
                }
                m_DamageSources.TryGetValue(entry.Key, out var source);
                if (body.Faction == 1 && body.Health <= 0 && body.Health + amount > 0 &&
                    gameplay != null && gameplay.Upgrades.Has(Evolution.CrimsonLegion) && EntityManager.HasComponent<GameplayActor>(source))
                {
                    var killer = EntityManager.GetComponentData<GameplayActor>(source);
                    if (killer.Kind == GameplayKind.Soldier)
                    {
                        killer.LegionStacks = math.min(5, killer.LegionStacks + 1);
                        EntityManager.SetComponentData(source, killer);
                    }
                }
                if (EntityManager.HasComponent<GameplayActor>(entry.Key))
                {
                    var actor = EntityManager.GetComponentData<GameplayActor>(entry.Key);
                    actor.LastDamager = source; actor.DamageSequence++;
                    if (amount > 0 && body.Faction == 0 && body.Health > 0 && actor.CanRecoil &&
                        m_HitDirections.TryGetValue(entry.Key, out var recoil) && math.lengthsq(recoil.xy) > .0001f)
                    {
                        actor.HitRecoilDirection = math.normalize(recoil.xy);
                        actor.HitRecoilDistanceOverride = recoil.z;
                        actor.HitRecoilTime = actor.CurrentRecoilDuration;
                    }
                    if (actor.IsFighter
                        && actor.Target == Entity.Null && TryGetBody(source, out var attacker) && attacker.Faction != body.Faction)
                        actor.Target = source;
                    EntityManager.SetComponentData(entry.Key, actor);
                }
                else if (body.ExternalId != 0) m_ExternalDamage.Enqueue(new ExternalDamage { ExternalId = body.ExternalId, Amount = entry.Value, Source = source });
            }
        }

        BlobAssetReference<Collider> CreateSphere(float radius)
        {
            if (m_Spheres.TryGetValue(radius, out var collider)) return collider;
            collider = Unity.Physics.SphereCollider.Create(new SphereGeometry { Center = 0, Radius = radius }, CollisionFilter.Default);
            m_Spheres.Add(radius, collider); return collider;
        }
        BlobAssetReference<Collider> CreateBox(float2 halfSize)
        {
            Vector2 key = new(halfSize.x, halfSize.y);
            if (m_Boxes.TryGetValue(key, out var collider)) return collider;
            collider = Unity.Physics.BoxCollider.Create(new BoxGeometry { Center = 0, Orientation = quaternion.identity,
                Size = new float3(halfSize * 2, 1), BevelRadius = 0 }, CollisionFilter.Default);
            m_Boxes.Add(key, collider); return collider;
        }
        void DisposeGrid()
        {
            if (m_Walkable.IsCreated) m_Walkable.Dispose();
            if (m_Flow.IsCreated) m_Flow.Dispose();
            if (m_Costs.IsCreated) m_Costs.Dispose();
            if (m_FlowQueue.IsCreated) m_FlowQueue.Dispose();
        }
        protected override void OnDestroy()
        {
            Dependency.Complete(); DisposeGrid();
            m_Grid.Dispose(); m_Targets.Dispose(); m_Damage.Dispose(); m_Shots.Dispose(); m_JobCues.Dispose();
            m_ExternalDamage.Dispose(); m_MonkImpactPositions.Dispose(); m_DamageTotals.Dispose(); m_RenderData.Dispose();
            m_DamageSources.Dispose();
            m_HitDirections.Dispose();
            foreach (var collider in m_Spheres.Values) if (collider.IsCreated) collider.Dispose();
            foreach (var collider in m_Boxes.Values) if (collider.IsCreated) collider.Dispose();
        }
    }

    [Unity.Burst.BurstCompile]
    [WithNone(typeof(SwarmAgent))]
    public partial struct CommitProxyMotionJob : IJobEntity
    {
        void Execute(ref CombatBody body) { body.PreviousPosition = body.Position; }
    }

    [Unity.Burst.BurstCompile]
    public partial struct CleanupAgentJob : IJobEntity
    {
        public EntityCommandBuffer.ParallelWriter Commands;
        void Execute([EntityIndexInQuery] int index, Entity entity, in SwarmAgent agent, in CombatBody body)
        {
            if ((agent.State == SwarmState.Dead && agent.StateTimer >= 0.8f)
                || (agent.State == SwarmState.Retreating && body.Health <= 0)) Commands.DestroyEntity(index, entity);
        }
    }
    [Unity.Burst.BurstCompile]
    public partial struct CleanupProjectileJob : IJobEntity
    {
        public EntityCommandBuffer.ParallelWriter Commands;
        void Execute([EntityIndexInQuery] int index, Entity entity, in SwarmProjectile shot)
        { if (shot.Consumed != 0) Commands.DestroyEntity(index, entity); }
    }
}
