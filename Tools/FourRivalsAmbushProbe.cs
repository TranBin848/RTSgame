// Unity MCP csharp-exec. Run inside Four Rivals Preview Play Mode.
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

public static class FourRivalsAmbushProbe
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();

    public static async Task<string> Run(string scenario)
    {
        if (!Application.isPlaying || scenario is not ("open" or "guarded" or "unknown"))
            throw new InvalidOperationException("Enter Preview and select open, guarded or unknown.");
        const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic;
        var suppress = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", staticFlags);
        var previous = suppress.GetValue(null);
        suppress.SetValue(null, true);
        try
        {
            var load = SceneManager.LoadSceneAsync("ProceduralGame");
            await Until(() => load.isDone && Find<GameSceneCompositionRoot>()?.IsReady == true, "Preview startup");
            var clock = Find<DayNightCycleManager>();
            var root = Find<GameSceneCompositionRoot>();
            var wave = Find<EnemyWaveManager>();
            Check(wave.CaptureSaveState().OutpostCount == 2, "Expected a two-rival preview.");
            var advance = typeof(DayNightCycleManager).GetMethod("AdvanceToNextPhase", BindingFlags.Instance | BindingFlags.NonPublic);
            while (clock.CurrentDay < 2) advance.Invoke(clock, null);
            Time.timeScale = 0;
            var saveService = root.SaveCapture;
            Check(saveService.RequestCapture(1), "Capture rejected.");
            await Until(() => !saveService.IsPending && !saveService.IsCapturing, "Capture");

            var checkpoint = saveService.LastSnapshot;
            Check(checkpoint != null, saveService.LastError ?? "No snapshot.");
            var baseGoal = Find<SwarmGameBridge>().Simulation.Goal;
            // Replay the same opening with three distinct reports. Physical scouts are verified by the scouting probe.
            checkpoint.Wave.RivalHostileMask = 3;
            checkpoint.Wave.RivalScouting = scenario == "unknown" ? Array.Empty<RivalScoutSaveData>()
                : new[] { new RivalScoutSaveData
                {
                    RivalId = 2, ObservedAt = 210f, NextDispatchAt = 240f,
                    Defenders = scenario == "guarded" ? 15 : 5,
                    Hall = new SaveVector { X = baseGoal.x, Y = baseGoal.y }
                } };
            checkpoint.Wave.RivalAmbushes = Array.Empty<RivalAmbushSaveData>();
            var packed = new SaveCodec(saveService.Catalog).Encode(checkpoint);
            var current = await Restore(root, packed);
            Resume();
            var waves = Find<EnemyWaveManager>();
            await Until(() => waves.CaptureSaveState().RivalAmbushes.Any(x => x.RivalId == 2), "First decision");
            if (scenario != "open")
            {
                await Until(() => waves.CaptureSaveState().RivalAmbushes.Single().NextDecisionAt >= 217f, "Repeated decision");
                Check(waves.CaptureSaveState().RivalAmbushes.Single().Committed == 0, "Ironmaw launched without an opening.");
                return $"PASS: {scenario} intelligence held the ambush over several decision ticks.";
            }

            await Until(() => Agents().Any(x => x.Order == OutpostOrder.Ambush), "Ambush march");
            var mission = waves.CaptureSaveState().RivalAmbushes.Single();
            var roster = Agents();
            Check(roster.Count(x => x.Order == OutpostOrder.Guard) >= Mathf.CeilToInt(roster.Length * .4f), "Home reserve violated.");
            Time.timeScale = 0;
            var marchingSave = current.SaveCapture;
            Check(marchingSave.RequestCapture(2), "March checkpoint rejected.");
            await Until(() => !marchingSave.IsPending && !marchingSave.IsCapturing, "March checkpoint");
            Check(marchingSave.LastSnapshot != null, marchingSave.LastError ?? "March checkpoint missing.");
            await Restore(current, new SaveCodec(marchingSave.Catalog).Encode(marchingSave.LastSnapshot));
            waves = Find<EnemyWaveManager>();
            Check(waves.CaptureSaveState().RivalAmbushes.Single().EndsAt == mission.EndsAt
                && Agents().Count(x => x.Order == OutpostOrder.Ambush) == mission.Committed,
                "The marching mission changed after load.");
            Resume();
            var swarm = Find<SwarmGameBridge>().Simulation;
            var manager = swarm.EntityManager;
            using (var query = manager.CreateEntityQuery(typeof(SwarmAgent)))
            using (var entities = query.ToEntityArray(Allocator.Temp))
            {
                var core = entities.ToArray().Single(entity =>
                {
                    var agent = manager.GetComponentData<SwarmAgent>(entity);
                    return agent.OutpostId == 2 && agent.Order == OutpostOrder.Core;
                });
                swarm.QueueDamage(core, 1);
            }
            await Until(() => waves.CaptureSaveState().RivalAmbushes.Single().Committed == 0, "Recall");
            Check(Agents().Any(x => x.Order == OutpostOrder.Return), "No surviving troops were recalled.");
            return $"PASS: {mission.Committed} troops mustered and marched, survived save/load, then returned on core damage.";
        }
        finally { suppress.SetValue(null, previous); }
    }

    static async Task<GameSceneCompositionRoot> Restore(GameSceneCompositionRoot root, byte[] bytes)
    {
        Check(root.SaveCapture.RequestLoad(bytes), root.SaveCapture.LastError ?? "Load rejected.");
        await Until(() => root == null && Find<GameSceneCompositionRoot>()?.IsReady == true, "Restore");
        Check(MatchLoadBootstrap.LastLoadSucceeded, MatchLoadBootstrap.LastError ?? "Load did not succeed.");
        return Find<GameSceneCompositionRoot>();
    }

    static void Resume()
    {
        Find<SwarmGameBridge>().Simulation.Paused = false;
        Time.timeScale = 2;
    }

    static SwarmAgent[] Agents()
    {
        var swarm = Find<SwarmGameBridge>().Simulation;
        var manager = swarm.EntityManager;
        using var query = manager.CreateEntityQuery(typeof(SwarmAgent));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.ToArray().Where(e => swarm.TryGetBody(e, out _))
            .Select(e => manager.GetComponentData<SwarmAgent>(e))
            .Where(a => a.OutpostId == 2 && a.Order != OutpostOrder.Core).ToArray();
    }

    static async Task Until(Func<bool> ready, string stage)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!ready())
        {
            Check(Time.realtimeSinceStartup < deadline, $"{stage} timed out.");
            await Task.Delay(30);
        }
    }

    static void Check(bool condition, string failure)
    {
        if (!condition) throw new InvalidOperationException(failure);
    }
}
