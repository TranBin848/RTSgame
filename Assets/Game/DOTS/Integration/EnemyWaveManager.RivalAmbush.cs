using System;
using System.Collections.Generic;
using RTS.DOTS;
using RTS.SaveLoad;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEngine;

public partial class EnemyWaveManager
{
    const float AmbushMusterSeconds = 4f, AmbushDuration = 90f, AmbushCooldown = 35f;
    const int MinimumAmbushTroops = 3;
    static readonly ProfilerMarker AmbushMarker = new("RTS.RivalAmbush");

    void TickAmbushes()
    {
        using var sample = AmbushMarker.Auto();
        float now = ScoutingTime;
        foreach (var camp in m_Camps)
        {
            if (!camp.Rival.OpportunityRaids) continue;
            bool hostile = IsHostile(camp.Id) && Swarm.TryGetBody(camp.Core, out _);
            if (camp.Ambush.Committed != 0)
            {
                if (!hostile || !Swarm.TryGetBody(camp.Core, out var core) || core.Health < camp.Ambush.CoreHealth)
                    RecallAmbush(camp, now, "camp under attack or lost");
                else if (now >= camp.Ambush.NextDecisionAt)
                    ContinueAmbush(camp, now);
                continue;
            }
            if (Campaign && RivalCombatBalance.NightRaidSize(camp.Id, GetCurrentDay()) > 0
                && m_DayNightCycleManager.CurrentPhase != DayNightPhase.Day) continue;
            if (!hostile || now < camp.Ambush.NextDecisionAt || now < camp.Ambush.RetryAt) continue;
            camp.Ambush.RivalId = camp.Id;
            camp.Ambush.NextDecisionAt = now + 2f;
            ConsiderAmbush(camp, now);
        }
    }

    void ConsiderAmbush(Camp camp, float now)
    {
        float confidence = ScoutingConfidence(camp.Id);
        if (confidence <= 0)
        {
            LogAmbushDecision(camp, "hold: no recent intelligence");
            return;
        }

        var hall = camp.Scouting.Hall;
        var target = new float2(hall.X, hall.Y);
        if (!IsAmbushTargetAvailable(hall))
        {
            LogAmbushDecision(camp, "hold: reported Hall unavailable");
            return;
        }
        if (!Swarm.TryGetBody(camp.Core, out var core) || core.Health <= camp.MaxHealth * .5f)
        {
            LogAmbushDecision(camp, "defend: core below half health");
            return;
        }

        int live = 0, guards = 0, ready = 0;
        foreach (var entity in camp.Troops)
        {
            if (!Swarm.TryGetBody(entity, out var body)) continue;
            live++;
            var agent = Entities.GetComponentData<SwarmAgent>(entity);
            if (agent.Order != OutpostOrder.Guard) continue;
            guards++;
            if (agent.Target == Unity.Entities.Entity.Null && Swarm.HasCurrentGoalRoute(body.Position)) ready++;
        }
        // A camp that can no longer resupply keeps more of its remaining troops at home.
        float homeReserve = Campaign && IsLost(camp.Supply) ? Mathf.Max(.65f, camp.Rival.HomeReserve) : camp.Rival.HomeReserve;
        int available = Mathf.Min(ready, guards - Mathf.CeilToInt(live * homeReserve), camp.Quota(GetCurrentDay()));
        // Keep the evening patrol and the home reserve out of daytime ambushes.
        int patrol = Campaign ? RivalCombatBalance.NightRaidSize(camp.Id, GetCurrentDay()) : 0;
        if (patrol > 0) available = Mathf.Min(available, guards - patrol - Mathf.Max(2, camp.GuardCount / 2));
        if (available < MinimumAmbushTroops)
        {
            LogAmbushDecision(camp, "hold: insufficient troops or route");
            return;
        }

        int defenders = camp.Scouting.Defenders;
        float distance = math.distance(camp.Home, target);
        float score = ScoreAmbush(defenders, available, confidence, distance);
        string evidence = $"defenders={defenders}, available={available}, confidence={confidence:F2}, distance={distance:F1}, score={score:F2}";
        if (score < camp.Rival.RaidThreshold)
        {
            LogAmbushDecision(camp, "hold: score below threshold", evidence);
            return;
        }
        camp.Ambush.Hall = hall;
        camp.Ambush.CoreHealth = core.Health;
        camp.Ambush.LaunchAt = now + AmbushMusterSeconds;
        camp.Ambush.EndsAt = camp.Ambush.LaunchAt + AmbushDuration;
        camp.Ambush.Committed = available;
        camp.Ambush.Warned = 0;
        foreach (var entity in camp.Troops)
        {
            if (!Swarm.TryGetBody(entity, out var body)) continue;
            var agent = Entities.GetComponentData<SwarmAgent>(entity);
            if (agent.Order != OutpostOrder.Guard || agent.Target != Unity.Entities.Entity.Null
                || !Swarm.HasCurrentGoalRoute(body.Position)) continue;
            SetExpeditionOrder(entity, OutpostOrder.AmbushRally);
            if (--available == 0) break;
        }
        LogAmbushDecision(camp, "ambush: muster", evidence);
    }

