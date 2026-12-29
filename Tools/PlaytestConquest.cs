// Unity MCP csharp-exec, full class mode. Run only in a disposable Editor Play session.
// The log includes the final phase and finished technologies. Exit Play after the trials.
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;
using RTS.DOTS;

public static class ConquestTrial
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    static T Asset<T>(string id) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>("Assets/Game/ScriptableObjects/Units/" + id + "Action.asset");
    public static async Task<string> Run(int seed, bool fresh = true, int limit = 15, int seconds = 265,
        bool closeRally = false, bool siegeTower = true, bool letTowerLead = false, bool earlySiege = false,
        bool preferCoreSite = false, int firstTowerHoldDay = 6, bool siegeApproach = false,
        int siegeSiteX = 0, int siegeSiteY = 0, bool homeDefense = false,
        bool requireRivalCampaign = false, int researchCap = int.MaxValue, bool skipTowerResearch = false,
        bool offerPeace = false, bool prioritizeArchery = false)
    {
        if (!EditorApplication.isPlaying) throw new Exception("Play Mode required");
        if (homeDefense)
        {
            siegeTower = false;
            siegeApproach = false;
        }
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var suppress = typeof(GameFlowMenu).GetProperty("ValidationSuppressAutosave", flags);
        var seedOverride = typeof(ProceduralMapAuthoring).GetProperty("BenchmarkSeedOverride", flags);
        var log = new System.Text.StringBuilder();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        suppress.SetValue(null, true);
        try
        {
            if (fresh)
            {
                seedOverride.SetValue(null, seed);
                Time.timeScale = 0;
                var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("ProceduralGame");
                while (!op.isDone || Find<GameSceneCompositionRoot>()?.IsReady != true)
                {
                    if (watch.Elapsed.TotalSeconds > 25) throw new Exception(Find<GameSceneCompositionRoot>()?.LastError ?? "startup timeout");
                    await Task.Delay(25);
                }
            }
            var root = Find<GameSceneCompositionRoot>(); var bridge = Find<SwarmGameBridge>(); var gp = bridge.Gameplay;
            var em = gp.EntityManager; var game = Find<GameManager>(); var clock = Find<DayNightCycleManager>();
            var map = Find<TilemapManager>(); var fog = Find<FogOfWarManager>(); var hall = Find<TownHall>(); var home = hall.transform.position;
            var waves = Find<EnemyWaveManager>();
            if (Find<ProceduralMapAuthoring>().GeneratedMap.Seed != seed || gp.OutpostCount != 4
                || requireRivalCampaign && !waves.CaptureSaveState().RivalCampaign)
                throw new Exception("wrong seed/mode");
            var barracks = Asset<BuildActionSo>("BuildBarrack"); var range = Asset<BuildActionSo>("BuildArcheryRange");
            var towerAction = Asset<BuildActionSo>("BuildTower");
            var villager = Asset<SpawnVillagerActionSO>("SpawnVillager"); var warrior = Asset<SpawnWarriorActionSO>("SpawnWarrior");
            var archer = Asset<SpawnArcherActionSO>("SpawnArcher"); var monk = Asset<SpawnMonkActionSO>("SpawnMonk");
            using var mobs = em.CreateEntityQuery(typeof(SwarmAgent), typeof(CombatBody));
            using var nodes = em.CreateEntityQuery(typeof(GameplayResource));
            // Prioritize economic upgrades, archery and a synergy, then keep researching beyond rank three.
            var plan = "economy_tools economy_cargo military_archery expansion_tower economy_road military_hold titan_blood giant_spear army_of_giants expansion_fortify twin_turret frost_tower military_training military_volley triple_shot arcane_split arcane_giant wide_slash blade_wave golden_fever economy_dusk giant_axe battle_workers adrenaline_rush earth_splitter".Split(' ');
            var all = Enumerable.Range(0, gp.TechnologyCount).Select(i => gp.GetTechnologyId(i)).ToArray();
            var preferredOrder = prioritizeArchery ? new[] { "military_archery" }.Concat(plan) : plan;
            var researchOrder = preferredOrder.Concat(all).Distinct().ToArray();
            int lastRemaining = gp.RemainingOutposts;
            bool shrineWasProtected = gp.StrongholdSupplyProtected;
            int phase = -1, targetId = 0; float next = 0, attackTime = 0; var research = root.Research;
            var startConstruction = typeof(GameManager).GetMethod("TryStartConstruction", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingMethodException(nameof(GameManager), "TryStartConstruction");
            var rally = new HashSet<Entity>();
            var last = new Dictionary<Entity, (Entity node, float start)>();
            var failed = new Dictionary<Entity, float>();
            bool towerOrdered = false;
            bool towerCompleted = false;
            int towerShots = 0;
            int stuckRetasks = 0;
            var workerProgress = new Dictionary<Entity, (float2 pos, WorkPhase phase, float time, bool reported)>();
            int immobile = 0;
            float towerCoverUntil = 0;
            float nextBuilderCheck = 0;
            int towerWorkers = 0;
            int towerCamp = 0;
            int towerFoundationDay = 0;
            float nextTowerSiteCheck = 0;
            Entity siegeBuilder = Entity.Null;
            float siegeBuilderDeadline = 0;
            var raidTraffic = new Dictionary<(int camp, Vector2Int cell), int>();
            string Status() => $"day={clock.CurrentDay} {clock.CurrentPhase} {clock.SavePhaseElapsed:F1}s outcome={gp.Outcome} remaining={gp.RemainingOutposts} hall={(hall ? hall.CurrentHealth : 0)} nodes={gp.ConquestResearch.Completed} wallet={game.Wood}/{game.Gold}/{game.Meat}";
            bool Ready(ProductionBuilding p) => p && !p.isUnderConstruction && em.HasBuffer<TrainingRequest>(p.DotsEntity) && em.GetBuffer<TrainingRequest>(p.DotsEntity).Length == 0;
            bool AvailableBuilder(WorkerUnit worker) => gp.TryGetWorker(worker.DotsEntity, out var state)
                && state.Phase is not (WorkPhase.Constructing or WorkPhase.ReturningToShelter or WorkPhase.Sheltered);
            bool Build(BuildActionSo act, WorkerUnit w, Vector3? forwardPosition = null)
            {
                var quote = game.QuoteConstruction(act);
                if (!game.CanBuild(act) || game.Gold < quote.Gold || game.Wood < quote.Wood) return false;
                if (forwardPosition.HasValue) return TryBuildAt(forwardPosition.Value);
                for (int d = 4; d <= 9; d++)
                    for (int x = -d; x <= d; x++)
                        for (int y = d; y >= -d; y--)
                            if (Math.Max(Math.Abs(x), Math.Abs(y)) == d && TryBuildAt(home + new Vector3(x, y))) return true;
                return false;

                bool TryBuildAt(Vector3 position)
                {
                    var pp = new PlacementProcess(act, map, position, fog);
                    if (!pp.TryGetPlacementPosition(out var pos)) return false;
                    if (forwardPosition.HasValue)
                    {
                        if (!fog.IsWorldPositionExplored(pos)) return false;
                    }
                    else
                    {
                        var center = Vector3Int.RoundToInt(pos);
                        for (int a = -2; a <= 2; a++)
                            for (int b = -2; b <= 2; b++)
                                if (!map.CanPlaceTiles(center + new Vector3Int(a, b, 0))) return false;
                    }
                    if (!(bool)startConstruction.Invoke(game, new object[] { act, pos, w })) return false;
                    log.AppendLine($"day={clock.CurrentDay} build {act.name} {pos}");
                    return true;
                }
            }
            log.AppendLine($"seed={seed} {Status()}");
            Time.timeScale = 21;
            while (!gp.IsMatchOver && clock.CurrentDay <= limit && watch.Elapsed.TotalSeconds < seconds
                && (!letTowerLead || towerShots == 0))
            {
                if (shrineWasProtected && !gp.StrongholdSupplyProtected)
                {
                    shrineWasProtected = false;
                    log.AppendLine("shrine " + Status());
                }
                if (Time.timeScale == 0 || bridge.Simulation.Paused)
                {
                    var arrival = GameObject.Find("Rival arrival");
                    if (arrival)
                    {
                        string label = offerPeace ? "Offer peace" : "Stand firm";
                        var choice = arrival.GetComponentsInChildren<UnityEngine.UI.Button>()
                            .FirstOrDefault(button => button.GetComponentInChildren<UnityEngine.UI.Text>()?.text == label);
                        if (choice)
                        {
                            log.AppendLine($"arrival {label} {Status()}");
                            choice.onClick.Invoke();
                        }
                    }
                    var report = Find<MatchDialogView>();
                    if (report && report.name.Contains("NightReport")) report.Footer.onClick.Invoke();
                    await Task.Delay(30); continue;
                }
                if (Time.time < next) { await Task.Delay(15); continue; }
                next = Time.time + 1.5f;
                var units = game.GetFriendlyUnits(true).Where(u => u && u.IsDotsControlled && u.CurrentHealth > 0).ToArray();
                var workers = units.OfType<WorkerUnit>().OrderBy(w => w.DotsEntity.Index).ToArray();
                foreach (var worker in workers)
                {
                    var idWorker = worker.DotsEntity;
                    if (!gp.TryGetActor(idWorker, out var order, out var position)
                        || !gp.TryGetWorker(idWorker, out var job)
                        || order.State != GameplayState.Moving || order.Moving == 0)
                    { workerProgress.Remove(idWorker); continue; }
                    if (!workerProgress.TryGetValue(idWorker, out var tracked) || tracked.phase != job.Phase
                        || math.distancesq(tracked.pos, position.Position) > .09f)
                        workerProgress[idWorker] = (position.Position, job.Phase, Time.time, false);
                    else if (!tracked.reported && Time.time - tracked.time >= 12)
                    {
                        immobile++;
                        workerProgress[idWorker] = (tracked.pos, tracked.phase, tracked.time, true);
                        log.AppendLine($"day={clock.CurrentDay} immobile worker={idWorker.Index} job={job.Phase} at={position.Position} to={order.Destination}");
                    }
                }
                if (siegeBuilder != Entity.Null && (Time.time >= siegeBuilderDeadline
                    || !workers.Any(w => w.DotsEntity == siegeBuilder && AvailableBuilder(w))))
                    siegeBuilder = Entity.Null;
                var army = units.OfType<WarriorUnit>().ToArray();
                int m = army.Count(u => u is MonkUnit), a = army.Count(u => u is RangerUnit) - m, s = army.Length - a - m;
                var bar = Find<Barrack>(); var bow = Find<ArcheryRange>();
                var tower = Find<TowerUnit>();
                if (tower && !tower.isUnderConstruction && gp.TryGetActor(tower.DotsEntity, out var towerActor, out var towerBody))
                {
                    if (towerActor.Strikes > 0 && towerShots == 0)
                    {
                        Find<CameraController>().FocusWorldPosition(tower.transform.position);
                        ScreenCapture.CaptureScreenshot($"Temp/qa-tower-{seed}.png");
                        log.AppendLine($"day={clock.CurrentDay} {clock.CurrentPhase} first tower shot");
                    }
                    towerShots = Math.Max(towerShots, towerActor.Strikes);
                    if (!towerCompleted)
                    {
                        using var targets = mobs.ToEntityArray(Allocator.Temp);
                        int inReach = 0;
                        float nearest = float.PositiveInfinity;
                        bool coreAlive = false;
                        foreach (var target in targets)
                        {
                            if (!bridge.Simulation.TryGetBody(target, out var enemy) || enemy.Health <= 0 || enemy.Targetable == 0) continue;
                            var swarm = em.GetComponentData<SwarmAgent>(target);
                            if (swarm.OutpostId == towerCamp && swarm.Order == OutpostOrder.Core) coreAlive = true;
                            float gap = GameplayMath.DistanceToBody(towerBody.Position, enemy);
                            nearest = math.min(nearest, gap);
                            if (gap <= towerActor.Range) inReach++;
                        }
                        log.AppendLine($"day={clock.CurrentDay} {clock.CurrentPhase} tower ready {tower.transform.position} range={towerActor.Range} camp={towerCamp} coreAlive={coreAlive} inReach={inReach} nearest={nearest:F2}");
                    }
                    towerCompleted = true;
                }
                if ((!siegeTower || siegeApproach) && !towerOrdered && clock.CurrentPhase == DayNightPhase.Night)
                {
                    using var raiders = mobs.ToEntityArray(Allocator.Temp);
                    foreach (var enemy in raiders)
                    {
                        var agent = em.GetComponentData<SwarmAgent>(enemy);
                        if (agent.Order != OutpostOrder.Raid || !bridge.Simulation.TryGetBody(enemy, out var body)) continue;
                        if (siegeApproach
                            ? math.distancesq(body.Position, agent.Home) is < 25 or > 225
                            : math.distancesq(body.Position, (float2)(Vector2)home) < 16
                                || math.distancesq(body.Position, (float2)(Vector2)home) > (homeDefense ? 784 : 144)) continue;
                        var key = (agent.OutpostId, Vector2Int.RoundToInt((Vector2)body.Position));
                        raidTraffic.TryGetValue(key, out var count);
                        raidTraffic[key] = count + 1;
                    }
                }
                bool canTryTower = !towerOrdered && gp.CanUseTowers && (homeDefense || bow && !bow.isUnderConstruction)
                    && s + a >= (earlySiege ? 3 : 4) && clock.CurrentDay >= 3;
                bool EscortNear(Vector2 site) => army.Count(u => ((Vector2)u.transform.position - site).sqrMagnitude < 64) >= 3;
                bool saveForTower = !siegeTower && canTryTower && clock.CurrentDay <= 8;
                if (gp.RemainingOutposts != lastRemaining)
                {
                    lastRemaining = gp.RemainingOutposts;
                    log.AppendLine("capture " + Status());
                }
                if (phase != clock.CurrentDay * 10 + (int)clock.CurrentPhase)
                {
                    phase = clock.CurrentDay * 10 + (int)clock.CurrentPhase;
                    if (clock.CurrentDay == 5 && clock.CurrentPhase == DayNightPhase.Night) ScreenCapture.CaptureScreenshot($"Temp/qa-night-{seed}.png");
                    log.AppendLine($"{Status()} workers={workers.Length} army={s}/{a}/{m} towerShots={towerShots}");
                }
                if (workers.Length > 0)
                {
                    if (tower && tower.isUnderConstruction && clock.CurrentPhase == DayNightPhase.Day
                        && Time.time >= nextBuilderCheck && towerWorkers < 4
                        && (!siegeTower || targetId == towerCamp && EscortNear(tower.transform.position)))
                    {
                        nextBuilderCheck = Time.time + 6;
                        bool assigned = workers.Any(w => gp.TryGetWorker(w.DotsEntity, out var state)
                            && state.Phase == WorkPhase.Constructing && state.Structure == tower.DotsEntity
                            || w.SaveResumeConstruction == tower.DotsEntity && (w.IsSheltered || w.IsReturningToShelter));
                        if (!assigned && gp.TryGetActor(tower.DotsEntity, out _, out var site))
                        {
                            var replacement = workers.Where(AvailableBuilder)
                                .OrderBy(w => ((Vector2)w.transform.position - (Vector2)site.Position).sqrMagnitude)
                                .FirstOrDefault(w => gp.TryGetActor(w.DotsEntity, out _, out var body)
                                    && gp.TryLogisticsRoute(body.Position, body.Radius, site, .75f, out _, out _));
                            if (replacement)
                            {
                                replacement.SendToBuild(tower);
                                towerWorkers++;
                                log.AppendLine($"day={clock.CurrentDay} tower replacement worker={replacement.DotsEntity.Index}");
                            }
                        }
                    }
                    if (!bar) Build(barracks, workers[0]);
                    else if (!bow && !bar.isUnderConstruction && game.CanTrainArchers) Build(range, workers[0]);
                    else if (canTryTower && clock.CurrentPhase == DayNightPhase.Day && Time.time >= nextTowerSiteCheck
                        && game.Wood >= towerAction.WoodCost && game.Gold >= towerAction.GoldCost)
                    {
                        nextTowerSiteCheck = Time.time + 4;
                        using var enemies = mobs.ToEntityArray(Allocator.Temp);
                        var livingCamps = new HashSet<int>();
                        var guardPositions = new List<Vector2>();
                        CombatBody? campCore = null;
                        foreach (var enemy in enemies)
                        {
                            var agent = em.GetComponentData<SwarmAgent>(enemy);
                            if (!bridge.Simulation.TryGetBody(enemy, out var body) || body.Health <= 0) continue;
                            if (agent.Order == OutpostOrder.Core)
                            {
                                livingCamps.Add(agent.OutpostId);
                                if (agent.OutpostId == targetId) campCore = body;
                            }
                            if (siegeTower && agent.OutpostId == targetId &&
                                agent.Order is OutpostOrder.Core or OutpostOrder.Guard or OutpostOrder.Rally)
                                guardPositions.Add((Vector2)body.Position);
                        }
                        IEnumerable<Vector2Int> candidates;
                        if (siegeTower && !siegeApproach)
                        {
                            var sites = new HashSet<Vector2Int>();
                            foreach (var guard in guardPositions)
                            {
                                var center = Vector2Int.RoundToInt(guard);
                                int span = preferCoreSite ? 3 : 2;
                                for (int x = -span; x <= span; x++)
                                    for (int y = -span; y <= span; y++) sites.Add(center + new Vector2Int(x, y));
                            }
                            bool CoreInRange(Vector2Int c) => campCore.HasValue
                                && GameplayMath.DistanceToBody((float2)(Vector2)c, campCore.Value) <= 1.8f
                                && math.distancesq((float2)(Vector2)c, campCore.Value.Position) < 8.4f;
                            bool prioritizeCore = preferCoreSite && clock.CurrentDay <= 6;
                            candidates = sites.Where(c => EscortNear(c)
                                && (prioritizeCore ? CoreInRange(c) : guardPositions.Any(p => (p - c).sqrMagnitude <= 4)))
                                .Where(c => !letTowerLead || campCore.HasValue
                                    && GameplayMath.DistanceToBody((float2)(Vector2)c, campCore.Value) <= 1.8f
                                    && math.distancesq((float2)(Vector2)c, campCore.Value.Position) < 8.4f)
                                .OrderByDescending(c => campCore.HasValue
                                    && GameplayMath.DistanceToBody((float2)(Vector2)c, campCore.Value) <= 1.85f
                                    && math.distancesq((float2)(Vector2)c, campCore.Value.Position) < 8.4f)
                                .ThenBy(c => ((Vector2)home - c).sqrMagnitude)
                                .ThenByDescending(c => guardPositions.Count(p => (p - c).sqrMagnitude <= 4));
                        }
                        else
                        {
                            var traffic = raidTraffic.Where(p => livingCamps.Contains(p.Key.camp) && (!siegeApproach || p.Key.camp == targetId))
                                .GroupBy(p => p.Key.cell).ToDictionary(p => p.Key, p => p.Sum(x => x.Value));
                            if (homeDefense)
                            {
                                var town = Vector2Int.RoundToInt(home);
                                var approaches = new Dictionary<Vector2Int, int>();
                                foreach (var (cell, count) in traffic)
                                {
                                    Vector2 offset = cell - town;
                                    var nearHome = town + Vector2Int.RoundToInt(offset.normalized * Mathf.Clamp(offset.magnitude, 4, 8));
                                    approaches[nearHome] = approaches.GetValueOrDefault(nearHome) + count;
                                }
                                candidates = approaches.Keys
                                    .OrderByDescending(c => approaches[c])
                                    .SelectMany(c => new[] { c, c + Vector2Int.up, c + Vector2Int.down, c + Vector2Int.left, c + Vector2Int.right })
                                    .Distinct();
                            }
                            else
                                candidates = traffic.Keys.SelectMany(c => new[] { c, c + Vector2Int.up, c + Vector2Int.down,
                                        c + Vector2Int.left, c + Vector2Int.right }).Distinct().OrderByDescending(c => traffic.Where(p =>
                                    (p.Key - c).sqrMagnitude <= 2).Sum(p => p.Value));
                        }
                        if (siegeApproach && (siegeSiteX != 0 || siegeSiteY != 0) && targetId == 1)
                            candidates = new[] { new Vector2Int(siegeSiteX, siegeSiteY) };
                        foreach (var cell in candidates)
                        {
                            var position = new Vector3(cell.x, cell.y);
                            var preview = new PlacementProcess(towerAction, map, position, fog);
                            if (!preview.TryGetPlacementPosition(out var sitePosition) || !fog.IsWorldPositionExplored(sitePosition)) continue;
                            if (siegeApproach && !EscortNear(sitePosition)) continue;
                            var near = workers.Where(AvailableBuilder)
                                .OrderByDescending(w => w.DotsEntity == siegeBuilder)
                                .ThenBy(w => ((Vector2)w.transform.position - cell).sqrMagnitude).FirstOrDefault();
                            if (!near) break;
                            if (siegeTower && ((Vector2)near.transform.position - cell).sqrMagnitude > 64)
                            {
                                if (siegeBuilder == Entity.Null)
                                {
                                    var safeSide = ((Vector2)home - cell).normalized * 5;
                                    if (map.TryResolveWalkableDestination((Vector2)cell + safeSide, out var staging)
                                        && gp.TryGetActor(near.DotsEntity, out _, out var builderBody)
                                        && gp.TryLogisticsRoute(builderBody.Position, builderBody.Radius,
                                            new CombatBody { Position = (float2)(Vector2)staging }, .8f, out _, out var reachable))
                                    {
                                        siegeBuilder = near.DotsEntity;
                                        siegeBuilderDeadline = Time.time + 95;
                                        gp.SetDestination(siegeBuilder, reachable, true);
                                        log.AppendLine($"day={clock.CurrentDay} tower staging worker={siegeBuilder.Index} camp={targetId}");
                                    }
                                }
                                break;
                            }
                            if (!Build(towerAction, near, position)) continue;
                            siegeBuilder = Entity.Null;
                            towerOrdered = true;
                            towerWorkers = 1;
                            towerCamp = targetId;
                            towerFoundationDay = clock.CurrentDay;
                            if (siegeTower)
                            {
                                towerCoverUntil = Time.time + 115;
                                rally.Clear();
                            }
                            break;
                        }
                    }
                }
                if (gp.Research.Active == 0 && gp.ConquestResearch.Completed < researchCap && (!saveForTower || towerOrdered))
                {
                    bool finishPrerequisites = siegeApproach && gp.ConquestResearch.HasCombination && gp.ConquestResearch.StrongholdProtected;
                    var order = finishPrerequisites ? researchOrder.OrderBy(id => research.GetDefinition(id).Duration).ToArray() : researchOrder;
                    foreach (var id in order)
                    {
                        if (!research.HasTechnology(id) || research.IsUnlocked(id)) continue;
                        if (skipTowerResearch && id == "expansion_tower") continue;
                        var t = research.GetDefinition(id);
                        if (t.Combined && gp.ConquestResearch.HasCombination) continue;
                        if (!string.IsNullOrEmpty(t.Prerequisite) && !research.IsUnlocked(t.Prerequisite) || t.Combined && !research.IsUnlocked(t.SecondPrerequisite)) continue;
                        if (!bow && game.CanTrainArchers) break;
                        if (t.Gold <= game.Gold && t.Wood <= game.Wood && t.Meat <= game.Meat) { research.Start(id, hall); break; }
                        if (!finishPrerequisites && (!game.CanTrainArchers || id is "military_hold" or "titan_blood" or "wide_slash" or "giant_spear" or "army_of_giants")) break;
                    }
                }
                if (workers.Length < 11 && (army.Length >= 6 || workers.Length < 6 || game.Meat >= 45) && Ready(hall) && game.Meat >= 12) villager.ExecuteAt(game, hall);
                bool saveForCombination = army.Length >= 8 && gp.Research.Active == 0 && gp.ConquestResearch.Completed < researchCap
                    && research.IsUnlocked("giant_spear") && !gp.ConquestResearch.HasCombination;
                bool saveSiegeFunds = siegeTower && canTryTower && !towerOrdered && army.Length >= 6
                    && clock.CurrentDay <= 8 && game.Gold >= 45;
                bool canReachArchery = game.CanTrainArchers || gp.ConquestResearch.Completed < researchCap;
                bool saveForRange = !bow && bar && s >= 3 && canReachArchery;
                bool saveGold = saveForRange || saveForTower && !towerOrdered || saveForCombination || saveSiegeFunds;
                if (!saveGold && Ready(bow) && game.CanTrainArchers)
                {
                    if (m < 5 && (m < 2 || m <= a + 1) && game.Gold >= monk.GoldCost && game.Meat >= monk.MeatCost) monk.ExecuteAt(game, bow);
                    else if (a < 6 && game.Gold >= archer.GoldCost && game.Meat >= archer.MeatCost && game.Wood >= archer.WoodCost) archer.ExecuteAt(game, bow);
                }
                if (!saveGold && Ready(bar) && s < 8 && game.Meat >= warrior.MeatCost && game.Gold >= warrior.GoldCost && (s < 4 || m >= 2 || game.Gold > 70)) warrior.ExecuteAt(game, bar);
                // Avoid retrying a stalled resource immediately. Do not change stock or worker positions.
                var resources = nodes.ToEntityArray(Allocator.Temp);
                int[] roles = { 0, 1, 0, 2, 1, 2, 1, 0, 0, 1, 0 };
                for (int i = 0; i < workers.Length; i++)
                {
                    var worker = workers[i]; var e = worker.DotsEntity;
                    if (e == siegeBuilder) continue;
                    if (!gp.TryGetWorker(e, out var state) || state.Phase == WorkPhase.Constructing || worker.IsSheltered) continue;
                    // After shelter or node depletion a worker can still carry goods without an active order.
                    if (state.Carried > 0 && state.Phase != WorkPhase.None) continue;
                    int type = roles[i % roles.Length];
                    if (game.Wood < 100 && i == 6) type = 0;
                    if (workers.Length < 4 && game.Meat < 55 && i == 0 && game.Wood >= 120) type = 2;
                    if (game.Meat > 160 && type == 2) type = game.Wood < 120 ? 0 : 1;
                    if (state.Phase == WorkPhase.ReturningToShelter) continue;
                    if (state.Node != Entity.Null && gp.TryGetResource(state.Node, out var current) && !current.IsDepleted && current.Type == type)
                    {
                        if (worker.CurrentState != UnitState.Idle) { last.Remove(e); continue; }
                        if (!last.TryGetValue(e, out var seen) || seen.node != state.Node) { last[e] = (state.Node, Time.time); continue; }
                        if (Time.time - seen.start < 10) continue;
                        stuckRetasks++;
                        log.AppendLine($"day={clock.CurrentDay} idle gather >10s worker={e.Index} at={worker.transform.position} node={state.Node.Index} point={current.Position} type={current.Type} radius={current.Radius}");
                        failed[state.Node] = Time.time + 100;
                        last.Remove(e);
                    }
                    var candidates = new List<(float dist, Entity node)>();
                    foreach (var n in resources)
                    {
                        if (failed.TryGetValue(n, out var until) && until > Time.time) continue;
                        if (!gp.TryGetResource(n, out var r) || r.Type != type || r.IsDepleted || r.Claims >= r.Capacity) continue;
                        float dist = math.distance(r.Position, (float2)(Vector2)home);
                        candidates.Add((dist + math.distance(r.Position, (float2)(Vector2)worker.transform.position) * .3f, n));
                    }
                    foreach (var c in candidates.OrderBy(c => c.dist)) if (gp.AssignResource(e, c.node)) break;
                }
                resources.Dispose();
                // Rally outside each camp. Wait for the stronghold shield to fall before attacking.
                // Keep the army in town for the first raid covered by the new defensive tower.
                bool holdTown = homeDefense && towerShots == 0 && clock.CurrentDay <= 6;
                if (!holdTown && (army.Length >= (earlySiege ? 4 : 6) || targetId != 0))
                {
                    var enemies = mobs.ToEntityArray(Allocator.Temp);
                    Entity core = Entity.Null; int id = 99; float2 goal = default;
                    Entity shrine = Entity.Null;
                    Entity towerThreat = Entity.Null;
                    float threatDistance = siegeApproach ? 25 : 64;
                    foreach (var e in enemies)
                    {
                        var agent = em.GetComponentData<SwarmAgent>(e);
                        if (!bridge.Simulation.TryGetBody(e, out var body) || body.Health <= 0) continue;
                        if (agent.Order == OutpostOrder.Supply && agent.OutpostId == 4) shrine = e;
                        if (agent.Order == OutpostOrder.Core && agent.OutpostId < id)
                        {
                            id = agent.OutpostId; core = e; goal = body.Position;
                        }
                        if ((tower && (!siegeApproach || agent.OutpostId == towerCamp) || letTowerLead && agent.OutpostId == 1) && agent.Order != OutpostOrder.Core)
                        {
                            float distance = math.distancesq(body.Position, tower
                                ? (float2)(Vector2)tower.transform.position : agent.Home);
                            if (distance < threatDistance) { threatDistance = distance; towerThreat = e; }
                        }
                    }
                    enemies.Dispose();
                    bool attackShrine = id == 4 && gp.StrongholdSupplyProtected && shrine != Entity.Null;
                    if (attackShrine && bridge.Simulation.TryGetBody(shrine, out var shrineBody))
                    {
                        core = shrine;
                        goal = shrineBody.Position;
                    }
                    if (core != Entity.Null)
                    {
                        if (targetId != id) { targetId = id; attackTime = Time.time + 32; rally.Clear(); }
                        var approach = math.normalizesafe((float2)(Vector2)home - goal);
                        float rallyDistance = siegeApproach && id == 4 ? 6
                            : (letTowerLead || earlySiege && !siegeApproach) && id == 1 ? 5 : 9;
                        var point = goal + approach * rallyDistance;
                        if (map.TryResolveWalkableDestination((Vector2)point, out var resolved)) point = (Vector2)resolved;
                        foreach (var u in army)
                        {
                            if (!gp.TryGetActor(u.DotsEntity, out var actor, out var body)) continue;
                            bool coverTower = siegeTower && tower && id == towerCamp && towerShots < 2 && Time.time < towerCoverUntil;
                            bool waitForShot = id == 1 && towerShots == 0 &&
                                (letTowerLead || earlySiege && clock.CurrentDay <= firstTowerHoldDay)
                                || siegeApproach && tower && id == towerCamp && towerShots == 0 && clock.CurrentDay <= towerFoundationDay + 1;
                            if (siegeApproach && !waitForShot && !coverTower && actor.Offensive == 0) gp.SetStance(u.DotsEntity, true);
                            if (Time.time < attackTime || siegeBuilder != Entity.Null || coverTower || waitForShot
                                || id == 4 && gp.ConquestResearch.StrongholdProtected && !attackShrine)
                            {
                                if ((coverTower || waitForShot) && towerThreat != Entity.Null)
                                {
                                    if (actor.Target != towerThreat) gp.Attack(u.DotsEntity, towerThreat);
                                    rally.Remove(u.DotsEntity);
                                    continue;
                                }
                                if (rally.Add(u.DotsEntity))
                                {
                                    if (coverTower)
                                    {
                                        var cover = (Vector2)tower.transform.position + (Vector2)approach * 3.5f;
                                        if (map.TryResolveWalkableDestination(cover, out var shelter)) cover = (Vector2)shelter;
                                        gp.SetDestination(u.DotsEntity, (float2)cover, true);
                                    }
                                    else gp.SetDestination(u.DotsEntity, point, waitForShot);
                                }
                            }
                            else if (closeRally && id == 4 && math.distance(body.Position, goal) > 5)
                            {
                                // Spread the advance across the entrance and reissue a move after interruptions.
                                float side = (u.DotsEntity.Index % 5 - 2) * .65f;
                                var staging = goal + approach * 3.3f + new float2(-approach.y, approach.x) * side;
                                if (siegeApproach && bridge.Simulation.TryGetBody(core, out var lastCore)
                                    && gp.TryLogisticsRoute(body.Position, body.Radius, lastCore, 2.2f, out _, out var reachable))
                                    staging = reachable;
                                else if (map.TryResolveWalkableDestination((Vector2)staging, out var entry))
                                    staging = (Vector2)entry;
                                if (actor.Moving == 0 || math.distance(actor.Destination, staging) > .5f)
                                    gp.SetDestination(u.DotsEntity, staging, true);
                            }
                            else if (actor.Target != core) gp.Attack(u.DotsEntity, core);
                        }
                    }
                }
                await Task.Delay(15);
            }
            using (var enemies = mobs.ToEntityArray(Allocator.Temp))
                foreach (var enemy in enemies)
                {
                    var agent = em.GetComponentData<SwarmAgent>(enemy);
                    if (agent.Order == OutpostOrder.Core && bridge.Simulation.TryGetBody(enemy, out var core))
                        log.AppendLine($"core={agent.OutpostId} hp={core.Health} position={core.Position}");
                }
            ScreenCapture.CaptureScreenshot($"Temp/qa-end-{seed}.png");
            log.AppendLine($"end {Status()} hallMax={(hall ? hall.MaxHealth : 0)} hallDamage={gp.Statistics.TownHallDamage:F1} nights={clock.CurrentDay - 1} shielded={gp.ConquestResearch.StrongholdProtected} towerOrdered={towerOrdered} towerCompleted={towerCompleted} towerShots={towerShots} towerWorkers={towerWorkers} stuckRetasks={stuckRetasks} immobile={immobile} elapsed={watch.Elapsed.TotalSeconds:F1}");
            log.AppendLine("captureOrder=" + string.Join(",", waves.CaptureSaveState().RivalJournal
                .Where(entry => entry.Kind == 5).Select(entry => $"{entry.RivalId}@day{entry.Day}")));
            log.AppendLine("unlocked=" + string.Join(",", all.Where(research.IsUnlocked)));
            if (gp.Outcome == MatchOutcome.Victory)
            {
                await Task.Delay(150);
                var session = Find<MatchSession>();
                if (session != null) log.AppendLine("result=" + session.ResultStatisticsText);
            }
            return log.ToString();
        }
        finally
        {
            Time.timeScale = 0;
            seedOverride.SetValue(null, null);
            suppress.SetValue(null, false);
        }
    }
}
