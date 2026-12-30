using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Physics;

namespace RTS.DOTS
{
    public static class LancerThrust
    {
        public const float Defence = .08f, Impact = .14f, Duration = .24f;
        public const float HeadHeight = .28f, Length = 1.65f, Width = 1.02f, Recoil = 1.35f;
        public const float BackdashSpeed = 20f, BackdashTime = .18f;
        public const float MaxLead = 1.25f;
        public static float2 HeadOffset => new float2(0, HeadHeight);
        public const int ExtendedFrame = 1;

        public static int Angle(float2 facing) =>
            (int)math.round(math.atan2(facing.y, math.abs(facing.x)) / (math.PI / 4));

        public static float2 Tip(float2 facing, int frame)
        {
            int angle = Angle(facing);
            float2 tip = angle switch
            {
                -2 => frame == 2 ? new float2(-.03f, -1.75f) : new float2(-.1f, -2.2f),
                -1 => frame == 2 ? new float2(1.02f, -1.38f) : new float2(1.3f, -1.78f),
                0 => frame == 2 ? new float2(1.73f, -.14f) : new float2(2.28f, -.18f),
                1 => frame == 2 ? new float2(1.26f, .83f) : new float2(1.56f, 1.12f),
                _ => frame == 2 ? new float2(.09f, 1.3f) : new float2(.07f, 1.77f)
            };
            tip.x *= facing.x < 0 ? -1 : 1;
            return tip;
        }

        public static float2 Direction(float2 facing)
        {
            int angle = Angle(facing);
            if (math.abs(angle) == 2) return new float2(0, math.sign(angle));
            float radians = angle * (math.PI / 4);
            return new float2(math.cos(radians) * (facing.x < 0 ? -1 : 1), math.sin(radians));
        }

        public static bool Overlaps(float2 point, float2 tip, float2 direction, float radius, float scale = 1)
        {
            float2 delta = point - tip;
            float2 local = new float2(math.dot(delta, direction), math.dot(delta, new float2(-direction.y, direction.x)));
            return math.lengthsq(local / (new float2(Length, Width) * (.5f * scale) + radius)) <= 1;
        }
    }

    public static class WarriorMelee
    {
        // The two four-frame clips run at 10 fps; frame 2 is the widest slash.
        public const float ClipDuration = 0.4f, Duration = 0.8f, FirstHit = 0.2f, SecondHit = 0.6f;
        public static float2 Center(float2 position, float2 facing) => position + new float2(facing.x < 0 ? -0.1f : 0.1f, -0.12f);
        public static float2 HalfSize => new float2(0.95f, 0.8f);
        public static bool Overlaps(float2 center, CombatBody target, float scale = 1)
        {
            // Expand by the enemy body's radius so contact with the edge counts as a hit.
            float2 normalized = (target.Position - center) / (HalfSize * scale + target.Radius);
            return math.lengthsq(normalized) <= 1;
        }
    }

    public static class GameplayMath
    {
        public static float2 NearestWalkable(float2 position, float radius, float2 origin, float cellSize, int2 size, NativeArray<byte> walkable)
        {
            if (!walkable.IsCreated || SwarmMath.Fits(position, radius, origin, cellSize, size, walkable)) return position;
            int2 center = math.clamp((int2)math.floor((position - origin) / cellSize), 0, size - 1);
            float best = float.MaxValue; float2 result = position;
            for (int y = -16; y <= 16; y++)
            for (int x = -16; x <= 16; x++)
            {
                int2 cell = center + new int2(x, y); if (!SwarmMath.InBounds(cell, size)) continue;
                float2 candidate = origin + (new float2(cell) + 0.5f) * cellSize;
                float d = math.distancesq(position, candidate);
                if (d < best && SwarmMath.Fits(candidate, radius, origin, cellSize, size, walkable)) { result = candidate; best = d; }
            }
            return result;
        }
        public static float DistanceToBody(float2 position, CombatBody body)
        {
            if (body.Collider.IsCreated && body.Collider.Value.CalculateDistance(new PointDistanceInput
                { Position = new float3(position - body.Position, 0), MaxDistance = float.MaxValue, Filter = CollisionFilter.Default }, out DistanceHit hit))
                return math.max(0, hit.Distance);
            return math.max(0, math.distance(position, body.Position) - body.Radius);
        }
    }

    // Generation persists across jobs. The remaining counters describe only the latest tick.
    public struct GameplayPathStats
    {
        public int Generation, Searches, Fields, Guided, Direct;
    }

    [BurstCompile]
    public struct GameplayPathJob : IJob
    {
        [ReadOnly] public NativeArray<Entity> Entities;
        [ReadOnly] public ComponentLookup<CombatBody> Bodies;
        public ComponentLookup<GameplayActor> Actors;
        public BufferLookup<GameplayWaypoint> Paths;
        [ReadOnly] public NativeArray<byte> Walkable;
        [ReadOnly] public ComponentLookup<GameplayWorker> Workers;
        [ReadOnly] public ComponentLookup<GameplayResource> Resources;
        public bool GatherOnImpact;
        public NativeArray<int> Costs, Parents, Heap, HeapPositions, Stamps, Field;
        public NativeArray<GameplayPathStats> Stats;
#if UNITY_EDITOR
        public bool BenchmarkFullReset, BenchmarkNoField;
#endif
        GameplayPathStats m_Stats;
        bool m_Checked, m_Guided;
        int2 m_Anchor;
        int m_SlotCost, m_FieldBase;
        const int GroupThreshold = 4, MinTrip = 16, SlotSpread = 8;
        const int SplitDistance = 16, ApproachRange = 12;
        int CostAt(int cell) => Field[m_FieldBase + cell];
        public float2 Origin;
        public float CellSize;
        public int2 Size;
        public int StartIndex, Budget;
        int m_HeapCount;
        int2 m_Goal;

