using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RTS.DOTS;
using RTS.SaveLoad;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ValidateSaveLoadSL6
{
    static string Folder = "Outputs/SaveLoad/SL6";
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    static GameSceneCompositionRoot Root => Find<GameSceneCompositionRoot>();
    static SwarmGameBridge Bridge => Root.GetComponent<SwarmGameBridge>();
    static DayNightCycleManager Clock => Find<DayNightCycleManager>();
    static EnemyWaveManager Waves => Find<EnemyWaveManager>();
    static FogOfWarManager Fog => Find<FogOfWarManager>();
    static GameFlowMenu Menu => Find<GameFlowMenu>();
    static SaveContentCatalog Content => Resources.Load<SaveContentCatalog>("ProceduralSaveCatalog");
    static SaveCodec Codec => new(Content.BuildRuntimeCatalog());
    static void Check(bool condition, string error) { if (!condition) throw new Exception(error); }

    static async Task Until(Func<bool> ready, Func<string> error)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 30;
        while (!ready())
        {
            Check(Time.realtimeSinceStartupAsDouble < deadline, error());
            await Task.Delay(25);
        }
    }

    static async Task<MatchSaveData> Capture()
    {
        var capture = Root.SaveCapture;
        Check(capture.RequestCapture(1), "Capture rejected");
        await Until(() => !capture.IsPending && !capture.IsCapturing, () => "Capture timeout");
        Check(capture.LastSnapshot != null, capture.LastError ?? "Capture empty");
        MatchLoadBootstrap.ValidateSnapshot(capture.LastSnapshot, Content);
        return capture.LastSnapshot;
    }

    static async Task WaitForReplacement(GameSceneCompositionRoot oldRoot)
    {
        await Until(() => oldRoot == null && !MatchLoadBootstrap.IsLoading && Root != null,
            () => MatchLoadBootstrap.LastError ?? "Scene replacement timeout");
    }

    static async Task Load(byte[] bytes)
    {
        var old = Root;
        Check(old.SaveCapture.RequestLoad(bytes), old.SaveCapture.LastError ?? "Load rejected");
        await WaitForReplacement(old);
        Check(Root.IsReady && MatchLoadBootstrap.LastLoadSucceeded && Time.timeScale == 0 && Bridge.Simulation.Paused,
            MatchLoadBootstrap.LastError ?? "Replacement did not publish a paused match");
    }

    static void Step(MonoBehaviour owner, float delta)
    {
        var simulation = Bridge.Simulation;
        bool paused = simulation.Paused;
        simulation.Paused = false;
        try { owner.GetType().GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, new object[] { delta }); }
        finally { simulation.Paused = paused; }
    }

    static void CrossPhase() => Step(Clock, DayNightCycleManager.PhaseDuration(Clock.Definition, Clock.CurrentPhase));

    static void Same(MatchSaveData expected, MatchSaveData actual, string stage)
    {
        var a = JObject.FromObject(expected);
        var b = JObject.FromObject(actual);
        foreach (var key in new[] { "SaveId", "CapturedUtc", "Generation" }) { a.Remove(key); b.Remove(key); }
        if (JToken.DeepEquals(a, b)) return;
        File.WriteAllText(Path.Combine(Folder, "Mismatch.json"), JsonConvert.SerializeObject(new { stage, expected = a, actual = b }));
        throw new Exception(stage + " canonical mismatch in " + string.Join(", ", a.Properties().Where(p => !JToken.DeepEquals(p.Value, b[p.Name])).Select(p => p.Name)));
    }

    static void CheckFog(MatchSaveData snapshot)
    {
        var generator = Find<ProceduralMapAuthoring>();
        int unknown = 0;
        foreach (var gate in snapshot.Map.Gateways)
        {
            var cell = generator.OriginCell + new Vector3Int(gate.X, gate.Y, 0);
            bool explored = snapshot.Map.Explored[gate.Y * snapshot.Map.Width + gate.X] != 0;
            Check(Fog.TryGetCellState(cell, out var state, out _) && state == (explored ? FogCellState.Explored : FogCellState.Unexplored),
                "Gateway leaked or previous exploration was lost");
            if (!explored) unknown++;
        }
        Check(unknown > 0 && unknown < snapshot.Map.Gateways.Length
            && Root.DuskWarning.KnownApproachCount == snapshot.Map.Gateways.Length - unknown, "Gateway markers differ");
    }

    static EnemyWaveManager.WaveSpawnRecord NextSpawn()
    {
        EnemyWaveManager.WaveSpawnRecord? next = null;
        void OnSpawn(EnemyWaveManager.WaveSpawnRecord spawned) => next = spawned;
        Waves.Spawned += OnSpawn;
        try
        {
            Step(Waves, Waves.SpawnIntervalForDay(Clock.CurrentDay) + .01f);
            Check(next.HasValue, "Expected next tactical reinforcement");
            return next.Value;
        }
        finally { Waves.Spawned -= OnSpawn; }
    }

    static int CheckRejections(byte[] bytes)
    {
        var root = Root;
        Action<MatchSaveData>[] edits =
        {
            x => x.Wave.WaveSeed++,
            x => x.Wave.SpawnedInWave = 999,
            x => x.Clock.Elapsed = Clock.Definition.NightDuration,
            x => x.Reports.PreviousPhase = (int)DayNightPhase.Day
        };
        foreach (var edit in edits)
        {
            var bad = Codec.Decode(bytes);
            edit(bad);
            Check(!root.SaveCapture.RequestLoad(Codec.Encode(bad)) && root.SaveCapture.LastError != null
                && !root.SaveCapture.IsPending && !MatchLoadBootstrap.IsLoading && Root == root, "Invalid timeline passed live preflight");
        }
        return edits.Length;
    }

    static async Task InjectApplyFailure(byte[] bytes, int failures)
    {
        var old = Root;
        int remaining = failures;
        void FailApply()
        {
            if (!MatchLoadBootstrap.IsLoading) return;
            remaining--;
            if (remaining == 0) ProceduralMapRuntime.Ready -= FailApply;
            throw new InvalidOperationException(remaining == failures - 1 ? "SL6 injected map apply failure" : "SL6 injected rollback apply failure");
        }
        ProceduralMapRuntime.Ready += FailApply;
        try
        {
            Check(old.SaveCapture.RequestLoad(bytes), old.SaveCapture.LastError ?? "Fault fixture rejected");
            await WaitForReplacement(old);
            Check(remaining == 0, Root.LastError ?? "Fault did not reach map apply");
        }
        finally { ProceduralMapRuntime.Ready -= FailApply; }
    }

    public static Task<string> Run() => RunInFolder("Outputs/SaveLoad/SL6");

    internal static async Task<string> RunInFolder(string folder)
    {
        var suppress = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", BindingFlags.Static | BindingFlags.NonPublic);
        object previous = suppress?.GetValue(null);
        suppress?.SetValue(null, true);
        try { return await CheckTimeline(folder); }
        finally { suppress?.SetValue(null, previous); }
    }

    static async Task<string> CheckTimeline(string folder)
    {
        Folder = folder;
        Check(Application.isPlaying && Root != null && Root.IsReady && Clock.CurrentDay == 1 && Clock.CurrentPhase == DayNightPhase.Day,
            "Use a fresh disposable ProceduralGame in Editor Play Mode");
        Directory.CreateDirectory(Folder);
        Menu.Pause();
        Bridge.Simulation.Paused = true;
        var before = await Capture();
        CrossPhase();
        Step(Clock, .73f);
        var explored = (byte[])before.Map.Explored.Clone();
        var knownGate = before.Map.Gateways[0];
        explored[knownGate.Y * before.Map.Width + knownGate.X] = 1;
        Fog.RestoreExplored(explored);
        var dusk = await Capture();
        var duskBytes = Codec.Encode(dusk);
        File.WriteAllBytes(Path.Combine(Folder, "Dusk.json"), duskBytes);
        await Load(duskBytes);
        Same(dusk, await Capture(), "Dusk");
        Check(Root.DuskWarning.DuskSignalCount == 0 && Root.DuskWarning.SecondsUntilNight > 0, "Dusk warning replayed or missing");
        CheckFog(dusk);

        CrossPhase();
        Step(Clock, .85f);
        var worker = Find<WorkerUnit>();
        var hall = Find<TownHall>();
        var em = Bridge.Gameplay.EntityManager;
        var work = em.GetComponentData<GameplayWorker>(worker.DotsEntity);
        Check(work.Phase == WorkPhase.ReturningToShelter && work.Shelter == hall.DotsEntity, "Night recall not issued");
        work.Phase = WorkPhase.Sheltered;
        em.SetComponentData(worker.DotsEntity, work);
        var body = em.GetComponentData<CombatBody>(worker.DotsEntity);
        body.Position = body.PreviousPosition = em.GetComponentData<CombatBody>(hall.DotsEntity).Position;
        body.Targetable = 0;
        em.SetComponentData(worker.DotsEntity, body);
        var first = NextSpawn();
        Bridge.Gameplay.AddResources(37, 0, 0);
        var night = await Capture();
        Check(night.Wave.SpawnedInWave == 1 && night.Clock.Elapsed > 0 && night.Objects.Any(x => x.Enemy != null), "Mid-wave fixture failed");
        var nightBytes = Codec.Encode(night);
        File.WriteAllBytes(Path.Combine(Folder, "Night.json"), nightBytes);
        int rejected = CheckRejections(nightBytes);
        var expected = NextSpawn();
        await Load(nightBytes);
        Same(night, await Capture(), "Night");
        CheckFog(night);
        Check(Root.DawnReport.DawnSignalCount == 0 && UnityEngine.Object.FindObjectsByType<WorkerUnit>(FindObjectsSortMode.None)
            .Any(w => w.IsSheltered && !w.SpriteRenderer.enabled && !w.Collider.enabled), "Night report replayed or sheltered worker visible");
        var actual = NextSpawn();
        Check(actual.Equals(expected) && actual.Ordinal == first.Ordinal + 1, "Next spawn differed or replayed old ordinal");

        CrossPhase();
        Check(Clock.CurrentDay == 2 && Root.Reports.CompletedNight == 1 && Root.DawnReport.DawnSignalCount == 1
            && !UnityEngine.Object.FindObjectsByType<WorkerUnit>(FindObjectsSortMode.None).Any(w => w.IsSheltered), "Dawn did not release workers or close once");
        var dawn = await Capture();
        Check(dawn.Reports.LatestNight.Statistics.Granted.Wood == night.Player.Statistics.Granted.Wood, "First night ledger total differed");
        var dawnBytes = Codec.Encode(dawn);
        File.WriteAllBytes(Path.Combine(Folder, "Dawn.json"), dawnBytes);
        await Load(dawnBytes);
        Same(dawn, await Capture(), "Dawn");
        Root.DawnReport.OpenLatest();
        Check(Root.DawnReport.DawnSignalCount == 0 && Root.DawnReport.DisplayedText == MatchReportText.Format(Root.Reports.LatestNight),
            "Previous report replayed or not available");
        Bridge.Gameplay.AddResources(13, 0, 0);
        CrossPhase();
        Check(Root.DuskWarning.DuskSignalCount == 1, "Next dusk warning did not fire");
        CrossPhase();
        Check(Waves.StartedWaveCount == 0 && Waves.CurrentWaveIndex == 0, "New night's wave cursor did not reset");
        for (int i = 0; i < Waves.EnemyCountForWave(2, 0); i++) NextSpawn();
        Step(Waves, .1f);
        var betweenWaves = await Capture();
        Check(betweenWaves.Wave.WaveIndex == 1 && betweenWaves.Wave.DelayTimer > 0, "Day 2 delay fixture did not start");
        await Load(Codec.Encode(betweenWaves));
        Same(betweenWaves, await Capture(), "Day 2 wave delay");
        Step(Waves, betweenWaves.Wave.DelayTimer + .01f);
        Check(NextSpawn().Wave == 1 && Waves.StartedWaveCount == 2, "Day 2 resumed the wrong wave");
        CrossPhase();
        Check(Root.Reports.CompletedNight == 2 && Root.Reports.LatestNight.Statistics.Granted.Wood == 13
            && Root.DawnReport.DawnSignalCount == 1, "Second report duplicated the first ledger");
        var checkpoint = await Capture();
        var camera = Find<CameraController>();
        Check(camera.LockCamera && Bridge.Simulation.Paused, "Checkpoint pause fixture invalid");
        await InjectApplyFailure(duskBytes, 1);
        Check(MatchLoadBootstrap.LastRollbackSucceeded && !MatchLoadBootstrap.LastLoadSucceeded && Root.IsReady
            && MatchLoadBootstrap.LastError.Contains("injected map apply failure")
            && Time.timeScale == 0 && Bridge.Simulation.Paused && Find<CameraController>().LockCamera, "Paused rollback failed");
        Same(checkpoint, await Capture(), "Rollback");

        Menu.Resume();
        Time.timeScale = .5f;
        await InjectApplyFailure(duskBytes, 1);
        Check(MatchLoadBootstrap.LastRollbackSucceeded && Root.IsReady && Time.timeScale == .5f
            && !Bridge.Simulation.Paused && !Find<CameraController>().LockCamera, "Running rollback lost pre-load pause state");

        Menu.Pause();
        await InjectApplyFailure(duskBytes, 2);
        Menu.Resume();
        Check(MatchLoadBootstrap.HasUnrecoverableFailure && !MatchLoadBootstrap.LastLoadSucceeded && !MatchLoadBootstrap.LastRollbackSucceeded
            && MatchLoadBootstrap.LastError.Contains("injected rollback apply failure") && !Root.IsReady
            && ProceduralMapRuntime.IsCompositionBlocked && Time.timeScale == 0
            && World.DefaultGameObjectInjectionWorld.GetExistingSystemManaged<SwarmSimulationSystem>().Paused,
            "Double failure did not block resume");
        string fault = MatchLoadBootstrap.LastError;
        Menu.ReturnToMenu();
        await Until(() => SceneManager.GetActiveScene().name == "MainMenu", () => "Failed match could not return to menu");
        MatchLoadBootstrap.LoadFromMenu(nightBytes, Content);
        await Until(() => Root != null && Root.IsReady && MatchLoadBootstrap.LastLoadSucceeded, () => MatchLoadBootstrap.LastError ?? "Menu load timed out");
        Same(night, await Capture(), "Menu night");
        Check(File.ReadAllBytes(Path.Combine(Folder, "Night.json")).SequenceEqual(nightBytes), "Load modified the fixture file");

        string evidence = JsonConvert.SerializeObject(new
        {
            status = "PASS", unity = Application.unityVersion, version = before.Map.GeneratorVersion, seed = before.Map.Seed,
            canonical = new[] { "Dusk", "Night", "Dawn", "Day 2 wave delay", "Rollback", "Menu night" }, rejected,
            duskElapsed = dusk.Clock.Elapsed, nightElapsed = night.Clock.Elapsed, wave = actual.Wave, ordinal = actual.Ordinal,
            actual.PrefabSlot, actual.RequestedGateway, actual.ActualGateway,
            firstDawn = dawn.Reports.CompletedNight, secondDawn = checkpoint.Reports.CompletedNight,
            fog = "explored gateway stayed explored, unknown gateway stayed hidden", shelter = "restored, then released at dawn",
            rollback = "paused canonical and running timeScale/native/camera restored", doubleFailure = fault
        }, Formatting.Indented);
        File.WriteAllText(Path.Combine(Folder, "SL6.json"), evidence);
        return evidence;
    }
}
