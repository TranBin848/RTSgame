using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;

namespace RTS.DOTS
{
    public enum GroupCommandResult : byte { Accepted, AlreadyReturning, Unavailable, InvalidActor, InvalidTarget, Unreachable }

    public partial class GameplaySimulationSystem
    {
        int[] m_PreviewDistance, m_PreviewQueue;
        // Read-only BFS over the same radius-aware four-neighbour grid as actor pathfinding.
        // A planned footprint can be excluded without changing live navigation.
        public bool TryLogisticsRoute(float2 start, float radius, CombatBody target, float approach,
            out float distance, out float2 endpoint, float2 blockedMin = default, float2 blockedMax = default, bool targetIsFootprint = false)
        {
            distance = 0; endpoint = start;
            if (!IsConfigured || !math.all(math.isfinite(start)) || !math.all(math.isfinite(target.Position))
                || !math.isfinite(radius) || radius <= 0 || !math.isfinite(approach) || approach < 0) return false;
            Dependency.Complete();
            int count = m_Walkable.Length;
            if (m_PreviewDistance == null || m_PreviewDistance.Length != count)
            { m_PreviewDistance = new int[count]; m_PreviewQueue = new int[count]; }
            System.Array.Fill(m_PreviewDistance, -1);
            bool blocked = math.all(blockedMax > blockedMin);
            bool Fits(float2 p) => (!blocked || p.x + radius < blockedMin.x || p.x - radius > blockedMax.x || p.y + radius < blockedMin.y || p.y - radius > blockedMax.y)
                && SwarmMath.Fits(p, radius, m_Origin, m_CellSize, m_Size, m_Walkable);
            int2 first = (int2)math.floor((start - m_Origin) / m_CellSize);
            // Actor pathfinding also permits an occupied start cell and exits through valid neighbours.
            if (!SwarmMath.InBounds(first, m_Size) || (blocked && start.x + radius >= blockedMin.x && start.x - radius <= blockedMax.x
                && start.y + radius >= blockedMin.y && start.y - radius <= blockedMax.y)) return false;
            int head = 0, tail = 0, index = SwarmMath.GridIndex(first, m_Size);
            m_PreviewQueue[tail++] = index; m_PreviewDistance[index] = 0;
            while (head < tail)
            {
                index = m_PreviewQueue[head++]; int2 cell = new(index % m_Size.x, index / m_Size.x);
                float2 p = m_Origin + (new float2(cell) + .5f) * m_CellSize;
                float gap = targetIsFootprint ? math.length(math.max(math.max(blockedMin - p, p - blockedMax), 0)) : GameplayMath.DistanceToBody(p, target);
                if (Fits(p) && gap - radius <= approach)
                { distance = m_PreviewDistance[index] * m_CellSize; endpoint = p; return true; }
                for (int d = 0; d < 4; d++)
                {
                    int2 next = cell + (d == 0 ? new int2(1, 0) : d == 1 ? new int2(-1, 0) : d == 2 ? new int2(0, 1) : new int2(0, -1));
                    if (!SwarmMath.InBounds(next, m_Size)) continue;
                    int n = SwarmMath.GridIndex(next, m_Size);
                    if (m_PreviewDistance[n] >= 0 || !Fits(m_Origin + (new float2(next) + .5f) * m_CellSize)) continue;
                    m_PreviewDistance[n] = m_PreviewDistance[index] + 1; m_PreviewQueue[tail++] = n;
                }
            }
            return false;
        }

