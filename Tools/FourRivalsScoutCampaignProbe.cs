// Unity MCP csharp-exec. Run in Play Mode with campaign enabled in ProceduralGame.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using RTS.DOTS;
using RTS.SaveLoad;
using Unity.Collections;
using Unity.Entities;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FourRivalsScoutCampaignProbe
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();

    public static async Task<string> Run(int seed)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode.");
        const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic;
        var suppress = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", staticFlags);
        var seedOverride = typeof(ProceduralMapAuthoring).GetProperty("BenchmarkSeedOverride", staticFlags);
        object previousSuppression = suppress.GetValue(null), previousSeed = seedOverride.GetValue(null);
        suppress.SetValue(null, true);
        seedOverride.SetValue(null, seed);
        try
        {
            var load = SceneManager.LoadSceneAsync("ProceduralGame");
            float deadline = Time.realtimeSinceStartup + 30;
            while (!load.isDone || Find<GameSceneCompositionRoot>()?.IsReady != true)
            {
                if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Campaign startup.");
                await Task.Delay(30);
            }

            var waves = Find<EnemyWaveManager>();
            var root = Find<GameSceneCompositionRoot>();
            var clock = Find<DayNightCycleManager>();
            var swarm = Find<SwarmGameBridge>().Simulation;
            if (!waves.CaptureSaveState().RivalCampaign) throw new InvalidOperationException("Campaign required.");
            var expectedVisuals = new[] { "Spider", "Thief", "PaddleFish", "Skull" }
                .Select(name => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/Units/{name}.prefab")
                    .GetComponent<EnemyUnit>().DotsVisualId).ToArray();
            var advance = typeof(DayNightCycleManager).GetMethod("AdvanceToNextPhase", BindingFlags.Instance | BindingFlags.NonPublic);
            var dispatched = new HashSet<int>();
            var reported = new HashSet<int>();
            var marched = new Dictionary<int, int>();
            var troopCounts = new Dictionary<int, int>();
            const int lastArrivalDay = 15;
            while (clock.CurrentDay < lastArrivalDay) advance.Invoke(clock, null);
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var pending = typeof(EnemyWaveManager).GetProperty("PendingRivalArrival", instance);
            var answer = typeof(EnemyWaveManager).GetMethod("ResolveRivalArrival", instance);
            while (pending.GetValue(waves) is int id && id > 0)
                if (!(bool)answer.Invoke(waves, new object[] { id, false }))
                    throw new InvalidOperationException($"Cannot start war with rival {id}.");
            while (GameObject.Find("Rival arrival"))
            {
                if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Rival introduction did not close.");
                await Task.Delay(25);
            }
            Find<GameFlowMenu>().Resume();
            swarm.Paused = false;
            Time.timeScale = 5;
            deadline = Time.realtimeSinceStartup + 75;
            while (clock.SavePhaseElapsed < 105 && clock.CurrentDay == lastArrivalDay)
            {
                var save = waves.CaptureSaveState();
                foreach (var intel in save.RivalScouting)
                    if (intel.ObservedAt > 0) reported.Add(intel.RivalId);
                using (var query = swarm.EntityManager.CreateEntityQuery(typeof(SwarmAgent)))
                using (var agents = query.ToComponentDataArray<SwarmAgent>(Allocator.Temp))
                {
                    troopCounts.Clear();
                    foreach (var agent in agents)
                    {
                        if (agent.Order == OutpostOrder.Scout)
                        {
                            if (agent.VisualId != expectedVisuals[agent.OutpostId - 1])
                                throw new InvalidOperationException($"Rival {agent.OutpostId} sent the wrong scout.");
                            dispatched.Add(agent.OutpostId);
                        }
                        if (agent.Order == OutpostOrder.Ambush)
                        {
                            troopCounts.TryGetValue(agent.OutpostId, out int count);
                            troopCounts[agent.OutpostId] = count + 1;
                        }
                    }
                    foreach (var entry in troopCounts)
                        if (!marched.TryGetValue(entry.Key, out int count) || count < entry.Value)
                            marched[entry.Key] = entry.Value;
                }
                if (marched.Count == 4) break;
                if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Scout observation window.");
                await Task.Delay(50);
            }
            if (dispatched.Count != 4 || reported.Count != 4 || marched.Count != 4)
                throw new InvalidOperationException($"Scout dispatch {Ids(dispatched)}; report {Ids(reported)}; march {Ids(marched.Keys)}.");

            Time.timeScale = 0;
            var capture = root.SaveCapture;
            if (!capture.RequestCapture(1)) throw new InvalidOperationException("Campaign capture rejected.");
            deadline = Time.realtimeSinceStartup + 20;
            while (capture.IsPending || capture.IsCapturing)
            {
                if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Campaign capture.");
                await Task.Delay(35);
            }
            var checkpoint = capture.LastSnapshot;
            if (checkpoint == null) throw new InvalidOperationException(capture.LastError ?? "No checkpoint.");
            var active = ActiveMissions(checkpoint.Wave);
            if (active.Length < 2) throw new InvalidOperationException("Expected at least two simultaneous ambushes at capture.");
            if (!capture.RequestLoad(new SaveCodec(capture.Catalog).Encode(checkpoint)))
                throw new InvalidOperationException(capture.LastError ?? "Campaign load rejected.");
            deadline = Time.realtimeSinceStartup + 20;
            while (root != null || Find<GameSceneCompositionRoot>()?.IsReady != true)
            {
                if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Campaign restore.");
                await Task.Delay(35);
            }
            var restored = Find<EnemyWaveManager>().CaptureSaveState();
            if (!MatchLoadBootstrap.LastLoadSucceeded || !active.SequenceEqual(ActiveMissions(restored)))
                throw new InvalidOperationException(MatchLoadBootstrap.LastError ?? "An active rival ambush changed after loading.");
            return $"PASS seed {seed}: four physical scouts reported, marches "
                + string.Join(", ", marched.OrderBy(entry => entry.Key).Select(entry => $"{entry.Key}={entry.Value}"))
                + $"; {active.Length} active ambushes preserved after load.";
        }
        finally
        {
            Time.timeScale = 0;
            suppress.SetValue(null, previousSuppression);
            seedOverride.SetValue(null, previousSeed);
        }
    }

    static string Ids(IEnumerable<int> ids) => string.Join(",", ids.OrderBy(id => id));

    static (int RivalId, int Committed, float EndsAt)[] ActiveMissions(WaveSaveData wave) => wave.RivalAmbushes
        .Where(mission => mission.Committed > 0).OrderBy(mission => mission.RivalId)
        .Select(mission => (mission.RivalId, mission.Committed, mission.EndsAt)).ToArray();
}
