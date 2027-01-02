using System;
using System.IO;
using System.Text;
using Unity.Entities;
using Unity.Core;
using Unity.Mathematics;
using RTS.DOTS;

// Independent four-way BFS reference. Run in Unity MCP outside Play Mode.
public static class CheckNav
{
    public static string Run()
    {
        using var world = new World("Random navigation validation");
        var combat = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
        var sim = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
        var rng = new System.Random(20270102);
        var map = new byte[1024];
        var units = new Entity[16];
        for (int i = 0; i < 16; i++)
        {
            units[i] = combat.CreateActorBody(i+1, new float2(2.5f+i%4,3.5f+i/4), .2f, 100, 0);
            sim.AttachActor(units[i], new GameplayActor { Kind = GameplayKind.Soldier, Speed = 4 });
        }
        var csv = new StringBuilder("map,barrier,unit,reference_steps,actual_steps,reached,direct_in_batch,fields\n");
        int reached = 0, direct = 0, blocked = 0, longer = 0;
        var costs = new int[1024];
        var queue = new int[1024];
        int[] offsets = { -1, 1, -32, 32 };
        for (int n = 0; n < 200; n++)
        {
            for (int i = 0; i < 1024; i++) map[i] = (byte)(rng.NextDouble() < .24 ? 0 : 1);
            for (int i = 0; i < 16; i++)
            {
                map[2+i%4+32*(3+i/4)] = 1;
                map[25+i%4+32*(23+i/4)] = 1;
            }
            if (n >= 170) for (int y = 0; y < 32; y++) map[16+32*y] = 0;
            combat.ConfigureGrid(0, new int2(32), 1, map);
            sim.ConfigureGrid(0, new int2(32), 1, map);
            for (int i = 0; i < 16; i++)
            {
                sim.Stop(units[i]);
                sim.SetDestination(units[i], new float2(25.5f+i%4,23.5f+i/4), true);
            }
            world.SetTime(new TimeData((n+1)/60.0,1f/60));
            sim.Update();
            var stats = sim.LastPathStats;
            direct += stats.Direct;
            for (int i = 0; i < 16; i++)
            {
                int first = 2+i%4+32*(3+i/4), last = 25+i%4+32*(23+i/4);
                Array.Fill(costs,-1);
                costs[first] = 0;
                queue[0] = first;
                int tail = 1;
                for (int h = 0; h < tail; h++)
                {
                    int cur = queue[h];
                    foreach (int delta in offsets)
                    {
                        int k = cur + delta;
                        if (k < 0 || k >= 1024 || Math.Abs(k%32-cur%32) > 1 || map[k] == 0 || costs[k] >= 0) continue;
                        costs[k] = costs[cur]+1;
                        queue[tail++] = k;
                    }
                }
                var path = world.EntityManager.GetBuffer<GameplayWaypoint>(units[i]);
                int prev = first, steps = 0;
                for (int j = 0; j < path.Length; j++)
                {
                    var p = path[j].Position;
                    if (math.any(p < 0) || math.any(p >= 32)) throw new Exception("Outside grid");
                    int k = (int)p.x+32*(int)p.y;
                    int distance = Math.Abs(k%32-prev%32)+Math.Abs(k/32-prev/32);
                    if (map[k] == 0 || distance > 1) throw new Exception("Invalid waypoint");
                    steps += distance;
                    prev = k;
                }
                csv.AppendLine($"{n},{n>=170},{i},{costs[last]},{steps},{prev==last},{stats.Direct},{stats.Fields}");
                if (costs[last] < 0)
                {
                    if (prev == last) throw new Exception("Unreachable goal");
                    blocked++;
                    continue;
                }
                if (prev != last || steps < costs[last] || steps > costs[last]+costs[last]/20)
                    throw new Exception($"Bad route map={n} unit={i} shortest={costs[last]} actual={steps}");
                if (steps > costs[last]) longer++;
                reached++;
            }
        }
        var file = "Temp/Nav-verify-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".csv";
        File.WriteAllText(file,csv.ToString());
        return $"{file} reached={reached} blocked={blocked} direct={direct} longer={longer}";
    }
}