        public void Execute()
        {
            m_Stats = new GameplayPathStats { Generation = Stats[0].Generation };
            m_Checked = false;
            int processed = 0;
            for (int offset = 0; offset < Entities.Length && processed < Budget; offset++)
            {
                Entity entity = Entities[(StartIndex + offset) % Entities.Length];
                var actor = Actors[entity];
                if (actor.PathDirty == 0 || actor.Moving == 0 || Bodies[entity].Health <= 0) continue;
                processed++;
                var path = Paths[entity]; path.Clear();
                var body = Bodies[entity];
                int2 start = math.clamp((int2)math.floor((body.Position - Origin) / CellSize), 0, Size - 1);
                int2 goal = math.clamp((int2)math.floor((actor.Destination - Origin) / CellSize), 0, Size - 1);
                GameplayResource tree = default;
                bool chopping = actor.Task == GameplayTask.Chop && Workers.HasComponent(entity) &&
                    TryGetChopTree(Workers[entity], out tree);
                float2 trunk = chopping && GatherOnImpact
                    ? GameplaySimulationSystem.AxeContact(body, tree, tree.Position, Origin, CellSize, Size, Walkable)
                    : tree.Position;
                if (chopping) goal = math.clamp((int2)math.floor((trunk - Origin) / CellSize), 0, Size - 1);
                if (!chopping && !FindGoal(ref goal, actor.Destination, body.Radius))
                {
                    actor.PathDirty = 0; actor.Moving = 0; actor.SuppressAcquire = 0; actor.State = GameplayState.Idle;
                    Actors[entity] = actor; continue;
                }
                m_Goal = goal;
                int first = SwarmMath.GridIndex(start, Size), last = SwarmMath.GridIndex(goal, Size);
                bool march = PlayerMarch(actor) && math.csum(math.abs(start-goal)) >= MinTrip;
#if UNITY_EDITOR
                march &= !BenchmarkNoField;
#endif
                m_FieldBase = 0;
                if (march && !m_Checked && Budget-processed >= GroupThreshold-1)
                    PrepareField(offset, Budget-processed, goal);
                bool cluster = march && m_Stats.Fields != 0 && math.cmax(math.abs(goal-m_Anchor)) <= SlotSpread;
                // A wall can separate adjacent destination slots. Use at most one
                // additional field, and only when enough slots are on the other side.
                if (cluster && (Field[last] < 0 || Field[last] > SplitDistance))
                {
                    if (m_Stats.Fields == 1 && Budget-processed >= GroupThreshold-1 &&
                        HasGroup(offset, Budget-processed, goal, true))
                    {
                        BuildField(goal, Walkable.Length);
                        m_Stats.Fields++;
                    }
                    if (m_Stats.Fields == 2) m_FieldBase = Walkable.Length;
                    else cluster = false;
                }
                m_Guided = cluster && CostAt(first) >= 0 && CostAt(last) >= 0 && CostAt(last) <= SplitDistance;
                if (m_Guided)
                {
                    m_Stats.Guided++;
                    m_SlotCost = CostAt(last);
                    if (FollowField(first, last, body.Radius, path))
                    {
                        m_Stats.Direct++;
                        if (CanFinishDirectly(Center(last), actor.Destination, body.Radius))
                            path.Add(new GameplayWaypoint { Position = actor.Destination });
                        actor.PathDirty = 0;
                        actor.RepathTimer = 0;
                        Actors[entity] = actor;
                        continue;
                    }
                }
                BeginSearch();
#if UNITY_EDITOR
                if (BenchmarkFullReset)
                {
                    for (int i = 0; i < Costs.Length; i++)
                    {
                        Costs[i] = int.MaxValue;
                        Parents[i] = -1;
                        HeapPositions[i] = -1;
                    }
                }
#endif
                Stamps[first] = m_Stats.Generation;
                Costs[first] = 0; Parents[first] = -1; Push(first);
                int nearest = first, bestHeuristic = Heuristic(first);
                bool foundContact = false;
                bool retryingChop = actor.PathDirty == 2;
                while (m_HeapCount > 0)
                {
                    int index = Pop();
                    int h = Heuristic(index);
                    if (h < bestHeuristic) { nearest = index; bestHeuristic = h; }
                    int2 c = new int2(index % Size.x, index / Size.x);
                    if (!chopping && index == last) { nearest = index; break; }
                    if (chopping && h <= 3)
                    {
                        float2 from = index == first ? body.Position : Origin + (new float2(c) + .5f) * CellSize;
                        if (TryChopContact(from, trunk, body.Radius, tree, out var contact))
                        {
                            nearest = index;
                            actor.Destination = contact;
                            foundContact = true;
                            break;
                        }
                    }
                    for (int d = 0; d < 4; d++)
                    {
                        int2 next = Neighbor(c,d);
                        if (!SwarmMath.InBounds(next, Size) || !Fits(next, body.Radius)) continue;
                        int n = SwarmMath.GridIndex(next, Size);
#if UNITY_EDITOR
                        if (BenchmarkFullReset)
                        {
                            if (HeapPositions[n] == -2 || Costs[index] + 1 >= Costs[n]) continue;
                        }
                        else
#endif
                        if (Stamps[n] != m_Stats.Generation)
                        {
                            Stamps[n] = m_Stats.Generation;
                            HeapPositions[n] = -1;
                        }
                        else if (HeapPositions[n] == -2 || Costs[index] + 1 >= Costs[n]) continue;
                        Costs[n] = Costs[index] + 1; Parents[n] = index;
                        if (HeapPositions[n] < 0) Push(n); else Up(HeapPositions[n]);
                    }
                }
                if (chopping && !foundContact) nearest = first;
                int current = nearest, length = 0;
                while (current != first && current >= 0 && length < Costs.Length)
                { Heap[length++] = current; current = Parents[current]; }
                for (int i = length - 1; i >= 0; i--)
                { int index = Heap[i]; path.Add(new GameplayWaypoint { Position = Origin + (new float2(index % Size.x, index / Size.x) + 0.5f) * CellSize }); }
                float2 endpoint = path.Length == 0 ? body.Position : path[path.Length - 1].Position;
                if (foundContact || !chopping && CanFinishDirectly(endpoint, actor.Destination, body.Radius))
                    path.Add(new GameplayWaypoint { Position = actor.Destination });
                actor.PathDirty = 0;
                actor.RepathTimer = chopping && !foundContact ? (retryingChop ? -1f : -.2f) : 0;
                if (path.Length == 0) { actor.Moving = 0; actor.SuppressAcquire = 0; actor.State = GameplayState.Idle; }
                Actors[entity] = actor;
            }
            Stats[0] = m_Stats;
        }

        // Up to two reverse BFS fields per batch. A formation has separate slots, so its field
        // is a guide, never a replacement destination. Heap doubles as the BFS queue.
        bool PlayerMarch(GameplayActor actor) => actor.SuppressAcquire != 0 &&
            actor.Task == GameplayTask.None && actor.Target == Entity.Null &&
            actor.Kind is GameplayKind.Soldier or GameplayKind.Archer or GameplayKind.Monk;

        int2 Cell(float2 point) => math.clamp((int2)math.floor((point-Origin)/CellSize), 0, Size-1);

        void PrepareField(int offset, int remaining, int2 anchor)
        {
            m_Checked = true;
            if (!HasGroup(offset, remaining, anchor, false)) return;
            m_Anchor = anchor;
            m_Stats.Fields = 1;
            BuildField(anchor, 0);
        }

        bool HasGroup(int offset, int remaining, int2 anchor, bool split)
        {
            int nearby = 1;
            for (int i = offset + 1; i < Entities.Length && remaining > 0; i++)
            {
                var e = Entities[(StartIndex + i) % Entities.Length];
                var a = Actors[e];
                if (a.PathDirty == 0 || a.Moving == 0 || Bodies[e].Health <= 0) continue;
                remaining--;
                int2 slot = Cell(a.Destination);
                if (!PlayerMarch(a) || math.cmax(math.abs(slot-anchor)) > SlotSpread ||
                    math.csum(math.abs(Cell(Bodies[e].Position)-slot)) < MinTrip) continue;
                if (split)
                {
                    int cost = Field[SwarmMath.GridIndex(slot, Size)];
                    if (math.cmax(math.abs(slot-m_Anchor)) > SlotSpread || (cost >= 0 && cost <= SplitDistance)) continue;
                }
                if (++nearby >= GroupThreshold) return true;
            }
            return false;
        }

        void BuildField(int2 anchor, int start)
        {
            m_FieldBase = start;
            for (int j=0; j<Walkable.Length; j++) Field[start+j] = -1;
            int root = SwarmMath.GridIndex(anchor, Size);
            Field[start+root] = 0;
            Heap[0] = root;
            int tail = 1;
            for (int head=0; head<tail; head++)
            {
                int current = Heap[head];
                int x = current % Size.x;
                if (x > 0) Visit(current-1,current,ref tail);
                if (x+1 < Size.x) Visit(current+1,current,ref tail);
                if (current >= Size.x) Visit(current-Size.x,current,ref tail);
                if (current+Size.x < Walkable.Length) Visit(current+Size.x,current,ref tail);
            }
        }

        void Visit(int next, int current, ref int tail)
        {
            if (CostAt(next) >= 0 || Walkable[next] == 0) return;
            Field[m_FieldBase+next] = CostAt(current)+1;
            Heap[tail++] = next;
        }

