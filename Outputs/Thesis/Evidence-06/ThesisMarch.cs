using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Diagnostics;
using RTS.DOTS;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

public static class ThesisMarch
{
    const int N = 16, Hz = 30, CloseTick = 90;
    enum Map { Open, Bridge, Block }
    static readonly string[] Names = { "Đồng trống", "Cầu hẹp", "Chặn sau 3 giây" };
    sealed class Trace
    {
        public readonly List<float2[]> Frames = new();
        public int Arrived, Searches, Fields, Direct;
        public double OrderMs, ReplanMs, P95;
        public int Ticks => Frames.Count - 1;
    }

    static byte[] Grid(Map map, int tick)
    {
        var grid = new byte[64 * 32];
        Array.Fill(grid, (byte)1);
        for (int y = 0; y < 32; y++)
        for (int x = 30; x <= 33; x++)
            if ((map == Map.Bridge && (y < 15 || y > 16)) ||
                (map == Map.Block && tick >= CloseTick && y < 26))
                grid[y * 64 + x] = 0;
        return grid;
    }

    static float2 Slot(int i, int x) => new(x + i % 4 + .5f, 14.5f + i / 4);

    static Trace March(Map map, bool shared, StringBuilder csv)
    {
        using var world = new World("Formation comparison");
        var combat = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
        var sim = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
        sim.BenchmarkNoField = !shared;
        var size = new int2(64, 32);
        var grid = Grid(map, 0);
        combat.ConfigureGrid(0, size, 1, grid);
        sim.ConfigureGrid(0, size, 1, grid);
        var t = new Trace();
        var units = new Entity[N];
        var start = new float2[N];
        t.Frames.Add(start);
        for (int i = 0; i < N; i++)
        {
            start[i] = Slot(i, 4);
            units[i] = combat.CreateActorBody(i + 1, start[i], .2f, 100, 0);
            sim.AttachActor(units[i], new GameplayActor { Kind = GameplayKind.Soldier, Speed = 6 });
        }
        // Initialize system queries and spatial buffers before timing the move command.
        world.SetTime(new TimeData(0, 1f / Hz));
        sim.Update();
        for (int i = 0; i < N; i++)
            sim.SetDestination(units[i], Slot(i, 55), true);
        var times = new List<double>();
        var em = world.EntityManager;
        for (int tick = 1; tick <= 25 * Hz; tick++)
        {
            bool changed = map == Map.Block && tick == CloseTick;
            if (changed)
            {
                grid = Grid(map, tick);
                combat.ConfigureGrid(0, size, 1, grid);
                sim.ConfigureGrid(0, size, 1, grid);
            }
            world.SetTime(new TimeData((double)tick / Hz, 1f / Hz));
            long before = Stopwatch.GetTimestamp();
            sim.Update();
            double ms = (Stopwatch.GetTimestamp() - before) * 1000.0 / Stopwatch.Frequency;
            times.Add(ms);
            if (tick == 1) t.OrderMs = ms;
            if (changed) t.ReplanMs = ms;
            var stats = sim.LastPathStats;
            t.Fields += stats.Fields;
            t.Searches += stats.Searches;
            t.Direct += stats.Direct;
            var frame = new float2[N];
            t.Frames.Add(frame);
            t.Arrived = 0;
            for (int i = 0; i < N; i++)
            {
                var pos = em.GetComponentData<CombatBody>(units[i]).Position;
                frame[i] = pos;
                if (!math.all(math.isfinite(pos)) || math.any(pos < 0) || math.any(pos >= new float2(64,32)) ||
                    grid[(int)pos.y * 64 + (int)pos.x] == 0)
                    throw new InvalidOperationException($"{map} shared={shared} tick {tick} unit {i} invalid position {pos}");
                if (em.GetComponentData<GameplayActor>(units[i]).Moving == 0 && math.distance(pos, Slot(i, 55)) < .2f)
                    t.Arrived++;
            }
            csv?.AppendLine(FormattableString.Invariant($"{map},{(shared ? "shared" : "astar")},{tick},{ms:F6},{t.Arrived},{stats.Searches},{stats.Fields},{stats.Direct}"));
            if (t.Arrived == N) break;
        }
        times.Sort();
        t.P95 = times[(int)Math.Ceiling(.95 * times.Count) - 1];
        return t;
    }

    // Run via Unity MCP in Edit Mode. Each pair uses independent ECS worlds.
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only");
        var rows = new StringBuilder("pair,order,layout,mode,arrived,ticks,order_ms,replan_ms,p95_ms,searches,fields,direct\n");
        for (int pair = -2; pair < 20; pair++)
        for (int k = 0; k < 3; k++)
        {
            Map map = (Map)((k + pair + 3) % 3);
            for (int order = 0; order <= 1; order++)
            {
                bool shared = ((pair + order) & 1) != 0;
                var t = March(map, shared, null);
                if (pair >= 0)
                    rows.AppendLine(FormattableString.Invariant($"{pair},{order},{map},{(shared ? "shared" : "stamp")},{t.Arrived},{t.Ticks},{t.OrderMs:F6},{t.ReplanMs:F6},{t.P95:F6},{t.Searches},{t.Fields},{t.Direct}"));
            }
        }
        var file = "Temp/ThesisMarch-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".csv";
        File.WriteAllText(file, rows.ToString());
        return file;
    }
}
