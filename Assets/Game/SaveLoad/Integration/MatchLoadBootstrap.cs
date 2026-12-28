using System;
using System.Linq;
using RTS.SaveLoad;
using UnityEngine;
using UnityEngine.SceneManagement;

// Application bootstrap owns detached data across scene load, never scene service references.
public static class MatchLoadBootstrap
{
    public static MatchSaveData Pending { get; private set; }
    public static bool IsLoading => Pending != null;
    public static string LastError { get; private set; }
    public static bool LastLoadSucceeded { get; private set; }
    public static bool LastRollbackSucceeded { get; private set; }
    public static bool HasUnrecoverableFailure { get; private set; }
    internal static bool IsRestoringCheckpoint { get; private set; }
    static MatchSaveData s_Checkpoint;
    internal static MatchPauseState PreviousPause { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        ClearTransaction();
        LastError = null;
        LastLoadSucceeded = LastRollbackSucceeded = HasUnrecoverableFailure = false;
    }

    static void ClearTransaction()
    {
        Pending = s_Checkpoint = null;
        IsRestoringCheckpoint = false;
        PreviousPause = default;
    }

    public static void ValidateSnapshot(MatchSaveData save, SaveContentCatalog content)
    {
        SaveValidator.Validate(save, content.BuildRuntimeCatalog());
        ValidateTimeline(save, content.Clock);
        var settings = JsonUtility.FromJson<RTS.ProceduralGeneration.MapGenerationSettingsData>(save.Map.SettingsJson);
        var settingsToken = Newtonsoft.Json.Linq.JObject.Parse(save.Map.SettingsJson);
        foreach (var token in settingsToken.Descendants().Where(x => x.Type == Newtonsoft.Json.Linq.JTokenType.Float))
        { double value = (double)token; if (double.IsNaN(value) || double.IsInfinity(value)) throw new SaveValidationException("Non-finite map settings."); }
        string settingsError = RTS.ProceduralGeneration.MapGenerationSettingsValidator.Validate(settings);
        if (settingsError != null || settings.Seed != save.Map.Seed || settings.Width != save.Map.Width || settings.Height != save.Map.Height)
            throw new SaveValidationException("Invalid saved generation settings: " + settingsError);
        int version=settings.Preset==RTS.ProceduralGeneration.MapLayoutPreset.LegacyMainland?1
            :settings.Preset==RTS.ProceduralGeneration.MapLayoutPreset.StrategicRegions?3:4;
        if(version!=save.Map.GeneratorVersion)throw new SaveValidationException("Saved preset/version mismatch.");
        if(version==4)
        {
            foreach(RTS.ProceduralGeneration.ProceduralResourceKind kind in Enum.GetValues(typeof(RTS.ProceduralGeneration.ProceduralResourceKind)))
            {
                int start=kind==RTS.ProceduralGeneration.ProceduralResourceKind.Tree?settings.StartingTreeCount
                    :kind==RTS.ProceduralGeneration.ProceduralResourceKind.Gold?settings.StartingGoldCount:settings.StartingSheepCount;
                if(save.Map.Placements.Count(p=>p.IsStartingResource&&p.Kind==(int)kind)!=start)
                    throw new SaveValidationException("Saved starting resource budget mismatch.");
                for(int id=1;id<5;id++)
                    if(save.Map.Placements.Count(p=>!p.IsStartingResource&&p.Kind==(int)kind&&save.Map.RegionIds[p.Y*settings.Width+p.X]==id)
                        !=RTS.ProceduralGeneration.ProceduralMapGenerator.FourFrontiersBudget(settings,id,kind))
                        throw new SaveValidationException("Saved regional resource budget mismatch.");
                if(save.Map.Placements.Any(p=>!p.IsStartingResource&&p.Kind==(int)kind&&save.Map.RegionIds[p.Y*settings.Width+p.X]==0))
                    throw new SaveValidationException("Unexpected outer resource in Start region.");
            }
        }
        var objects = save.Objects.ToDictionary(x => x.Id);
        var claims = save.Objects.Where(x => x.Worker?.Node > 0).GroupBy(x => x.Worker.Node).ToDictionary(x => x.Key, x => x.Count());
        var unlocked = save.Player.UnlockedTechnologyIds.ToHashSet(StringComparer.Ordinal);
        var techs = content.Research.ToCatalog();
        if (techs.Count(t => t.Combined && (unlocked.Contains(t.Id) || save.Player.ActiveTechnologyId == t.Id)) > 1)
            throw new SaveValidationException("Multiple combined technologies.");
        foreach (var tech in techs)
            if ((unlocked.Contains(tech.Id) || save.Player.ActiveTechnologyId == tech.Id)
                && ((!string.IsNullOrEmpty(tech.Prerequisite) && !unlocked.Contains(tech.Prerequisite))
                    || (tech.Combined && !unlocked.Contains(tech.SecondPrerequisite))))
                throw new SaveValidationException("Missing research prerequisite.");
        if (save.Player.ActiveTechnologyId != null)
        {
            var tech = techs.Single(x => x.Id == save.Player.ActiveTechnologyId);
            var hall = objects[save.Player.ResearchTownHall];
            if (save.Player.ResearchElapsed >= tech.Duration || hall.Body.Faction != 0 || hall.Construction?.Active != false)
                throw new SaveValidationException("Invalid active research progress or Hall.");
        }
        foreach (var obj in save.Objects)
        {
            var prefab = content.ResolvePrefab(obj.DefinitionId);
            if (content.DefinitionFor(prefab) != obj.DefinitionId) throw new SaveValidationException("Invalid prefab resolver.");
            if (obj.Enemy != null && content.NativeDefinition(obj.Enemy.VisualId, false) != obj.DefinitionId)
                throw new SaveValidationException("Enemy definition/visual mismatch.");
            if (obj.Projectile is { } shot && (content.NativeDefinition(shot.VisualId, true) != obj.DefinitionId
                || shot.Age >= shot.Lifetime && !shot.Consumed))
                throw new SaveValidationException("Invalid projectile visual or lifetime.");
            if (obj.Resource is { } resource && resource.Claims != (claims.TryGetValue(obj.Id, out int count) ? count : 0))
                throw new SaveValidationException("Resource claims do not match worker assignments.");
            if (obj.Worker is { } worker && worker.Carried > 0 && !worker.Profiles.Any(x => x.ResourceType == worker.ResourceType))
                throw new SaveValidationException("Worker cargo has no gathering profile.");
            if (obj.Construction?.RequestId > 0)
            {
                var action = content.ResolveAction(obj.Construction.ActionId) as BuildActionSo;
                if (action == null || action.StructureUnitPrefab == null || action.StructureUnitPrefab.gameObject != prefab
                    || !obj.Construction.Active && !obj.Construction.Finished)
                    throw new SaveValidationException("Construction definition/action mismatch.");
            }
            if (obj.Producer is { } producer)
                foreach (var request in producer.Queue)
                    if (prefab.GetComponent<ProductionBuilding>() is not { } building
                        || !building.TryGetTrainingDefinition(content.ResolveAction(request.ActionId), out var unitPrefab, out _)
                        || content.DefinitionFor(unitPrefab) != request.PrefabId
                        || producer.RequiresArchery && !unlocked.Contains("military_archery"))
                        throw new SaveValidationException("Training action, producer and prefab must match the catalog.");
        }
        if (save.Player.Wallet.Wood > int.MaxValue || save.Player.Wallet.Gold > int.MaxValue || save.Player.Wallet.Meat > int.MaxValue)
            throw new SaveValidationException("Wallet exceeds native integer range.");
    }