        // Leave the common gradient near the formation. A monotone final approach
        // avoids funneling everyone through the anchor. Reject blocked or long detours.
        bool FollowField(int first, int last, float radius, DynamicBuffer<GameplayWaypoint> path)
        {
            int current = first;
            int lowerBound = math.max(Heuristic(first), CostAt(first) - m_SlotCost);
            int limit = lowerBound + lowerBound / 20;
            while (current != last && path.Length < limit)
            {
                int distance = Heuristic(current);
                // A slot may be geometrically close but still across a long wall.
                bool finalApproach = distance <= ApproachRange && CostAt(current) <= distance + m_SlotCost;
                int best = -1, score = int.MaxValue;
                int2 c = new int2(current % Size.x, current / Size.x);
                for (int d=0; d<4; d++)
                {
                    int2 next = Neighbor(c,d);
                    if (!SwarmMath.InBounds(next, Size)) continue;
                    int index = SwarmMath.GridIndex(next, Size);
                    int h = Heuristic(index);
                    if (finalApproach ? h >= distance : CostAt(index) != CostAt(current)-1) continue;
                    if (h >= score || !Fits(next,radius)) continue;
                    score = h;
                    best = index;
                }
                if (best < 0) break;
                current = best;
                path.Add(new GameplayWaypoint { Position = Center(best) });
            }
            if (current == last) return true;
            path.Clear();
            return false;
        }

        float2 Center(int i) => Origin + (new float2(i % Size.x, i / Size.x) + .5f) * CellSize;
        static int2 Neighbor(int2 c, int d) => c + (d == 0 ? new int2(1,0) : d == 1 ? new int2(-1,0) :
            d == 2 ? new int2(0,1) : new int2(0,-1));

        void BeginSearch()
        {
            if (m_Stats.Generation == int.MaxValue)
            {
                for (int i=0; i<Stamps.Length; i++) Stamps[i] = 0;
                m_Stats.Generation = 0;
            }
            m_Stats.Generation++;
            m_Stats.Searches++;
            m_HeapCount = 0;
        }

        bool TryGetChopTree(GameplayWorker worker, out GameplayResource tree)
        {
            tree = default;
            if (worker.Phase != WorkPhase.Gathering || !Resources.HasComponent(worker.Node)) return false;
            tree = Resources[worker.Node];
            return tree.Type == 0 && tree.RequiresKill == 0 && !tree.IsDepleted;
        }

        bool TryChopContact(float2 from, float2 trunk, float radius, GameplayResource tree, out float2 contact)
        {
            contact = default;
            float side = from.x < trunk.x ? -1 : 1;
            for (int i = 0; i < 6; i++)
            {
                float2 point = GameplaySimulationSystem.ChopStand(trunk, tree.Radius, radius, side, i);
                if (!CanFinishDirectly(from, point, radius)) continue;
                contact = point;
                return true;
            }
            return false;
        }

        bool CanFinishDirectly(float2 from, float2 destination, float radius)
        {
            // A precise work position can fit near a cell edge even when that cell's center is blocked.
            float distance = math.distance(from, destination);
            if (distance > CellSize * 1.5f) return false;
            int steps = math.max(1, (int)math.ceil(distance / (CellSize * .1f)));
            for (int i = 1; i <= steps; i++)
                if (!SwarmMath.Fits(math.lerp(from, destination, (float)i / steps), radius, Origin, CellSize, Size, Walkable))
                    return false;
            return true;
        }

        bool Fits(int2 c, float radius) => SwarmMath.Fits(Origin + (new float2(c) + 0.5f) * CellSize, radius, Origin, CellSize, Size, Walkable);
        bool FindGoal(ref int2 goal, float2 destination, float radius)
        {
            if (Fits(goal, radius)) return true;
            float best = float.MaxValue; int2 result = goal;
            // Scan a bounded neighborhood around blocked building/resource centers for an approach point.
            for (int y = -12; y <= 12; y++)
            for (int x = -12; x <= 12; x++)
            {
                int2 c = goal + new int2(x, y);
                if (!SwarmMath.InBounds(c, Size) || !Fits(c, radius)) continue;
                float distance = math.distancesq(Origin + (new float2(c) + 0.5f) * CellSize, destination);
                if (distance < best) { result = c; best = distance; }
            }
            goal = result; return best < float.MaxValue;
        }
        int Heuristic(int index) => math.abs(index % Size.x - m_Goal.x) + math.abs(index / Size.x - m_Goal.y);
        int Score(int index)
        {
            int h = Heuristic(index);
            // Triangle inequality on the four-connected grid. Extra radius restrictions
            // can only increase the actual cost, so this remains an admissible estimate.
            if (m_Guided) h = math.max(h, math.abs(CostAt(index) - m_SlotCost));
            return Costs[index] + h;
        }
        bool Before(int a, int b)
        {
            int diff = Score(a) - Score(b);
            return diff < 0 || (diff == 0 && m_Guided && Costs[a] > Costs[b]);
        }
        void Swap(int a, int b) { int old = Heap[a]; Heap[a] = Heap[b]; Heap[b] = old; HeapPositions[Heap[a]] = a; HeapPositions[Heap[b]] = b; }
        void Up(int i) { while (i > 0) { int p = (i - 1) / 2; if (!Before(Heap[i],Heap[p])) break; Swap(p, i); i = p; } }
        void Push(int index) { Heap[m_HeapCount] = index; HeapPositions[index] = m_HeapCount; Up(m_HeapCount++); }
        int Pop()
        {
            int result = Heap[0]; m_HeapCount--;
            if (m_HeapCount > 0)
            {
                Heap[0] = Heap[m_HeapCount]; HeapPositions[Heap[0]] = 0;
                int i = 0;
                while (i * 2 + 1 < m_HeapCount)
                {
                    int child = i * 2 + 1;
                    if (child + 1 < m_HeapCount && Before(Heap[child+1],Heap[child])) child++;
                    if (!Before(Heap[child],Heap[i])) break;
                    Swap(i, child); i = child;
                }
            }
            HeapPositions[result] = -2; return result;
        }
    }

    [BurstCompile]
    public partial struct GameplayActorJob : IJobEntity
    {
        const float RangedDashDuration = .12f, RangedDashSpeed = 8f, RangedDashCooldown = 4f;
        public NativeQueue<GameplayEvent>.ParallelWriter Events;
        public float TowerMultiplier;
        public bool Road, Hold, Volley, Beacon, GatherOnImpact;
        [ReadOnly] public ComponentLookup<GameplayWorker> Hunters;
        [ReadOnly] public NativeArray<Entity> MarkedTargets;
        [ReadOnly] public NativeParallelHashMap<Entity, TargetSnapshot> Targets;
        [ReadOnly] public NativeParallelMultiHashMap<int2, TargetSnapshot> Grid;
        [ReadOnly] public ComponentLookup<GameplayResource> Resources;
        [ReadOnly] public ComponentLookup<GameplayConstruction> Construction;
        [ReadOnly] public NativeArray<byte> Walkable;
        public NativeQueue<DamageEvent>.ParallelWriter Damage;
        public NativeQueue<ProjectileRequest>.ParallelWriter Shots;
        public NativeQueue<MonkHealRequest>.ParallelWriter MonkHeals;
        public float DeltaTime, CellSize;
        public float2 Origin;
        public int2 Size;

