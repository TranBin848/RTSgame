// Run via Unity MCP csharp-exec inside a campaign Play session.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FourRivalsPerformanceProbe
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();

    public static async Task<string> Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter campaign Play Mode first.");
        var load = SceneManager.LoadSceneAsync("ProceduralGame");
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!load.isDone || Find<GameSceneCompositionRoot>()?.IsReady != true)
        {
            if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Campaign loading timed out.");
            await Task.Delay(30);
        }

        var waves = Find<EnemyWaveManager>();
        if (!waves.CaptureSaveState().RivalCampaign) throw new InvalidOperationException("Expected Four Rivals Campaign.");
        var clock = Find<DayNightCycleManager>();
        var swarm = Find<SwarmGameBridge>().Simulation;
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
        var resolve = typeof(EnemyWaveManager).GetMethod("ResolveRivalArrival", instance);
        if ((waves.CaptureSaveState().RivalHostileMask & 1) == 0
            && !(bool)resolve.Invoke(waves, new object[] { 1, false }))
            throw new InvalidOperationException("Cannot start war with Wildfang.");
        while (GameObject.Find("Rival arrival"))
        {
            if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Wildfang introduction did not close.");
            await Task.Delay(25);
        }
        var advance = typeof(DayNightCycleManager).GetMethod("AdvanceToNextPhase", BindingFlags.Instance | BindingFlags.NonPublic);
        advance.Invoke(clock, null);
        advance.Invoke(clock, null);
        swarm.Paused = false;
        Time.timeScale = 1;
        await Task.Delay(1500);

        var frames = new List<double>();
        using var dots = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "RTS.DOTS.Tick", 1024);
        int lastFrame = -1;
        float end = Time.realtimeSinceStartup + 8;
        while (Time.realtimeSinceStartup < end)
        {
            if (Time.frameCount != lastFrame)
            {
                lastFrame = Time.frameCount;
                frames.Add(Time.unscaledDeltaTime * 1000d);
            }
            await Task.Delay(1);
        }
        if (frames.Count == 0) throw new InvalidOperationException("No frame samples.");
        double P(double[] xs, double p) => xs[(int)Math.Round((xs.Length - 1) * p)];
        var sorted = frames.OrderBy(x => x).ToArray();
        var cpu = dots.Valid ? dots.ToArray().Where(x => x.Count > 0).Select(x => x.Value / 1e6).OrderBy(x => x).ToArray() : Array.Empty<double>();
        var timing = cpu.Length == 0 ? "RTS.DOTS.Tick unavailable" : $"RTS.DOTS.Tick p50={P(cpu,.5):F2}ms p95={P(cpu,.95):F2}ms n={cpu.Length}";
        return $"Editor seed {Find<ProceduralMapAuthoring>().GeneratedMap.Seed}, {Screen.width}x{Screen.height}, " +
            $"day {clock.CurrentDay} {clock.CurrentPhase}, agents={swarm.AgentCount}, n={sorted.Length}, frame p50={P(sorted,.5):F2}ms p95={P(sorted,.95):F2}ms, {timing}";
    }
}
