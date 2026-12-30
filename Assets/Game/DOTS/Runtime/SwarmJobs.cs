using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

namespace RTS.DOTS
{
    [BurstCompile]
    public partial struct BuildSwarmSpatialJob : IJobEntity
    {
        public NativeParallelMultiHashMap<int2, TargetSnapshot>.ParallelWriter Grid;
        public NativeParallelHashMap<Entity, TargetSnapshot>.ParallelWriter Targets;
        [ReadOnly] public ComponentLookup<SwarmAgent> Agents;
        public int PassiveOutpostMask;

        void Execute(Entity entity, in CombatBody body)
        {
            if (body.Targetable == 0 || body.Health <= 0) return;
            var snapshot = new TargetSnapshot { Entity = entity, Body = body };
            if (PassiveOutpostMask != 0 && body.Faction == 1 && Agents.TryGetComponent(entity, out var agent)
                && agent.OutpostId is > 0 and <= 4 && (PassiveOutpostMask & (1 << (agent.OutpostId - 1))) != 0)
                snapshot.Passive = 1;
            Targets.TryAdd(entity, snapshot);
            int2 min = SwarmMath.SpatialCell(math.min(body.PreviousPosition, body.Position) - body.Radius);
            int2 max = SwarmMath.SpatialCell(math.max(body.PreviousPosition, body.Position) + body.Radius);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++) Grid.Add(new int2(x, y), snapshot);
        }
    }

    [BurstCompile]
    public partial struct SwarmAgentJob : IJobEntity
    {
        [ReadOnly] public NativeParallelMultiHashMap<int2, TargetSnapshot> Grid;
        [ReadOnly] public NativeParallelHashMap<Entity, TargetSnapshot> Targets;
        [ReadOnly] public NativeArray<byte> Walkable;
        [ReadOnly] public ComponentLookup<GameplayWorker> Workers;
        [ReadOnly] public ComponentLookup<GameplayDepot> Depots;

        bool IsRaidTarget(Entity entity) => Workers.HasComponent(entity)
            || (Depots.TryGetComponent(entity, out var depot) && depot.TownHall == 0 && depot.ResourceMask != 0);
        [ReadOnly] public NativeArray<float2> Flow;
        public NativeQueue<DamageEvent>.ParallelWriter Damage;
        public NativeQueue<ProjectileRequest>.ParallelWriter Shots;
        public NativeQueue<SwarmCue>.ParallelWriter Cues;
        public bool CaptureCues;
        public Entity PrimaryTarget;
        public float DeltaTime, CellSize;
        public float2 Origin, Goal;
        public int2 Size;
        public bool EnemiesHoldPosition;
        public int CampaignDay;
        public bool Campaign;
        public int PassiveOutpostMask;

        void Execute(Entity entity, ref CombatBody body, ref SwarmAgent agent)
        {
            bool skullAttack = agent.VisualId == SkullAttackTiming.VisualId && agent.Ranged == 0;
            if (skullAttack) agent.AttackDelay = SkullAttackTiming.ImpactTime;
            bool lancerSweep = agent.VisualId == EnemyCombatVisuals.Lancer;
            bool shamanCast = agent.VisualId == EnemyCombatVisuals.Shaman;
            bool gnollThrow = agent.VisualId == EnemyCombatVisuals.Gnoll && agent.Ranged != 0;
            if (lancerSweep) agent.AttackDelay = EnemyCombatVisuals.LancerContact;
            if (shamanCast) agent.AttackDelay = EnemyCombatVisuals.ShamanRelease;
            if (agent.VisualId == EnemyCombatVisuals.Turtle) agent.AttackDelay = EnemyCombatVisuals.TurtleContact;
            if (gnollThrow) agent.AttackDelay = EnemyCombatVisuals.GnollRelease;
            bool minotaurSweep = agent.VisualId == EnemyCombatVisuals.Minotaur;
            if (minotaurSweep) agent.AttackDelay = EnemyCombatVisuals.MinotaurContact;

            bool rivalLeader = agent.VisualId is EnemyCombatVisuals.Bear or EnemyCombatVisuals.Troll or EnemyCombatVisuals.Turtle;
            body.PreviousPosition = body.Position;
            agent.WalkSpeed = 0;
            if (agent.FacingX == 0) agent.FacingX = agent.Velocity.x < 0 ? -1 : 1;
            if (agent.State != SwarmState.Moving && agent.State != SwarmState.Retreating) agent.TurnTime = 0;
            float previousHitTime = agent.HitTimeRemaining;
            agent.HitTimeRemaining = math.max(0, agent.HitTimeRemaining - DeltaTime);
            if (body.Health <= 0)
            {
                if (agent.State != SwarmState.Dead) Cue(SwarmCueKind.Death, body.Position, agent.VisualId);
                agent.StateTimer = agent.State == SwarmState.Dead ? agent.StateTimer + DeltaTime : 0;
                agent.State = SwarmState.Dead;
                body.Targetable = 0;
                agent.Velocity = 0;
                return;
            }
            if (agent.Order is OutpostOrder.Core or OutpostOrder.Supply) return;
            agent.Chill = math.max(0, agent.Chill - DeltaTime);
            if (agent.PullTime > 0)
            {
                float2 delta = agent.PullCenter - body.Position;
                float rate = minotaurSweep ? .35f : 2.6f;
                body.Position = SwarmMath.MoveOnGrid(body.Position, math.normalizesafe(delta) * math.min(math.length(delta), rate * DeltaTime),
                    body.Radius, Origin, CellSize, Size, Walkable);
                agent.PullTime = math.max(0, agent.PullTime - DeltaTime);
                if (agent.PullTime == 0 && agent.CollapseDamage > 0)
                {
                    Damage.Enqueue(new DamageEvent { Target = entity, Amount = agent.CollapseDamage, IncomingDirection = -delta });
                    agent.CollapseDamage = 0;
                }
            }
            if (previousHitTime > 0 && math.any(agent.HitDirection != 0))
            {
                float landingTime = SwarmAgent.HitReactionSeconds - SwarmAgent.HitTravelSeconds;
                float before = math.saturate((previousHitTime - landingTime) / SwarmAgent.HitTravelSeconds);
                float after = math.saturate((agent.HitTimeRemaining - landingTime) / SwarmAgent.HitTravelSeconds);
                float travelDistance = (agent.HitDistance > 0 ? agent.HitDistance : SwarmAgent.HitTravelDistance) *
                    (math.smoothstep(0, 1, before) - math.smoothstep(0, 1, after));
                body.Position = SwarmMath.MoveOnGrid(body.Position, agent.HitDirection * travelDistance,
                    body.Radius, Origin, CellSize, Size, Walkable);
                agent.Velocity = 0;
                return;
            }
            agent.StateTimer += DeltaTime;
            if (EnemiesHoldPosition)
            {
                agent.Velocity = 0;
                agent.Windup = -1;
                if (skullAttack) agent.State = SwarmState.Idle;
                return;
            }
            if (agent.State == SwarmState.Retreating)
            {
                Move(entity, ref body, ref agent, agent.RetreatGoal, true);
                if (math.distance(body.Position, agent.RetreatGoal) < 0.6f || agent.StateTimer > 12)
                    body.Health = 0;
                return;
            }

            bool scouting = agent.Order == OutpostOrder.Scout;
            if (scouting && agent.Target == Entity.Null)
            {
                agent.Windup = -1;
                if (math.distancesq(body.Position, Goal) > 7.25f * 7.25f)
                {
                    agent.StateTimer = 0;
                    agent.State = SwarmState.Moving;
                    Move(entity, ref body, ref agent, Goal, false);
                }
                else
                {
                    if (agent.State != SwarmState.Idle) agent.StateTimer = 0;
                    agent.State = SwarmState.Idle;
                    agent.Velocity = 0;
                    agent.FacingX = Goal.x < body.Position.x ? -1 : 1;
                }
                return;
            }
            // Only a deliberate probe or a real hit can give a scout a combat target.
            if (scouting && (!Targets.TryGetValue(agent.Target, out var attacker) || attacker.Body.Faction != 0
                || (agent.ThinkTimer <= 0 && agent.Windup < 0)
                || math.distancesq(body.Position, attacker.Body.Position) > 144))
            {
                agent.Order = OutpostOrder.Return;
                agent.Target = Entity.Null;
                agent.Windup = -1;
                return;
            }

            bool local = agent.Order is OutpostOrder.Guard or OutpostOrder.Rally or OutpostOrder.Return or OutpostOrder.AmbushRally;
            float homeDistance = math.distancesq(body.Position, agent.Home);
            if (local && homeDistance > 81) agent.Order = OutpostOrder.Return;
            if (agent.Order == OutpostOrder.Return)
            {
                agent.Target = Entity.Null;
                agent.Windup = -1;
                if (homeDistance > (math.any(agent.GuardPost != 0) ? 49f : 6.25f))
                {
                    agent.State = SwarmState.Moving;
                    Move(entity, ref body, ref agent, agent.Home, false);
                    return;
                }
                agent.Order = OutpostOrder.Guard;
            }
            bool passive = agent.OutpostId is > 0 and <= 4 && (PassiveOutpostMask & (1 << (agent.OutpostId - 1))) != 0;
            if (passive) { agent.Target = Entity.Null; agent.Windup = -1; }
            agent.ThinkTimer -= DeltaTime;
            bool hasTarget = Targets.TryGetValue(agent.Target, out var target) && target.Body.Faction != body.Faction && !passive;
            float guardRadiusSq = Campaign && agent.Order == OutpostOrder.Guard && agent.OutpostId >= 2
                ? 10.5f * 10.5f : 64f;
            if (local && hasTarget && math.distancesq(target.Body.Position, agent.Home) > guardRadiusSq)
            { hasTarget = false; agent.Target = Entity.Null; agent.Windup = -1; }
            bool raidHall = Campaign && !passive && RivalCombatBalance.IsOpeningRaid(agent);
            bool huntsWorkers = raidHall && !RivalCombatBalance.IsVanguard(agent);
            float workerRange = math.min(agent.DetectionRange, RivalCombatBalance.RaidWorkerRange);
            if (huntsWorkers && hasTarget && (!IsRaidTarget(agent.Target)
                || math.distancesq(body.Position, target.Body.Position) > workerRange * workerRange))
                hasTarget = false;

            // Ashen Crown's vanguard remains committed to the Town Hall.
            if (raidHall && !huntsWorkers && Targets.TryGetValue(PrimaryTarget, out var hall))
            {
                if (agent.Target != PrimaryTarget) agent.Windup = -1;
                agent.Target = PrimaryTarget;
                target = hall;
                hasTarget = true;
            }
            else if (!scouting && agent.ThinkTimer <= 0 && !passive)
            {
                agent.ThinkTimer = 0.25f + (agent.RandomSeed % 7) * 0.013f;
                Entity previousTarget = agent.Target;
                float searchRange = huntsWorkers ? workerRange : agent.DetectionRange;
                float best = searchRange * searchRange;
                int2 min = SwarmMath.SpatialCell(body.Position - searchRange);
                int2 max = SwarmMath.SpatialCell(body.Position + searchRange);
                int examined = 0;
                for (int y = min.y; y <= max.y; y++)
                for (int x = min.x; x <= max.x; x++)
                {
                    if (!Grid.TryGetFirstValue(new int2(x, y), out var candidate, out var iterator)) continue;
                    do
                    {
                        if (++examined > 128) break;
                        if (candidate.Body.Faction != 0 || (huntsWorkers && !IsRaidTarget(candidate.Entity))) continue;
                        if (local && math.distancesq(candidate.Body.Position, agent.Home) > guardRadiusSq) continue;
                        float d = math.lengthsq(candidate.Body.Position - body.Position);
                        if (d < best) { best = d; target = candidate; agent.Target = candidate.Entity; hasTarget = true; }
                    } while (Grid.TryGetNextValue(out candidate, ref iterator));
                }
                if (huntsWorkers && agent.Target != previousTarget) agent.Windup = -1;
                if (!huntsWorkers && !local && !hasTarget && Targets.TryGetValue(PrimaryTarget, out target))
                { agent.Target = PrimaryTarget; hasTarget = true; }
            }
            if (huntsWorkers && !hasTarget
                && Targets.TryGetValue(PrimaryTarget, out target))
            {
                if (agent.Target != PrimaryTarget) agent.Windup = -1;
                agent.Target = PrimaryTarget;
                hasTarget = true;
            }

            agent.Cooldown = math.max(0, agent.Cooldown - DeltaTime);
            float distance = float.MaxValue;
            if (hasTarget && target.Body.Collider.IsCreated)
            {
                var input = new PointDistanceInput { Position = new float3(body.Position - target.Body.Position, 0),
                    MaxDistance = float.MaxValue, Filter = CollisionFilter.Default };
                if (target.Body.Collider.Value.CalculateDistance(input, out DistanceHit hit)) distance = math.max(0, hit.Distance);
            }
            if (agent.Windup >= 0)
            {
                // Finish a committed thrust using its original clock, even if the target moves.
                if (agent.State == SwarmState.Attacking && agent.StateTimer < agent.AttackDelay)
                {
                    agent.Windup = agent.AttackDelay - agent.StateTimer;
                    return;
                }
                // Every attack uses the render clock, including after hit-reaction freezes or restore.
                agent.Windup = agent.State == SwarmState.Attacking
                    ? math.max(0, agent.AttackDelay - agent.StateTimer) : agent.Windup - DeltaTime;
                if (agent.Windup <= 0)
                {
                    agent.Windup = -1;
                    if (minotaurSweep || lancerSweep || rivalLeader || hasTarget && distance <= agent.AttackRange + .25f)
                        Cue(SwarmCueKind.Attack, body.Position, agent.VisualId);
                    if (minotaurSweep)
                        SweepMelee(entity, body.Position + new float2(.8f * agent.FacingX, .15f),
                            new float2(1.5f, 1.2f), agent.Damage, EnemyCombatVisuals.MinotaurKnockbackDistance);
                    else if (lancerSweep)
                        SweepMelee(entity, body.Position + new float2(.75f * agent.FacingX, .20f),
                            new float2(1.05f, .86f), agent.Damage);
                    else if (agent.VisualId == EnemyCombatVisuals.Bear)
                        SweepMelee(entity, body.Position + new float2(.65f * agent.FacingX, .15f),
                            new float2(1.15f, .95f), agent.Damage, .7f);
                    else if (agent.VisualId == EnemyCombatVisuals.Troll)
                        SweepMelee(entity, body.Position + new float2(1.1f * agent.FacingX, .1f),
                            new float2(1.6f, .85f), agent.Damage, 1.8f);
                    else if (agent.VisualId == EnemyCombatVisuals.Turtle)
                        SweepMelee(entity, body.Position + new float2(.8f * agent.FacingX, .1f),
                            new float2(1.2f, .75f), agent.Damage, 1.3f);
                    else if (hasTarget && distance <= agent.AttackRange + 0.25f)
                    {
                        if (agent.Ranged != 0) Shots.Enqueue(new ProjectileRequest
                        {
                            Owner = entity, Target = agent.Target, Position = body.Position,
                            Aim = target.Body.Position, Damage = agent.Damage, Faction = body.Faction,
                            VisualId = agent.ProjectileVisualId, Speed = agent.Projectile.Speed,
                            ArcHeight = agent.Projectile.ArcHeight, Arc = agent.Projectile.Arc, Spinning = agent.Projectile.Spinning,
                            VisualScale = agent.Projectile.VisualScale, MinDuration = agent.Projectile.MinDuration,
                            MaxDuration = agent.Projectile.MaxDuration, DurationFactor = agent.Projectile.DurationFactor
                        });
                        else Damage.Enqueue(new DamageEvent { Target = agent.Target, Source = entity, Amount = agent.Damage });
                    }
                    if (scouting)
                    {
                        agent.Order = OutpostOrder.Return;
                        agent.Target = Entity.Null;
                    }
                    if (agent.State == SwarmState.Attacking) return;
                }
            }
            float facing = hasTarget && math.abs(target.Body.Position.x - body.Position.x) > .001f
                ? math.sign(target.Body.Position.x - body.Position.x) : agent.FacingX;
            if (hasTarget && distance <= agent.AttackRange &&
                (!lancerSweep || SpearReachesBuilding(body.Position + new float2(.75f * facing, .20f), target.Body)))
            {
                if (agent.State != SwarmState.Attacking && agent.Cooldown > 0)
                {
                    agent.State = SwarmState.Idle;
                    agent.Velocity = 0;
                    return;
                }
                if (agent.State != SwarmState.Attacking) agent.StateTimer = 0;
                agent.State = SwarmState.Attacking;
                float2 aim = target.Body.Position - body.Position;
                if (math.abs(aim.x) > .001f) agent.FacingX = math.sign(aim.x);
                agent.Velocity = math.normalizesafe(aim) * 0.001f;
                if (agent.Cooldown <= 0 && agent.Windup < 0)
                { agent.Cooldown = agent.AttackInterval; agent.Windup = agent.AttackDelay; agent.StateTimer = 0; }
                return;
            }
            if (agent.State != SwarmState.Moving) agent.StateTimer = 0;
            agent.State = SwarmState.Moving;
            float2 destination = hasTarget ? target.Body.Position : Goal;
            if (local && !hasTarget)
            {
                bool rally = agent.Order is OutpostOrder.Rally or OutpostOrder.AmbushRally;
                destination = agent.Home + agent.GuardPost;
                float2 stop = destination + CampLayout.PatrolOffset(agent.RandomSeed, agent.StateTimer);
                if (!rally && CampLayout.Clearance(stop - agent.Home) > 0 &&
                    SwarmMath.Fits(stop, body.Radius, Origin, CellSize, Size, Walkable))
                    destination = stop;
                if (math.distancesq(body.Position, destination) < .025f)
                {
                    agent.Velocity = 0;
                    agent.FacingX = body.Position.x < (rally ? Goal.x : agent.Home.x) ? 1 : -1;
                    return;
                }
            }
            Move(entity, ref body, ref agent, destination, false);
        }

        void Cue(SwarmCueKind kind, float2 position, int visualId)
        {
            if (CaptureCues) Cues.Enqueue(new SwarmCue { Kind = kind, Position = position, VisualId = visualId });
        }

        // A building's broad-phase radius includes its corners. Test the actual box at windup and impact.
        static bool SpearReachesBuilding(float2 center, CombatBody body)
        {
            if (!body.Collider.IsCreated || body.Collider.Value.Type != Unity.Physics.ColliderType.Box) return true;
            float2 delta = center - body.Position;
            float2 half = body.Collider.Value.CalculateAabb().Max.xy;
            float2 gap = math.max(math.abs(delta) - half, 0);
            return math.lengthsq(gap / new float2(.85f, .57f)) <= 1;
        }

        void SweepMelee(Entity source, float2 center, float2 halfSize, int amount, float knockbackDistance = 0)
        {
            int2 min = SwarmMath.SpatialCell(center - halfSize), max = SwarmMath.SpatialCell(center + halfSize);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                var cell = new int2(x, y);
                if (!Grid.TryGetFirstValue(cell, out var target, out var it)) continue;
                do
                {
                    var body = target.Body;
                    int2 first = math.max(min, SwarmMath.SpatialCell(math.min(body.Position, body.PreviousPosition) - body.Radius));
                    if (body.Faction != 0 || !math.all(cell == first)) continue;
                    if (knockbackDistance == 0 && !SpearReachesBuilding(center, body)) continue;
                    if (math.lengthsq((body.Position - center) / (halfSize + body.Radius)) > 1) continue;
                    Damage.Enqueue(new DamageEvent { Source = source, Target = target.Entity, Amount = amount,
                        KnockbackDistance = knockbackDistance });
                } while (Grid.TryGetNextValue(out target, ref it));
            }
        }

        bool ClearPath(float2 start, float2 end, float2 home, float radius)
        {
            int steps = math.max(1, (int)math.ceil(math.distance(start, end) * 6));
            float margin = math.min(.13f, CampLayout.Clearance(end - home));
            for (int i = 1; i <= steps; i++)
            {
                float2 p = math.lerp(start, end, (float)i / steps);
                if (CampLayout.Clearance(p - home) < margin * math.min(1, i * .5f) ||
                    !SwarmMath.Fits(p, radius + .04f, Origin, CellSize, Size, Walkable)) return false;
            }
            return true;
        }

        // The shared home flow ends at the keep. Route the last stretch to each post
        // on a bounded local grid, then skip visible intermediate nodes.
        const int Side = 29;
        static float2 Node(int id) => new float2(id % Side - Side / 2, id / Side - Side / 2) * .625f;

        float2 CampRoute(float2 start, float2 end, float2 home, float radius)
        {
            if (ClearPath(start, end, home, radius)) return end;
            var queue = new FixedList4096Bytes<int>();
            var parent = new FixedList4096Bytes<int> { Length = Side * Side };
            int2 cell = math.clamp((int2)math.round((start - home) / .625f) + Side / 2, 0, Side - 1);
            int root = cell.y * Side + cell.x;
            queue.Add(root);
            parent[root] = -1;
            int best = root;
            float distance = float.MaxValue;
            for (int head = 0; head < queue.Length; head++)
            {
                int id = queue[head];
                float d = math.distancesq(home + Node(id), end);
                if (d < distance) { best = id; distance = d; }
                if (distance < .2f) break;
                for (int k = 0; k < 4; k++)
                {
                    int next = id + (k == 0 ? 1 : k == 1 ? -1 : k == 2 ? Side : -Side);
                    if (next < 0 || next >= Side * Side || math.abs(next % Side - id % Side) > 1 || parent[next] != 0) continue;
                    parent[next] = id + 1;
                    float2 p = Node(next);
                    if (CampLayout.Clearance(p) > .12f && SwarmMath.Fits(home + p, radius, Origin, CellSize, Size, Walkable))
                        queue.Add(next);
                }
            }
            float2 fallback = end;
            while (best != root)
            {
                float2 point = home + Node(best);
                if (ClearPath(start, point, home, radius)) return point;
                fallback = point;
                best = parent[best] - 1;
            }
            return fallback;
        }

        float2 ApproachDirection(in CombatBody body, in SwarmAgent agent, float2 flow)
        {
            int wing = agent.Order == OutpostOrder.Scout ? agent.ScoutWing : RivalCombatBalance.ApproachWing(agent, CampaignDay);
            if (wing == 0) return flow;
            float2 inward = Goal - body.Position;
            float d2 = math.lengthsq(inward);
            if (d2 >= 14 * 14 || d2 <= 4 * 4) return flow;
            inward *= math.rsqrt(d2);
            // Never override a detour around a wall or a river.
            if (math.dot(flow, inward) < -.05f) return flow;
            float2 axis = agent.Order == OutpostOrder.None ? inward : math.normalizesafe(Goal - agent.Home, inward);
            float2 wingAxis = wing * new float2(-axis.y, axis.x);
            float lateral = math.dot(body.Position - Goal, wingAxis);
            float strength = math.saturate((5f - lateral) * .65f);
            float2 tangent = wing * new float2(-inward.y, inward.x);
            float2 approach = math.normalizesafe(inward + tangent * (1.15f * strength));
            if (strength <= 0) return flow;
            for (int i = 1; i <= 3; i++)
                if (!SwarmMath.Fits(body.Position + approach * (i * .45f), body.Radius, Origin, CellSize, Size, Walkable))
                    return flow;
            return approach;
        }

        void Move(Entity entity, ref CombatBody body, ref SwarmAgent agent, float2 destination, bool retreat)
        {
            float2 direction = math.normalizesafe(destination - body.Position);
            int2 cell = (int2)math.floor((body.Position - Origin) / CellSize);
            bool posted = agent.Order is OutpostOrder.Guard or OutpostOrder.Rally or OutpostOrder.AmbushRally && math.any(agent.GuardPost != 0);
            if (posted && agent.Target == Entity.Null && !retreat)
            {
                agent.CampRepath -= DeltaTime;
                if (agent.CampRepath <= 0 || math.distancesq(body.Position, agent.CampWaypoint) < .06f)
                {
                    agent.CampWaypoint = CampRoute(body.Position, destination, agent.Home, body.Radius);
                    agent.CampRepath = .65f;
                }
                direction = math.normalizesafe(agent.CampWaypoint - body.Position);
            }
            else if (!retreat && SwarmMath.InBounds(cell, Size))
            {
                int offset = agent.Order is OutpostOrder.Guard or OutpostOrder.Rally or OutpostOrder.Return or OutpostOrder.AmbushRally
                    ? agent.OutpostId * Walkable.Length : 0;
                float2 flow = Flow[offset + SwarmMath.GridIndex(cell, Size)];
                // Direct steering only with a clear short corridor. Otherwise follow the shared field.
                bool direct = math.distancesq(body.Position, destination) < (offset > 0 ? 64 : 16);
                if (direct)
                {
                    for (int i = 1; i <= 8; i++)
                        if (!SwarmMath.Fits(math.lerp(body.Position, destination, i / 8f), body.Radius, Origin, CellSize, Size, Walkable))
                        { direct = false; break; }
                }
                if (!direct) direction = SwarmMath.FlowDirection(body.Position, flow, Origin, CellSize);
                if (agent.Order == OutpostOrder.Scout && agent.Target != Entity.Null && agent.Target != PrimaryTarget)
                {
                    float2 toward = math.normalizesafe(destination - body.Position);
                    direction = SwarmMath.Fits(body.Position + toward * .5f, body.Radius, Origin, CellSize, Size, Walkable)
                        ? toward : float2.zero;
                }
                else if ((Campaign || agent.Order == OutpostOrder.None) && (agent.Target == Entity.Null || agent.Target == PrimaryTarget))
                    direction = ApproachDirection(body, agent, direction);
            }
            float2 separation = 0;
            var contacts = new FixedList512Bytes<float3>();
            int2 center = SwarmMath.SpatialCell(body.Position);
            int count = 0;
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                int2 c = center + new int2(x, y);
                if (!Grid.TryGetFirstValue(c, out var n, out var it)) continue;
                do
                {
                    if (count >= 48) break;
                    if (n.Entity == entity || n.Body.Faction != body.Faction || !math.all(SwarmMath.SpatialCell(n.Body.Position) == c)) continue;
                    count++;
                    float2 delta = body.Position - n.Body.Position;
                    float length = math.length(delta);
                    float clearance = math.max(.32f, body.Radius) + math.max(.32f, n.Body.Radius) + .04f;
                    float gap = length - clearance;
                    if (gap >= .28f + 2 * agent.Speed * DeltaTime) continue;

                    // At a coincident spawn, use opposite normals for the two entities.
                    uint pair = math.hash(new int2(math.min(entity.Index, n.Entity.Index), math.max(entity.Index, n.Entity.Index)));
                    float angle = (pair & 255) * (2 * math.PI / 256);
                    float2 away = length > .001f ? delta / length
                        : new float2(math.cos(angle), math.sin(angle)) * (entity.Index < n.Entity.Index ? 1 : -1);
                    if (contacts.Length < contacts.Capacity) contacts.Add(new float3(away, gap));
                    if (gap >= .28f) continue;

                    float weight = math.saturate((.28f - gap) / .28f);
                    separation += away * weight;
                    if (math.dot(direction, away) < -.7f)
                    {
                        float2 side = new float2(-direction.y, direction.x);
                        separation += side * (math.dot(side, away) < -.08f ? -weight : weight);
                    }
                } while (Grid.TryGetNextValue(out n, ref it));
            }
            float distance = math.distance(body.Position, destination);
            float2 desired = distance <= .08f ? float2.zero :
                SwarmMath.CrowdSteering(direction, separation, math.max(distance, .45f)) * agent.Speed;
            if (Campaign && RivalCombatBalance.IsOpeningRaid(agent))
                desired *= agent.OutpostId switch
                {
                    2 => RivalCombatBalance.IronmawRaidMoveFactor,
                    ConquestResearchProgress.StrongholdId => RivalCombatBalance.VanguardMoveFactor,
                    _ => RivalCombatBalance.OpeningRaidMoveFactor
                };
            if (agent.Order == OutpostOrder.Guard && agent.Target == Entity.Null) desired *= .52f;
            if (agent.Chill > 0) desired *= agent.VisualId == EnemyCombatVisuals.Minotaur ? .9f : .75f;
            if (agent.PullTime > 0 && agent.VisualId != EnemyCombatVisuals.Minotaur) desired *= .2f;
            agent.Velocity = math.lerp(agent.Velocity, desired, math.saturate(DeltaTime * 12));
            float2 step = LimitCrowdStep(agent.Velocity * DeltaTime, ref contacts, math.min(agent.Speed, 1.8f) * DeltaTime);
            float2 next = SwarmMath.MoveOnGrid(body.Position, step, body.Radius, Origin, CellSize, Size, Walkable);
            if (posted)
            {
                float gap = math.min(0, CampLayout.Clearance(body.Position - agent.Home));
                if (CampLayout.Clearance(next - agent.Home) < gap)
                {
                    // Keep the component parallel to the wall. Replan before taking another shortcut.
                    float2 alongX = new float2(next.x, body.Position.y);
                    float2 alongY = new float2(body.Position.x, next.y);
                    next = CampLayout.Clearance(alongX - agent.Home) >= gap ? alongX :
                        CampLayout.Clearance(alongY - agent.Home) >= gap ? alongY : body.Position;
                    agent.CampRepath = math.min(.2f, agent.CampRepath);
                }
            }
            float2 traveled = next - body.Position;
            // Sliding along a wall or the camp boundary can change the projected step.
            if (math.distancesq(traveled, step) > 1e-8f)
            {
                for (int i = 0; i < contacts.Length; i++)
                    if (math.dot(traveled, contacts[i].xy) < -.5f * math.max(0, contacts[i].z) - .001f)
                    { traveled = 0; break; }
            }
            agent.WalkSpeed = math.length(traveled) / math.max(DeltaTime, .001f);
            float horizontal = agent.WalkSpeed >= SwarmMath.WalkAnimationMinSpeed ? math.normalizesafe(traveled).x : 0;
            agent.FacingX = SwarmMath.MovementFacing(agent.FacingX, horizontal, DeltaTime, ref agent.TurnTime);
            body.Position += traveled;
        }

        static float2 LimitCrowdStep(float2 step, ref FixedList512Bytes<float3> contacts, float recovery)
        {
            // Each agent may close half the free gap. Overlapping agents can step apart without teleporting.
            float2 requested = step;
            float budget = math.max(math.length(step), recovery);
            for (int i = 0; i < contacts.Length; i++)
            {
                float3 contact = contacts[i];
                float minimum = math.min(-.5f * contact.z, recovery);
                float normalStep = math.dot(step, contact.xy);
                if (normalStep < minimum) step += contact.xy * (minimum - normalStep);
            }
            step *= math.min(1, budget / math.max(.0001f, math.length(step)));
            for (int i = 0; i < contacts.Length; i++)
                if (math.dot(step, contacts[i].xy) < -.5f * math.max(0, contacts[i].z) - .001f)
                    return UnpackCrowd(requested, step, budget, ref contacts);
            return step;
        }

        static float2 UnpackCrowd(float2 requested, float2 projected, float budget, ref FixedList512Bytes<float3> contacts)
        {
            // In a dense pack the pairwise constraints can conflict. Permit a step only
            // when it reduces total penetration and does not create contact with a new neighbor.
            float2 outward = 0;
            float bestCost = 0;
            for (int i = 0; i < contacts.Length; i++)
            {
                float penetration = math.max(0, -contacts[i].z);
                outward += contacts[i].xy * penetration;
                bestCost += penetration * penetration;
            }
            float2 forward = math.normalizesafe(requested, new float2(1, 0));
            float2 side = new float2(-forward.y, forward.x);
            float2 best = 0;
            for (int i = 0; i < 5; i++)
            {
                float2 candidate = i switch
                {
                    0 => requested,
                    1 => projected,
                    2 => math.normalizesafe(outward) * budget,
                    3 => side * budget,
                    _ => -side * budget
                };
                float cost = 0;
                for (int j = 0; j < contacts.Length; j++)
                {
                    float3 contact = contacts[j];
                    float normalStep = math.dot(candidate, contact.xy);
                    if (contact.z >= 0 && normalStep < -.5f * contact.z - .001f)
                    { cost = float.MaxValue; break; }
                    float penetration = math.max(0, -contact.z - normalStep);
                    cost += penetration * penetration;
                }
                if (cost >= bestCost - 1e-6f) continue;
                best = candidate;
                bestCost = cost;
            }
            return best;
        }
    }

    [BurstCompile]
    public unsafe partial struct SwarmProjectileJob : IJobEntity
    {
        [ReadOnly] public NativeParallelMultiHashMap<int2, TargetSnapshot> Grid;
        [ReadOnly] public NativeParallelHashMap<Entity, TargetSnapshot> Targets;
        public NativeQueue<DamageEvent>.ParallelWriter Damage;
        public NativeQueue<float4>.ParallelWriter SpellImpacts;
        [ReadOnly] public BlobAssetReference<Collider> CastShape;
        public float DeltaTime;

        public NativeQueue<ProjectileRequest>.ParallelWriter FollowUps;

        void ImpactEffects(SwarmProjectile shot, TargetSnapshot victim)
        {
            float2 center = victim.Body.Position;
            if ((shot.Effects & ShotEffect.Blast) != 0)
            {
                MonkBlast(Grid, center, 1.35f, shot.Owner, math.max(1, shot.Damage / 2), Damage, knockback: .6f);
                SpellImpacts.Enqueue(new float4(center, 1.35f, MonkSpellVisuals.Impact));
            }
            if ((shot.Effects & ShotEffect.Frost) != 0)
                MonkBlast(Grid, center, 1.25f, shot.Owner, 0, Damage, chill: 1.5f);
            if ((shot.Effects & ShotEffect.Gravity) != 0)
                MonkBlast(Grid, center, 3, shot.Owner, 0, Damage, pull: 1.5f,
                    collapse: (shot.Effects & ShotEffect.Collapse) != 0 ? shot.Damage : 0);

            if (shot.Pierce > 0)
            {
                float2 dir = math.normalizesafe(shot.Aim - shot.Start, new float2(1, 0));
                FollowUps.Enqueue(new ProjectileRequest { Owner = shot.Owner, Position = center, Aim = center + dir * 3,
                    Speed = shot.Speed, VisualScale = shot.VisualScale, VisualId = shot.VisualId,
                    Damage = math.max(1, (int)math.round(shot.Damage * .75f)), Pierce = (byte)(shot.Pierce - 1),
                    PreviousHit = victim.Entity, EarlierHit = shot.PreviousHit, FirstHit = shot.EarlierHit,
                    Effects = shot.Effects & (ShotEffect.Heavy | ShotEffect.Frost | ShotEffect.Wave) });
            }

            bool lightning = (shot.Effects & ShotEffect.Lightning) != 0;
            if (shot.Bounces == 0 && !lightning) return;
            FixedList64Bytes<Entity> skip = default;
            skip.Add(victim.Entity);
            skip.Add(shot.PreviousHit);
            skip.Add(shot.EarlierHit);
            var next = EvolutionTargets.Nearest(Grid, center, 3, skip, out _);
            if (lightning)
            {
                Damage.Enqueue(new DamageEvent { Target = victim.Entity, Source = shot.Owner, Amount = shot.Damage });
                SpellImpacts.Enqueue(new float4(center, .9f, MonkSpellVisuals.Impact));
            }
            if (next.Entity == Entity.Null) return;
            FollowUps.Enqueue(new ProjectileRequest { Owner = shot.Owner, Target = next.Entity, Position = center, Aim = next.Body.Position,
                Speed = lightning ? 23 : shot.Speed, VisualScale = shot.VisualScale, VisualId = lightning ? MonkSpellVisuals.Bolt : shot.VisualId,
                Damage = math.max(1, (int)math.round(shot.Damage * .6f)), MonkImpactRadius = lightning ? .35f : shot.MonkImpactRadius,
                Bounces = (byte)(lightning ? 1 : shot.Bounces - 1), PreviousHit = victim.Entity, EarlierHit = shot.PreviousHit });
        }

        internal static int MonkBlast(NativeParallelMultiHashMap<int2, TargetSnapshot> grid, float2 center, float radius,
            Entity owner = default, int amount = 0, NativeQueue<DamageEvent>.ParallelWriter damage = default,
            float2 impactDirection = default, int targetFaction = 1, float knockback = MonkSpellVisuals.ImpactKnockbackDistance,
            float chill = 0, float pull = 0, int collapse = 0)
        {
            int count = 0;
            int2 min = SwarmMath.SpatialCell(center - radius);
            int2 max = SwarmMath.SpatialCell(center + radius);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                int2 cell = new int2(x, y);
                if (!grid.TryGetFirstValue(cell, out var target, out var iterator)) continue;
                do
                {
                    var body = target.Body;
                    int2 first = math.max(min, SwarmMath.SpatialCell(math.min(body.Position, body.PreviousPosition) - body.Radius));
                    float reach = radius + body.Radius;
                    if (body.Faction != targetFaction || !math.all(cell == first) ||
                        math.distancesq(body.Position, center) > reach * reach) continue;
                    count++;
                    if (owner != Entity.Null || amount > 0 || chill > 0 || pull > 0)
                        damage.Enqueue(new DamageEvent { Source = owner, Target = target.Entity, Amount = amount,
                            IncomingDirection = math.normalizesafe(body.Position - center, impactDirection),
                            Chill = chill, Pull = pull, PullCenter = center, CollapseDamage = collapse,
                            KnockbackDistance = targetFaction == 1 ? knockback : EnemyCombatVisuals.ShamanKnockbackDistance,
                            EnemyAttack = (byte)(targetFaction == 0 ? 1 : 0) });
                } while (grid.TryGetNextValue(out target, ref iterator));
            }
            return count;
        }

        void Execute(ref SwarmProjectile shot)
        {
            if (shot.Consumed != 0) return;
            shot.PreviousPosition = shot.Position;
            shot.Age += DeltaTime;
            if (shot.Age >= shot.Lifetime) { shot.Consumed = 1; return; }
            bool hasTarget = Targets.TryGetValue(shot.Target, out var aimed);
            if (hasTarget) shot.Aim = aimed.Body.Position;
            else if (shot.Target != Entity.Null) { shot.Consumed = 1; return; }
            bool archerArc = shot.Arc != 0 && shot.Faction == 0 && shot.VisualId == 2;
            bool monkBolt = shot.VisualId == MonkSpellVisuals.Bolt && shot.Faction == 0;
            bool shamanBolt = shot.VisualId == EnemyCombatVisuals.ShamanBolt && shot.Faction == 1;
            bool landed = shot.Age >= shot.Duration;
            if (shot.Arc != 0) shot.Position = math.lerp(shot.Start, shot.Aim, math.saturate(shot.Age / shot.Duration));
            else
            {
                float2 delta = shot.Aim - shot.Position;
                shot.Position += math.normalizesafe(delta) * math.min(math.length(delta), shot.Speed * DeltaTime);
            }

            if ((shot.Effects & ShotEffect.Rain) != 0)
            {
                if (math.distancesq(shot.Position, shot.Aim) < .0001f)
                {
                    MonkBlast(Grid, shot.Aim, .72f, shot.Owner, shot.Damage, Damage, knockback: .4f);
                    shot.Consumed = 1;
                }
                return;
            }
            float closest = float.MaxValue;
            Entity hitEntity = Entity.Null;
            int hitFaction = -1;
            int2 min = SwarmMath.SpatialCell(math.min(shot.Position, shot.PreviousPosition) - shot.Radius);
            int2 max = SwarmMath.SpatialCell(math.max(shot.Position, shot.PreviousPosition) + shot.Radius);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                if (!Grid.TryGetFirstValue(new int2(x, y), out var target, out var iterator)) continue;
                do
                {
                    if (target.Entity == shot.PreviousHit || target.Entity == shot.EarlierHit || target.Entity == shot.FirstHit) continue;
                    if (target.Entity == shot.Owner || target.Body.Faction == shot.Faction || !target.Body.Collider.IsCreated) continue;
                    if (archerArc && target.Entity == shot.Target) continue;
                    if (monkBolt && hasTarget && target.Body.Faction == 1 && target.Entity != shot.Target) continue;
                    // Relative sweep also handles a moving victim crossing a stationary projectile.
                    var input = new ColliderCastInput
                    {
                        Collider = (Collider*)CastShape.GetUnsafePtr(), Orientation = quaternion.identity,
                        Start = new float3(shot.PreviousPosition - target.Body.PreviousPosition, 0),
                        End = new float3(shot.Position - target.Body.Position, 0)
                    };
                    if (target.Body.Collider.Value.CastCollider(input, out ColliderCastHit hit) && hit.Fraction < closest)
                    { closest = hit.Fraction; hitEntity = target.Entity; hitFaction = target.Body.Faction; }
                } while (Grid.TryGetNextValue(out target, ref iterator));
            }
            // The flat sweep can reach the target's collider while the arrow is still above it.
            if (hitEntity == Entity.Null && archerArc && landed && hasTarget && aimed.Body.Faction != shot.Faction)
                hitEntity = shot.Target;
            if (hitEntity != Entity.Null)
            {
                if (monkBolt && (shot.Effects & ShotEffect.Wave) == 0 && hitFaction == 1 && Targets.TryGetValue(hitEntity, out var impact))
                {
                    float radius = MonkSpellVisuals.ImpactRadiusOrDefault(shot.MonkImpactRadius);
                    // The enemy at the center of the blast follows the incoming bolt.
                    float2 impactDirection = math.normalizesafe(shot.Position - shot.PreviousPosition,
                        math.normalizesafe(shot.Aim - shot.Start, new float2(1, 0)));
                    MonkBlast(Grid, impact.Body.Position, radius, shot.Owner, shot.Damage, Damage, impactDirection);
                    SpellImpacts.Enqueue(new float4(impact.Body.Position, radius, MonkSpellVisuals.Impact));
                }
                else if (shamanBolt && hitFaction == 0 && Targets.TryGetValue(hitEntity, out var shamanImpact))
                {
                    float radius = EnemyCombatVisuals.ShamanRadius;
                    float2 incoming = math.normalizesafe(shot.Position - shot.PreviousPosition, math.normalizesafe(shot.Aim - shot.Start));
                    MonkBlast(Grid, shamanImpact.Body.Position, radius, shot.Owner, shot.Damage, Damage, incoming, targetFaction: 0);
                    SpellImpacts.Enqueue(new float4(shamanImpact.Body.Position, radius, EnemyCombatVisuals.ShamanImpact));
                }
                else Damage.Enqueue(new DamageEvent
                {
                    Source = shot.Owner, Target = hitEntity, Amount = shot.Damage,
                    IncomingDirection = shot.Position - shot.PreviousPosition,
                    KnockbackDistance = (shot.Effects & ShotEffect.Heavy) != 0 ? 1.3f : 0,
                    EnemyAttack = (byte)(shot.Faction == 1 ? 1 : 0)
                });
                if (hitFaction == 1 && shot.Faction == 0 && Targets.TryGetValue(hitEntity, out var victim))
                    ImpactEffects(shot, victim);
                shot.Consumed = 1;
            }
            else if ((!archerArc || landed) && math.distancesq(shot.Position, shot.Aim) < 0.0001f) shot.Consumed = 1;
        }
    }

    [BurstCompile]
    public partial struct AgentRenderJob : IJobEntity
    {
        public NativeList<SwarmRenderData>.ParallelWriter Output;
        public bool EnemiesHoldPosition;
        void Execute(Entity entity, in CombatBody body, in SwarmAgent agent)
        {
            if (agent.Order is OutpostOrder.Core or OutpostOrder.Supply) return;
            float hit = agent.HitTimeRemaining / SwarmAgent.HitReactionSeconds;
            Output.AddNoResize(new SwarmRenderData
            {
                Entity = entity, Position = body.Position, Health = body.Health,
                Direction = new float2(agent.FacingX != 0 ? agent.FacingX : agent.Velocity.x, 0),
                HitFlash = math.saturate((agent.HitTimeRemaining - (SwarmAgent.HitReactionSeconds - .06f)) / .035f),
                HitPose = body.Health > 0 ? hit : 0,
                Effects = agent.PullTime > 0 ? ShotEffect.Gravity : agent.Chill > 0 ? ShotEffect.Frost : 0,
                HitDirection = agent.HitDirection,
                Age = agent.StateTimer,
                State = agent.State != SwarmState.Dead && (EnemiesHoldPosition ||
                    (agent.State is SwarmState.Moving or SwarmState.Retreating) && agent.WalkSpeed < SwarmMath.WalkAnimationMinSpeed)
                    ? SwarmState.Idle : agent.State,
                VisualId = agent.VisualId, Faction = body.Faction, VisualScale = agent.VisualScale
            });
        }
    }

    [BurstCompile]
    public partial struct ProjectileRenderJob : IJobEntity
    {
        public NativeList<SwarmRenderData>.ParallelWriter Output;
        void Execute(Entity entity, in SwarmProjectile shot)
        {
            if (shot.Consumed != 0) return;
            float t = math.saturate(shot.Age / shot.Duration);
            float2 direction = shot.Position - shot.PreviousPosition;
            float height = 0;
            if (shot.Arc != 0)
            {
                height = 4 * shot.ArcHeight * t * (1 - t);
                // Use the tangent of the visible parabola, including the height term.
                direction = shot.Aim - shot.Start + new float2(0, 4 * shot.ArcHeight * (1 - 2 * t));
            }
            Output.AddNoResize(new SwarmRenderData
            {
                Entity = entity, Position = shot.Position, Direction = direction,
                Height = height,
                Age = shot.Age, Effects = shot.Effects, VisualId = shot.VisualId, Faction = shot.Faction, Projectile = 1, VisualScale = shot.VisualScale,
                Spinning = shot.Spinning, State = shot.VisualId == MonkSpellVisuals.Bolt ? SwarmState.Attacking : SwarmState.Moving
            });
        }
    }
}