        void Execute(Entity entity, ref GameplayActor actor, ref CombatBody body, DynamicBuffer<GameplayWaypoint> path)
        {
            body.PreviousPosition = body.Position;
            if (actor.Task != GameplayTask.Build || actor.State != GameplayState.Moving || actor.Moving != 0) actor.WalkSpeed = 0;
            if (actor.Kind == GameplayKind.Archer && Volley) actor.QuietSeconds = math.min(5, actor.QuietSeconds + DeltaTime);
            if (actor.Kind == GameplayKind.Soldier && Hold)
                actor.HoldSeconds = actor.State == GameplayState.Attacking && actor.Moving == 0 ? math.min(2, actor.HoldSeconds + DeltaTime) : 0;
            if (body.Health <= 0)
            { actor.State = GameplayState.Dead; actor.Moving = 0; actor.Target = Entity.Null; actor.Windup = -1; actor.Grazing = 0; body.Targetable = 0; path.Clear(); return; }
            if (body.Targetable == 0) return; // Sheltered workers retain ECS data but cannot act or be hit.
            // A spawn or a navigation refresh can leave a mobile unit overlapping a blocked tile.
            if ((actor.Kind == GameplayKind.Sheep || actor.Moving != 0 && actor.Speed > 0) &&
                !SwarmMath.Fits(body.Position, body.Radius, Origin, CellSize, Size, Walkable))
            {
                float2 exit = GameplayMath.NearestWalkable(body.Position, body.Radius, Origin, CellSize, Size, Walkable);
                if (math.any(exit != body.Position))
                {
                    body.PreviousPosition = body.Position = exit;
                    path.Clear();
                    actor.PathDirty = actor.Moving;
                }
            }
            if (Effects != 0) UpdateSkills(entity, ref actor, ref body);
            actor.RangedBackdashCooldown = math.max(0, actor.RangedBackdashCooldown - DeltaTime);
            if (actor.HitRecoilTime > 0)
            {
                float step = math.min(DeltaTime, actor.HitRecoilTime);
                float recoilDistance = math.max(GameplayActor.HitRecoilDistance, actor.HitRecoilDistanceOverride)
                    * (step / actor.CurrentRecoilDuration);
                body.Position = SwarmMath.MoveOnGrid(body.Position, actor.HitRecoilDirection * recoilDistance,
                    body.Radius, Origin, CellSize, Size, Walkable);
                actor.HitRecoilTime = math.max(0, actor.HitRecoilTime - step);
                return;
            }
            if (actor.RangedBackdash > 0)
            {
                float2 delta = actor.Destination - body.Position;
                float step = math.min(math.length(delta), RangedDashSpeed * math.min(DeltaTime, actor.RangedBackdash));
                body.Position = SwarmMath.MoveOnGrid(body.Position, math.normalizesafe(delta) * step, body.Radius, Origin, CellSize, Size, Walkable);
                actor.RangedBackdash = math.max(0, actor.RangedBackdash - DeltaTime);
                actor.Cooldown = math.max(0, actor.Cooldown - DeltaTime);
                return;
            }
            if (actor.Kind is GameplayKind.Archer or GameplayKind.Monk &&
                actor.Speed > 0 && actor.SuppressAcquire == 0 && actor.Windup < 0 && actor.RangedBackdashCooldown <= 0 &&
                TryRangedBackdash(ref actor, body))
            {
                path.Clear();
                return;
            }
            if (actor.Kind == GameplayKind.Sheep)
            {
                if (actor.LastDamager != Entity.Null)
                {
                    float2 away = Targets.TryGetValue(actor.LastDamager, out var attacker) ? body.Position - attacker.Body.Position : new float2(1, 0);
                    var random = Unity.Mathematics.Random.CreateFromIndex((uint)(actor.RandomSeed * 157 + actor.DamageSequence + 1));
                    actor.Destination = body.Position + math.normalizesafe(away, random.NextFloat2Direction()) * actor.FleeDistance + random.NextFloat2Direction() * actor.FleeJitter;
                    actor.Moving = 1; actor.PathDirty = 1; actor.Grazing = 0; actor.LastDamager = Entity.Null;
                }
                bool claimed = Resources.HasComponent(entity) && Resources[entity].Claims > 0;
                if (actor.Moving != 0 || claimed) { actor.Grazing = 0; actor.GrazeTimer = math.max(actor.MinIdle, 0.1f); }
                else
                {
                    actor.GrazeTimer -= DeltaTime;
                    if (actor.GrazeTimer <= 0)
                    {
                        var random = Unity.Mathematics.Random.CreateFromIndex((uint)(actor.RandomSeed * 37 + actor.AttackSequence++ + 1));
                        actor.Grazing = (byte)(actor.Grazing == 0 ? 1 : 0);
                        actor.GrazeTimer = actor.Grazing != 0 ? random.NextFloat(actor.MinGraze, actor.MaxGraze) : random.NextFloat(actor.MinIdle, actor.MaxIdle);
                    }
                }
            }
            else if (actor.LancerBackdash > 0)
            {
                float2 delta = actor.Destination - body.Position;
                float step = math.min(math.length(delta), LancerThrust.BackdashSpeed * math.min(DeltaTime, actor.LancerBackdash));
                body.Position = SwarmMath.MoveOnGrid(body.Position, math.normalizesafe(delta) * step, body.Radius, Origin, CellSize, Size, Walkable);
                actor.LancerBackdash = math.max(0, actor.LancerBackdash - DeltaTime);
                if (math.distancesq(actor.Destination, body.Position) < .0001f) actor.LancerBackdash = 0;
                return;
            }
            else if (actor.IsFighter || actor.Target != Entity.Null)
            {
                Entity before = actor.Target;
                if (actor.Pursuing != 0 && actor.Windup < 0 &&
                    (!Targets.TryGetValue(before, out var chased) ||
                     math.distancesq(body.Position, actor.PursuitOrigin) > 64 ||
                     GameplayMath.DistanceToBody(actor.PursuitOrigin, chased.Body) > math.max(8f, actor.Detection)))
                {
                    actor.Pursuing = 0;
                    actor.Target = Entity.Null;
                    actor.Task = GameplayTask.None;
                    actor.Moving = actor.PathDirty = 0;
                    actor.State = GameplayState.Idle;
                    path.Clear();
                    if (math.distancesq(body.Position, actor.PursuitOrigin) > .25f)
                    {
                        actor.SuppressAcquire = 1;
                        GameplayEconomyJob.Approach(ref actor, actor.PursuitOrigin);
                    }
                }
                else
                {
                    Combat(entity, ref actor, body, path);
                    if (before != actor.Target && actor.Pursuing == 0 && actor.Target != Entity.Null && actor.Speed > 0 && actor.IsFighter)
                    {
                        actor.Pursuing = 1;
                        actor.PursuitOrigin = body.Position;
                    }
                }
            }

            if (actor.Moving == 0 && actor.Kind == GameplayKind.Worker &&
                actor.State is GameplayState.Mining or GameplayState.Chopping &&
                Hunters.TryGetComponent(entity, out var gathering) &&
                Resources.TryGetComponent(gathering.Node, out var resource))
            {
                // Spread out only while the new position still permits the same tool impact.
                float2 contact = GatherOnImpact
                    ? GameplaySimulationSystem.AxeContact(body, resource, resource.Position, Origin, CellSize, Size, Walkable)
                    : resource.Position;
                int2 bucket = SwarmMath.SpatialCell(body.Position);
                if (Grid.TryGetFirstValue(bucket, out var nearby, out var it))
                do
                {
                    if (nearby.Entity.Index >= entity.Index ||
                        math.distancesq(nearby.Body.Position, body.Position) > .12f ||
                        !Hunters.HasComponent(nearby.Entity)) continue;
                    float2 radial = math.normalizesafe(body.Position - contact, new float2(1, 0));
                    float2 tangent = new float2(-radial.y, radial.x);
                    float sign = (entity.Index & 1) == 0 ? 1f : -1f;
                    for (int i = 0; i < 2; i++)
                    {
                        var candidate = body;
                        candidate.Position += tangent * (sign * (i == 0 ? 1 : -1) * math.min(DeltaTime * actor.Speed, .08f));
                        if (!GameplaySimulationSystem.IsGatherInRange(candidate, resource, contact, GatherOnImpact) ||
                            !SwarmMath.Fits(candidate.Position, body.Radius, Origin, CellSize, Size, Walkable)) continue;
                        body.Position = candidate.Position;
                        break;
                    }
                    break;
                } while (Grid.TryGetNextValue(out nearby, ref it));
            }
            if (actor.Moving == 0 || actor.Speed <= 0) return;
            if (actor.PathDirty != 0 || path.Length == 0) { actor.State = GameplayState.Moving; return; }
            // Once inside the destination cell, finish at the click without walking past it to the cell center.
            if (actor.LancerThrust != 0 && path.Length == 2 && math.all(path[1].Position == actor.Destination)
                && math.all(math.floor((body.Position - Origin) / CellSize) == math.floor((actor.Destination - Origin) / CellSize)))
                path.RemoveAt(0);
            float2 destination = path[0].Position;
            float distance = math.distance(body.Position, destination);
            if (distance <= 0.08f)
            {
                path.RemoveAt(0);
                if (path.Length == 0) { actor.Moving = 0; actor.SuppressAcquire = 0; actor.State = GameplayState.Idle; return; }
                destination = path[0].Position; distance = math.distance(body.Position, destination);
            }
            float2 direction = math.normalizesafe(destination - body.Position);
            float2 separation = 0;
            int2 cell = SwarmMath.SpatialCell(body.Position); int count = 0;
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                int2 c = cell + new int2(x, y);
                if (!Grid.TryGetFirstValue(c, out var n, out var iterator)) continue;
                do
                {
                    if (count >= 48) break;
                    if (n.Entity == entity || n.Body.Faction != body.Faction || !math.all(SwarmMath.SpatialCell(n.Body.Position) == c)) continue;
                    count++;
                    float2 delta = body.Position - n.Body.Position;
                    float length = math.length(delta), preferred = math.min(1, body.Radius + n.Body.Radius + 0.1f);
                    if (length <= .001f && actor.Kind == GameplayKind.Worker && Hunters.HasComponent(n.Entity))
                    {
                        // Coincident workers have no normal. Pick opposite sides of their route.
                        separation += new float2(-direction.y, direction.x) * (entity.Index < n.Entity.Index ? -.7f : .7f);
                    }
                    else if (length > 0.001f && length < preferred) separation += delta / length * (preferred - length);
                } while (Grid.TryGetNextValue(out n, ref iterator));
            }
            float speed = actor.Speed * (actor.Rushing ? 1.6f : 1) * (Road && actor.Kind == GameplayKind.Worker && actor.Task == GameplayTask.ReturnResource ? 1.2f : 1f);
            float walkStep = math.min(distance, speed * DeltaTime);
            float2 next = SwarmMath.MoveOnGrid(body.Position, SwarmMath.CrowdSteering(direction, separation, distance) * walkStep,
                body.Radius, Origin, CellSize, Size, Walkable);
            if (math.distancesq(next, destination) >= distance * distance)
                next = SwarmMath.MoveOnGrid(body.Position, direction * walkStep, body.Radius, Origin, CellSize, Size, Walkable);
            actor.WalkSpeed = math.distance(next, body.Position) / math.max(DeltaTime, .001f);
            actor.RepathTimer = actor.WalkSpeed < SwarmMath.WalkAnimationMinSpeed ? actor.RepathTimer + DeltaTime : 0;
            if (actor.RepathTimer > 1) { actor.PathDirty = 1; actor.RepathTimer = 0; }
            // Face along the route instead of alternating lateral corrections toward each waypoint.
            if (actor.WalkSpeed >= SwarmMath.WalkAnimationMinSpeed && distance > .18f)
            {
                if (actor.LancerThrust == 0 || path.Length == 1)
                    actor.Facing = direction;
                else
                {
                    // The last waypoint is the click inside the cell, which can lie behind its center.
                    float2 from = path.Length == 2 ? body.Position : destination;
                    actor.Facing = math.normalizesafe(path[1].Position - from, direction);
                }
            }
            body.Position = next; actor.State = GameplayState.Moving;
        }

