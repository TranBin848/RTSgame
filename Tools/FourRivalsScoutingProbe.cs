// Run in Four Rivals Preview with Unity MCP csharp-exec. Each call replaces the current playtest match.
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using RTS.DOTS;
using RTS.SaveLoad;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FourRivalsScoutingProbe
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();

    public static async Task<string> Run(bool intercept)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Preview Play Mode first.");
        var suppress = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", BindingFlags.Static | BindingFlags.NonPublic);
        var previous = suppress.GetValue(null);
        suppress.SetValue(null, true);
        try
        {
            var load = SceneManager.LoadSceneAsync("ProceduralGame");
            await Until(() => load.isDone && Find<GameSceneCompositionRoot>()?.IsReady == true, "Preview startup");
            var root = Find<GameSceneCompositionRoot>();
            var clock = Find<DayNightCycleManager>();
            var swarm = Find<SwarmGameBridge>().Simulation;
            var waves = Find<EnemyWaveManager>();
            Require(waves.CaptureSaveState().OutpostCount == 2, "Expected a two-rival match.");
            Require(FindOrder(swarm, OutpostOrder.Scout) == Entity.Null, "Neutral Ironmaw sent a scout.");
            swarm.QueueDamage(FindOrder(swarm, OutpostOrder.Core), 1);
            Time.timeScale = 3;
            swarm.Paused = false;
            await Until(() => FindOrder(swarm, OutpostOrder.Scout) != Entity.Null, "Scout departure");
            Entity scout = FindOrder(swarm, OutpostOrder.Scout);
            var record = waves.CaptureSaveState().RivalScouting.Single();
            Require(record.ObservedAt == 0 && record.RivalId == 2, "Intel appeared before observation.");

            if (intercept)
            {
                swarm.QueueDamage(scout, 10000);
                await Until(() => !swarm.TryGetBody(scout, out _), "Scout interception");
                Require(waves.CaptureSaveState().RivalScouting.Single().ObservedAt == 0, "Killed scout reported intel.");
                return "PASS: neutral camp stayed home, a single Thief departed after provocation, and interception prevented intel.";
            }

            Time.timeScale = 0;
            var capture = root.SaveCapture;
            Require(capture.RequestCapture(1), "Capture request rejected.");
            await Until(() => !capture.IsPending && !capture.IsCapturing, "Scout checkpoint");
            Require(capture.LastSnapshot != null, capture.LastError ?? "Missing checkpoint.");
            var encoded = new SaveCodec(capture.Catalog).Encode(capture.LastSnapshot);
            Require(capture.RequestLoad(encoded), capture.LastError ?? "Restore request rejected.");
            await Until(() => root == null && Find<GameSceneCompositionRoot>()?.IsReady == true, "Scout restore");
            swarm = Find<SwarmGameBridge>().Simulation;
            waves = Find<EnemyWaveManager>();
            Require(FindOrder(swarm, OutpostOrder.Scout) != Entity.Null, "Scout order disappeared after restore.");
            var restored = waves.CaptureSaveState().RivalScouting.Single();
            Require(restored.NextDispatchAt == record.NextDispatchAt && restored.ObservedAt == 0,
                "Scout deadline or memory changed during restore.");
            Find<GameFlowMenu>().Resume();
            Time.timeScale = 3;
            await Until(() => waves.CaptureSaveState().RivalScouting.Single().ObservedAt > 0, "Hall observation", 55);
            var intel = waves.CaptureSaveState().RivalScouting.Single();
            Require(FindOrder(swarm, OutpostOrder.Scout) == Entity.Null, "Scout did not withdraw after observation.");
            return $"PASS: active scouting restored, Thief reported Hall at {intel.Hall.X:F1}/{intel.Hall.Y:F1}, visible defenders={intel.Defenders}, then withdrew.";
        }
        finally { suppress.SetValue(null, previous); }
    }

    static Entity FindOrder(SwarmSimulationSystem swarm, OutpostOrder order)
    {
        var manager = swarm.EntityManager;
        using var query = manager.CreateEntityQuery(typeof(SwarmAgent));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.ToArray().SingleOrDefault(entity =>
        {
            var agent = manager.GetComponentData<SwarmAgent>(entity);
            return agent.OutpostId == 2 && agent.Order == order && swarm.TryGetBody(entity, out _);
        });
    }

    static async Task Until(Func<bool> condition, string stage, float timeout = 20f)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (!condition())
        {
            Require(Time.realtimeSinceStartup < deadline, $"{stage} timed out.");
            await Task.Delay(40);
        }
    }

    static void Require(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }
}
