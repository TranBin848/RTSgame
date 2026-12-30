using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace RTS.DOTS
{
    // A single writer owns claims, construction, queues and wallet transactions.
    // This avoids races when several workers deposit or finish the same building on one tick.
    [BurstCompile]
    public struct GameplayEconomyJob : IJob
    {
        [ReadOnly] public NativeArray<Entity> Workers, Buildings, Depots;
        public ComponentLookup<GameplayActor> Actors;
        public ComponentLookup<GameplayWorker> WorkerData;
        public ComponentLookup<GameplayResource> Resources;
        public ComponentLookup<CombatBody> Bodies;
        public ComponentLookup<GameplayConstruction> Construction;
        public ComponentLookup<GameplayProducer> Producers;
        public ComponentLookup<PlayerWallet> Wallets;
        public int Day, Phase;
        public bool LateShift, Supplies, Meals;
        public ComponentLookup<GameplayDepot> DepotData;
        public double Now;
        public float RouteRetryDelta;
        [ReadOnly] public BufferLookup<GatheringProfileData> Profiles;
        public BufferLookup<TrainingRequest> Requests;
        public NativeQueue<GameplayEvent> Events;
        public Entity Wallet;
        public float DeltaTime;
        public float WoodMultiplier;
        public float CargoMultiplier;
        public float ConstructionSpeed;
        public Evolution Effects;
        [ReadOnly] public NativeArray<Entity> Trees;
        public bool GatherOnImpact;

        internal static int HarvestBonus(Evolution effects, Entity source, ref GameplayResource node,
            ref GatheringProfileData profile, NativeArray<Entity> trees, ComponentLookup<GameplayResource> resources,
            NativeQueue<GameplayEvent> events, Entity worker)
        {
            if (node.Type > 1) return 0;
            node.Harvests++;
            if (node.Richness == 1) profile.Amount += (profile.Amount + node.Harvests % 2) / 2;
            if (node.Richness == 2) profile.Amount *= 2;
            uint roll = math.hash(new int3((int2)math.round(node.Position * 100), node.Harvests));
            if (node.Type == 1 && effects.Has(Evolution.GoldenFever) && roll % 100 < 15) profile.Amount *= 2;
            if (node.InitialStock == 0 && node.Type == 0 && effects.Has(Evolution.GiantAxe))
            {
                foreach (var other in trees)
                {
                    if (source == other) continue;
                    var tree = resources[other];
                    if (tree.Type != 0 || math.distancesq(node.Position, tree.Position) > 6.25f) continue;
                    tree.Harvests++;
                    resources[other] = tree;
                    profile.Amount *= 2;
                    events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.ExtraTree, Entity = worker, ResourceNode = other });
                    break;
                }
            }
            if (!effects.Has(Evolution.TreasureHunter) || node.Harvests % 10 != 0 || (roll >> 16) % 4 != 0) return 0;
            events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.Treasure, Entity = worker, Position = node.Position, Amount = 20 });
            return 20;
        }
        [ReadOnly] public NativeArray<byte> Walkable;
        public float2 Origin;
        public float CellSize;
        public int2 Size;

        public void Execute()
        {
            foreach (var entity in Workers)
            {
                var worker = WorkerData[entity];
                var actor = Actors[entity];
                var body = Bodies[entity];
                if (body.Health <= 0)
                {
                    Release(ref worker, entity); WorkerData[entity] = worker; continue;
                }
                if (worker.Phase == WorkPhase.Sheltered)
                {
                    if (!Alive(worker.Shelter))
                    {
                        worker.Phase = WorkPhase.None; worker.Shelter = Entity.Null; body.Targetable = 1;
                        body.Position = body.PreviousPosition = GameplayMath.NearestWalkable(body.Position, body.Radius, Origin, CellSize, Size, Walkable);
                    }
                }
                else if (worker.Phase == WorkPhase.ReturningToShelter)
                {
                    if (!Alive(worker.Shelter))
                    { worker.Phase = WorkPhase.None; worker.Shelter = Entity.Null; actor.Moving = 0; }
                    else if (Distance(body, Bodies[worker.Shelter]) <= .55f &&
                        (Distance(body, Bodies[worker.Shelter]) <= .12f ||
                         math.distancesq(body.Position, actor.Destination) <= .20f * .20f ||
                         math.distancesq(actor.Destination, Bodies[worker.Shelter].Position) < .001f))
                    {
                        body.Position = Bodies[worker.Shelter].Position; body.PreviousPosition = body.Position;
                        body.Targetable = 0; actor.Moving = 0; actor.State = GameplayState.Idle;
                        worker.Phase = WorkPhase.Sheltered;
                    }
                }
                else if (worker.Phase == WorkPhase.Constructing)
                {
                    if (!Alive(worker.Structure) || !Construction.HasComponent(worker.Structure) || Construction[worker.Structure].Active == 0)
                    {
                        ExitSite(ref body);
                        worker.Structure = Entity.Null; worker.Phase = WorkPhase.None;
                        actor.Task = GameplayTask.None; actor.State = GameplayState.Idle; actor.Moving = 0;
                    }
                    else if (AtConstructionSite(ref body, Bodies[worker.Structure], Construction[worker.Structure], ref actor))
                    {
                        var build = Construction[worker.Structure];
                        if (build.Worker == Entity.Null || build.Worker == entity || !Alive(build.Worker))
                        {
                            build.Worker = entity; Construction[worker.Structure] = build;
                            actor.Moving = 0; actor.State = GameplayState.Building;
                        }
                    }
                }
                else if (worker.Phase == WorkPhase.Gathering || worker.Phase == WorkPhase.Depositing)
                {
                    GatheringProfileData profile = default;
                    bool hasProfile = false;
                    foreach (var candidate in Profiles[entity])
                        if (candidate.ResourceType == worker.ResourceType) { profile = candidate; hasProfile = true; break; }
                    if (!hasProfile) { Release(ref worker, entity); actor.Moving = 0; }
                    else if (worker.Phase == WorkPhase.Depositing)
                    {
                        if (!ValidDepot(worker.Depot, worker.ResourceType)) worker.Depot = FindDepot(body.Position, worker.ResourceType);
                        if (worker.Depot != Entity.Null)
                        {
                            var depotBody = Bodies[worker.Depot];
                            if (Distance(body, depotBody) <= 0.55f)
                            {
                                int delivered = worker.Carried;
                                if (Supplies || Meals)
                                {
                                    var depot = DepotData[worker.Depot];
                                    if (depot.TownHall == 0 && delivered > 0)
                                    {
                                        if (Supplies)
                                        {
                                            int stock = math.min(120, depot.Crates * 40 + depot.Stored + delivered);
                                            depot.Crates = stock / 40;
                                            depot.Stored = stock % 40;
                                        }
                                        if (Meals && worker.ResourceType == 2)
                                        {
                                            if (depot.SupplyDay != Day)
                                            { depot.SupplyDay = Day; depot.Rations = 0; depot.RationsUsed = 0; }
                                            if (depot.Rations + depot.RationsUsed < 3) depot.Rations++;
                                        }
                                        DepotData[worker.Depot] = depot;
                                    }
                                }
                                if (LateShift && Phase == 1 && actor.LastBonusDay != Day && delivered > 0)
                                {
                                    actor.LastBonusDay = Day;
                                    worker.Carried = GameplaySimulationSystem.EffectiveGatherAmount(delivered, 1.25f);
                                }
                                var wallet = Wallets[Wallet]; wallet.Add(worker.ResourceType, worker.Carried); Wallets[Wallet] = wallet;
                                Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.Deposit, Entity = entity, Source = worker.Depot, Amount = worker.Carried, ResourceType = worker.ResourceType, Position = depotBody.Position });
                                worker.Carried = 0; worker.Timer = 0; worker.Depot = Entity.Null;
                                worker.Phase = Resources.HasComponent(worker.Node) ? WorkPhase.Gathering : WorkPhase.None;
                                if (worker.Phase == WorkPhase.Gathering) worker.ResourceType = Resources[worker.Node].Type;
                                actor.Task = worker.Phase == WorkPhase.None ? GameplayTask.None : profile.Task;
                                actor.State = GameplayState.Idle; actor.Moving = 0;
                            }
                            else { Approach(ref actor, depotBody.Position); actor.Task = GameplayTask.ReturnResource; }
                        }
                        else { actor.Moving = 0; actor.State = GameplayState.Idle; }
                    }
                    else if (!Resources.HasComponent(worker.Node))
                    {
                        worker.Node = Entity.Null;
                        worker.Phase = worker.Carried > 0 ? WorkPhase.Depositing : WorkPhase.None;
                        actor.Target = Entity.Null; actor.Moving = 0; actor.State = GameplayState.Idle; actor.Task = GameplayTask.None;
                    }
                    else if (Resources[worker.Node].IsDepleted)
                    {
                        var exhausted = Resources[worker.Node];
                        if (worker.Carried == 0)
                            Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.ResourceExhausted, Entity = entity,
                                ResourceNode = worker.Node, ResourceType = exhausted.Type, Position = exhausted.Position });
                        // Preserve the previous node until a partial load has been delivered.
                        if (worker.Carried == 0) Release(ref worker, entity);
                        worker.Phase = worker.Carried > 0 ? WorkPhase.Depositing : WorkPhase.None;
                        actor.Target = Entity.Null;
                        actor.Moving = 0;
                        actor.State = GameplayState.Idle;
                        actor.Task = worker.Carried > 0 ? GameplayTask.ReturnResource : GameplayTask.None;
                    }
                    else
                    {
                        var node = Resources[worker.Node];
                        float2 point = Bodies.HasComponent(worker.Node) ? Bodies[worker.Node].Position : node.Position;
                        if (node.RequiresKill != 0 && Alive(worker.Node))
                        { actor.Target = worker.Node; actor.Task = GameplayTask.Attack; }
                        else
                        {
                            actor.Target = Entity.Null;
                            float2 contact = GatherOnImpact
                                ? GameplaySimulationSystem.AxeContact(body, node, point, Origin, CellSize, Size, Walkable)
                                : point;
                            if (GameplaySimulationSystem.IsGatherInRange(body, node, contact, GatherOnImpact))
                            {
                                actor.Moving = 0; actor.State = profile.State; actor.Task = profile.Task;
                                actor.Facing = math.normalizesafe(point - body.Position, actor.Facing);
                                if (!GatherOnImpact)
                                {
                                    float interval = math.max(0.01f, profile.TickTime);
                                    worker.Timer += DeltaTime;
                                    if (worker.Timer >= interval)
                                    {
                                        worker.Timer -= interval;
                                        int gold = HarvestBonus(Effects, worker.Node, ref node, ref profile, Trees, Resources, Events, entity);
                                        var gathered = GameplaySimulationSystem.CollectResource(entity, ref worker, ref actor,
                                            ref node, profile, point, WoodMultiplier, CargoMultiplier, Effects, Trees, Resources, Events);
                                        Resources[worker.Node] = node;
                                        if (gold > 0)
                                        {
                                            var reward = Wallets[Wallet];
                                            reward.Gold += gold;
                                            Wallets[Wallet] = reward;
                                        }
                                        if (gathered.Amount > 0) Events.Enqueue(gathered);
                                    }
                                }
                            }
                            else if (node.Type == 0 && node.RequiresKill == 0)
                            {
                                if (actor.Moving == 0 && actor.Task == profile.Task && actor.RepathTimer <= -1f)
                                {
                                    // Let the worker finish delivering a partial load before requesting another tree.
                                    if (worker.Carried > 0)
                                    {
                                        worker.Phase = WorkPhase.Depositing;
                                        actor.Task = GameplayTask.ReturnResource;
                                    }
                                    else
                                    {
                                        worker.RememberFailure(worker.Node, Now);
                                        Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.ResourceUnreachable, Entity = entity,
                                            ResourceNode = worker.Node, ResourceType = node.Type, Position = node.Position });
                                        Release(ref worker, entity);
                                        actor.Task = GameplayTask.None;
                                        actor.State = GameplayState.Idle;
                                    }
                                    actor.RepathTimer = 0;
                                }
                                else if (actor.Moving == 0 && actor.Task == profile.Task && actor.RepathTimer < 0)
                                {
                                    // A claim can unblock the trunk before the bridge refreshes its grid.
                                    // Never spend the second search against a known stale snapshot.
                                    actor.RepathTimer += RouteRetryDelta;
                                    if (RouteRetryDelta > 0 && actor.RepathTimer >= -.00001f)
                                    {
                                        Approach(ref actor, contact);
                                        actor.PathDirty = 2; // Retry once after any pending collider/grid refresh.
                                    }
                                }
                                else if (actor.Moving == 0 || actor.Task != profile.Task)
                                {
                                    Approach(ref actor, contact);
                                    actor.Task = profile.Task;
                                }
                            }
                            else Approach(ref actor, point + math.normalizesafe(body.Position - point, new float2(1, 0)) * node.Radius);
                        }
                    }
                }
                Actors[entity] = actor; Bodies[entity] = body; WorkerData[entity] = worker;
            }

            foreach (var entity in Buildings)
            {
                if (!Alive(entity)) continue;
                var build = Construction[entity];
                if (build.Active != 0)
                {
                    if (Alive(build.Worker) && WorkerData.HasComponent(build.Worker)
                        && WorkerData[build.Worker].Structure == entity && Actors[build.Worker].State == GameplayState.Building)
                    {
                        build.Elapsed += DeltaTime * math.max(1, ConstructionSpeed);
                        if (build.Middle == 0 && build.Elapsed >= build.Duration * 0.5f)
                        { build.Middle = 1; Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.ConstructionMiddle, Entity = entity, RequestId = build.RequestId }); }
                        if (build.Elapsed >= build.Duration)
                        {
                            build.Active = 0; build.Finished = 1;
                            var builder = Bodies[build.Worker];
                            ExitSite(ref builder);
                            Bodies[build.Worker] = builder;
                            var worker = WorkerData[build.Worker]; worker.Structure = Entity.Null; worker.Phase = WorkPhase.None; WorkerData[build.Worker] = worker;
                            var actor = Actors[build.Worker]; actor.Task = GameplayTask.None; actor.State = GameplayState.Idle; actor.Moving = 0; Actors[build.Worker] = actor;
                            Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.ConstructionComplete, Entity = entity, RequestId = build.RequestId });
                        }
                    }
                    else build.Worker = Entity.Null;
                    Construction[entity] = build;
                    continue; // Production and tower combat start on the next tick after completion.
                }
                if (!Requests.HasBuffer(entity)) continue;
                var queue = Requests[entity];
                if (queue.Length == 0) continue;
                var producer = Producers[entity];
                producer.CurrentRequest = queue[0].RequestId; producer.Elapsed += DeltaTime;
                if (producer.Elapsed >= math.max(0.01f, queue[0].Duration))
                {
                    Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.TrainComplete, Entity = entity, RequestId = queue[0].RequestId });
                    queue.RemoveAt(0); producer.Elapsed = 0; producer.CurrentRequest = queue.Length > 0 ? queue[0].RequestId : 0;
                }
                Producers[entity] = producer;
            }
        }

        bool Alive(Entity entity) => Bodies.HasComponent(entity) && Bodies[entity].Health > 0;
        bool ValidDepot(Entity entity, int type) => Alive(entity) && DepotData.HasComponent(entity)
            && (DepotData[entity].ResourceMask & (1 << type)) != 0 && (!Construction.HasComponent(entity) || Construction[entity].Active == 0);
        Entity FindDepot(float2 position, int type)
        {
            Entity best = Entity.Null; float distance = float.MaxValue;
            foreach (var entity in Depots)
                if (ValidDepot(entity, type))
                { float d = math.distancesq(position, Bodies[entity].Position); if (d < distance) { best = entity; distance = d; } }
            return best;
        }
        void ExitSite(ref CombatBody body)
        {
            body.Position = body.PreviousPosition = GameplayMath.NearestWalkable(body.Position, body.Radius, Origin, CellSize, Size, Walkable);
        }

        bool AtConstructionSite(ref CombatBody body, CombatBody site, GameplayConstruction build, ref GameplayActor actor)
        {
            float gap = Distance(body, site);
            if (build.FoundationRadius > 0)
            {
                float2 delta = build.FoundationCenter - body.Position;
                float remaining = math.length(delta) - (build.FoundationRadius + body.Radius);
                // The front of the timber can be within reach from a walkable tile
                // even when the finished building's collider is farther away.
                if (math.min(gap, remaining) > GameplayWorker.ConstructionReach)
                {
                    Approach(ref actor, site.Position);
                    return false;
                }

                // The reserved footprint remains blocked to everyone else. Only the
                // assigned builder can take the final steps inside the unfinished site.
                float2 toward = math.normalizesafe(delta, new float2(1, 0));
                actor.Moving = actor.PathDirty = 0;
                actor.Facing = toward;
                actor.WalkSpeed = 0;
                if (remaining <= .04f) return true;
                float travel = math.min(remaining, actor.Speed * DeltaTime);
                body.Position += toward * travel;
                actor.State = GameplayState.Moving;
                actor.WalkSpeed = travel / math.max(.001f, DeltaTime);
                return false;
            }

            if (gap > GameplayWorker.ConstructionReach)
            {
                Approach(ref actor, site.Position);
                return false;
            }

            // A blocked building cell can extend past the collider. Close the last
            // fraction of a tile where possible without walking into the footprint.
            float2 direction = math.normalizesafe(site.Position - body.Position);
            float2 goal = body.Position;
            for (float step = .1f; step < gap; step += .1f)
            {
                float2 next = body.Position + direction * step;
                if (!SwarmMath.Fits(next, body.Radius, Origin, CellSize, Size, Walkable)) break;
                goal = next;
            }
            if (math.all(goal == body.Position))
            {
                actor.Facing = math.normalizesafe(direction, actor.Facing);
                return true;
            }
            Approach(ref actor, goal);
            return false;
        }
        static float Distance(CombatBody a, CombatBody b) => GameplayMath.DistanceToBody(a.Position, b) - a.Radius;
        public static void Approach(ref GameplayActor actor, float2 destination)
        {
            if (actor.Moving == 0 || math.distancesq(actor.Destination, destination) > 0.25f)
            { actor.Destination = destination; actor.Moving = 1; actor.PathDirty = 1; }
            actor.State = GameplayState.Moving;
        }
        void Release(ref GameplayWorker worker, Entity entity)
        {
            if (Resources.HasComponent(worker.Node))
            { var node = Resources[worker.Node]; node.Claims = math.max(0, node.Claims - 1); Resources[worker.Node] = node; }
            if (Construction.HasComponent(worker.Structure))
            { var build = Construction[worker.Structure]; if (build.Worker == entity) { build.Worker = Entity.Null; Construction[worker.Structure] = build; } }
            worker.Node = worker.Depot = worker.Structure = Entity.Null; worker.Phase = WorkPhase.None;
        }
    }
}