        float2 PredictHead(CombatBody target, float seconds)
        {
            float2 lead = (target.Position - target.PreviousPosition) * (seconds / math.max(DeltaTime, .001f));
            lead *= math.min(1, LancerThrust.MaxLead / math.max(.001f, math.length(lead)));
            return target.Position + lead + LancerThrust.HeadOffset;
        }

        void ChooseThrust(CombatBody body, TargetSnapshot target, float2 forward, float leadTime,
            bool dash, out float2 landing, out float2 facing)
        {
            float2 head = PredictHead(target.Body, leadTime);
            landing = head - LancerThrust.Tip(forward, LancerThrust.ExtendedFrame) * SpearScale;
            facing = forward;
            int bestHits = 0;
            float bestCost = float.MaxValue;
            float2 side = new float2(-forward.y, forward.x);
            for (int turn = -1; turn <= 1; turn++)
            {
                float2 aim = forward + side * turn;
                float2 direction = LancerThrust.Direction(aim);
                float2 tip = LancerThrust.Tip(aim, LancerThrust.ExtendedFrame) * SpearScale;
                float2 lateral = new float2(-direction.y, direction.x);
                for (int offset = 0; offset < 5; offset++)
                {
                    float2 shift = offset switch
                    {
                        1 => lateral * .4f,
                        2 => lateral * -.4f,
                        3 => direction * .45f,
                        4 => direction * -.45f,
                        _ => float2.zero
                    };
                    float2 candidate = head - tip + shift;
                    float2 delta = candidate - body.Position;
                    float distance = math.length(delta);
                    if (dash && (distance > LancerThrust.BackdashTime * LancerThrust.BackdashSpeed ||
                        math.dot(delta, target.Body.Position + LancerThrust.HeadOffset - body.Position) > 0)) continue;
                    // Keep the ordered target inside the prospective sweep while maximizing the group hit.
                    if (!SwarmMath.Fits(candidate, body.Radius, Origin, CellSize, Size, Walkable)) continue;
                    if (dash && math.distancesq(candidate, SwarmMath.MoveOnGrid(body.Position, delta,
                        body.Radius, Origin, CellSize, Size, Walkable)) > .0001f) continue;
                    if (!LancerThrust.Overlaps(head, candidate + tip, direction, target.Body.Radius)) continue;
                    int hits = QueryThrust(Entity.Null, target.Entity, candidate + tip, direction, leadTime, 0);
                    if (hits == 0) continue;
                    float cost = distance + math.abs(turn) * .28f + math.length(shift) * 1.25f;
                    if (hits < bestHits || hits == bestHits && cost >= bestCost) continue;
                    bestHits = hits;
                    bestCost = cost;
                    landing = candidate;
                    facing = aim;
                }
            }
        }

