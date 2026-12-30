using System;
using System.IO;
using System.Text;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using RTS.DOTS;

// Unity MCP csharp-exec, full class MarchNav.Run, outside Play Mode.
// Check physical arrival in an isolated gameplay world.
public static class MarchNav
{
    public static string Run()
    {
        const int count = 16;
        using var world = new World("Formation movement");
        var combat = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
        var sim = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
        var map = new byte[128 * 128];
        Array.Fill(map, (byte)1);
        for (int y = 0; y < 94; y++) map[64 + 128*y] = 0;
        combat.ConfigureGrid(0, new int2(128), 1, map);
        sim.ConfigureGrid(0, new int2(128), 1, map);
        var units = new Entity[count];
        var goals = new float2[count];
        for (int i = 0; i < count; i++)
        {
            units[i] = combat.CreateActorBody(i+1, new float2(14.5f+i%4,14.5f+i/4), .2f, 100, 0);
            sim.AttachActor(units[i], new GameplayActor { Kind = GameplayKind.Soldier, Speed = 6 });
            goals[i] = new float2(109.5f+i%4,19.5f+i/4);
            sim.SetDestination(units[i], goals[i], true);
        }
        var csv = new StringBuilder("tick,idle,arrived,max_distance,fields_total,astar_total\n");
        int fields = 0, searches = 0;
        for (int tick = 1; tick <= 3800; tick++)
        {
            world.SetTime(new TimeData(tick / 60.0, 1f / 60));
            sim.Update();
            fields += sim.LastPathStats.Fields;
            searches += sim.LastPathStats.Searches;
            int idle = 0, arrived = 0;
            float max = 0;
            for (int i = 0; i < count; i++)
            {
                var actor = world.EntityManager.GetComponentData<GameplayActor>(units[i]);
                var pos = world.EntityManager.GetComponentData<CombatBody>(units[i]).Position;
                if (math.any(pos < 0) || math.any(pos >= 128) || map[(int)pos.x+128*(int)pos.y] == 0)
                    throw new Exception("Blocked cell");
                float d = math.distance(pos,goals[i]);
                if (actor.Moving == 0) idle++;
                if (d < .2f) arrived++;
                max = math.max(max,d);
            }
            if (tick % 60 == 0 || idle == count)
                csv.AppendLine(FormattableString.Invariant($"{tick},{idle},{arrived},{max:F5},{fields},{searches}"));
            if (idle != count || arrived != count) continue;
            var file = "Temp/Nav-march-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".csv";
            File.WriteAllText(file,csv.ToString());
            return file + " tick=" + tick;
        }
        throw new Exception("Formation did not arrive");
    }
}
