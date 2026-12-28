// Unity MCP csharp-exec, class FourRivalsBaseline, method Run.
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

public static class FourRivalsBaseline
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();

    public static async Task<string> Run(int seed, int expectedOutposts = 4, bool fresh = true)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic;
        var seedOverride = typeof(ProceduralMapAuthoring).GetProperty("BenchmarkSeedOverride", staticFlags);
        var suppressAutosave = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", staticFlags);
        var previousSeed = seedOverride.GetValue(null);
        var previousAutosave = suppressAutosave.GetValue(null);
        var previousTimeScale = Time.timeScale;
        try
        {
            seedOverride.SetValue(null, seed);
            suppressAutosave.SetValue(null, true);
            if (fresh)
            {
                var load = SceneManager.LoadSceneAsync("ProceduralGame");
                await Until(() => load.isDone && Find<GameSceneCompositionRoot>()?.IsReady == true);
            }
            else await Until(() => Find<GameSceneCompositionRoot>()?.IsReady == true);
            Time.timeScale = 0;
            var root = Find<GameSceneCompositionRoot>();
            var clock = Find<DayNightCycleManager>();
            var advance = typeof(DayNightCycleManager).GetMethod("AdvanceToNextPhase", BindingFlags.Instance | BindingFlags.NonPublic);
            var start = Roster();
            advance.Invoke(clock, null);
            var dusk = Roster();
            advance.Invoke(clock, null);
            var night = Roster();
            var capture = root.SaveCapture;
            Require(capture.RequestCapture(1), capture.LastError ?? "Capture not accepted.");
            await Until(() => !capture.IsPending && !capture.IsCapturing);
            var snapshot = capture.LastSnapshot;
            Require(snapshot != null, capture.LastError ?? "Snapshot missing.");
            Require(snapshot.Map.Seed == seed && snapshot.Wave.OutpostCount == expectedOutposts, "Wrong seed or mode.");
            var bytes = new SaveCodec(capture.Catalog).Encode(snapshot);
            var hall = Find<TownHall>().CurrentHealth;
            Require(capture.RequestLoad(bytes), capture.LastError ?? "Load not accepted.");
            await Until(() => root == null && Find<GameSceneCompositionRoot>()?.IsReady == true);
            var restoredClock = Find<DayNightCycleManager>();
            var gameplay = Find<SwarmGameBridge>().Gameplay;
            Require(clock == null && restoredClock.CurrentDay == snapshot.Clock.Day
                && restoredClock.CurrentPhase == DayNightPhase.Night, "Clock changed on restore.");
            Require(gameplay.OutpostCount == expectedOutposts && gameplay.RemainingOutposts == expectedOutposts
                && gameplay.Outcome == MatchOutcome.Running, "Match state changed on restore.");
            Require(night == Roster() && hall == Find<TownHall>().CurrentHealth, "Roster or Hall HP changed on restore.");
            return $"seed={seed} day=1 {start} | dusk {dusk} | night {night} | hall={hall} schema={snapshot.SchemaVersion} bytes={bytes.Length} restored=PASS";
        }
        finally
        {
            seedOverride.SetValue(null, previousSeed);
            suppressAutosave.SetValue(null, previousAutosave);
            Time.timeScale = previousTimeScale;
        }
    }

    static string Roster()
    {
        var manager = Find<SwarmGameBridge>().Simulation.EntityManager;
        using var query = manager.CreateEntityQuery(typeof(SwarmAgent), typeof(CombatBody));
        using var agents = query.ToComponentDataArray<SwarmAgent>(Allocator.Temp);
        return string.Join(" ", agents.ToArray().GroupBy(a => a.Order).OrderBy(g => g.Key)
            .Select(g => $"{g.Key}={g.Count()}"));
    }

    static async Task Until(Func<bool> ready)
    {
        var deadline = Time.realtimeSinceStartup + 20f;
        while (!ready())
        {
            Require(Time.realtimeSinceStartup < deadline, "Scene or snapshot timed out.");
            await Task.Delay(25);
        }
    }

    static void Require(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }
}