    static void ValidateTimeline(MatchSaveData save, DayNightCycleDefinition clock)
    {
        var phase = (DayNightPhase)save.Clock.Phase;
        var duration = save.Wave.OutpostCount > 0 ? DayNightCycleDefinition.ConquestDuration(phase)
            : DayNightCycleManager.PhaseDuration(clock, phase);
        if (!float.IsFinite(duration) || save.Clock.Elapsed >= duration)
            throw new SaveValidationException("Saved clock exceeds its phase duration.");

        var plan = Resources.Load<TacticalNightPlan>("ProceduralNightPlan");
        if (plan == null || save.Map.Gateways.Length == 0 || plan.WaveSeed != save.Wave.WaveSeed)
            throw new SaveValidationException("Saved wave schedule does not match the procedural tactical plan.");
        plan.Validate();
        if (save.Player.SurvivalNights != plan.Nights.Length)
            throw new SaveValidationException("Saved objective does not match the tactical plan.");
        var wave = save.Wave;
        // Day and Dusk keep the previous night's cursor until the next Night transition.
        int scheduleDay = phase == DayNightPhase.Night ? save.Clock.Day : save.Clock.Day - 1;
        if (wave.OutpostCount > 0)
        {
            int regions = save.Map.Regions.Length;
            bool preview = FourRivalsPreview.IsPreviewLayout(regions, wave.OutpostCount);
            if ((!preview && wave.OutpostCount != regions - 1) || wave.WaveIndex != 0 || wave.StartedWaveCount != 0)
                throw new SaveValidationException("Invalid conquest layout or cursor.");
            if (preview || wave.RivalCampaign) FourRivalsPreview.Load(wave.RivalCampaign);
        }
        else if (scheduleDay == 0)
        {
            if (wave.WaveIndex != 0 || wave.SpawnedInWave != 0 || wave.StartedWaveCount != 0
                || wave.SpawnTimer != 0 || wave.DelayTimer != 0 || wave.FailedSpawnAttempts != 0 || wave.FallbackSpawnCount != 0)
                throw new SaveValidationException("Wave progress precedes the first night.");
        }
        else
        {
            var night = plan.ForDay(scheduleDay);
            int quota = wave.WaveIndex < night.Counts.Length ? night.Counts[wave.WaveIndex] : 0;
            if (wave.WaveIndex > night.Counts.Length || wave.SpawnedInWave > quota
                || wave.StartedWaveCount != wave.WaveIndex + (wave.SpawnedInWave > 0 ? 1 : 0)
                || wave.SpawnTimer < 0 || wave.SpawnTimer > Mathf.Max(night.SpawnInterval, .5f)
                || wave.DelayTimer > night.Delay || wave.DelayTimer > 0 && wave.SpawnTimer != 0)
                throw new SaveValidationException("Invalid tactical wave cursor or timer.");
        }

        var reports = save.Reports;
        if (reports.PreviousPhase != save.Clock.Phase || reports.CompletedNight != save.Clock.Day - 1
            || reports.WarningConsumedDay != save.Clock.Day - (phase == DayNightPhase.Day ? 1 : 0)
            || reports.PreviousDawn.ExploredCells > save.Map.Explored.Count(x => x != 0)
            || reports.LatestNight.ExploredCells > reports.PreviousDawn.ExploredCells
            || !Within(reports.LatestNight.Statistics, reports.PreviousDawn.Statistics)
            || !Within(reports.PreviousDawn.Statistics, save.Player.Statistics)
            || reports.CompletedNight == 0 && (!reports.PreviousDawn.Equals(default(ReportSnapshotData))
                || !reports.LatestNight.Equals(default(ReportSnapshotData))))
            throw new SaveValidationException("Saved report baseline does not match clock or match totals.");
    }

