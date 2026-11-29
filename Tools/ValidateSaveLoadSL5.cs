using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RTS.DOTS;
using RTS.SaveLoad;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ValidateSaveLoadSL5
{
    const string Folder = "Outputs/SaveLoad/SL5";
    static GameSceneCompositionRoot Root => UnityEngine.Object.FindFirstObjectByType<GameSceneCompositionRoot>();
    static SaveContentCatalog Content => Resources.Load<SaveContentCatalog>("ProceduralSaveCatalog");
    static void Check(bool success, string reason) { if (!success) throw new Exception(reason); }
    static MatchSaveData Read() => new SaveCodec(Content.BuildRuntimeCatalog()).Decode(File.ReadAllBytes(Path.Combine(Folder, "Active.json")));
    public static string Prepare()
    {
        Check(Root != null && Root.IsReady, "Source scene is not ready.");
        Time.timeScale = 0;
        Application.runInBackground = true;
        var bridge = Root.GetComponent<SwarmGameBridge>();
        var game = Root.GetComponent<GameManager>();
        var em = bridge.Gameplay.EntityManager;
        var hall = UnityEngine.Object.FindFirstObjectByType<TownHall>();
        var hallPosition = em.GetComponentData<CombatBody>(hall.DotsEntity).Position;
        var workers = UnityEngine.Object.FindObjectsByType<WorkerUnit>(FindObjectsSortMode.None).Take(3).ToArray();
        var node = UnityEngine.Object.FindObjectsByType<ResourceNodeBase>(FindObjectsSortMode.None).First(x => x.MaxWorkers >= 2);
        void Place(Entity entity, float2 position)
        {
            var body = em.GetComponentData<CombatBody>(entity);
            body.Position = body.PreviousPosition = position;
            em.SetComponentData(entity, body);
        }
        bridge.Gameplay.AddResources(500, 500, 500);
        Check(bridge.AssignResource(workers[0], node), "Deposit assignment failed.");
        var worker = em.GetComponentData<GameplayWorker>(workers[0].DotsEntity);
        worker.Carried = 7; worker.Phase = WorkPhase.Depositing; worker.Depot = hall.DotsEntity;
        em.SetComponentData(workers[0].DotsEntity, worker);
        Place(workers[0].DotsEntity, hallPosition + new float2(1, 0));

        var buildAction = Content.Actions.Select(x => x.Action).OfType<BuildActionSo>()
            .First(x => Content.DefinitionFor(x.StructureUnitPrefab.gameObject) == "storagepit");
        new BuildingProcess(buildAction, new Vector3(hallPosition.x + 8, hallPosition.y + 3), workers[1], game, bridge);
        bridge.Gameplay.AddResources(-buildAction.WoodCost, -buildAction.GoldCost, 0);
        var build = em.GetComponentData<GameplayWorker>(workers[1].DotsEntity).Structure;
        var construction = em.GetComponentData<GameplayConstruction>(build);
        construction.Worker = workers[1].DotsEntity; construction.Middle = 1; construction.Elapsed = construction.Duration - .03f;
        em.SetComponentData(build, construction);
        Place(workers[1].DotsEntity, em.GetComponentData<CombatBody>(build).Position);
        var builder = em.GetComponentData<GameplayActor>(workers[1].DotsEntity);
        builder.State = GameplayState.Building;
        em.SetComponentData(workers[1].DotsEntity, builder);

        var train = Content.Actions.Select(x => x.Action).OfType<SpawnVillagerActionSO>().Single();
        for (int i = 0; i < 2; i++)
        {
            Check(bridge.EnqueueTraining(hall, train, Content.ResolvePrefab("worker"), train.TrainDuration, "fixture"), "FIFO fixture failed.");
            bridge.Gameplay.AddResources(0, 0, -train.MeatCost);
        }
        var barrack = bridge.SpawnGameplay(Content.ResolvePrefab("barrack"), new Vector3(hallPosition.x - 8, hallPosition.y + 3),
            Quaternion.identity).GetComponent<Barrack>();
        var trainSoldier = Content.Actions.Select(x => x.Action).OfType<SpawnWarriorActionSO>().Single();
        Check(bridge.EnqueueTraining(barrack, trainSoldier, Content.ResolvePrefab("warrior"), trainSoldier.TrainDuration, "fixture"),
            "Warrior request fixture failed.");
        bridge.Gameplay.AddResources(-trainSoldier.WoodCost, -trainSoldier.GoldCost, -trainSoldier.MeatCost);
        foreach (var building in new ProductionBuilding[] { hall, barrack })
        {
            var head = em.GetBuffer<TrainingRequest>(building.DotsEntity)[0];
            var producer = em.GetComponentData<GameplayProducer>(building.DotsEntity);
            producer.CurrentRequest = head.RequestId; producer.Elapsed = head.Duration - .03f;
            em.SetComponentData(building.DotsEntity, producer);
        }
        Check(bridge.Gameplay.StartResearch("economy_tools", hall.DotsEntity) == ResearchResult.Started, "Research start failed.");
        var research = bridge.Gameplay.Research;
        research.Elapsed = bridge.Gameplay.ResearchDuration - .03f;
        em.SetComponentData(bridge.Gameplay.WalletEntity, research);

        Check(bridge.AssignResource(workers[2], node), "Suspended resource assignment failed.");
        Check(workers[2].TryRecallToTownHall(hall) == GroupCommandResult.Accepted, "Shelter recall failed.");
        var sheltered = em.GetComponentData<GameplayWorker>(workers[2].DotsEntity);
        sheltered.Phase = WorkPhase.Sheltered;
        em.SetComponentData(workers[2].DotsEntity, sheltered);
        Place(workers[2].DotsEntity, hallPosition);
        var shelterBody = em.GetComponentData<CombatBody>(workers[2].DotsEntity);
        shelterBody.Targetable = 0;
        em.SetComponentData(workers[2].DotsEntity, shelterBody);
        var corpse = UnityEngine.Object.FindFirstObjectByType<SheepUnit>();
        bridge.Simulation.QueueDamage(corpse.DotsEntity, corpse.CurrentHealth + 1);

        Check(bridge.Simulation.TryResolveSpawnPosition(hallPosition + new float2(8, 8), 1f, out var target), "Enemy position unavailable.");
        var settings = EnemySpawnSettings.Default; settings.Speed = 0; settings.Health = 400; settings.Damage = 0;
        var enemy = bridge.Simulation.SpawnEnemy(target, settings);
        var shot = bridge.Simulation.SpawnProjectile(new ProjectileRequest { Owner = hall.DotsEntity, Target = enemy,
            Position = target - new float2(1, 0), Aim = target, Speed = 6, Damage = 9, VisualId = 2, VisualScale = 1 });
        var projectile = em.GetComponentData<SwarmProjectile>(shot);
        projectile.Age = .11f; projectile.Position = target - new float2(.39f, 0);
        projectile.PreviousPosition = target - new float2(.49f, 0);
        em.SetComponentData(shot, projectile);

        var soldier = bridge.SpawnGameplay(Content.ResolvePrefab("warrior"), new Vector3(target.x, target.y + .7f),
            Quaternion.identity).GetComponent<WarriorUnit>();
        Place(soldier.DotsEntity, target + new float2(0, .7f));
        bridge.Gameplay.Attack(soldier.DotsEntity, enemy);
        var attack = em.GetComponentData<GameplayActor>(soldier.DotsEntity);
        attack.State = GameplayState.Attacking; attack.Windup = .07f; attack.Cooldown = .8f; attack.Damage = 4;
        em.SetComponentData(soldier.DotsEntity, attack);

        var returning = bridge.SpawnGameplay(Content.ResolvePrefab("worker"), workers[0].transform.position,
            Quaternion.identity).GetComponent<WorkerUnit>();
        Check(bridge.AssignResource(returning, node), "Returning worker assignment failed.");
        Check(returning.TryRecallToTownHall(hall) == GroupCommandResult.Accepted, "Returning recall failed.");
        Check(Root.SaveCapture.RequestCapture(1), "Capture request rejected.");
        return "SL5 active checkpoint requested.";
    }
    public static string SaveAndExit()
    {
        var c = Root.SaveCapture;
        Check(c.LastSnapshot != null, c.LastError ?? "Capture pending.");
        Directory.CreateDirectory(Folder);
        MatchLoadBootstrap.ValidateSnapshot(c.LastSnapshot, Content);
        File.WriteAllBytes(Path.Combine(Folder, "Active.json"), new SaveCodec(c.Catalog).Encode(c.LastSnapshot));
        SceneManager.LoadScene("MainMenu");
        return "Saved SL5 active fixture and unloaded match.";
    }
    public static string Load()
    {
        var bytes = File.ReadAllBytes(Path.Combine(Folder, "Active.json"));
        var codec = new SaveCodec(Content.BuildRuntimeCatalog());
        var bad = codec.Decode(bytes);
        bad.Objects.First(x => x.Producer?.Queue.Length > 0).Producer.Queue[0].PrefabId = "archer";
        bool rejected = false;
        try { MatchLoadBootstrap.LoadFromMenu(codec.Encode(bad), Content); } catch (SaveValidationException) { rejected = true; }
        Check(rejected && !MatchLoadBootstrap.IsLoading && SceneManager.GetActiveScene().name == "MainMenu", "Wrong training prefab was accepted.");
        MatchLoadBootstrap.LoadFromMenu(bytes, Content);
        return "Wrong prefab rejected. Active checkpoint loading.";
    }
    public static string Recapture()
    {
        Check(Root != null && Root.IsReady && MatchLoadBootstrap.LastLoadSucceeded, MatchLoadBootstrap.LastError ?? Root?.LastError);
        Check(Root.GetComponent<SwarmGameBridge>().Simulation.Paused && Time.timeScale == 0, "Loaded match advanced before Resume.");
        Check(Root.SaveCapture.RequestCapture(2), "Recapture rejected.");
        return "Paused snapshot requested.";
    }
    public static string VerifyAndAdvance() => VerifyLoaded(Read(), Folder);

    internal static string VerifyLoaded(MatchSaveData saved, string folder)
    {
        var bridge = Root.GetComponent<SwarmGameBridge>();
        var loaded = Root.SaveCapture.LastSnapshot;
        Check(loaded != null, Root.SaveCapture.LastError ?? "Recapture pending.");
        var a = JObject.FromObject(saved); var b = JObject.FromObject(loaded);
        foreach (var key in new[] { "SaveId", "CapturedUtc", "Generation" }) { a.Remove(key); b.Remove(key); }
        if (!JToken.DeepEquals(a, b))
        {
            File.WriteAllText(Path.Combine(folder, "Mismatch.json"), JsonConvert.SerializeObject(new { expected = a, actual = b }));
            throw new Exception("Canonical active state mismatch.");
        }
        var em = bridge.Gameplay.EntityManager;
        using var query = em.CreateEntityQuery(typeof(SaveIdentity));
        using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
        var byId = entities.ToArray().ToDictionary(e => em.GetComponentData<SaveIdentity>(e).Value);
        var sheltered = saved.Objects.Single(x => x.Worker?.Phase == (int)WorkPhase.Sheltered);
        var sleeper = (WorkerUnit)bridge.ViewFor(byId[sheltered.Id]);
        Check(!sleeper.SpriteRenderer.enabled && !sleeper.Collider.enabled, "Shelter view is not hidden.");
        var corpse = saved.Objects.Single(x => x.Actor?.Kind == (int)GameplayKind.Sheep && x.Body.Health <= 0);
        Check(bridge.ViewFor(byId[corpse.Id]).CurrentState == UnitState.Dead && em.HasComponent<GameplayResource>(byId[corpse.Id]),
            "Sheep corpse lost its resource identity.");
        var construct = saved.Objects.Single(x => x.Construction?.Active == true);
        Check(((StructureUnit)bridge.ViewFor(byId[construct.Id])).isUnderConstruction, "Construction presentation is missing.");
        Check(bridge.Simulation.RenderData.ToArray().Any(x => x.Projectile != 0), "Paused projectile is invisible.");
        var cargo = saved.Objects.Single(x => x.Worker?.Carried == 7);
        var target = byId[saved.Objects.Single(x => x.Projectile != null).Projectile.Target];
        int hits = bridge.Simulation.TotalHits;
        var returning = saved.Objects.Single(x => x.Worker?.Phase == (int)WorkPhase.ReturningToShelter);
        var returningView = (WorkerUnit)bridge.ViewFor(byId[returning.Id]);
        var returningPosition = em.GetComponentData<CombatBody>(returningView.DotsEntity).Position;
        returningView.LeaveTownHallAtDaybreak();
        Check(em.GetComponentData<CombatBody>(returningView.DotsEntity).Position.Equals(returningPosition)
            && em.GetComponentData<GameplayWorker>(returningView.DotsEntity).Node == byId[returning.Worker.ResumeResource],
            "Returning worker teleported or lost its work at daybreak.");
        var world = em.World;
        bridge.Simulation.Paused = false;
        try
        {
            for (int i = 0; i < 5; i++)
            {
                world.SetTime(new TimeData(world.Time.ElapsedTime + .02, .02f));
                bridge.Gameplay.Update(); bridge.Simulation.Update(); bridge.PrepareSaveCapture();
            }
            sleeper.LeaveTownHallAtDaybreak();
        }
        finally { bridge.Simulation.Paused = true; }
        var deposited = bridge.Gameplay.Statistics.Deposited;
        Check(bridge.Gameplay.Wallet.Get(cargo.Worker.ResourceType) == (cargo.Worker.ResourceType == 0 ? saved.Player.Wallet.Wood :
            cargo.Worker.ResourceType == 1 ? saved.Player.Wallet.Gold : saved.Player.Wallet.Meat) + 7, "Cargo did not deposit exactly once.");
        Check(em.GetComponentData<GameplayConstruction>(byId[construct.Id]).Finished == 1, "Construction did not complete.");
        Check(!((StructureUnit)bridge.ViewFor(byId[construct.Id])).isUnderConstruction, "Completion did not apply to the view.");
        Check(bridge.Gameplay.Statistics.ResearchCompleted == saved.Player.Statistics.ResearchCompleted + 1
            && bridge.Gameplay.IsTechnologyUnlocked("economy_tools"), "Research completed incorrectly.");
        Check(bridge.Gameplay.Statistics.Spent.Equals(new ResourceTotals { Wood = saved.Player.Statistics.Spent.Wood,
            Gold = saved.Player.Statistics.Spent.Gold, Meat = saved.Player.Statistics.Spent.Meat }), "Paid costs were debited again.");
        Check(bridge.Gameplay.ActorCount == saved.Objects.Count(x => x.Actor != null) + 2, "Training did not add exactly two units.");
        using var actorQuery = em.CreateEntityQuery(typeof(GameplayActor), typeof(SaveIdentity));
        using var actorEntities = actorQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
        var trained = actorEntities.ToArray().Where(e => em.GetComponentData<SaveIdentity>(e).Value >= saved.NextSaveId)
            .Select(e => em.GetComponentData<GameplayActor>(e).Kind).OrderBy(kind => kind).ToArray();
        Check(trained.SequenceEqual(new[] { GameplayKind.Worker, GameplayKind.Soldier }), "Training produced the wrong types.");
        var hall = saved.Objects.Single(x => x.Depot?.TownHall == true);
        Check(em.GetBuffer<TrainingRequest>(byId[hall.Id]).Length == 1 &&
            em.GetBuffer<TrainingRequest>(byId[hall.Id])[0].RequestId == hall.Producer.Queue[1].RequestId, "FIFO head was not preserved.");
        Check(em.GetComponentData<GameplayWorker>(sleeper.DotsEntity).Node == byId[sheltered.Worker.ResumeResource]
            && em.GetComponentData<CombatBody>(sleeper.DotsEntity).Targetable != 0, "Suspended work did not resume.");
        Check(em.GetComponentData<CombatBody>(target).Health == 387 && bridge.Simulation.TotalHits == hits + 2
            && bridge.Simulation.ProjectileCount == 0, $"Projectile or windup did not hit exactly once: HP {em.GetComponentData<CombatBody>(target).Health}, hits {bridge.Simulation.TotalHits - hits}.");
        var report = new { canonical = true, seed = saved.Map.Seed, mapVersion = saved.Map.GeneratorVersion, cargoDeposited = 7,
            deposited, constructionCompletions = 1, researchCompletions = 1, trained = new[] { "worker", "warrior" },
            remainingFifo = 1, suspendedWorkResumed = true, returningWorkerStayedInPlace = true, corpseResource = true,
            projectileDamage = 9, windupDamage = 4, duplicateDebit = false };
        File.WriteAllText(Path.Combine(folder, "Result.json"), JsonConvert.SerializeObject(report, Formatting.Indented));
        return JsonConvert.SerializeObject(report);
    }
}
