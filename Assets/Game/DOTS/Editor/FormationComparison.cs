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

public sealed class FormationComparison : EditorWindow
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

    Trace[,] traces;
    int scenario;
    float cursor;
    double last;
    bool running;

    [MenuItem("RTS/DOTS/Formation comparison")]
    static void Open() => GetWindow<FormationComparison>("Điều quân A/B").minSize = new Vector2(800, 420);

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        var data = new Trace[3, 2];
        var csv = new StringBuilder("layout,mode,tick,update_ms,arrived,searches,fields,direct\n");
        var summary = new StringBuilder("layout,mode,arrived,ticks,order_ms,replan_ms,p95_ms,searches,fields,direct\n");
        March(Map.Open, false, null);
        March(Map.Open, true, null);
        for (int s = 0; s < 3; s++)
        for (int order = 0; order < 2; order++)
        {
            int mode = (s + order) % 2;
            var t = data[s, mode] = March((Map)s, mode == 1, csv);
            summary.AppendLine(FormattableString.Invariant($"{(Map)s},{(mode == 1 ? "shared" : "astar")},{t.Arrived},{t.Ticks},{t.OrderMs:F6},{t.ReplanMs:F6},{t.P95:F6},{t.Searches},{t.Fields},{t.Direct}"));
        }
        var path = "Temp/Formation-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
        Directory.CreateDirectory(path);
        File.WriteAllText(path + "/ticks.csv", csv.ToString());
        File.WriteAllText(path + "/summary.csv", summary.ToString());
        Open();
        var view = GetWindow<FormationComparison>();
        view.traces = data;
        view.Restart();
        return path + "\n" + summary;
    }

    int End => Math.Max(traces[scenario, 0].Ticks, traces[scenario, 1].Ticks);

    void Restart()
    {
        cursor = 0;
        last = EditorApplication.timeSinceStartup;
        running = true;
        Repaint();
    }

    void Update()
    {
        if (!running || traces == null) return;
        double now = EditorApplication.timeSinceStartup;
        cursor = Mathf.Min(End, cursor + (float)(now - last) * Hz);
        last = now;
        if (cursor >= End) running = false;
        Repaint();
    }

    void OnGUI()
    {
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("Đo cả 3 bản đồ và xuất CSV"))
            {
                UnityEngine.Debug.Log(Run());
                GUIUtility.ExitGUI();
            }
        if (traces == null) return;
        int selected = GUILayout.Toolbar(scenario, Names);
        if (scenario != selected) { scenario = selected; Restart(); GUIUtility.ExitGUI(); }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(running ? "Dừng" : "Phát", GUILayout.Width(75)))
        {
            if (cursor >= End) Restart();
            else { running = !running; last = EditorApplication.timeSinceStartup; }
        }
        if (GUILayout.Button("Từ đầu", GUILayout.Width(75))) Restart();
        EditorGUI.BeginChangeCheck();
        cursor = GUILayout.HorizontalSlider(cursor, 0, End);
        if (EditorGUI.EndChangeCheck()) running = false;
        GUILayout.Label($"{cursor / Hz:F2} s", GUILayout.Width(70));
        GUILayout.EndHorizontal();
        var grid = Grid((Map)scenario, (int)cursor);
        GUILayout.BeginHorizontal();
        for (int m = 0; m < 2; m++)
        {
            var t = traces[scenario, m];
            GUILayout.BeginVertical(GUILayout.Width(position.width / 2 - 6));
            GUILayout.Label(m == 0 ? "A* riêng" : "Trường chung + A* dự phòng", EditorStyles.boldLabel);
            var area = GUILayoutUtility.GetRect(1, Mathf.Min(position.width / 4 - 6, position.height - 210), GUILayout.ExpandWidth(true));
            float k = Mathf.Min(area.width / 64, area.height / 32);
            area.x += (area.width - k * 64) / 2;
            area.width = k * 64;
            Rect Cell(float x, float y, float d) => new(area.x + (x - d/2)*k, area.y + (32-y-d/2)*k, d*k, d*k);
            EditorGUI.DrawRect(area, new Color(.09f,.17f,.19f));
            for (int j = 0; j < grid.Length; j++)
                if (grid[j] == 0) EditorGUI.DrawRect(Cell(j%64+.5f, j/64+.5f, 1), Color.gray);
            var frame = t.Frames[Math.Min((int)cursor, t.Ticks)];
            for (int i = 0; i < N; i++)
            {
                var goal = Slot(i, 55);
                EditorGUI.DrawRect(Cell(goal.x, goal.y, .9f), new Color(.26f,.55f,.38f));
                EditorGUI.DrawRect(Cell(frame[i].x, frame[i].y, .7f), m == 0 ? Color.yellow : Color.cyan);
            }
            GUILayout.Label($"Kết quả   {t.Arrived}/{N} đến đích trong {(float)t.Ticks/Hz:F2} s");
            GUILayout.Label($"A*   {t.Searches}     Trường   {t.Fields}     Đi theo trường   {t.Direct}");
            GUILayout.Label($"Tick nhận lệnh   {t.OrderMs:F3} ms     P95 toàn lượt   {t.P95:F3} ms");
            if (scenario == 2) GUILayout.Label($"Tick đổi đường   {t.ReplanMs:F3} ms");
            GUILayout.EndVertical();
        }
        GUILayout.EndHorizontal();
        GUILayout.Label("Đo GameplaySimulationSystem.Update trong Editor. Ô xanh lá là đích, ô xám bị chặn.");
    }
}
