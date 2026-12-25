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
        bool closeRally = false, bool siegeTower = true)
    {
        if (!EditorApplication.isPlaying) throw new Exception("Play Mode required");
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
            if (Find<ProceduralMapAuthoring>().GeneratedMap.Seed != seed || gp.OutpostCount != 4) throw new Exception("wrong seed/mode");
            var barracks = Asset<BuildActionSo>("BuildBarrack"); var range = Asset<BuildActionSo>("BuildArcheryRange");
            var towerAction = Asset<BuildActionSo>("BuildTower");
            var villager = Asset<SpawnVillagerActionSO>("SpawnVillager"); var warrior = Asset<SpawnWarriorActionSO>("SpawnWarrior");
            var archer = Asset<SpawnArcherActionSO>("SpawnArcher"); var monk = Asset<SpawnMonkActionSO>("SpawnMonk");
            using var mobs = em.CreateEntityQuery(typeof(SwarmAgent), typeof(CombatBody));
            using var nodes = em.CreateEntityQuery(typeof(GameplayResource));
            // Prioritize economic upgrades, archery and a synergy, then keep researching beyond rank three.
            var plan = "economy_tools economy_cargo military_archery military_training expansion_tower military_hold titan_blood wide_slash giant_spear army_of_giants expansion_fortify economy_road military_volley triple_shot arcane_split arcane_giant blade_wave golden_fever economy_dusk giant_axe battle_workers adrenaline_rush earth_splitter".Split(' ');
            var all = Enumerable.Range(0, 50).Select(i => gp.GetTechnologyId(i)).ToArray();
            int phase = -1, targetId = 0; float next = 0, attackTime = 0; var research = root.Research;
            var rally = new HashSet<Entity>();
            var last = new Dictionary<Entity, (Entity node, float start)>();
            var failed = new Dictionary<Entity, float>();
            bool towerOrdered = false;
            bool towerCompleted = false;
            int towerShots = 0;
            float towerCoverUntil = 0;
            var raidTraffic = new Dictionary<(int camp, Vector2Int cell), int>();
            string Status() => $"day={clock.CurrentDay} {clock.CurrentPhase} {clock.SavePhaseElapsed:F1}s outcome={gp.Outcome} remaining={gp.RemainingOutposts} hall={(hall ? hall.CurrentHealth : 0)} nodes={gp.ConquestResearch.Completed} wallet={game.Wood}/{game.Gold}/{game.Meat}";
            bool Ready(ProductionBuilding p) => p && !p.isUnderConstruction && em.HasBuffer<TrainingRequest>(p.DotsEntity) && em.GetBuffer<TrainingRequest>(p.DotsEntity).Length == 0;
            bool Build(BuildActionSo act, WorkerUnit w, Vector3? forwardPosition = null)
            {
                if (!game.CanBuild(act) || game.Gold < act.GoldCost || game.Wood < act.WoodCost) return false;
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
                    game.AddResources(-act.GoldCost, -act.WoodCost, 0);
                    new BuildingProcess(act, pos, w, game, bridge);
                    log.AppendLine($"day={clock.CurrentDay} build {act.name} {pos}");
                    return true;
                }
            }
            log.AppendLine($"seed={seed} {Status()}");
            Time.timeScale = 21;
            while (!gp.IsMatchOver && clock.CurrentDay <= limit && watch.Elapsed.TotalSeconds < seconds)
            {
                if (Time.timeScale == 0 || bridge.Simulation.Paused)
                {
                    var report = Find<MatchDialogView>();
                    if (report && report.name.Contains("NightReport")) report.Footer.onClick.Invoke();
                    await Task.Delay(30); continue;
                }
                if (Time.time < next) { await Task.Delay(15); continue; }
                next = Time.time + 1.5f;
                var units = game.GetFriendlyUnits(true).Where(u => u && u.IsDotsControlled && u.CurrentHealth > 0).ToArray();
                var workers = units.OfType<WorkerUnit>().OrderBy(w => w.DotsEntity.Index).ToArray();
                var army = units.OfType<WarriorUnit>().ToArray();
                int m = army.Count(u => u is MonkUnit), a = army.Count(u => u is RangerUnit) - m, s = army.Length - a - m;
                var bar = Find<Barrack>(); var bow = Find<ArcheryRange>();
                var tower = Find<TowerUnit>();
                if (tower && !tower.isUnderConstruction && gp.TryGetActor(tower.DotsEntity, out var towerActor, out _))
                {
                    towerShots = Math.Max(towerShots, towerActor.Strikes);
                    if (!towerCompleted)
                        log.AppendLine($"day={clock.CurrentDay} tower ready {tower.transform.position} range={towerActor.Range}");
                    towerCompleted = true;
                }
                if (!siegeTower && !towerOrdered && clock.CurrentPhase == DayNightPhase.Night)
                {
                    using var raiders = mobs.ToEntityArray(Allocator.Temp);
                    foreach (var enemy in raiders)
                    {
                        var agent = em.GetComponentData<SwarmAgent>(enemy);
                        if (agent.Order != OutpostOrder.Raid || !bridge.Simulation.TryGetBody(enemy, out var body)) continue;
                        if (math.distancesq(body.Position, (float2)(Vector2)home) is < 16 or > 144) continue;
                        var key = (agent.OutpostId, Vector2Int.RoundToInt((Vector2)body.Position));
                        raidTraffic.TryGetValue(key, out var count);
                        raidTraffic[key] = count + 1;
                    }
                }
                bool canTryTower = !towerOrdered && gp.CanUseTowers && bow && !bow.isUnderConstruction
                    && s + a >= 4 && clock.CurrentDay >= 4;
                bool saveForTower = !siegeTower && canTryTower && clock.CurrentDay <= 8;
                if (phase != clock.CurrentDay * 10 + (int)clock.CurrentPhase)
                {
                    phase = clock.CurrentDay * 10 + (int)clock.CurrentPhase;
                    log.AppendLine($"{Status()} workers={workers.Length} army={s}/{a}/{m} towerShots={towerShots}");
                }
                if (workers.Length > 0)
                {
                    if (!bar) Build(barracks, workers[0]);
                    else if (!bow && !bar.isUnderConstruction && game.CanTrainArchers) Build(range, workers[0]);
                    else if (canTryTower && game.Wood >= towerAction.WoodCost && game.Gold >= towerAction.GoldCost)
                    {
                        using var enemies = mobs.ToEntityArray(Allocator.Temp);
                        var livingCamps = new HashSet<int>();
                        var guardPositions = new List<Vector2>();
                        foreach (var enemy in enemies)
                        {
                            var agent = em.GetComponentData<SwarmAgent>(enemy);
                            if (!bridge.Simulation.TryGetBody(enemy, out var body) || body.Health <= 0) continue;
                            if (agent.Order == OutpostOrder.Core)
                                livingCamps.Add(agent.OutpostId);
                            if (siegeTower && agent.OutpostId == targetId &&
                                agent.Order is OutpostOrder.Core or OutpostOrder.Guard or OutpostOrder.Rally)
                                guardPositions.Add((Vector2)body.Position);
                        }
                        IEnumerable<Vector2Int> candidates;
                        if (siegeTower)
                        {
                            var sites = new HashSet<Vector2Int>();
                            foreach (var guard in guardPositions)
                            {
                                var center = Vector2Int.RoundToInt(guard);
                                for (int x = -2; x <= 2; x++)
                                    for (int y = -2; y <= 2; y++) sites.Add(center + new Vector2Int(x, y));
                            }
                            candidates = sites.Where(c => guardPositions.Any(p => (p - c).sqrMagnitude <= 4))
                                .OrderByDescending(c => guardPositions.Count(p => (p - c).sqrMagnitude <= 4))
                                .ThenBy(c => ((Vector2)home - c).sqrMagnitude);
                        }
                        else
                        {
                            var traffic = raidTraffic.Where(p => livingCamps.Contains(p.Key.camp))
                                .GroupBy(p => p.Key.cell).ToDictionary(p => p.Key, p => p.Sum(x => x.Value));
                            candidates = traffic.Keys.OrderByDescending(c => traffic.Where(p =>
                                (p.Key - c).sqrMagnitude <= 2).Sum(p => p.Value));
                        }
                        foreach (var cell in candidates)
                        {
                            var near = workers.OrderBy(w => ((Vector2)w.transform.position - cell).sqrMagnitude)
                                .FirstOrDefault(w => !w.IsSheltered && gp.TryGetWorker(w.DotsEntity, out var state)
                                    && state.Phase != WorkPhase.Constructing);
                            if (!near || !Build(towerAction, near, new Vector3(cell.x, cell.y))) continue;
                            towerOrdered = true;
                            if (siegeTower)
                            {
                                towerCoverUntil = Time.time + 115;
                                rally.Clear();
                            }
                            break;
                        }
                    }
                }
                if (gp.Research.Active == 0 && (!saveForTower || towerOrdered))
                {
                    foreach (var id in plan.Concat(all).Distinct())
                    {
                        if (!research.HasTechnology(id) || research.IsUnlocked(id)) continue;
                        var t = research.GetDefinition(id);
                        if (t.Combined && gp.ConquestResearch.HasCombination) continue;
                        if (!string.IsNullOrEmpty(t.Prerequisite) && !research.IsUnlocked(t.Prerequisite) || t.Combined && !research.IsUnlocked(t.SecondPrerequisite)) continue;
                        if (!bow && game.CanTrainArchers) break;
                        if (t.Gold <= game.Gold && t.Wood <= game.Wood && t.Meat <= game.Meat) { research.Start(id, hall); break; }
                        if (!game.CanTrainArchers || id is "military_hold" or "titan_blood" or "wide_slash" or "giant_spear" or "army_of_giants") break;
                    }
                }
                if (workers.Length < 11 && Ready(hall) && game.Meat >= 12) villager.ExecuteAt(game, hall);
                bool saveForCombination = army.Length >= 8 && gp.Research.Active == 0
                    && research.IsUnlocked("giant_spear") && !gp.ConquestResearch.HasCombination;
                bool saveSiegeFunds = siegeTower && canTryTower && !towerOrdered && army.Length >= 8
                    && clock.CurrentDay <= 9 && game.Gold >= 50;
                bool saveGold = (!bow && bar && s >= 3) || saveForTower && !towerOrdered || saveForCombination || saveSiegeFunds;
                if (!saveGold && Ready(bow) && game.CanTrainArchers)
                {
                    if (m < 6 && (m < 2 || m <= a + 1) && game.Gold >= monk.GoldCost && game.Meat >= monk.MeatCost) monk.ExecuteAt(game, bow);
                    else if (a < 7 && game.Gold >= archer.GoldCost && game.Meat >= archer.MeatCost && game.Wood >= archer.WoodCost) archer.ExecuteAt(game, bow);
                }
                if (!saveGold && Ready(bar) && s < 10 && game.Meat >= warrior.MeatCost && game.Gold >= warrior.GoldCost && (s < 4 || m >= 2 || game.Gold > 70)) warrior.ExecuteAt(game, bar);
                // Avoid retrying a stalled resource immediately. Do not change stock or worker positions.
                var resources = nodes.ToEntityArray(Allocator.Temp);
                int[] roles = { 0, 1, 0, 2, 1, 2, 1, 0, 2, 1, 2 };
                for (int i = 0; i < workers.Length; i++)
                {
                    var worker = workers[i]; var e = worker.DotsEntity;
                    if (!gp.TryGetWorker(e, out var state) || state.Phase == WorkPhase.Constructing || worker.IsSheltered) continue;
                    // After shelter or node depletion a worker can still carry goods without an active order.
                    if (state.Carried > 0 && state.Phase != WorkPhase.None) continue;
                    int type = roles[i % roles.Length];
                    if (game.Wood < 100 && i == 6) type = 0;
                    if (game.Meat > 200 && (i == 8 || i == 10)) type = game.Wood < 100 ? 0 : 1;
                    if (state.Phase == WorkPhase.ReturningToShelter) continue;
                    if (state.Node != Entity.Null && gp.TryGetResource(state.Node, out var current) && !current.IsDepleted && current.Type == type)
                    {
                        if (worker.CurrentState != UnitState.Idle) { last.Remove(e); continue; }
                        if (!last.TryGetValue(e, out var seen) || seen.node != state.Node) { last[e] = (state.Node, Time.time); continue; }
                        if (Time.time - seen.start < 10) continue;
                        failed[state.Node] = Time.time + 100; last.Remove(e);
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
                if (army.Length >= 6 || targetId != 0)
                {
                    var enemies = mobs.ToEntityArray(Allocator.Temp);
                    Entity core = Entity.Null; int id = 99; float2 goal = default;
                    foreach (var e in enemies)
                    {
                        var agent = em.GetComponentData<SwarmAgent>(e);
                        if (agent.Order != OutpostOrder.Core || agent.OutpostId >= id || !bridge.Simulation.TryGetBody(e, out var body)) continue;
                        id = agent.OutpostId; core = e; goal = body.Position;
                    }
                    enemies.Dispose();
                    if (core != Entity.Null)
                    {
                        if (targetId != id) { targetId = id; attackTime = Time.time + 32; rally.Clear(); }
                        var approach = math.normalizesafe((float2)(Vector2)home - goal);
                        var point = goal + approach * 9;
                        if (map.TryResolveWalkableDestination((Vector2)point, out var resolved)) point = (Vector2)resolved;
                        foreach (var u in army)
                        {
                            if (!gp.TryGetActor(u.DotsEntity, out var actor, out var body)) continue;
                            bool coverTower = siegeTower && towerShots < 2 && Time.time < towerCoverUntil;
                            if (Time.time < attackTime || coverTower || id == 4 && gp.ConquestResearch.StrongholdProtected)
                            {
                                if (rally.Add(u.DotsEntity)) gp.SetDestination(u.DotsEntity, point);
                            }
                            else if (closeRally && id == 4 && math.distance(body.Position, goal) > 5)
                            {
                                // Spread the advance across the entrance and reissue a move after interruptions.
                                float side = (u.DotsEntity.Index % 5 - 2) * .65f;
                                var staging = goal + approach * 3.3f + new float2(-approach.y, approach.x) * side;
                                if (map.TryResolveWalkableDestination((Vector2)staging, out var entry))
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
            log.AppendLine($"end {Status()} towerOrdered={towerOrdered} towerCompleted={towerCompleted} towerShots={towerShots} elapsed={watch.Elapsed.TotalSeconds:F1}");
            log.AppendLine("unlocked=" + string.Join(",", all.Where(research.IsUnlocked)));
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
