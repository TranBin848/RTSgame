using System.Collections;
using System.Threading.Tasks;
using RTS.ProceduralGeneration;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class KingdomLoading : MonoBehaviour
{
    static KingdomLoading current;
    static KingdomLoading standby;
    public static bool Active => current != null;

    // Keep the prepared instance in MainMenu until Play claims it.
    public static IEnumerator Warmup()
    {
        var request = Resources.LoadAsync<GameObject>("LoadingScreen");
        yield return request;
        if (!Active && !standby && SceneManager.GetActiveScene().name == "MainMenu")
            standby = Prepare(request.asset as GameObject);
    }

    LoadingArt art;
    LoadingScreen screen;
    double start;
    const float HoldSeconds = .55f;
    float age, elapsed, exitTime;
    bool ready, restoring;
    bool started, taken;
    MapGenerationSettingsData settings;
    MapData map;
    double coreMs;
    GameObject[] views, originals;
    RTS.DOTS.SwarmSimulationSystem simulation;
    AsyncOperation operation;

    static KingdomLoading Prepare(GameObject prefab)
    {
        if (!prefab || !prefab.TryGetComponent<KingdomLoading>(out var loader))
        {
            Debug.LogError("LoadingScreen prefab or KingdomLoading component missing.");
            return null;
        }
        var instance = Instantiate(loader);
        try
        {
            instance.screen = instance.GetComponent<LoadingScreen>();
            instance.art = instance.screen.Art;
            instance.screen.Initialize();
            instance.screen.Draw(0, 0, 0, 0, "Reading the chronicles");
            return instance;
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
            Destroy(instance.gameObject);
            return null;
        }
    }

    public static void Show()
    {
        if (Active) return;
        current = standby ? standby : Prepare(Resources.Load<GameObject>("LoadingScreen"));
        standby = null;
        if (!current) return;
        DontDestroyOnLoad(current.gameObject);
        current.start = Time.realtimeSinceStartupAsDouble;
        current.screen.Begin();
    }

    public static void Cancel()
    {
        if (!Active) return;
        Destroy(current.gameObject);
        current = null;
    }

    public static void Begin(bool restore)
    {
        if (!Application.CanStreamedLevelBeLoaded("ProceduralGame"))
            throw new System.InvalidOperationException("ProceduralGame is missing from build settings.");
        Show();
        if (!Active) { SceneManager.LoadScene("ProceduralGame"); return; }
        if (current.started) return;
        current.started = true;
        current.restoring = restore;
        current.StartCoroutine(current.Load(restore));
    }

    void OnDestroy()
    {
        if (operation != null && !operation.isDone) operation.allowSceneActivation = true;
        if (current == this) current = null;
        if (standby == this) standby = null;
    }

    string Caption(float progress)
    {
        if (progress >= 1) return "The gates are open";
        if (progress >= .8f) return "Opening the gates";
        if (progress >= .55f) return restoring ? "Reuniting the garrison" : "Gathering the settlers";
        if (progress >= .25f) return restoring ? "Restoring the settlement" : "Planting forests and marking mines";
        return restoring ? "Reading the chronicles" : "Charting the frontiers";
    }

    void Update()
    {
        if (current != this) return;
        // Never fast-forward the visual clock to catch up after a long activation frame.
        float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
        age += dt;
        float entrance = Mathf.SmoothStep(0, 1, age / screen.EntranceSeconds);
        // Let the backdrop cover scene activation. On slow loads start the stories anyway.
        if (age >= screen.EntranceSeconds && (ready || age >= screen.EntranceSeconds + 1.5f))
        {
            if (elapsed == 0) screen.StartStories((float)(Time.realtimeSinceStartupAsDouble - start), HoldSeconds);
            float limit = ready ? screen.Duration : screen.Duration * .94f;
            elapsed = Mathf.Min(limit, elapsed + dt);
        }
        float t = elapsed / screen.Duration;
        float progress = .65f * t + .35f * Mathf.SmoothStep(0, 1, t);
        if (ready && t >= 1) exitTime += dt;
        float exit = Mathf.Clamp01((exitTime - HoldSeconds) / screen.ExitSeconds);
        screen.Draw(age, elapsed, entrance, progress, Caption(progress), exit);
    }

    IEnumerator Load(bool restore)
    {
        yield return null;
        Task<MapData> work = null;
#if !UNITY_WEBGL || UNITY_EDITOR
        if (!restore && art.Settings && !ProceduralMapAuthoring.BenchmarkForceExhaustion)
        {
            settings = art.Settings.ToData();
            settings.Seed = ProceduralMapAuthoring.BenchmarkSeedOverride ?? ProceduralMapAuthoring.NextMatchSeed ?? settings.Seed;
            settings.Preset = ProceduralMapAuthoring.BenchmarkPresetOverride ?? settings.Preset;
            var input = settings;
            work = Task.Run(() =>
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                bool ok = new ProceduralMapGenerator().TryGenerate(input,out var result,out _);
                coreMs = timer.Elapsed.TotalMilliseconds;
                return ok ? result : null;
            });
        }
#endif
        while (age < screen.EntranceSeconds) yield return null;
        Time.timeScale = 0;
        try
        {
            operation = SceneManager.LoadSceneAsync("ProceduralGame");
            if (operation == null) throw new System.InvalidOperationException("Cannot load ProceduralGame.");
        }
        catch (System.Exception error)
        {
            Time.timeScale = 1;
            if (restore) MatchLoadBootstrap.AbortMenuLoad(error.Message);
            ProceduralMapAuthoring.NextMatchSeed = null;
            var menu = FindFirstObjectByType<GameFlowMenu>();
            if (menu) menu.LoadingFailed(error.Message);
            Cancel();
            yield break;
        }
        operation.allowSceneActivation = false;
        while (work != null && !work.IsCompleted) yield return null;
        if (work != null && work.IsFaulted) Debug.LogWarning(work.Exception);
        if (work != null && work.Status == TaskStatus.RanToCompletion) map = work.Result;
        if (map != null) yield return PrepareViews();
        while (operation.progress < .9f) yield return null;
        yield return null;
        double activation = Time.realtimeSinceStartupAsDouble;
        operation.allowSceneActivation = true;
        yield return operation;
        yield return null;
        if (simulation == null && !ProceduralMapRuntime.HasFailed)
        {
            ProceduralMapRuntime.FailComposition("Gameplay did not report ready.");
            if (restore) MatchLoadBootstrap.Recover("Gameplay did not report ready.");
        }
        if (ProceduralMapRuntime.HasFailed) { Cancel(); yield break; }
        Debug.Log($"[KingdomLoading] restore={restore} ready={Time.realtimeSinceStartupAsDouble-start:F3}s activation through first frame={(Time.realtimeSinceStartupAsDouble-activation)*1000:F1}ms views={(taken ? views?.Length : 0)}");
        ready = true;
        while (exitTime < HoldSeconds + screen.ExitSeconds) yield return null;
        yield return null;
        Debug.Log($"[KingdomLoading] stories={screen.StoryCount} duration={screen.Duration:F1}s total={Time.realtimeSinceStartupAsDouble-start:F2}s");
        if (!restore) { Time.timeScale = 1; simulation.Paused = false; }
        Cancel();
    }

    IEnumerator PrepareViews()
    {
        var pool = new GameObject("Staged resources");
        pool.SetActive(false);
        pool.transform.SetParent(transform,false);
        views = new GameObject[map.Resources.Count];
        originals = new GameObject[views.Length];
        var budget = System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<views.Length;i++)
        {
            var p = map.Resources[i];
            var prefab = p.Kind switch {
                ProceduralResourceKind.Tree => art.Tree,
                ProceduralResourceKind.Sheep => art.Sheep,
                ProceduralResourceKind.Gold when art.Gold.Length>0 => art.Gold[Mathf.Clamp(p.VariantId,0,art.Gold.Length-1)],
                _ => null
            };
            originals[i] = prefab;
            if (prefab) views[i] = Instantiate(prefab,pool.transform,false);
            if (budget.Elapsed.TotalMilliseconds < 3) continue;
            yield return null;
            budget.Restart();
        }
    }

    internal static bool TakeMap(ProceduralMapSettings source, MapGenerationSettingsData input, out MapData result, out double ms)
    {
        result = null;
        ms = 0;
        if (!Active || current.map == null || current.taken || current.art.Settings != source ||
            input.Seed != current.settings.Seed || input.Preset != current.settings.Preset ||
            input.FrontierEconomy != current.settings.FrontierEconomy) return false;
        current.taken = true;
        result = current.map;
        ms = current.coreMs;
        return true;
    }

    internal static GameObject TakeView(int i, GameObject prefab, Vector3 position, Transform parent)
    {
        if (!Active || !current.taken || current.originals[i] != prefab) return null;
        var view = current.views[i];
        if (!view) return null;
        view.transform.SetPositionAndRotation(position,Quaternion.identity);
        view.transform.SetParent(parent,true);
        view.transform.localScale = prefab.transform.localScale;
        current.views[i] = null;
        return view;
    }

    internal static void Ready(GameSceneCompositionRoot root, ProceduralMapAuthoring generator, RTS.DOTS.SwarmSimulationSystem swarm)
    {
        if (!Active || !root.IsReady) return;
        current.simulation = swarm;
        Debug.Log($"[KingdomLoading] ms core={generator.CoreMilliseconds:F1} terrain={generator.TerrainMilliseconds:F1} resources={generator.ResourceMilliseconds:F1} nav={generator.NavigationMilliseconds:F1} saved={generator.SavedMapMilliseconds:F1} init={root.InitializeMilliseconds:F1} bind={root.BindMilliseconds:F1}");
    }
}