        bool TryRangedBackdash(ref GameplayActor actor, CombatBody body)
        {
            const float closeRange = .35f;
            float2 away = default;
            float nearest = closeRange;
            int2 min = SwarmMath.SpatialCell(body.Position - (body.Radius + closeRange));
            int2 max = SwarmMath.SpatialCell(body.Position + (body.Radius + closeRange));
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                if (!Grid.TryGetFirstValue(new int2(x, y), out var candidate, out var iterator)) continue;
                do
                {
                    if (candidate.Body.Faction != 1 || candidate.Passive != 0) continue;
                    float2 delta = body.Position - candidate.Body.Position;
                    float distance = math.length(delta) - body.Radius - candidate.Body.Radius;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    away = math.normalizesafe(delta, -actor.Facing);
                } while (Grid.TryGetNextValue(out candidate, ref iterator));
            }
            if (nearest >= closeRange) return false;
            float2 landing = SwarmMath.MoveOnGrid(body.Position, away * (RangedDashSpeed * RangedDashDuration),
                body.Radius, Origin, CellSize, Size, Walkable);
            if (math.distancesq(landing, body.Position) < .35f * .35f) return false;
            actor.Destination = landing;
            actor.Facing = -away;
            actor.RangedBackdash = RangedDashDuration;
            actor.RangedBackdashCooldown = RangedDashCooldown;
            actor.Moving = actor.PathDirty = 0;
            actor.State = GameplayState.Moving;
            return true;
        }

        void Combat(Entity entity, ref GameplayActor actor, CombatBody body, DynamicBuffer<GameplayWaypoint> path)
        {
            if (Construction.HasComponent(entity) && Construction[entity].Active != 0) return;
            actor.Cooldown = math.max(0, actor.Cooldown - DeltaTime * AttackSpeed(actor)); actor.ThinkTimer -= DeltaTime;
            if (actor.Kind == GameplayKind.Monk)
            {
                MonkCombat(entity, ref actor, body, path);
                return;
            }
            if (actor.LancerThrust != 0 && actor.Windup >= 0)
            {
                float remaining = actor.Windup - DeltaTime;
                float contact = LancerThrust.Duration - LancerThrust.Impact;
                if (actor.Windup > contact && remaining <= contact)
                {
                    float2 tip = body.Position + LancerThrust.Tip(actor.Facing, LancerThrust.ExtendedFrame) * SpearScale;
                    float2 forward = LancerThrust.Direction(actor.Facing);
                    int hits = QueryThrust(entity, actor.Target, tip, forward, 0, actor.Damage);
                    if (Effects.Has(Evolution.PhantomSpear))
                    {
                        float2 side = new float2(-forward.y, forward.x) * 1.05f;
                        int amount = math.max(1, (int)math.round(actor.Damage * .45f));
                        hits += QueryThrust(entity, actor.Target, tip + side, forward, 0, amount);
                        hits += QueryThrust(entity, actor.Target, tip - side, forward, 0, amount);
                    }
                    if (hits > 0)
                    {
                        EmitAttackCue(entity, body.Position, GameplayAttackCue.Spear);
                        actor.Strikes++;
                        if (Effects.Has(Evolution.Shockwave))
                            SwarmProjectileJob.MonkBlast(Grid, tip + forward, 1.3f, entity, math.max(1, actor.Damage / 4), Damage, forward);
                        if (Effects.Has(Evolution.ImpalingCharge) && actor.Strikes % 4 == 0)
                        {
                            actor.ChargeRemaining = 2.6f;
                            QueryThrust(entity, actor.Target, tip + forward * 1.8f, forward, 0, actor.Damage);
                        }
                    }
                    else
                    {
                        actor.Windup = -1;
                        actor.Cooldown = 0;
                        actor.State = GameplayState.Idle;
                        return;
                    }
                }
                actor.Windup = remaining <= 0 ? -1 : remaining;
                return;
            }
            if (actor.WarriorCombo != 0 && actor.Windup >= 0)
            {
                AdvanceWarriorCombo(entity, ref actor, body, path);
                return;
            }
            Entity previousTarget = actor.Target;
            bool marked = false;
            if (actor.Kind == GameplayKind.Archer && actor.SuppressAcquire == 0 && actor.Offensive != 0)
            {
                float best = float.MaxValue;
                foreach (var candidate in MarkedTargets)
                    if (Targets.TryGetValue(candidate, out var sight) && sight.Passive == 0)
                    {
                        float d = GameplayMath.DistanceToBody(body.Position, sight.Body);
                        if (d <= actor.Range && d < best)
                        { actor.Target = candidate; best = d; marked = true; }
                    }
            }
            bool targetValid = Targets.TryGetValue(actor.Target, out var target) && target.Body.Faction != body.Faction;
            bool fixedDefense = actor.Kind is GameplayKind.TownHall or GameplayKind.Tower;
            if (fixedDefense && targetValid && GameplayMath.DistanceToBody(body.Position, target.Body) > actor.Range)
                targetValid = false;
            if (!targetValid)
            {
                actor.Target = Entity.Null; actor.Windup = -1;
                if (actor.State == GameplayState.Attacking) { actor.State = GameplayState.Idle; actor.Task = GameplayTask.None; }
                if (actor.IsFighter && actor.Offensive != 0 && actor.SuppressAcquire == 0 && actor.ThinkTimer <= 0)
                {
                    actor.ThinkTimer = 0.25f + (actor.RandomSeed % 7) * 0.01f;
                    float best = actor.Detection * actor.Detection;
                    int2 min = SwarmMath.SpatialCell(body.Position - actor.Detection), max = SwarmMath.SpatialCell(body.Position + actor.Detection);
                    for (int y = min.y; y <= max.y; y++)
                    for (int x = min.x; x <= max.x; x++)
                    {
                        if (!Grid.TryGetFirstValue(new int2(x, y), out var n, out var it)) continue;
                        do
                        {
                            if (n.Body.Faction != 1 || n.Passive != 0) continue;
                            if (fixedDefense && GameplayMath.DistanceToBody(body.Position, n.Body) > actor.Range) continue;
                            float d = math.distancesq(n.Body.Position, body.Position);
                            if (d < best) { best = d; actor.Target = n.Entity; target = n; targetValid = true; }
                        } while (Grid.TryGetNextValue(out n, ref it));
                    }
                }
            }
            if (actor.Kind == GameplayKind.Tower && Beacon)
            {
                actor.BeaconCooldown = math.max(0, actor.BeaconCooldown - DeltaTime);
                actor.MarkSeconds = previousTarget == actor.Target ? math.max(0, actor.MarkSeconds - DeltaTime) : 0;
                if (targetValid && actor.BeaconCooldown <= 0 && GameplayMath.DistanceToBody(body.Position, target.Body) <= actor.Range)
                {
                    actor.MarkSeconds = 4; actor.BeaconCooldown = 8;
                    Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.BeaconMark, Entity = actor.Target, Position = target.Body.Position });
                }
            }
            if (!targetValid) return;
            if (actor.LancerThrust != 0)
            {
                float2 head = PredictHead(target.Body, LancerThrust.Impact);
                float2 aim = math.normalizesafe(head - body.Position, actor.Facing);
                aim = LancerThrust.Direction(aim);
                float2 direction = aim;
                if (actor.Cooldown > 0)
                {
                    actor.Moving = actor.PathDirty = 0;
                    actor.State = GameplayState.Idle;
                    path.Clear();
                    return;
                }
                float2 direct = head - LancerThrust.Tip(aim, LancerThrust.ExtendedFrame) * SpearScale;
                bool canMove = actor.Speed > 0 && actor.Offensive != 0;
                bool retreat = canMove && math.dot(direct - body.Position, direction) < -.24f;
                float leadTime = LancerThrust.Impact + (retreat ? LancerThrust.BackdashTime : 0);
                ChooseThrust(body, target, aim, leadTime, retreat, out float2 goal, out float2 facing);
                float2 tip = body.Position + LancerThrust.Tip(facing, LancerThrust.ExtendedFrame) * SpearScale;
                bool inReach = LancerThrust.Overlaps(head, tip, LancerThrust.Direction(facing), target.Body.Radius) &&
                    QueryThrust(Entity.Null, actor.Target, tip, LancerThrust.Direction(facing), LancerThrust.Impact, 0) > 0;
                if (!inReach || canMove && math.distancesq(goal, body.Position) > .24f * .24f)
                {
                    if (actor.Speed > 0 && actor.Offensive != 0)
                    {
                        float2 delta = goal - body.Position;
                        if (retreat && math.dot(delta, direction) < -.12f &&
                            math.length(delta) <= LancerThrust.BackdashTime * LancerThrust.BackdashSpeed &&
                            math.distancesq(goal, SwarmMath.MoveOnGrid(body.Position, delta, body.Radius, Origin, CellSize, Size, Walkable)) < .0001f)
                        {
                            actor.Facing = facing;
                            actor.Destination = goal;
                            actor.LancerBackdash = LancerThrust.BackdashTime;
                            actor.Moving = actor.PathDirty = 0;
                            actor.State = GameplayState.Moving;
                            path.Clear();
                            return;
                        }
                        if (math.distancesq(actor.Destination, goal) > .0225f) actor.Moving = 0;
                        GameplayEconomyJob.Approach(ref actor, goal);
                    }
                    return;
                }
                actor.Moving = 0;
                path.Clear();
                actor.State = GameplayState.Attacking;
                actor.Task = GameplayTask.Attack;
                actor.Facing = facing;
                if (actor.Cooldown <= 0)
                {
                    actor.Cooldown = math.max(actor.Interval, LancerThrust.Duration);
                    actor.Windup = LancerThrust.Duration;
                    actor.AttackSequence++;
                }
                return;
            }
            float distance = GameplayMath.DistanceToBody(body.Position, target.Body);
            bool inRange = distance <= actor.Range * (actor.WarriorCombo != 0 ? SlashScale : 1);
            bool knifeContact = GatherOnImpact && actor.Kind == GameplayKind.Worker
                && Hunters.TryGetComponent(entity, out var hunter) && hunter.Phase == WorkPhase.Gathering
                && hunter.Node == actor.Target && Resources.TryGetComponent(actor.Target, out var prey) && prey.RequiresKill != 0;
            if (knifeContact) actor.Windup = -1;
            if (actor.WarriorCombo != 0)
                inRange &= WarriorMelee.Overlaps(WarriorMelee.Center(body.Position, target.Body.Position - body.Position), target.Body, SlashScale);
            if (actor.Windup >= 0)
            {
                actor.Windup -= DeltaTime;
                if (actor.Windup <= 0)
                {
                    actor.Windup = -1;
                    if (inRange)
                    {
                        if (actor.Kind is GameplayKind.Archer or GameplayKind.Tower or GameplayKind.TownHall)
                        {
                            var p = actor.Projectile; float2 offset = actor.ProjectileOffset;
                            offset.x = math.abs(offset.x) * (target.Body.Position.x < body.Position.x ? -1 : 1);
                            bool opening = actor.Kind == GameplayKind.Archer && Volley && actor.QuietSeconds >= 5;
                            var shot = new ProjectileRequest { Owner = entity, Target = actor.Target, Position = body.Position + offset,
                                Aim = target.Body.Position, Damage = GameplaySimulationSystem.EffectiveGatherAmount(actor.Damage, actor.Kind is GameplayKind.Tower or GameplayKind.TownHall ? TowerMultiplier : opening && marked ? 1.25f : 1), Faction = body.Faction,
                                VisualId = 2,
                                Speed = p.Speed, Arc = p.Arc, ArcHeight = p.ArcHeight, Spinning = p.Spinning, VisualScale = p.VisualScale,
                                MinDuration = p.MinDuration, MaxDuration = p.MaxDuration, DurationFactor = p.DurationFactor };
                            Fire(ref actor, body, ref shot);
                            if (opening || actor.AmmoShots > 0)
                            {
                                shot.Position.y += 0.14f;
                                shot.SupplyArrow = (byte)(actor.AmmoShots > 0 ? 1 : 0);
                                Shots.Enqueue(shot);
                                EmitAttackCue(entity, body.Position, GameplayAttackCue.Bow);
                                if (actor.AmmoShots > 0) actor.AmmoShots--;
                            }
                            actor.QuietSeconds = 0;
                        }
                        else
                        {
                            EmitAttackCue(entity, body.Position, GameplayAttackCue.Sword);
                            Damage.Enqueue(new DamageEvent { Target = actor.Target, Source = entity, Amount = actor.Damage });
                        }
                    }
                }
            }
            if (inRange)
            {
                actor.Moving = 0; path.Clear(); actor.State = GameplayState.Attacking; actor.Task = GameplayTask.Attack;
                actor.Facing = math.normalizesafe(target.Body.Position - body.Position, actor.Facing);
                if (!knifeContact && actor.Cooldown <= 0 && actor.Windup < 0)
                {
                    actor.Cooldown = actor.WarriorCombo != 0 ? math.max(actor.Interval, WarriorMelee.Duration) : actor.Interval;
                    actor.Windup = actor.WarriorCombo != 0 ? WarriorMelee.Duration : actor.Delay;
                    actor.AttackSequence++;
                }
            }
            else if (actor.Speed > 0 && (actor.Offensive != 0 || actor.Kind == GameplayKind.Worker))
                GameplayEconomyJob.Approach(ref actor, target.Body.Position);
            else { actor.Target = Entity.Null; actor.State = GameplayState.Idle; actor.Task = GameplayTask.None; }
        }

        void EmitAttackCue(Entity entity, float2 position, GameplayAttackCue cue)
        {
            Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.AttackImpact,
                Entity = entity, Position = position, AttackCue = cue });
        }

        void AdvanceWarriorCombo(Entity entity, ref GameplayActor actor, CombatBody body, DynamicBuffer<GameplayWaypoint> path)
        {
            float before = actor.Windup;
            float after = math.max(0, before - DeltaTime);
            actor.Moving = 0; path.Clear(); actor.State = GameplayState.Attacking; actor.Task = GameplayTask.Attack;
            // Keep the committed facing even if the primary target dies or runs behind the Warrior.
            if (before > WarriorMelee.Duration - WarriorMelee.FirstHit && after <= WarriorMelee.Duration - WarriorMelee.FirstHit)
            {
                EmitAttackCue(entity, body.Position, GameplayAttackCue.Sword);
                Sweep(entity, actor, body);
            }
            if (before > WarriorMelee.Duration - WarriorMelee.SecondHit && after <= WarriorMelee.Duration - WarriorMelee.SecondHit)
            {
                EmitAttackCue(entity, body.Position, GameplayAttackCue.SwordFollowup);
                Sweep(entity, actor, body);
                if (Effects.Has(Evolution.BladeWave))
                    Shots.Enqueue(new ProjectileRequest { Owner = entity, Position = body.Position,
                        Aim = body.Position + actor.Facing * 5, Speed = 9, VisualScale = 1.6f, VisualId = MonkSpellVisuals.Bolt,
                        Damage = math.max(1, actor.Damage / 2), Pierce = 3, Effects = ShotEffect.Wave });
                if (Effects.Has(Evolution.EarthSplitter))
                    SwarmProjectileJob.MonkBlast(Grid, body.Position, 2.2f, entity, math.max(1, actor.Damage / 3), Damage);
            }
            actor.Windup = after <= 0 ? -1 : after;
        }

        void MonkCombat(Entity entity, ref GameplayActor actor, CombatBody body, DynamicBuffer<GameplayWaypoint> path)
        {
            if (actor.Windup >= 0 && actor.MonkCast != MonkCastKind.None)
            {
                actor.Windup -= DeltaTime;
                if (actor.Windup > 0) return;
                actor.Windup = -1;
                if (!Targets.TryGetValue(actor.MonkCastTarget, out var target) ||
                    GameplayMath.DistanceToBody(body.Position, target.Body) > actor.Range)
                {
                    actor.Cooldown = 0;
                    return;
                }
                if (actor.MonkCast == MonkCastKind.Heal)
                {
                    if (actor.MonkHealingEnabled != 0)
                        MonkHeals.Enqueue(new MonkHealRequest { Caster = entity, Target = target.Entity });
                }
                else
                {
                    var p = actor.Projectile;
                    float2 offset = actor.ProjectileOffset;
                    offset.x = math.abs(offset.x) * (actor.Facing.x < 0 ? -1 : 1);
                    Cast(ref actor, body, new ProjectileRequest { Owner = entity, Target = target.Entity,
                        Position = body.Position + offset, Aim = target.Body.Position, Damage = actor.Damage,
                        Faction = body.Faction, VisualId = MonkSpellVisuals.Bolt, Speed = p.Speed,
                        MonkImpactRadius = actor.MonkImpactRadius,
                        Arc = p.Arc, ArcHeight = p.ArcHeight, Spinning = p.Spinning,
                        VisualScale = p.VisualScale * MonkSpellVisuals.BoltScale, MinDuration = p.MinDuration,
                        MaxDuration = p.MaxDuration, DurationFactor = p.DurationFactor });
                    EmitAttackCue(entity, body.Position, GameplayAttackCue.Magic);
                    actor.MonkHealNext = actor.MonkHealingEnabled;
                }
                return;
            }

            if (actor.SuppressAcquire != 0) return;
            if (actor.State == GameplayState.Attacking && actor.Cooldown > math.max(0, actor.Interval - 1.1f)) return;
            bool hasTarget = Targets.TryGetValue(actor.Target, out var ordered) && ordered.Body.Faction != body.Faction;
            if (!hasTarget) actor.Target = Entity.Null;
            if (actor.Cooldown <= 0 && (actor.ThinkTimer <= 0 || hasTarget))
            {
                actor.ThinkTimer = .15f;
                bool canHeal = actor.MonkHealingEnabled != 0;
                var heal = canHeal && actor.MonkHealNext != 0 ? FindMonkTarget(body, actor.Range, true, exclude: entity) : default;
                var spell = heal.Entity == Entity.Null && (actor.Offensive != 0 || hasTarget)
                    ? FindMonkTarget(body, actor.Range, false, MonkSpellVisuals.ImpactRadiusOrDefault(actor.MonkImpactRadius)) : default;
                if (spell.Entity == Entity.Null && heal.Entity == Entity.Null && hasTarget &&
                    GameplayMath.DistanceToBody(body.Position, ordered.Body) <= actor.Range)
                    spell = ordered;
                if (canHeal && spell.Entity == Entity.Null && heal.Entity == Entity.Null)
                    heal = FindMonkTarget(body, actor.Range, true, exclude: entity);
                var target = heal.Entity != Entity.Null ? heal : spell;
                if (target.Entity != Entity.Null)
                {
                    actor.MonkCast = heal.Entity != Entity.Null ? MonkCastKind.Heal : MonkCastKind.Spell;
                    actor.MonkCastTarget = target.Entity;
                    actor.Facing = math.normalizesafe(target.Body.Position - body.Position, actor.Facing);
                    actor.Windup = actor.Delay;
                    actor.Cooldown = actor.Interval;
                    actor.AttackSequence++;
                    actor.Moving = actor.PathDirty = 0;
                    actor.State = GameplayState.Attacking;
                    actor.Task = GameplayTask.Attack;
                    path.Clear();
                    return;
                }
                if (!hasTarget && actor.Offensive != 0)
                {
                    ordered = FindMonkTarget(body, actor.Detection, false);
                    actor.Target = ordered.Entity;
                    hasTarget = ordered.Entity != Entity.Null;
                }
            }
            if (hasTarget && actor.Speed > 0 && actor.Offensive != 0 &&
                GameplayMath.DistanceToBody(body.Position, ordered.Body) > actor.Range)
                GameplayEconomyJob.Approach(ref actor, ordered.Body.Position);
            else if (actor.Moving != 0 || actor.State == GameplayState.Attacking)
            {
                actor.Moving = actor.PathDirty = 0;
                actor.State = GameplayState.Idle;
                path.Clear();
            }
        }

        TargetSnapshot FindMonkTarget(CombatBody caster, float range, bool heal, float impactRadius = 0, Entity exclude = default)
        {
            TargetSnapshot best = default;
            int bestCount = 0;
            float bestScore = float.MaxValue;
            int2 min = SwarmMath.SpatialCell(caster.Position - range), max = SwarmMath.SpatialCell(caster.Position + range);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                int2 cell = new int2(x, y);
                if (!Grid.TryGetFirstValue(cell, out var candidate, out var iterator)) continue;
                do
                {
                    if (candidate.Entity == exclude) continue;
                    var body = candidate.Body;
                    if (heal ? body.Faction != caster.Faction || body.HealCapacity <= body.Health : body.Faction != 1) continue;
                    if (!math.all(cell == FirstQueryCell(body, min))) continue;
                    float distance = GameplayMath.DistanceToBody(caster.Position, body);
                    if (distance > range) continue;
                    float score = heal ? body.Health / body.HealCapacity : distance;
                    int count = impactRadius > 0 ? SwarmProjectileJob.MonkBlast(Grid, body.Position, impactRadius) : 0;
                    if (count < bestCount || count == bestCount && (score > bestScore ||
                        score == bestScore && candidate.Entity.Index >= best.Entity.Index)) continue;
                    bestCount = count;
                    bestScore = score;
                    best = candidate;
                } while (Grid.TryGetNextValue(out candidate, ref iterator));
            }
            return best;
        }

        static int2 FirstQueryCell(CombatBody body, int2 min) =>
            math.max(min, SwarmMath.SpatialCell(math.min(body.PreviousPosition, body.Position) - body.Radius));

        int QueryThrust(Entity source, Entity primary, float2 tip, float2 direction, float leadTime, int damage)
        {
            int hits = 0;
            bool skewer = Effects.Has(Evolution.Skewer) && source != Entity.Null;
            float2 center = tip - LancerThrust.HeadOffset;
            if (skewer) center += direction * 1.25f;
            float extent = (skewer ? 1.25f : 0) + LancerThrust.Length * .5f + (leadTime > 0 ? LancerThrust.MaxLead : 0);
            int2 min = SwarmMath.SpatialCell(center - extent), max = SwarmMath.SpatialCell(center + extent);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                int2 cell = new int2(x, y);
                if (!Grid.TryGetFirstValue(cell, out var target, out var iterator)) continue;
                do
                {
                    bool selectedSheep = target.Body.Faction == 2 && target.Entity == primary;
                    if ((!selectedSheep && target.Body.Faction != 1) || target.Body.Health <= 0 || target.Body.Targetable == 0) continue;
                    int2 first = math.max(min, SwarmMath.SpatialCell(math.min(target.Body.PreviousPosition, target.Body.Position) - target.Body.Radius));
                    if (!math.all(cell == first)) continue;
                    float2 head = PredictHead(target.Body, leadTime);
                    float along = skewer ? math.clamp(math.dot(head - tip, direction), 0, 2.5f) : 0;
                    if (!LancerThrust.Overlaps(head, tip + direction * along, direction, target.Body.Radius)) continue;
                    hits++;
                    if (source != Entity.Null)
                        Damage.Enqueue(new DamageEvent { Source = source, Target = target.Entity, Amount = damage,
                            IncomingDirection = direction, KnockbackDistance = LancerThrust.Recoil });
                    if (skewer && hits >= 4) return hits;
                } while (Grid.TryGetNextValue(out target, ref iterator));
            }
            return hits;
        }

        void Sweep(Entity source, GameplayActor actor, CombatBody body)
        {
            float2 center = WarriorMelee.Center(body.Position, actor.Facing);
            int2 min = SwarmMath.SpatialCell(center - WarriorMelee.HalfSize * SlashScale);
            int2 max = SwarmMath.SpatialCell(center + WarriorMelee.HalfSize * SlashScale);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                int2 cell = new int2(x, y);
                if (!Grid.TryGetFirstValue(cell, out var target, out var iterator)) continue;
                do
                {
                    if (target.Body.Faction != 1 || target.Body.Health <= 0 || target.Body.Targetable == 0) continue;
                    // A body occupies several hash cells. Process only its first cell inside this query.
                    int2 first = math.max(min, SwarmMath.SpatialCell(math.min(target.Body.PreviousPosition, target.Body.Position) - target.Body.Radius));
                    if (!math.all(cell == first)) continue;
                    if (!WarriorMelee.Overlaps(center, target.Body, SlashScale)) continue;
                    Damage.Enqueue(new DamageEvent { Source = source, Target = target.Entity, Amount = actor.Damage,
                        KnockbackDistance = Effects.Has(Evolution.ArmyOfGiants) ? .75f : 0 });
                } while (Grid.TryGetNextValue(out target, ref iterator));
            }
        }
    }
}
