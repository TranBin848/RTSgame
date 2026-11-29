using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using RTS.DOTS;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Run through script-execute in a fresh, Ready ProceduralGame, with Editor Play paused.
public static class WorkerResumeValidation
{
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    static void Sync(SwarmGameBridge bridge) => typeof(SwarmGameBridge)
        .GetMethod("SynchronizeGameplay", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bridge, null);
    public static string Run()
    {
        var root = Find<GameSceneCompositionRoot>(); var bridge = Find<SwarmGameBridge>();
        Check(EditorApplication.isPlaying && EditorApplication.isPaused && root.IsReady, "Need Ready paused Play");
        var gp = bridge.Gameplay; var em = gp.EntityManager; var clock = Find<DayNightCycleManager>();
        var workers = Find<GameManager>().GetFriendlyUnits(true).OfType<WorkerUnit>().ToArray();
        var hall = Find<TownHall>(); var carrier = workers[0]; var builder = workers[1];
        var service = root.Expansion; var view = root.ExpansionView;
        var resumeButton = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(b => b.name == "CHO DÂN ĐI LÀM");
        var phaseProperty = typeof(DayNightCycleManager).GetProperty("CurrentPhase");
        var oldPhase = clock.CurrentPhase; var oldTime = gp.World.Time;
        float oldScale = Time.timeScale; bool oldPaused = bridge.Simulation.Paused;
        var log = new StringBuilder("Controlled Unity Editor fixture; not a performance or natural play result.\n");
        try
        {
            Time.timeScale = 1; bridge.Simulation.Paused = false; phaseProperty.SetValue(clock, DayNightPhase.Day);
            gp.TryGetActor(carrier.DotsEntity, out _, out var before);
            var node = gp.CreateResource(new GameplayResource { Position = before.Position, Radius = .3f, Type = 0, Capacity = 4 });
            Check(gp.AssignResource(carrier.DotsEntity, node), "Assign carrier resource");
            var cargo = em.GetComponentData<GameplayWorker>(carrier.DotsEntity); cargo.Carried = 3; em.SetComponentData(carrier.DotsEntity, cargo);
            var building = em.CreateEntity(typeof(CombatBody));
            em.SetComponentData(building, new CombatBody { Position = before.Position, Health = 100 });
            gp.AttachActor(building, new GameplayActor { Kind = GameplayKind.Building });
            gp.AttachBuilding(building, 0, false, false); Check(gp.BeginConstruction(building, 10000, 0), "Begin build fixture");
            gp.AssignConstruction(builder.DotsEntity, building);
            var wallet = gp.Wallet; var stats = gp.Statistics;
            Check(service.RecallWorkers().Accepted >= 2, "Recall carrier/builder");
            var position = em.GetComponentData<CombatBody>(carrier.DotsEntity).Position;
            view.Refresh(); Check(resumeButton.interactable, "Day button disabled"); resumeButton.onClick.Invoke();
            var state = em.GetComponentData<GameplayWorker>(carrier.DotsEntity);
            Check(state.Node == node && state.Carried == 3 && state.Phase == WorkPhase.Gathering, "Cargo/resource not resumed");
            Check(em.GetComponentData<CombatBody>(carrier.DotsEntity).Position.Equals(position), "Returning worker teleported");
            Check(em.GetComponentData<GameplayWorker>(builder.DotsEntity).Structure == building, "Construction not resumed");
            Check(service.ResumeWorkers().Accepted == 0 && em.GetComponentData<GameplayWorker>(carrier.DotsEntity).Equals(state), "Duplicate changed work");
            Check(gp.Wallet.Equals(wallet) && gp.Statistics.Equals(stats), "Command changed wallet/statistics");
            log.AppendLine("PASS actual HUD button: returning carrier retains cargo3/resource and position; builder resumes unfinished construction; duplicate harmless; wallet/statistics unchanged.");
            Check(carrier.TryRecallToTownHall(hall) == GroupCommandResult.Accepted, "Recall for shelter arrival");
            int steps = 0;
            while (steps++ < 1200 && !carrier.IsSheltered)
            {
                gp.World.SetTime(new TimeData(oldTime.ElapsedTime + .05 * steps, .05f)); gp.Update(); Sync(bridge);
            }
            Check(carrier.IsSheltered, "Worker never reached shelter");
            resumeButton.onClick.Invoke(); Sync(bridge); state = em.GetComponentData<GameplayWorker>(carrier.DotsEntity);
            Check(!carrier.IsSheltered && state.Node == node && state.Carried == 3
                && em.GetComponentData<CombatBody>(carrier.DotsEntity).Targetable == 1, "Sheltered worker not released");
            log.AppendLine($"PASS native walking reached shelter in {steps - 1} ticks; button releases worker, restores targetable/resource/cargo.");
            carrier.TryRecallToTownHall(hall); state = em.GetComponentData<GameplayWorker>(carrier.DotsEntity);
            foreach (var phase in new[] { DayNightPhase.Dusk, DayNightPhase.Night })
            {
                phaseProperty.SetValue(clock, phase); view.Refresh();
                Check(!resumeButton.interactable && !service.CanResumeWorkers && service.ResumeWorkers().Accepted == 0
                    && em.GetComponentData<GameplayWorker>(carrier.DotsEntity).Equals(state), "Non-day release accepted");
            }
            phaseProperty.SetValue(clock, DayNightPhase.Day); Time.timeScale = 0; view.Refresh();
            Check(!resumeButton.interactable && service.ResumeWorkers().Accepted == 0, "Paused release accepted");
            Time.timeScale = 1; bridge.Simulation.Paused = true;
            Check(service.ResumeWorkers().Accepted == 0, "Simulation paused release accepted"); bridge.Simulation.Paused = false;
            var body = em.GetComponentData<CombatBody>(carrier.DotsEntity); var dead = body; dead.Health = 0; em.SetComponentData(carrier.DotsEntity, dead);
            Check(service.ResumeWorkers().Accepted == 0 && em.GetComponentData<GameplayWorker>(carrier.DotsEntity).Equals(state), "Dead worker released");
            em.SetComponentData(carrier.DotsEntity, body);
            Check(service.ResumeWorkers().Accepted == 1, "Day release did not recover after guards");
            log.AppendLine("PASS Dusk/Night, Time.timeScale=0, simulation pause and dead worker reject release; Day recovers.");
            Directory.CreateDirectory("Docs/Modules/GameExperience/Evidence/WorkerResume");
            File.WriteAllText("Docs/Modules/GameExperience/Evidence/WorkerResume/integration.txt", log.ToString());
            return log.ToString();
        }
        finally
        {
            phaseProperty.SetValue(clock, oldPhase); Time.timeScale = oldScale;
            bridge.Simulation.Paused = oldPaused; gp.World.SetTime(oldTime); view.Refresh();
        }
    }
}
