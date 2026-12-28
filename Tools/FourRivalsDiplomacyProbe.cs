// Unity MCP csharp-exec class probe. Start ProceduralGame in Preview Play Mode first.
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

public static class FourRivalsDiplomacyProbe
{
    const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();

    public static async Task<string> Run(string scenario)
    {
        if (!Application.isPlaying || scenario is not ("pay" or "refuse" or "expire" or "attack"))
            throw new InvalidOperationException("Enter Play Mode and specify pay, refuse, expire or attack.");
        var noAutosave = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", BindingFlags.Static | BindingFlags.NonPublic);
        var previous = noAutosave.GetValue(null);
        noAutosave.SetValue(null, true);
        try
        {
            var load = SceneManager.LoadSceneAsync("ProceduralGame");
            await Until(() => load.isDone && Find<GameSceneCompositionRoot>()?.IsReady == true);
            var waves = Find<EnemyWaveManager>();
            var clock = Find<DayNightCycleManager>();
            var advance = typeof(DayNightCycleManager).GetMethod("AdvanceToNextPhase", PrivateInstance);
            var resolve = typeof(EnemyWaveManager).GetMethod("ResolveTribute", PrivateInstance);
            Time.timeScale = 0;
            Check(waves.CaptureSaveState().RivalHostileMask == 1, "Only Wildfang should be hostile on day 1.");
            AssertPreviewRoster();
            if (scenario == "attack")
            {
                while (clock.CurrentDay < 2) advance.Invoke(clock, null);
                var swarm = Find<SwarmGameBridge>().Simulation;
                var entities = swarm.EntityManager;
                using (var query = entities.CreateEntityQuery(typeof(SwarmAgent)))
                using (var probes = query.ToEntityArray(Allocator.Temp))
                {
                    var mineCore = probes.ToArray().Single(entity =>
                    {
                        var agent = entities.GetComponentData<SwarmAgent>(entity);
                        return agent.OutpostId == 2 && agent.Order == OutpostOrder.Core;
                    });
                    ResumeSimulation();
                    swarm.QueueDamage(mineCore, 1);
                }
                await Until(() => swarm.PassiveOutpostMask == 0);
                Check(waves.CaptureSaveState().TributeOfferedDay == 0, "Early attack consumed tribute.");
                Time.timeScale = 0;
                while (clock.CurrentDay < 4) advance.Invoke(clock, null);
                Check(waves.CaptureSaveState().TributeOfferedDay == 0, "Early war replayed the tribute event.");
                return "PASS: day 2 hit started war and skipped day 4 tribute.";
            }

            advance.Invoke(clock, null);
            advance.Invoke(clock, null);
            Check(RaidCount(1) == 3 && RaidCount(2) == 0, "First night must send only the forest raid.");
            while (clock.CurrentDay < 4) advance.Invoke(clock, null);
            Check(waves.CaptureSaveState().TributeOfferedDay == 4, "Day 4 tribute did not appear.");
            if (scenario == "expire")
            {
                advance.Invoke(clock, null);
                Check(waves.CaptureSaveState().RivalHostileMask == 3, "Dusk should end the offer.");
                return "PASS: missed tribute started war at dusk.";
            }

            ResumeSimulation();
            var game = Find<GameManager>();
            int gold = game.Gold;
            bool pay = scenario == "pay";
            Check((bool)resolve.Invoke(waves, new object[] { pay }), "Tribute choice was rejected.");
            Check(!(bool)resolve.Invoke(waves, new object[] { pay }), "Tribute choice replayed.");
            Check(game.Gold == gold - (pay ? 50 : 0), "Tribute charged the wrong amount.");
            if (!pay)
            {
                Check(waves.CaptureSaveState().RivalHostileMask == 3, "Refusal should start war immediately.");
                return "PASS: refusal started war and preserved gold.";
            }

            var root = Find<GameSceneCompositionRoot>();
            var capture = root.SaveCapture;
            Time.timeScale = 0;
            Check(capture.RequestCapture(1), "Capture request failed.");
            await Until(() => !capture.IsPending && !capture.IsCapturing);
            Check(capture.LastSnapshot?.Wave.TruceUntilDay == 5, capture.LastError ?? "Truce missing from checkpoint.");
            var bytes = new SaveCodec(capture.Catalog).Encode(capture.LastSnapshot);
            Check(capture.RequestLoad(bytes), capture.LastError ?? "Load was rejected.");
            await Until(() => root == null && Find<GameSceneCompositionRoot>()?.IsReady == true);
            AssertPreviewRoster();
            waves = Find<EnemyWaveManager>();
            clock = Find<DayNightCycleManager>();
            Check(waves.CaptureSaveState().TruceUntilDay == 5 && Find<GameManager>().Gold == gold - 50,
                "Truce or wallet changed after restore.");
            ResumeSimulation();
            Check(!(bool)resolve.Invoke(waves, new object[] { true }), "Restored offer accepted a second payment.");
            Time.timeScale = 0;
            advance.Invoke(clock, null);
            advance.Invoke(clock, null);
            Check(RaidCount(2) == 0, "The truce did not stop the mine raid.");
            advance.Invoke(clock, null);
            Check(waves.CaptureSaveState().RivalHostileMask == 3, "The truce did not expire at dawn.");
            return "PASS: day 1 forest raid, day 4 tribute charged once, schema 6 truce restored, day 5 war.";
        }
        finally { noAutosave.SetValue(null, previous); }
    }

    static int RaidCount(int id) => Agents().Count(agent => agent.OutpostId == id && agent.Order == OutpostOrder.Raid);

    // The probe advances several phases in one frame, bypassing the normal dawn report dismissal.
    static void ResumeSimulation()
    {
        Find<SwarmGameBridge>().Simulation.Paused = false;
        Time.timeScale = 1;
    }

    static void AssertPreviewRoster()
    {
        var agents = Agents();
        Check(agents.Count(agent => agent.VisualId == 11 && agent.OutpostId == 1) == 1, "Expected one Bear.");
        Check(agents.Count(agent => agent.VisualId == 12 && agent.OutpostId == 2) == 1, "Expected one Troll.");
        Check(agents.Any(agent => agent.VisualId == 13 && agent.OutpostId == 2), "The mine needs Thieves.");
    }

    static SwarmAgent[] Agents()
    {
        var manager = Find<SwarmGameBridge>().Simulation.EntityManager;
        using var query = manager.CreateEntityQuery(typeof(SwarmAgent));
        using var agents = query.ToComponentDataArray<SwarmAgent>(Allocator.Temp);
        return agents.ToArray();
    }

    static async Task Until(Func<bool> ready)
    {
        float end = Time.realtimeSinceStartup + 20;
        while (!ready())
        {
            Check(Time.realtimeSinceStartup < end, "Unity scenario timed out.");
            await Task.Delay(25);
        }
    }

    static void Check(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }
}