    static bool Within(ResourceAmounts a, ResourceAmounts b) => a.Wood <= b.Wood && a.Gold <= b.Gold && a.Meat <= b.Meat;
    static bool Within(StatisticsSaveData a, StatisticsSaveData b) => Within(a.Deposited, b.Deposited)
        && Within(a.Spent, b.Spent) && Within(a.Granted, b.Granted) && a.UnitsLost <= b.UnitsLost
        && a.WorkersLost <= b.WorkersLost && a.EnemiesKilled <= b.EnemiesKilled
        && a.SupplyArrows <= b.SupplyArrows && a.IssuedCrates <= b.IssuedCrates && a.ResearchCompleted <= b.ResearchCompleted && a.TownHallDamage <= b.TownHallDamage;

    public static void LoadFromMenu(byte[] encoded, SaveContentCatalog content)
        => BeginMenuLoad(() => new SaveCodec(content.BuildRuntimeCatalog()).Decode(encoded), content);

    internal static void LoadFromMenu(MatchSaveData save, SaveContentCatalog content)
        => BeginMenuLoad(() => save, content);

    static void BeginMenuLoad(Func<MatchSaveData> read, SaveContentCatalog content)
    {
        if (IsLoading || SceneManager.GetActiveScene().name != "MainMenu")
            throw new InvalidOperationException("Menu load requires MainMenu and no active load.");
        Reset();
        try
        {
            var save = read();
            ValidateSnapshot(save, content);
            Pending = save;
            KingdomLoading.Begin(true);
        }
        catch (Exception error) { ClearTransaction(); LastError = error.Message; throw; }
    }

    internal static void AbortMenuLoad(string message)
    {
        ClearTransaction();
        LastError = message;
    }

    internal static void LoadOverMatch(MatchSaveData incoming, MatchSaveData checkpoint, MatchPauseState pause)
    {
        Reset();
        Pending = incoming;
        s_Checkpoint = checkpoint;
        PreviousPause = pause;
        try { SceneManager.LoadScene("ProceduralGame"); }
        catch (Exception error) { ClearTransaction(); LastError = error.Message; throw; }
    }

    internal static void Complete()
    {
        LastRollbackSucceeded = IsRestoringCheckpoint;
        LastLoadSucceeded = !IsRestoringCheckpoint;
        ClearTransaction();
    }

    // Called from LateUpdate so a failure in Awake never starts a nested scene load.
    internal static void Recover(string error)
    {
        if (s_Checkpoint != null)
        {
            LastError = error;
            Pending = s_Checkpoint;
            s_Checkpoint = null;
            IsRestoringCheckpoint = true;
            try { SceneManager.LoadScene("ProceduralGame"); }
            catch (Exception recovery) { Recover(recovery.Message); }
            return;
        }

        LastError = IsRestoringCheckpoint ? $"Load failed: {LastError}. Rollback failed: {error}" : error;
        HasUnrecoverableFailure = true;
        ClearTransaction();
    }

    internal static void LeaveFailedMatch() => HasUnrecoverableFailure = false;
}

internal struct MatchPauseState
{
    public float TimeScale;
    public bool SimulationPaused, CameraLocked, PausePanel, OptionsPanel;
}
