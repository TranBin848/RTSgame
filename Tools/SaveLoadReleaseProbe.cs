using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RTS.SaveLoad;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Stopwatch = System.Diagnostics.Stopwatch;

// Compiled by BuildSaveLoadSL89 only, into the non-Development validation Player.
public static class SaveLoadReleaseProbe
{
    static GameSceneCompositionRoot Root => UnityEngine.Object.FindFirstObjectByType<GameSceneCompositionRoot>();
    static SaveContentCatalog Content => Resources.Load<SaveContentCatalog>("ProceduralSaveCatalog");
    static SaveCodec Codec => new(Content.BuildRuntimeCatalog());
    static int Pid => System.Diagnostics.Process.GetCurrentProcess().Id;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static async void Run()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "--sl89");
        if (index < 0) return;
        if (index + 3 >= args.Length) { Application.Quit(2); return; }
        string mode = args[index + 1];
        string folder = Path.GetFullPath(args[index + 2]);
        try
        {
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;
            GameFlowMenu.ValidationSaveDirectory = Path.Combine(folder, "UiSlots");
            GameFlowMenu.ValidationSuppressAutosave = mode != "ui-read";
            int seed = int.Parse(args[index + 3]);
            if (mode == "write") await Write(folder, seed);
            else if (mode == "read") await Read(folder, seed);
            else if (mode == "interrupt") InterruptWrite(folder);
            else if (mode == "ui-write") { await WriteUsingUi(folder); return; }
            else if (mode == "ui-read") await ReadUsingUi(folder);
            else if (mode == "timeline")
            {
                await NewMatch(seed);
                WriteJson(folder, "timeline", JObject.Parse(await ValidateSaveLoadSL6.RunInFolder(folder)));
            }
            else throw new ArgumentException("Unknown SL89 mode.");
            Application.Quit(0);
        }
        catch (Exception error)
        {
            WriteJson(folder, mode + "-error", new { pid = Pid, error = error.ToString() });
            Debug.LogException(error);
            Application.Quit(1);
        }
    }

    static void Check(bool valid, string error) { if (!valid) throw new InvalidOperationException(error); }
    static void WriteJson(string folder, string name, object data)
        => File.WriteAllText(Path.Combine(folder, name + ".json"), JsonConvert.SerializeObject(data, Formatting.Indented));

    static async Task Until(Func<bool> predicate, Func<string> error)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 40;
        while (!predicate())
        {
            Check(Time.realtimeSinceStartupAsDouble < deadline, error());
            await Task.Yield();
        }
    }

    static async Task NewMatch(int seed)
    {
        ProceduralMapAuthoring.BenchmarkSeedOverride = seed;
        SceneManager.LoadScene("ProceduralGame");
        await Until(() => Root != null && Root.IsReady, () => Root?.LastError ?? "New match timeout.");
        Menu.Pause();
        Root.GetComponent<SwarmGameBridge>().Simulation.Paused = true;
    }

    static GameFlowMenu Menu => UnityEngine.Object.FindFirstObjectByType<GameFlowMenu>();
    static Button ButtonNamed(string name) => GameObject.Find(name)?.GetComponent<Button>();
    static string MenuStatus
    {
        get
        {
            var status = GameObject.Find("SaveStatus");
            return status?.GetComponent<TMPro.TMP_Text>()?.text ?? status?.GetComponent<Text>()?.text;
        }
    }

    static void Click(string name)
    {
        var button = ButtonNamed(name);
        Check(button != null && button.interactable, "Button unavailable: " + name);
        var ui = EventSystem.current;
        var pointer = new PointerEventData(ui)
        {
            button = PointerEventData.InputButton.Left,
            position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position)
        };
        var hits = new List<RaycastResult>();
        ui.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
            "Button is not the first click target: " + name);
        pointer.pointerCurrentRaycast = hits[0];
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    static async Task SaveUiReady()
        => await Until(() => Menu != null && !Menu.SaveOperationBlocksNavigation && MenuStatus != null,
            () => MenuStatus ?? "Save UI timeout.");

    static async Task WriteUsingUi(string folder)
    {
        await SaveUiReady();
        Check(ButtonNamed("SaveContinue") is { interactable: false } && MenuStatus.Contains("Chưa có bản lưu"), "Continue enabled without a save.");
        await Screenshot(folder, "no-save");
        Click("PlayButton");
        await Until(() => Root != null && Root.IsReady, () => Root?.LastError ?? "New Game button did not start match.");
        Menu.Pause();
        await SaveUiReady();
        ValidateSaveLoadSL5.Prepare();
        await Captured(Root.SaveCapture);
        await Until(() => ButtonNamed("SaveManual") is { interactable: true }, () => "Save button stayed disabled.");
        Click("SaveManual");
        // A second click in the same frame reaches the same Button and must not queue another generation.
        Click("SaveManual");
        await SaveUiReady();
        var storage = new SaveSlotStorage(GameFlowMenu.ValidationSaveDirectory, Codec);
        var first = storage.Read(SaveSlot.Manual);
        Check(first.Snapshot.Generation == 1 && MenuStatus.StartsWith("Đã lưu trận"), "Double-click wrote twice or commit status missing.");
        await Screenshot(folder, "saved-manual");
        Root.GetComponent<SwarmGameBridge>().Gameplay.AddResources(23, 0, 0);
        Click("SaveManual");
        Click("QuitButton");
        Check(Menu.SaveOperationBlocksNavigation, "Quit bypassed an active write.");
        WriteJson(folder, "ui-write", new { passed = true, pid = Pid, noSaveDisabled = true, firstGeneration = first.Snapshot.Generation,
            doubleClickBlocked = true, quitWhileWriting = true });
    }

    static void AdvancePhase()
    {
        var clock = UnityEngine.Object.FindFirstObjectByType<DayNightCycleManager>();
        var simulation = Root.GetComponent<SwarmGameBridge>().Simulation;
        simulation.Paused = false;
        try
        {
            var tick = typeof(DayNightCycleManager).GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
            tick.Invoke(clock, new object[] { DayNightCycleManager.PhaseDuration(clock.Definition, clock.CurrentPhase) });
        }
        finally { simulation.Paused = true; }
    }

    static async Task ReadUsingUi(string folder)
    {
        string directory = GameFlowMenu.ValidationSaveDirectory;
        var storage = new SaveSlotStorage(directory, Codec);
        Check(storage.Read(SaveSlot.Manual).Snapshot.Generation == 2, "Quit left the second write uncommitted.");
        string primary = Path.Combine(directory, "manual.json");
        File.WriteAllText(primary, "{");
        await SaveUiReady();
        await Until(() => ButtonNamed("SaveContinue") is { interactable: true }, () => MenuStatus ?? "Continue did not become available.");
        await Screenshot(folder, "continue-enabled");
        var timer = Stopwatch.StartNew();
        Click("SaveContinue");
        await Until(() => Root != null && Root.IsReady && MatchLoadBootstrap.LastLoadSucceeded,
            () => MatchLoadBootstrap.LastError ?? MenuStatus ?? "Continue timeout.");
        double continueMs = timer.Elapsed.TotalMilliseconds;
        await Until(() => MenuStatus?.Contains("Đã tải bản dự phòng lúc") == true, () => MenuStatus ?? "Backup notice missing.");
        Check(Time.timeScale == 0 && Root.GetComponent<SwarmGameBridge>().Simulation.Paused, "Continue did not wait for Resume.");
        var read = storage.Read(SaveSlot.Manual);
        Check(read.UsedBackup && read.Snapshot.Generation == 1 && File.ReadAllText(primary) == "{", "Wrong recovery generation or primary was overwritten.");
        Check(Root.SaveCapture.RequestCapture(1), "Continue verification capture rejected.");
        Same(read.Snapshot, await Captured(Root.SaveCapture), folder);
        await Screenshot(folder, "continued-backup");
        JObject completions = JObject.Parse(ValidateSaveLoadSL5.VerifyLoaded(read.Snapshot, folder));

        AdvancePhase();
        AdvancePhase();
        AdvancePhase();
        await Until(() => !Menu.SaveOperationBlocksNavigation && MenuStatus?.StartsWith("Đã lưu bình minh") == true,
            () => MenuStatus ?? "Dawn autosave timeout.");
        var dawn = storage.Read(SaveSlot.Dawn).Snapshot;
        Check(dawn.Generation == 1 && dawn.Clock.Day == 2 && dawn.Reports.LastAutosavedNight == 1, "Dawn saved the wrong checkpoint.");
        var previousRoot = Root;
        Click("LoadDawn");
        await Until(() => previousRoot == null && Root != null && Root.IsReady && MatchLoadBootstrap.LastLoadSucceeded,
            () => MatchLoadBootstrap.LastError ?? MenuStatus ?? "In-game load timeout.");
        await SaveUiReady();
        Check(Root.SaveCapture.RequestCapture(1), "Dawn verification capture rejected.");
        Same(dawn, await Captured(Root.SaveCapture), folder);
        Check(storage.Read(SaveSlot.Dawn).Snapshot.Generation == 1, "Hydration replayed dawn autosave.");
        Click("ResumeButton");
        Check(Time.timeScale == 1 && !Root.GetComponent<SwarmGameBridge>().Simulation.Paused, "Resume button did not release pause.");
        WriteJson(folder, "ui-read", new { passed = true, pid = Pid, committedBeforeQuit = 2, usedBackupGeneration = 1,
            continueMs, backupNotice = true, canonical = true, dawnAutosave = dawn.Clock.Day, noRepeatedAutosave = true,
            inGameLoad = true, resumed = true, completions });
    }

    static async Task<MatchSaveData> Captured(MatchCaptureService capture)
    {
        await Until(() => !capture.IsPending && !capture.IsCapturing, () => "Capture timeout.");
        Check(capture.LastSnapshot != null, capture.LastError ?? "Empty capture.");
        return capture.LastSnapshot;
    }

    static string SlotFolder(string folder, bool active) => Path.Combine(folder, active ? "Active" : "Small");

    static async Task Write(string folder, int seed)
    {
        await NewMatch(seed);
        var codec = Codec;
        var service = Root.SaveCapture;
        var measurements = new List<object>();
        foreach (bool active in new[] { false, true })
        {
            var writeTimer = new Stopwatch();
            var stages = new Dictionary<SaveCommitStage, double>();
            var storage = new SaveSlotStorage(SlotFolder(folder, active), codec, stage => stages[stage] = writeTimer.Elapsed.TotalMilliseconds);
            int samples = seed == 1 ? 5 : 2;
            if (active)
            {
                var simulation = Root.GetComponent<SwarmGameBridge>().Simulation;
                simulation.Paused = false;
                try { ValidateSaveLoadSL5.Prepare(); }
                finally { simulation.Paused = true; }
            }
            for (int generation = 1; generation <= samples; generation++)
            {
                bool focused = Application.isFocused;
                if (!active || generation != 1) Check(service.RequestCapture(generation), "Capture rejected.");
                var snapshot = await Captured(service);
                MatchLoadBootstrap.ValidateSnapshot(snapshot, Content);
                var timer = Stopwatch.StartNew();
                var encoded = codec.Encode(snapshot);
                double encodeMs = timer.Elapsed.TotalMilliseconds;
                writeTimer.Restart();
                storage.Write(SaveSlot.Manual, snapshot);
                measurements.Add(new
                {
                    active, generation, focused = focused && Application.isFocused, captureMs = service.CaptureMilliseconds,
                    encodeMs, storageWriteMs = writeTimer.Elapsed.TotalMilliseconds,
                    flushMs = stages[SaveCommitStage.TempFlushed] - stages[SaveCommitStage.TempWritten],
                    commitMs = stages[SaveCommitStage.Committed] - stages[SaveCommitStage.BeforeCommit], bytes = encoded.Length,
                    objects = snapshot.Objects.Length, actors = snapshot.Objects.Count(x => x.Actor != null),
                    enemies = snapshot.Objects.Count(x => x.Enemy != null), projectiles = snapshot.Objects.Count(x => x.Projectile != null),
                    resources = snapshot.Objects.Count(x => x.Resource != null),
                    queues = snapshot.Objects.Sum(x => x.Producer?.Queue.Length ?? 0), contentFingerprint = snapshot.ContentFingerprint
                });
            }
        }
        await Screenshot(folder, "source-active");
        WriteJson(folder, "write", new { passed = true, pid = Pid, seed, system = SystemInfo.operatingSystem, cpu = SystemInfo.processorType,
            gpu = SystemInfo.graphicsDeviceName, graphics = SystemInfo.graphicsDeviceType.ToString(), ramMb = SystemInfo.systemMemorySize,
            width = Screen.width, height = Screen.height, quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
            vsync = QualitySettings.vSyncCount, unity = Application.unityVersion, measurements });
    }

    static async Task Screenshot(string folder, string name)
    {
        string path = Path.Combine(folder, name + ".png");
        ScreenCapture.CaptureScreenshot(path);
        await Until(() => File.Exists(path) && new FileInfo(path).Length > 0, () => "Screenshot timeout: " + path);
    }

    static object ReadAndCheckFaults(string folder, SaveCodec codec)
    {
        string active = SlotFolder(folder, true);
        var primary = Path.Combine(active, "manual.json");
        var backup = primary + ".bak";
        var validPrimary = File.ReadAllBytes(primary);
        var validBackup = File.ReadAllBytes(backup);
        var storage = new SaveSlotStorage(active, codec);
        var latest = storage.Read(SaveSlot.Manual).Snapshot;
        var corrupt = validPrimary.Take(validPrimary.Length / 2).ToArray();
        File.WriteAllBytes(primary, corrupt);
        try
        {
            var recovered = storage.Read(SaveSlot.Manual);
            Check(recovered.UsedBackup && recovered.PrimaryError != null && recovered.Snapshot.Generation == latest.Generation - 1,
                "Truncated primary did not recover the preceding generation.");
            Check(File.ReadAllBytes(primary).SequenceEqual(corrupt) && File.ReadAllBytes(backup).SequenceEqual(validBackup),
                "Read mutated the slot files.");
            File.WriteAllBytes(backup, new byte[] { 123 });
            try { storage.Read(SaveSlot.Manual); throw new InvalidOperationException("Double corruption passed."); }
            catch (SaveValidationException) { }
            return new { latest = latest.Generation, recovered = recovered.Snapshot.Generation, primaryError = recovered.PrimaryError, doubleCorruptionRejected = true };
        }
        finally { File.WriteAllBytes(primary, validPrimary); File.WriteAllBytes(backup, validBackup); }
    }

    static void InterruptWrite(string folder)
    {
        var codec = Codec;
        string directory = SlotFolder(folder, true);
        var snapshot = new SaveSlotStorage(directory, codec).Read(SaveSlot.Manual).Snapshot;
        snapshot.Generation++;
        var storage = new SaveSlotStorage(directory, codec, stage =>
        {
            if (stage != SaveCommitStage.TempFlushed) return;
            WriteJson(folder, "interrupt", new { pid = Pid, stage = stage.ToString(), interruptedGeneration = snapshot.Generation });
            // Keep the temp lease open while the launcher ends this exact test process.
            System.Threading.Thread.Sleep(TimeSpan.FromSeconds(35));
            throw new TimeoutException("Launcher did not interrupt the write after flush.");
        });
        storage.Write(SaveSlot.Manual, snapshot);
        throw new InvalidOperationException("Expected process interruption before commit.");
    }

    static void Same(MatchSaveData expected, MatchSaveData actual, string folder)
    {
        var a = JObject.FromObject(expected);
        var b = JObject.FromObject(actual);
        foreach (var key in new[] { "SaveId", "CapturedUtc", "Generation" }) { a.Remove(key); b.Remove(key); }
        if (JToken.DeepEquals(a, b)) return;
        WriteJson(folder, "mismatch", new { expected = a, actual = b });
        throw new InvalidOperationException("Canonical mismatch in " + string.Join(", ", a.Properties().Where(p => !JToken.DeepEquals(p.Value, b[p.Name])).Select(p => p.Name)));
    }

    static async Task Read(string folder, int seed)
    {
        Check(SceneManager.GetActiveScene().name == "MainMenu", "Cold process did not start in MainMenu.");
        var codec = Codec;
        var faults = ReadAndCheckFaults(folder, codec);
        var interrupted = Path.Combine(folder, "interrupt.json");
        if (File.Exists(interrupted))
        {
            string directory = SlotFolder(folder, true);
            var latest = new SaveSlotStorage(directory, codec).Read(SaveSlot.Manual);
            var evidence = JObject.Parse(File.ReadAllText(interrupted));
            Check(File.Exists(Path.Combine(directory, "manual.json.tmp")) && !latest.UsedBackup
                && latest.Snapshot.Generation + 1 == (long)evidence["interruptedGeneration"], "Uncommitted temp affected the verified slot.");
        }
        var measurements = new List<object>();
        MatchSaveData loaded = null;
        foreach (bool active in new[] { false, true })
        for (int i = 0; i < (seed == 1 ? 5 : 1); i++)
        {
            if (Root != null)
            {
                await Until(() => !Menu.SaveOperationBlocksNavigation, () => "Menu stayed busy after hydrating.");
                Menu.ReturnToMenu();
                await Until(() => SceneManager.GetActiveScene().name == "MainMenu", () => "Return to menu timeout.");
            }
            string directory = SlotFolder(folder, active);
            bool useBackup = active && i == 0;
            string primary = Path.Combine(directory, "manual.json");
            byte[] original = useBackup ? File.ReadAllBytes(primary) : null;
            if (useBackup) File.WriteAllText(primary, "{");
            try
            {
                bool focused = Application.isFocused;
                var elapsed = Stopwatch.StartNew();
                var read = new SaveSlotStorage(directory, codec).Read(SaveSlot.Manual);
                double readMs = elapsed.Elapsed.TotalMilliseconds;
                Check(read.UsedBackup == useBackup, "Wrong slot generation selected.");
                var encoded = codec.Encode(read.Snapshot);
                elapsed.Restart();
                MatchLoadBootstrap.LoadFromMenu(encoded, Content);
                double decodeAndScheduleMs = elapsed.Elapsed.TotalMilliseconds;
                await Until(() => Root != null && Root.IsReady && MatchLoadBootstrap.LastLoadSucceeded, () => MatchLoadBootstrap.LastError ?? Root?.LastError ?? "Load timeout.");
                var root = Root;
                var bridge = root.GetComponent<SwarmGameBridge>();
                var generator = UnityEngine.Object.FindFirstObjectByType<ProceduralMapAuthoring>();
                double hydrateAndSceneMs = elapsed.Elapsed.TotalMilliseconds - decodeAndScheduleMs;
                Check(bridge.Simulation.Paused && Time.timeScale == 0, "Loaded match was not paused.");
                Check(root.SaveCapture.RequestCapture(1), "Recapture rejected.");
                var recaptured = await Captured(root.SaveCapture);
                Same(read.Snapshot, recaptured, folder);
                loaded = read.Snapshot;
                var world = World.DefaultGameObjectInjectionWorld;
                measurements.Add(new
                {
                    active, cycle = i + 1, focused = focused && Application.isFocused,
                    readMs, decodeAndScheduleMs, hydrateAndSceneMs,
                    loadApiMs = decodeAndScheduleMs + hydrateAndSceneMs, root.InitializeMilliseconds, root.BindMilliseconds,
                    generator.SavedMapMilliseconds, bridge.RestoreEntitiesMilliseconds, bridge.RestoreCachesMilliseconds,
                    entities = world.EntityManager.UniversalQuery.CalculateEntityCount(),
                    materials = Resources.FindObjectsOfTypeAll<Material>().Length, unityAllocatedBytes = Profiler.GetTotalAllocatedMemoryLong(),
                    managedUsedBytes = Profiler.GetMonoUsedSizeLong(), paused = true, canonical = true, usedBackup = useBackup
                });
                if (useBackup) await Screenshot(folder, "loaded-backup");
            }
            finally
            {
                if (useBackup) File.WriteAllBytes(primary, original);
            }
        }
        JObject completions = JObject.Parse(ValidateSaveLoadSL5.VerifyLoaded(loaded, folder));
        await Screenshot(folder, "after-completions");
        WriteJson(folder, "read", new { passed = true, pid = Pid, seed = loaded.Map.Seed, requestedSeed = loaded.Map.RequestedSeed,
            faults, uncommittedTempIgnored = File.Exists(interrupted), measurements, completions });
    }
}
