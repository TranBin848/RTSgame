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

    public static async Task<string> Run(bool strongholdFirst, int seed = 1)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter campaign Play Mode first.");
        var suppress = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", BindingFlags.Static | BindingFlags.NonPublic);
        var seedOverride = typeof(ProceduralMapAuthoring).GetProperty("BenchmarkSeedOverride", BindingFlags.Static | BindingFlags.NonPublic);
        var previous = suppress.GetValue(null);
        var previousSeed = seedOverride.GetValue(null);
        suppress.SetValue(null, true);
        seedOverride.SetValue(null, seed);
        try
        {
            var load = SceneManager.LoadSceneAsync("ProceduralGame");
            await Until(() => load.isDone && Find<GameSceneCompositionRoot>()?.IsReady == true, "Campaign startup");
            var waves = Find<EnemyWaveManager>();
            var clock = Find<DayNightCycleManager>();
            var root = Find<GameSceneCompositionRoot>();
            var swarm = Find<SwarmGameBridge>().Simulation;
            Check(Find<ProceduralMapAuthoring>().GeneratedMap.Seed == seed, "Unexpected generated seed.");
            Check(waves.CaptureSaveState().RivalCampaign && waves.CampCount == 4, "Expected four rival camps.");
            AnswerDueArrivals(waves);
            Check(waves.CaptureSaveState().RivalHostileMask == 1, "Only Wildfang should be hostile on Day 1.");
            await Until(() => !GameObject.Find("Rival arrival"), "Exit Wildfang introduction");
            CheckDayLabel(1);
            Check(Find<SwarmGameBridge>().Gameplay.StrongholdSupplyProtected, "The stronghold shrine should protect its core.");
            Check(waves.CaptureSaveState().RivalSupplies.Length == 4, "Each rival needs its own budget.");
            foreach (int visual in new[] { 11, 12, 18, 10 })
                Check(Agents().Count(a => a.Order != OutpostOrder.Core && a.VisualId == visual) == 1, $"Missing leader {visual}.");

            var neutralShrine = CampObject(swarm, 4, OutpostOrder.Supply);
            swarm.Paused = false;
            Time.timeScale = 1;
            Check(swarm.TryGetBody(neutralShrine, out var shrineBefore), "Missing neutral Relic Shrine.");
            long neutralTick = swarm.TickCount;
            swarm.QueueDamage(neutralShrine, 100000);
            await Until(() => swarm.TickCount > neutralTick + 1, "Neutral Shrine immunity");
            Check(swarm.TryGetBody(neutralShrine, out var shrineAfter) && shrineAfter.Health == shrineBefore.Health,
                "Ashen Crown allowed early damage before its arrival.");

            int[] order = strongholdFirst ? new[] { 4, 3, 1, 2 } : new[] { 1, 2, 3, 4 };
            var advance = typeof(DayNightCycleManager).GetMethod("AdvanceToNextPhase", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var arrival in new[] { (Day: 5, Mask: 3), (Day: 10, Mask: 7), (Day: 15, Mask: 15) })
            {
                while (clock.CurrentDay < arrival.Day) advance.Invoke(clock, null);
                AnswerDueArrivals(waves);
                Check(waves.CaptureSaveState().RivalHostileMask == arrival.Mask, $"Wrong arrivals on Day {arrival.Day}.");
                CheckDayLabel(arrival.Day);
            }
            Check(Agents().Any(agent => agent.OutpostId == 4 && agent.Order == OutpostOrder.Raid),
                "Ashen Crown did not send its opening raid.");
            Check(swarm.TryGetBody(CampObject(swarm, 4, OutpostOrder.Core), out var initialKeep), "Missing Ashen Crown keep.");
            for (int i = 0; i < order.Length; i++)
            {
                swarm = Find<SwarmGameBridge>().Simulation;
                swarm.Paused = false;
                Time.timeScale = 1;
                int id = order[i];
                if (id == 4)
                {
                    var core = CampObject(swarm, id, OutpostOrder.Core);
                    int hits = swarm.TotalHits;
                    long tick = swarm.TickCount;
                    swarm.QueueDamage(core, 100000);
                    await Until(() => swarm.TickCount > tick + 1, "Stronghold shield");
                    Check(swarm.TryGetBody(core, out var shielded) && shielded.Health == initialKeep.Health && swarm.TotalHits >= hits,
                        "Shield allowed damage before its shrine was destroyed.");
                }
                var point = CampObject(swarm, id, OutpostOrder.Supply);
                swarm.QueueDamage(point, 100000);
                await Until(() => !swarm.TryGetBody(point, out _), "Sabotage");
                if (id == 4)
                {
                    await Until(() => !Find<SwarmGameBridge>().Gameplay.StrongholdSupplyProtected, "Shrine shield exposed");
                    var gameplay = Find<SwarmGameBridge>().Gameplay;
                    var core = CampObject(swarm, id, OutpostOrder.Core);
                    int required = ConquestResearchProgress.CampaignStrongholdTechnologies;
                    var research = gameplay.Research;
                    research.UnlockMask = (1UL << (required - 1)) - 1;
                    gameplay.EntityManager.SetComponentData(gameplay.WalletEntity, research);
                    long researchTick = swarm.TickCount;
                    swarm.QueueDamage(core, 100000);
                    await Until(() => swarm.TickCount > researchTick + 1, "Research shield");
                    Check(swarm.TryGetBody(core, out var protectedCore) && protectedCore.Health == initialKeep.Health,
                        "Destroying the Shrine allowed damage below Siege II.");
                    research.UnlockMask = (1UL << required) - 1;
                    gameplay.EntityManager.SetComponentData(gameplay.WalletEntity, research);
                    Check(!gameplay.ConquestResearch.StrongholdProtected, "Siege II and a destroyed Shrine must expose the gate.");
                }
                float reserve = waves.CaptureSaveState().RivalSupplies.Single(rival => rival.RivalId == id).Reserve;
                long sabotagedTick = swarm.TickCount;
                await Until(() => swarm.TickCount >= sabotagedTick + 5, "Budget after sabotage");
                Check(waves.CaptureSaveState().RivalSupplies.Single(rival => rival.RivalId == id).Reserve == reserve,
                    "Sabotaged depot still delivered supplies.");
                swarm.QueueDamage(CampObject(swarm, id, OutpostOrder.Core), 100000);
                int remaining = 3 - i;
                await Until(() => waves.RemainingCamps == remaining, "Core defeat");
                if (i != 0) continue;

                var choose = typeof(EnemyWaveManager).GetMethod("ChooseRegionalReward", BindingFlags.Instance | BindingFlags.NonPublic);
                choose.Invoke(waves, new object[] { id, true });
                choose.Invoke(waves, new object[] { id, false });
                Check(Find<SwarmGameBridge>().Gameplay.RegionalChoice(id) == 2, "Regional choice was lost or changed by a second click.");

                Time.timeScale = 0;
                var capture = root.SaveCapture;
                Check(capture.RequestCapture(1), "Campaign capture was rejected.");
                await Until(() => !capture.IsPending && !capture.IsCapturing, "Campaign capture");
                Check(capture.LastSnapshot?.Wave.RivalCampaign == true, capture.LastError ?? "Campaign flag missing.");
                int savedDay = capture.LastSnapshot.Clock.Day;
                var bytes = new SaveCodec(capture.Catalog).Encode(capture.LastSnapshot);
                Check(capture.RequestLoad(bytes), capture.LastError ?? "Campaign load was rejected.");
                await Until(() => root == null && Find<GameSceneCompositionRoot>()?.IsReady == true, "Restore");
                waves = Find<EnemyWaveManager>();
                Check(MatchLoadBootstrap.LastLoadSucceeded && waves.CampCount == 4 && waves.RemainingCamps == 3,
                    MatchLoadBootstrap.LastError ?? "Loaded campaign lost its mode or remaining camp count.");
                CheckDayLabel(savedDay);
                Check(waves.CaptureSaveState().RivalJournal.Count(entry => entry.Kind == 5 && entry.RivalId == order[0]) == 1,
                    "The first conquest disappeared from the journal or replayed after restore.");
                Check(Find<SwarmGameBridge>().Gameplay.RegionalChoice(id) == 2, "Regional reward did not survive loading.");
            }
            await Until(() => Find<SwarmGameBridge>().Gameplay.Outcome == MatchOutcome.Victory, "Victory");
            var journal = waves.CaptureSaveState().RivalJournal;
            Check(journal.Where(entry => entry.Kind == 5).Select(entry => entry.RivalId).SequenceEqual(order)
                && journal.Count(entry => entry.Kind == 6) == 1, "The conquest order or last stand event differs.");
            return $"PASS seed {seed}: arrivals 1/5/10/15, opening raid, neutral immunity, Shrine and Siege II gates, order {string.Join("-", order)}, checkpoint restored, Victory.";
        }
        finally
        {
            suppress.SetValue(null, previous);
            seedOverride.SetValue(null, previousSeed);
        }
    }

    static void AnswerDueArrivals(EnemyWaveManager waves)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var pending = typeof(EnemyWaveManager).GetProperty("PendingRivalArrival", flags);
        var answer = typeof(EnemyWaveManager).GetMethod("ResolveRivalArrival", flags);
        while (pending.GetValue(waves) is int id && id > 0)
            Check((bool)answer.Invoke(waves, new object[] { id, false }), $"Could not start war with rival {id}.");
    }

    static void CheckDayLabel(int day)
    {
        var clockView = Find<WaveProgressUI>();
        var label = clockView.GetComponentsInChildren<TMPro.TMP_Text>()
            .SingleOrDefault(text => text.gameObject.name == "Campaign Day");
        Check(label != null && label.text == $"Day {day}", $"Visible campaign clock should read Day {day}.");
    }

    static Entity CampObject(SwarmSimulationSystem swarm, int id, OutpostOrder order)
    {
        var em = swarm.EntityManager;
        using var query = em.CreateEntityQuery(typeof(SwarmAgent));
        using var units = query.ToEntityArray(Allocator.Temp);
        return units.ToArray().Single(x =>
        {
            var agent = em.GetComponentData<SwarmAgent>(x);
            return agent.Order == order && agent.OutpostId == id && swarm.TryGetBody(x, out _);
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
