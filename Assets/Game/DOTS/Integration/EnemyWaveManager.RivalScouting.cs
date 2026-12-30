using System;
using System.Collections.Generic;
using RTS.DOTS;
using RTS.SaveLoad;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEngine;

public partial class EnemyWaveManager
{
    const float ScoutSight = 8f, IntelLifetime = 30f, ScoutTimeout = 90f, ScoutRetry = 10f;
    static readonly ProfilerMarker ScoutingMarker = new("RTS.RivalScouting");

    float ScoutingTime
    {
        get
        {
            var clock = m_DayNightCycleManager;
            var durations = clock.Definition;
            float day = durations.DayDuration, dusk = durations.DuskDuration;
            float phaseStart = clock.CurrentPhase == DayNightPhase.Day ? 0
                : clock.CurrentPhase == DayNightPhase.Dusk ? day : day + dusk;
            return (clock.CurrentDay - 1) * (day + dusk + durations.NightDuration) + phaseStart + clock.SavePhaseElapsed;
        }
    }

    internal float ScoutingConfidence(int rivalId)
    {
        float observed = m_Camps[rivalId - 1].Scouting.ObservedAt;
        return observed > 0 ? Mathf.Clamp01(1f - (ScoutingTime - observed) / IntelLifetime) : 0f;
    }

    void TickScouting()
    {
        using var sample = ScoutingMarker.Auto();
        float now = ScoutingTime;
        foreach (var camp in m_Camps)
        {
            if (!camp.Rival.Scout || now < camp.Scouting.NextSampleAt) continue;
            camp.Scouting.RivalId = camp.Id;
            camp.Scouting.NextSampleAt = now + 2f;
            Entity available = Entity.Null, partner = Entity.Null;
            bool deployed = false, reported = false;
            bool hostile = IsHostile(camp.Id) && !IsLost(camp.Core);
            int guards = 0;
            foreach (var entity in camp.Troops)
            {
                if (IsLost(entity)) continue;
                var agent = Entities.GetComponentData<SwarmAgent>(entity);
                if (agent.Order == OutpostOrder.Scout)
                {
                    deployed = true;
                    if (!hostile || now >= camp.Scouting.NextDispatchAt)
                        SetExpeditionOrder(entity, OutpostOrder.Return);
                    else if (agent.Target == Entity.Null && agent.State == SwarmState.Idle)
                        reported |= FinishObservation(camp, entity, agent, now);
                    continue;
                }
                if (agent.Order != OutpostOrder.Guard) continue;
                guards++;
                if (agent.VisualId != camp.Rival.Scout.DotsVisualId || agent.Target != Entity.Null) continue;
                if (available == Entity.Null) available = entity;
                else if (partner == Entity.Null) partner = entity;
            }

            if (deployed)
            {
                if (reported) camp.Scouting.NextDispatchAt = now + IntelLifetime;
                else if (now >= camp.Scouting.NextDispatchAt) camp.Scouting.NextDispatchAt = now + ScoutRetry;
                continue;
            }

            if (!hostile || camp.Ambush.Committed > 0 || available == Entity.Null || guards - 1 < Mathf.CeilToInt(camp.GuardCount * .4f)
                || m_DayNightCycleManager.CurrentPhase != DayNightPhase.Day || now < camp.Scouting.NextDispatchAt
                || ScoutingConfidence(camp.Id) > 0)
                continue;

            camp.Scouting.NextDispatchAt = now + ScoutTimeout;
            SetExpeditionOrder(available, OutpostOrder.Scout, -1);
            int reserve = Mathf.Max(Mathf.CeilToInt(camp.GuardCount * .4f), RivalCombatBalance.NightRaidSize(camp.Id, GetCurrentDay()) + Mathf.Max(2, camp.GuardCount / 2));
            if (Campaign && partner != Entity.Null && guards - 2 >= reserve)
                SetExpeditionOrder(partner, OutpostOrder.Scout, 1);
        }
    }