        // Score all nearby work positions from one bounded search on the worker's navigation grid.
        public void MeasureWorkerRoutes(Entity entity, List<float2> destinations, float limit,
            System.Predicate<float2> allowed, List<float> scores)
        {
            scores.Clear();
            if (destinations.Count == 0) return;
            for (int i = 0; i < destinations.Count; i++) scores.Add(float.PositiveInfinity);
            if (!IsConfigured || !TryGetActor(entity, out _, out var body)) return;

            int2 Cell(float2 point) => (int2)math.floor((point - m_Origin) / m_CellSize);
            float2 Center(int2 cell) => m_Origin + (new float2(cell) + .5f) * m_CellSize;
            bool Fits(float2 point) => SwarmMath.Fits(point, body.Radius, m_Origin, m_CellSize, m_Size, m_Walkable);
            bool Segment(float2 from, float2 to)
            {
                int steps = math.max(1, (int)math.ceil(math.distance(from, to) / (.1f * m_CellSize)));
                for (int i = 1; i <= steps; i++)
                {
                    float2 point = math.lerp(from, to, (float)i / steps);
                    if (!Fits(point) || !allowed(point)) return false;
                }
                return true;
            }

            int2 start = Cell(body.Position);
            if (!SwarmMath.InBounds(start, m_Size)) return;
            int count = m_Walkable.Length;
            if (m_PreviewDistance == null || m_PreviewDistance.Length != count)
            { m_PreviewDistance = new int[count]; m_PreviewQueue = new int[count]; }
            System.Array.Fill(m_PreviewDistance, -1);
            int first = SwarmMath.GridIndex(start, m_Size);
            int head = 0, tail = 0;
            m_PreviewDistance[first] = 0;
            m_PreviewQueue[tail++] = first;
            while (head < tail)
            {
                int index = m_PreviewQueue[head++];
                int depth = m_PreviewDistance[index];
                if ((depth + 1) * m_CellSize > limit) continue;
                int2 cell = new(index % m_Size.x, index / m_Size.x);
                float2 point = index == first ? body.Position : Center(cell);
                for (int d = 0; d < 4; d++)
                {
                    int2 next = cell + (d == 0 ? new int2(1, 0) : d == 1 ? new int2(-1, 0) : d == 2 ? new int2(0, 1) : new int2(0, -1));
                    if (!SwarmMath.InBounds(next, m_Size)) continue;
                    int n = SwarmMath.GridIndex(next, m_Size);
                    if (m_PreviewDistance[n] >= 0) continue;
                    float2 center = Center(next);
                    if (!Fits(center) || !allowed(center) || !allowed((point + center) * .5f)) continue;
                    m_PreviewDistance[n] = depth + 1;
                    m_PreviewQueue[tail++] = n;
                }
            }

            for (int i = 0; i < destinations.Count; i++)
            {
                float2 goal = destinations[i];
                if (!Fits(goal) || !allowed(goal)) continue;
                int2 cell = Cell(goal);
                float best = float.PositiveInfinity;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    int2 next = cell + new int2(x, y);
                    if (!SwarmMath.InBounds(next, m_Size)) continue;
                    int index = SwarmMath.GridIndex(next, m_Size);
                    int depth = m_PreviewDistance[index];
                    if (depth < 0) continue;
                    float2 point = index == first ? body.Position : Center(next);
                    float lastLeg = math.distance(point, goal);
                    float distance = depth * m_CellSize + lastLeg;
                    if (lastLeg <= m_CellSize * 1.5f && distance <= limit && distance < best && Segment(point, goal))
                        best = distance;
                }
                scores[i] = best;
            }
        }

        bool CommandsAvailable => IsConfigured && !IsMatchOver && World.GetExistingSystemManaged<SwarmSimulationSystem>() is { Paused: false };
        public GroupCommandResult CanRecallWorker(Entity entity, Entity hall) => RecallRoute(entity, hall, out _, out _);

        public GroupCommandResult CanRecallWorker(Entity entity, Entity hall, out float distance)
            => RecallRoute(entity, hall, out _, out distance);

        GroupCommandResult RecallRoute(Entity entity, Entity hall, out float2 entrance, out float distance)
        {
            distance = 0; entrance = default;
            if (!CommandsAvailable) return GroupCommandResult.Unavailable;
            if (!TryGetActor(entity, out var actor, out var body) || actor.Kind != GameplayKind.Worker || body.Faction != 0 || body.Health <= 0 || actor.Speed <= 0
                || !TryGetWorker(entity, out var worker)) return GroupCommandResult.InvalidActor;
            if (!TryGetActor(hall, out _, out var depot) || depot.Health <= 0 || depot.Faction != 0 || !EntityManager.HasComponent<GameplayDepot>(hall)
                || !EntityManager.HasComponent<GameplayConstruction>(hall)
                || EntityManager.GetComponentData<GameplayConstruction>(hall).Active != 0) return GroupCommandResult.InvalidTarget;
            var storage = EntityManager.GetComponentData<GameplayDepot>(hall);
            if (storage.TownHall == 0 && storage.ResourceMask == 0) return GroupCommandResult.InvalidTarget;
            if ((worker.Phase == WorkPhase.ReturningToShelter || worker.Phase == WorkPhase.Sheltered) && worker.Shelter == hall) return GroupCommandResult.AlreadyReturning;
            if (!TryLogisticsRoute(body.Position, body.Radius, depot, .55f, out distance, out entrance)) return GroupCommandResult.Unreachable;
            // Refine the selected approach toward the actual footprint without crossing blocked navigation.
            float2 start = entrance;
            float2 toward = math.normalizesafe(depot.Position - start);
            for (int i = 1; i <= 5; i++)
            {
                float2 candidate = start + toward * (.07f * i);
                if (GameplayMath.DistanceToBody(candidate, depot) <= body.Radius ||
                    !SwarmMath.Fits(candidate, body.Radius, m_Origin, m_CellSize, m_Size, m_Walkable)) break;
                entrance = candidate;
            }
            return GroupCommandResult.Accepted;
        }
        public GroupCommandResult TryRallyActor(Entity entity, float2 destination)
        {
            if (!CommandsAvailable) return GroupCommandResult.Unavailable;
            if (!TryGetActor(entity, out var actor, out var body) || body.Health <= 0 || body.Faction != 0 || actor.Speed <= 0
                || actor.Kind is not (GameplayKind.Soldier or GameplayKind.Archer or GameplayKind.Monk)) return GroupCommandResult.InvalidActor;
            if (!math.all(math.isfinite(destination)) || !SwarmMath.Fits(destination, body.Radius, m_Origin, m_CellSize, m_Size, m_Walkable)) return GroupCommandResult.InvalidTarget;
            if (!TryLogisticsRoute(body.Position, body.Radius, new CombatBody { Position = destination }, m_CellSize * .75f, out _, out _)) return GroupCommandResult.Unreachable;
            SetDestination(entity, destination, true); return GroupCommandResult.Accepted;
        }
    }
}