    internal static float ScoreAmbush(int defenders, int attackers, float confidence, float distance)
    {
        float exposure = 1f - Mathf.Clamp01(defenders / 15f);
        float advantage = Mathf.Clamp01((float)attackers / Mathf.Max(attackers, 2 * defenders));
        return .35f * exposure + .25f * advantage + .20f + .20f * Mathf.Clamp01(confidence)
            - .20f * Mathf.Clamp01(distance / 100f);
    }

    bool IsAmbushTargetAvailable(SaveVector hall) =>
        math.distancesq(Swarm.Goal, new float2(hall.X, hall.Y)) <= 1f;

    void ContinueAmbush(Camp camp, float now)
    {
        camp.Ambush.NextDecisionAt = now + 2f;
        int survivors = 0;
        bool route = false, visible = false, launched = false;
        foreach (var entity in camp.Troops)
        {
            if (!Swarm.TryGetBody(entity, out var body)) continue;
            var agent = Entities.GetComponentData<SwarmAgent>(entity);
            if (agent.Order is not (OutpostOrder.AmbushRally or OutpostOrder.Ambush)) continue;
            survivors++;
            route |= Swarm.HasCurrentGoalRoute(body.Position);
        }
        if (now >= camp.Ambush.EndsAt || survivors * 2 <= camp.Ambush.Committed || !route || !IsAmbushTargetAvailable(camp.Ambush.Hall))
        {
            RecallAmbush(camp, now, "mission expired, costly or blocked");
            return;
        }

        if (now < camp.Ambush.LaunchAt) return;
        foreach (var entity in camp.Troops)
        {
            if (!Swarm.TryGetBody(entity, out var body)) continue;
            var agent = Entities.GetComponentData<SwarmAgent>(entity);
            if (agent.Order is not (OutpostOrder.AmbushRally or OutpostOrder.Ambush)) continue;
            if (agent.Order == OutpostOrder.AmbushRally)
            {
                SetExpeditionOrder(entity, OutpostOrder.Ambush);
                launched = true;
            }
            visible |= m_CampFog.IsWorldPositionVisible((Vector2)body.Position);
        }
        if (launched) LogAmbushDecision(camp, "ambush: marching");
        if (visible && camp.Ambush.Warned == 0)
        {
            camp.Ambush.Warned = 1;
            SetRivalNotice(camp, "A raiding party is marching toward your Town Hall.");
            CrownAudio.Play("RaidHorn", .46f * GameFlowMenu.AlertVolume, .8f);
        }
    }

    void RecallAmbush(Camp camp, float now, string reason)
    {
        foreach (var entity in camp.Troops)
            if (!IsLost(entity) && Entities.GetComponentData<SwarmAgent>(entity).Order is OutpostOrder.AmbushRally or OutpostOrder.Ambush)
                SetExpeditionOrder(entity, OutpostOrder.Return);
        camp.Ambush = new RivalAmbushSaveData
        {
            RivalId = camp.Id, RetryAt = now + AmbushCooldown, NextDecisionAt = now + 2f
        };
        LogAmbushDecision(camp, $"return: {reason}");
    }

    void LogAmbushDecision(Camp camp, string action, string evidence = null)
    {
        if (camp.AmbushDecision == action) return;
        camp.AmbushDecision = action;
        Debug.Log($"[Rival] day={GetCurrentDay()} {camp.Rival.Name} {action} {evidence}", this);
    }

    void RestoreAmbushes(RivalAmbushSaveData[] records)
    {
        foreach (var record in records) m_Camps[record.RivalId - 1].Ambush = record;
    }

    RivalAmbushSaveData[] CaptureAmbushes()
    {
        if (!Preview || m_Camps == null) return Array.Empty<RivalAmbushSaveData>();
        var records = new List<RivalAmbushSaveData>(m_Camps.Length);
        foreach (var camp in m_Camps)
            if (camp.Ambush.RivalId != 0) records.Add(camp.Ambush);
        return records.ToArray();
    }
}