    bool FinishObservation(Camp camp, Entity scout, SwarmAgent agent, float now)
    {
        if (!Swarm.TryGetBody(scout, out var body)) return false;
        if (agent.StateTimer < 2f)
        {
            if (m_CampFog.IsWorldPositionVisible((Vector2)body.Position))
                m_GameManager.ShowTextPopup(agent.ScoutWing < 0 ? "Psst..." : "Hmm...",
                    new Color32(255, 225, 163, 255), (Vector2)body.Position + Vector2.up * .7f, .82f);
            return false;
        }

        bool observed = ObserveHall(camp, scout, now);
        // At most one scout tests the defenses. A normal patrol leaves after its report.
        if (observed && Campaign && agent.ScoutWing < 0
            && math.hash(new int2(camp.Id, (int)now)) % 5 == 0
            && m_GameManager.TryFindClosestTownHall((Vector2)body.Position, out var hall))
        {
            agent.Target = hall.DotsEntity;
            agent.ThinkTimer = 6;
            Entities.SetComponentData(scout, agent);
        }
        else SetExpeditionOrder(scout, OutpostOrder.Return);
        if (!observed && ScoutingConfidence(camp.Id) <= 0) camp.Scouting.NextDispatchAt = now + ScoutRetry;
        return observed;
    }

    bool ObserveHall(Camp camp, Entity scout, float now)
    {
        if (!Swarm.TryGetBody(scout, out var scoutBody)
            || !m_GameManager.TryFindClosestTownHall((Vector2)scoutBody.Position, out var hall)
            || !Swarm.TryGetBody(hall.DotsEntity, out var hallBody)
            || !ScoutCanSee(scoutBody.Position, hallBody))
            return false;
        int defenders = 0;
        void CountDefender(Unit unit)
        {
            if (!unit || !unit.IsDotsControlled || !Entities.HasComponent<GameplayActor>(unit.DotsEntity)) return;
            var actor = Entities.GetComponentData<GameplayActor>(unit.DotsEntity);
            if (!actor.IsFighter || actor.Kind == GameplayKind.TownHall
                || !Swarm.TryGetBody(unit.DotsEntity, out var body)
                || math.distancesq(body.Position, hallBody.Position) > ScoutSight * ScoutSight
                || !ScoutCanSee(scoutBody.Position, body)) return;
            defenders++;
        }
        foreach (var unit in m_GameManager.GetFriendlyUnits(true)) CountDefender(unit);
        foreach (var structure in m_GameManager.GetPlayerStructures()) CountDefender(structure);
        camp.Scouting.Defenders = defenders;
        camp.Scouting.ObservedAt = now;
        camp.Scouting.Hall = new SaveVector { X = hallBody.Position.x, Y = hallBody.Position.y };
        return true;
    }

    bool ScoutCanSee(float2 origin, CombatBody body)
    {
        float distance = math.distance(origin, body.Position);
        if (distance > ScoutSight) return false;
        var tilemap = m_TilemapManager.WalkableTilemap;
        // Visibility reaches the body's edge. Its own occupied cell does not occlude the target.
        float2 edge = body.Position + math.normalizesafe(origin - body.Position) * math.min(distance, body.Radius);
        var target = tilemap.WorldToCell((Vector2)edge);
        int steps = Mathf.CeilToInt(math.distance(origin, edge) / (tilemap.cellSize.x * .5f));
        for (int step = 1; step < steps; step++)
        {
            var cell = tilemap.WorldToCell((Vector2)math.lerp(origin, edge, (float)step / steps));
            if (cell != target && !m_TilemapManager.CamWalkAtTile(cell)) return false;
        }
        return true;
    }

    void SetExpeditionOrder(Entity entity, OutpostOrder order, sbyte wing = 0)
    {
        var agent = Entities.GetComponentData<SwarmAgent>(entity);
        agent.Order = order;
        agent.ScoutWing = wing;
        if (order == OutpostOrder.Scout) { agent.StateTimer = 0; agent.State = SwarmState.Moving; }
        agent.Target = Entity.Null;
        agent.Windup = -1;
        agent.ThinkTimer = 0;
        Entities.SetComponentData(entity, agent);
    }

    void RestoreScouting(RivalScoutSaveData[] records)
    {
        foreach (var record in records) m_Camps[record.RivalId - 1].Scouting = record;
    }

    RivalScoutSaveData[] CaptureScouting()
    {
        if (!Preview || m_Camps == null) return Array.Empty<RivalScoutSaveData>();
        var records = new List<RivalScoutSaveData>(m_Camps.Length);
        foreach (var camp in m_Camps)
            if (camp.Scouting.RivalId != 0) records.Add(camp.Scouting);
        return records.ToArray();
    }
}
