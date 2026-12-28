// Unity MCP csharp-exec. Run inside the four-rival campaign Play Mode.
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

public static class FourRivalsCampaignProbe
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();

    public static async Task<string> Run(bool strongholdFirst)
    {
        var suppress = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", BindingFlags.Static | BindingFlags.NonPublic);
        var previous = suppress.GetValue(null);
        suppress.SetValue(null, true);
        try
        {
            var load = SceneManager.LoadSceneAsync("ProceduralGame");
            await Until(() => load.isDone && Find<GameSceneCompositionRoot>()?.IsReady == true, "Campaign startup");
            var waves = Find<EnemyWaveManager>();
            var clock = Find<DayNightCycleManager>();
            var root = Find<GameSceneCompositionRoot>();
            var swarm = Find<SwarmGameBridge>().Simulation;
            Check(waves.CaptureSaveState().RivalCampaign && waves.CampCount == 4 && waves.CaptureSaveState().RivalHostileMask == 1,
                "Expected four camps and only Wildfang hostile on Day 1.");
            Check(!Find<SwarmGameBridge>().Gameplay.ConquestResearch.StrongholdProtected, "The campaign trial should allow early siege.");
            foreach (int visual in new[] { 11, 12, 18, 10 })
                Check(Agents().Count(a => a.Order != OutpostOrder.Core && a.VisualId == visual) == 1, $"Missing leader {visual}.");

            int[] order = strongholdFirst ? new[] { 4, 3, 1, 2 } : new[] { 1, 2, 3, 4 };
            if (!strongholdFirst)
            {
                var advance = typeof(DayNightCycleManager).GetMethod("AdvanceToNextPhase", BindingFlags.Instance | BindingFlags.NonPublic);
                while (clock.CurrentDay < 7) advance.Invoke(clock, null);
                Check(waves.CaptureSaveState().RivalHostileMask == 7, "Reedhaven did not declare on Day 7.");
                while (clock.CurrentDay < 10) advance.Invoke(clock, null);
                Check(waves.CaptureSaveState().RivalHostileMask == 15, "Ashen Crown did not declare on Day 10.");
            }
            for (int i = 0; i < order.Length; i++)
            {
                swarm = Find<SwarmGameBridge>().Simulation;
                swarm.Paused = false;
                Time.timeScale = 1;
                swarm.QueueDamage(Core(swarm, order[i]), 100000);
                int remaining = 3 - i;
                await Until(() => waves.RemainingCamps == remaining, "Core defeat");
                if (i != 0) continue;

                Time.timeScale = 0;
                var capture = root.SaveCapture;
                Check(capture.RequestCapture(1), "Campaign capture was rejected.");
                await Until(() => !capture.IsPending && !capture.IsCapturing, "Campaign capture");
                Check(capture.LastSnapshot?.Wave.RivalCampaign == true, capture.LastError ?? "Campaign flag missing.");
                var bytes = new SaveCodec(capture.Catalog).Encode(capture.LastSnapshot);
                Check(capture.RequestLoad(bytes), capture.LastError ?? "Campaign load was rejected.");
                await Until(() => root == null && Find<GameSceneCompositionRoot>()?.IsReady == true, "Restore");
                waves = Find<EnemyWaveManager>();
                Check(MatchLoadBootstrap.LastLoadSucceeded && waves.CampCount == 4 && waves.RemainingCamps == 3,
                    MatchLoadBootstrap.LastError ?? "Loaded campaign lost its mode or remaining camp count.");
                Check(waves.CaptureSaveState().RivalJournal.Count(entry => entry.Kind == 5 && entry.RivalId == order[0]) == 1,
                    "The first conquest disappeared from the journal or replayed after restore.");
            }
            await Until(() => Find<SwarmGameBridge>().Gameplay.Outcome == MatchOutcome.Victory, "Victory");
            var journal = waves.CaptureSaveState().RivalJournal;
            Check(journal.Where(entry => entry.Kind == 5).Select(entry => entry.RivalId).SequenceEqual(order)
                && journal.Count(entry => entry.Kind == 6) == 1, "The conquest order or last stand event differs.");
            return $"PASS: order {string.Join("-", order)}, campaign checkpoint restored, Victory with Hall alive.";
        }
        finally { suppress.SetValue(null, previous); }
    }

    static Entity Core(SwarmSimulationSystem swarm, int id)
    {
        var em = swarm.EntityManager;
        using var query = em.CreateEntityQuery(typeof(SwarmAgent));
        using var units = query.ToEntityArray(Allocator.Temp);
        return units.ToArray().Single(x =>
        {
            var agent = em.GetComponentData<SwarmAgent>(x);
            return agent.Order == OutpostOrder.Core && agent.OutpostId == id && swarm.TryGetBody(x, out _);
        });
    }

    static SwarmAgent[] Agents()
    {
        var em = Find<SwarmGameBridge>().Simulation.EntityManager;
        using var query = em.CreateEntityQuery(typeof(SwarmAgent));
        using var units = query.ToComponentDataArray<SwarmAgent>(Allocator.Temp);
        return units.ToArray();
    }

    static async Task Until(Func<bool> ready, string stage)
    {
        float end = Time.realtimeSinceStartup + 20f;
        while (!ready())
        {
            Check(Time.realtimeSinceStartup < end, stage + " timed out.");
            await Task.Delay(25);
        }
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
