using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using RTS.DOTS;

// Unity MCP csharp-exec, full class NavBench.Run, outside Play Mode.
// Output is a new folder under Temp. Never writes to an active game world.
public static class NavBench
{
    static readonly string[] Modes = { "reset", "stamp", "shared" };
    static readonly int[,] Orders = { {0,1,2}, {1,2,0}, {2,0,1}, {2,1,0}, {1,0,2}, {0,2,1} };

    public static string Run()
    {
        var csv = new StringBuilder(150000);
        csv.AppendLine("scenario,units,round,order,mode,elapsed_ticks,ms,searches,fields,guided,direct,steps_sum,max_extra,allocated_main_bytes");
        var info = new StringBuilder();
        info.AppendLine("UTC " + DateTime.UtcNow.ToString("O"));
        info.AppendLine("Unity " + UnityEngine.Application.unityVersion + " target " + UnityEditor.EditorUserBuildSettings.activeBuildTarget);
        info.AppendLine(UnityEngine.SystemInfo.operatingSystem);
        info.AppendLine(UnityEngine.SystemInfo.processorType + " logical=" + UnityEngine.SystemInfo.processorCount +
            " RAM_MB=" + UnityEngine.SystemInfo.systemMemorySize + " GPU=" + UnityEngine.SystemInfo.graphicsDeviceName);
        info.AppendLine("BurstEnabled=" + Unity.Burst.BurstCompiler.IsEnabled + " StopwatchFrequency=" + Stopwatch.Frequency +
            " jobWorkers=" + Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount);
        foreach (var scenario in new[] { "short", "open", "wall", "split" })
        foreach (int count in new[] { 1, 4, 16 })
        {
            if (scenario == "split" && count != 16) continue;
            Measure(scenario, count, csv);
        }
        var folder = "Temp/Nav-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(folder);
        File.WriteAllText(folder + "/timings.csv",csv.ToString());
        File.WriteAllText(folder + "/environment.txt",info.ToString());
        return folder + "\n" + info;
    }

    static void Measure(string scenario, int count, StringBuilder csv)
    {
        using var world = new World("Navigation benchmark");
        var combat = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
        var sim = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
        var map = new byte[128 * 128];
        Array.Fill(map, (byte)1);
        if (scenario == "wall")
            for (int y = 0; y < 94; y++) map[64 + 128 * y] = 0;
        if (scenario == "split")
            for (int y = 0; y < 32; y++) map[111 + 128 * y] = 0;
        combat.ConfigureGrid(0, new int2(128), 1, map);
        sim.ConfigureGrid(0, new int2(128), 1, map);
        var units = new Entity[count];
        var goals = new float2[count];
        for (int i = 0; i < count; i++)
        {
            units[i] = combat.CreateActorBody(i + 1, new float2(14.5f + i % 4, 14.5f + i / 4), .2f, 100, 0);
            sim.AttachActor(units[i], new GameplayActor { Kind = GameplayKind.Soldier, Speed = 4 });
            int gx = scenario == "short" ? 22 : 109;
            goals[i] = new float2(gx + i % 4 + (scenario == "split" && i % 4 >= 2 ? 1 : 0) + .5f, 19.5f + i / 4);
        }
        int tick = 0;
        for (int round = -6; round < 30; round++)
        for (int order = 0; order < 3; order++)
        {
            int mode = Orders[(round+6)%6, order];
            sim.BenchmarkFullReset = mode == 0;
            sim.BenchmarkNoField = mode == 1;
            for (int i = 0; i < count; i++)
            {
                sim.Stop(units[i]);
                sim.SetDestination(units[i], goals[i], true);
            }
            world.SetTime(new TimeData(++tick / 60.0, 1f / 60));
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            sim.Update();
            long elapsed = Stopwatch.GetTimestamp() - start;
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            var stats = sim.LastPathStats;
            int maxExtra = 0, sum = 0;
            for (int i = 0; i < count; i++)
            {
                var path = world.EntityManager.GetBuffer<GameplayWaypoint>(units[i]);
                bool detour = scenario == "wall" || (scenario == "split" && i % 4 >= 2);
                int wallTop = scenario == "wall" ? 94 : 32;
                int shortest = (int)goals[i].x - 14 - i % 4 + 5 + (detour ? 2 * (wallTop - 19 - i / 4) : 0);
                int extra = path.Length - 1 - shortest;
                if (extra < 0 || extra > shortest / 20 || !math.all(path[path.Length-1].Position == goals[i]))
                    throw new Exception("Incorrect route: " + scenario + " " + i + " " + extra);
                sum += path.Length - 1;
                maxExtra = Math.Max(maxExtra, extra);
            }
            if (round < 0) continue;
            double ms = 1000.0 * elapsed / Stopwatch.Frequency;
            csv.AppendLine(FormattableString.Invariant($"{scenario},{count},{round},{order},{Modes[mode]},{elapsed},{ms:F6},{stats.Searches},{stats.Fields},{stats.Guided},{stats.Direct},{sum},{maxExtra},{allocated}"));
        }
    }
}
