using System;
using System.Collections.Generic;
using System.Linq;
using RTS.DOTS;
using RTS.SaveLoad;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public sealed partial class SwarmGameBridge
{
    public double RestoreEntitiesMilliseconds { get; private set; }
    public double RestoreCachesMilliseconds { get; private set; }

    public void RestoreSnapshot(MatchSaveData saved, SaveContentCatalog content, ProceduralMapAuthoring generator)
    {
        MatchLoadBootstrap.ValidateSnapshot(saved, content);
        if (!IsSceneBound || !Simulation.Paused || m_Proxies.Count != 0 || m_ResourceEntities.Count != 0 || Gameplay.ActorCount != 0)
            throw new InvalidOperationException("Restore requires a fresh bound scene with no authored gameplay instances.");
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var entities = new Dictionary<long, Entity>();
        var views = new Dictionary<long, GameObject>();
        // Pass 1 creates all objects; no saved relationship is attached until the entire table exists.
        foreach (var item in saved.Objects.OrderBy(x => x.Actor == null && x.Resource != null ? 0 : x.Depot != null ? 1 : x.Actor != null ? 2 : 3).ThenBy(x => x.Id))
        {
            if (item.Enemy != null || item.Projectile != null)
            { entities.Add(item.Id, Simulation.CreateImportShell()); continue; }
            var prefab = content.ResolvePrefab(item.DefinitionId);
            Vector2 position = item.Body != null ? new Vector2(item.Body.Position.X - item.ViewOffset.X, item.Body.Position.Y - item.ViewOffset.Y)
                : new Vector2(item.Resource.Position.X, item.Resource.Position.Y);
            var view = Instantiate(prefab, position, Quaternion.identity, item.Resource != null ? generator.GeneratedResourceRoot : null);
            views.Add(item.Id, view);
            Entity entity;
            if (view.TryGetComponent<Unit>(out var unit)) { Register(unit); entity = unit.DotsEntity; m_BodyOffsets[unit] = new Vector2(item.ViewOffset.X, item.ViewOffset.Y); }
            else
            {
                var node = view.GetComponent<ResourceNodeBase>();
                view.transform.position += (Vector3)(position - (Vector2)node.DotsCenter);
                Physics2D.SyncTransforms(); entity = RegisterResource(node);
            }
            if (entity == Entity.Null) throw new InvalidOperationException("Restored prefab did not bind a gameplay entity.");
            entities.Add(item.Id, entity);
        }
        Entity E(long id) => id == 0 ? Entity.Null : entities[id];
        // Pass 2 copies authoritative values and remaps every reference; it never issues a purchase/spawn command.
        foreach (var item in saved.Objects)
        {
            var state = new SimulationObjectSnapshot { Id = item.Id };
            if (item.Body is { } b) state.Body = new CombatBody { Position = F(b.Position), PreviousPosition = F(b.PreviousPosition), Radius = b.Radius,
                Health = b.Health, Faction = b.Faction, Targetable = (byte)(b.Targetable ? 1 : 0) };
            if (item.Body != null) state.BoxHalfSize = F(item.Body.BoxHalfSize);
            if (item.Actor is { } a) state.Actor = new GameplayActor
            {
                Kind = (GameplayKind)a.Kind, State = (GameplayState)a.State, Task = (GameplayTask)a.Task, Target = E(a.Target), LastDamager = E(a.LastDamager),
                MonkCastTarget = E(a.MonkCastTarget), MonkCast = (MonkCastKind)a.MonkCast, MonkHealNext = (byte)(a.MonkHealNext ? 1 : 0),
                Destination = F(a.Destination), Facing = F(a.Facing), ProjectileOffset = F(a.ProjectileOffset), Speed = a.Speed, Range = a.Range,
                HitRecoilDirection = F(a.HitRecoilDirection), HitRecoilTime = a.HitRecoilTime,
                HitRecoilDistanceOverride = a.HitRecoilDistanceOverride,
                Detection = a.Detection, Interval = a.Interval, Delay = a.Delay, Cooldown = a.Cooldown, Windup = a.Windup, ThinkTimer = a.ThinkTimer,
                RepathTimer = a.RepathTimer, MinIdle = a.MinIdle, MaxIdle = a.MaxIdle, MinGraze = a.MinGraze, MaxGraze = a.MaxGraze,
                GrazeTimer = a.GrazeTimer, FleeDistance = a.FleeDistance, FleeJitter = a.FleeJitter, Damage = a.Damage,
                BaseHealth = a.BaseHealth, LegionStacks = a.LegionStacks, Strikes = a.Strikes, Enraged = (byte)a.Enraged,
                SkillTime = a.SkillTime, SkillCooldown = a.SkillCooldown, BarrageClock = a.BarrageClock, ChargeRemaining = a.ChargeRemaining,
                HoldSeconds = a.HoldSeconds, QuietSeconds = a.QuietSeconds, MarkSeconds = a.MarkSeconds, BeaconCooldown = a.BeaconCooldown, AmmoShots = a.AmmoShots, LastBonusDay = a.LastBonusDay, MaxHealth = item.MaxHealth,
                AttackSequence = a.AttackSequence, DamageSequence = a.DamageSequence, RandomSeed = a.RandomSeed,
                Moving = (byte)(a.Moving ? 1 : 0), Offensive = (byte)(a.Offensive ? 1 : 0), SuppressAcquire = (byte)(a.SuppressAcquire ? 1 : 0),
                Grazing = (byte)(a.Grazing ? 1 : 0), WarriorCombo = (byte)(a.WarriorCombo ? 1 : 0), Projectile = PF(a.Projectile)
            };
            if (state.Actor.HasValue)
            {
                var actor = state.Actor.Value;
                var authored = Gameplay.EntityManager.GetComponentData<GameplayActor>(E(item.Id));
                if (authored.Kind == GameplayKind.TownHall && actor.Kind == GameplayKind.Building)
                {
                    actor.Kind = authored.Kind;
                    actor.Range = authored.Range;
                    actor.Detection = authored.Detection;
                    actor.Damage = authored.Damage;
                    actor.Interval = authored.Interval;
                    actor.Delay = authored.Delay;
                    actor.Projectile = authored.Projectile;
                    actor.ProjectileOffset = authored.ProjectileOffset;
                    actor.Offensive = authored.Offensive;
                    actor.Windup = -1;
                }
                byte combo = authored.WarriorCombo;
                // Older saves have a single-hit windup. Cancel that pending hit before enabling the new combo.
                if (combo != 0 && actor.WarriorCombo == 0) actor.Windup = -1;
                actor.WarriorCombo = combo;
                if (authored.LancerThrust != 0 && !item.Actor.LancerThrust) actor.Windup = -1;
                actor.LancerThrust = authored.LancerThrust;
                actor.MonkHealingEnabled = authored.MonkHealingEnabled;
                actor.MonkImpactRadius = authored.MonkImpactRadius;
                if (actor.Kind == GameplayKind.Monk && actor.MonkHealingEnabled == 0)
                {
                    actor.MonkHealNext = 0;
                    if (actor.MonkCast == MonkCastKind.Heal)
                    {
                        actor.MonkCast = MonkCastKind.None;
                        actor.MonkCastTarget = Entity.Null;
                        if (actor.Windup >= 0)
                        {
                            actor.Windup = -1;
                            actor.Cooldown = 0;
                            actor.State = GameplayState.Idle;
                        }
                    }
                }
                if (actor.Kind == GameplayKind.Monk && actor.MonkCast == MonkCastKind.None && actor.Windup >= 0)
                {
                    actor.MonkCast = MonkCastKind.Spell;
                    actor.MonkCastTarget = actor.Target;
                }
                if (actor.LancerThrust != 0) actor.Windup = math.min(actor.Windup, LancerThrust.Duration);
                if (actor.LancerThrust != 0) actor.Windup = math.min(actor.Windup, LancerThrust.Duration);
                actor.LancerBackdash = authored.LancerThrust != 0 ? item.Actor.LancerBackdash : 0;
                if (authored.Kind is GameplayKind.Archer or GameplayKind.Monk)
                {
                    actor.RangedBackdash = item.Actor.RangedBackdash;
                    actor.RangedBackdashCooldown = item.Actor.RangedBackdashCooldown;
                }
                state.Actor = actor;
            }
            if (item.Worker is { } w)
            {
                state.Worker = new GameplayWorker { Node = E(w.Node), Depot = E(w.Depot), Structure = E(w.Structure), Shelter = E(w.Shelter),
                    Phase = (WorkPhase)w.Phase, ResourceType = w.ResourceType, Carried = w.Carried, Timer = w.Timer };
                state.Profiles = w.Profiles.Select(p => new GatheringProfileData { ResourceType = p.ResourceType, Amount = p.Amount, Capacity = p.Capacity,
                    TickTime = p.TickTime, State = (GameplayState)p.State, Task = (GameplayTask)p.Task }).ToArray();
            }
            if (item.Resource is { } r) state.Resource = new GameplayResource { Position = F(r.Position),
                Radius = views[item.Id].TryGetComponent<ResourceNodeBase>(out var resourceNode) ? resourceNode.DotsRadius : r.Radius, Type = r.Type,
                Harvests = r.Harvests, GuardianDay = r.GuardianDay, GuardianCooldown = r.GuardianCooldown,
                InitialStock = r.InitialStock > 0 ? r.InitialStock : DefaultStock(r.Type, r.Richness),
                RemainingStock = r.InitialStock > 0 ? r.RemainingStock : DefaultStock(r.Type, r.Richness), Richness = (byte)r.Richness,
                Claims = r.Claims, Capacity = r.Capacity, RequiresKill = (byte)(r.RequiresKill ? 1 : 0) };
            if (item.Depot is { } d) state.Depot = new GameplayDepot { Stored = d.Stored, Crates = d.Crates, Rations = d.Rations, SupplyDay = d.SupplyDay, RationsUsed = d.RationsUsed, LastRepairDay = d.LastRepairDay, LastMealDay = d.LastMealDay, ResourceMask = d.ResourceMask, TownHall = (byte)(d.TownHall ? 1 : 0) };
            if (item.Construction is { } c) state.Construction = new GameplayConstruction { Worker = E(c.Worker), Duration = c.Duration, Elapsed = c.Elapsed,
                RequestId = c.RequestId, RequiredTechnology = (byte)c.RequiredTechnology, Active = (byte)(c.Active ? 1 : 0), Middle = (byte)(c.Middle ? 1 : 0), Finished = (byte)(c.Finished ? 1 : 0) };
            if (item.Producer is { } p)
            {
                state.Producer = new GameplayProducer { Elapsed = p.Elapsed, CurrentRequest = p.CurrentRequest, RequiresArchery = (byte)(p.RequiresArchery ? 1 : 0) };
                state.Training = p.Queue.Select(request => new TrainingRequest { RequestId = request.RequestId, Duration = request.Duration }).ToArray();
            }
            if (item.Enemy is { } e) state.Enemy = new SwarmAgent
            {
                OutpostId = e.OutpostId, Home = F(e.Home), Order = (OutpostOrder)e.Order, RecruitmentTimer = e.RecruitmentTimer,
                Chill = e.Chill, PullTime = e.PullTime, PullCenter = F(e.PullCenter), CollapseDamage = e.CollapseDamage,
                Target = E(e.Target), Velocity = F(e.Velocity), RetreatGoal = F(e.RetreatGoal), Speed = e.Speed, AttackRange = e.AttackRange,
                DetectionRange = e.DetectionRange, AttackInterval = e.AttackInterval, AttackDelay = e.AttackDelay, Cooldown = e.Cooldown,
                Windup = e.Windup, ThinkTimer = e.ThinkTimer, StateTimer = e.StateTimer, VisualScale = e.VisualScale, Damage = e.Damage,
                VisualId = e.VisualId, ProjectileVisualId = e.ProjectileVisualId, State = (SwarmState)e.State, RandomSeed = e.RandomSeed,
                Ranged = (byte)(e.Ranged ? 1 : 0), Projectile = PF(e.Projectile)
            };
            if (item.Projectile is { } shot) state.Projectile = new SwarmProjectile
            {
                Owner = E(shot.Owner), Target = E(shot.Target), Position = F(shot.Position), Start = F(shot.Start),
                Aim = F(shot.Aim), PreviousPosition = F(shot.PreviousPosition), Speed = shot.Speed, Radius = shot.Radius,
                Lifetime = shot.Lifetime, Age = shot.Age, Duration = shot.Duration, ArcHeight = shot.ArcHeight, VisualScale = shot.VisualScale,
                Effects = (ShotEffect)shot.Effects, Pierce = (byte)shot.Pierce, Bounces = (byte)shot.Bounces,
                PreviousHit = E(shot.PreviousHit), EarlierHit = E(shot.EarlierHit), FirstHit = E(shot.FirstHit),
                MonkImpactRadius = shot.MonkImpactRadius,
                Damage = shot.Damage, Faction = shot.Faction, VisualId = shot.VisualId,
                Arc = (byte)(shot.Arc ? 1 : 0), Consumed = (byte)(shot.Consumed ? 1 : 0), Spinning = (byte)(shot.Spinning ? 1 : 0)
            };
            views.TryGetValue(item.Id, out var view);
            Simulation.ApplyImportedObject(E(item.Id), state, view != null ? view.TryGetComponent<Unit>(out var viewUnit) ? viewUnit.GetInstanceID()
                : view.GetComponent<ResourceNodeBase>().GetInstanceID() : 0);
        }
        T View<T>(long id) where T : Component => views.TryGetValue(id, out var view) ? view.GetComponent<T>() : null;
        var em = Gameplay.EntityManager;
        foreach (var item in saved.Objects)
        {
            var bound = View<Unit>(item.Id);
            if (bound != null)
            {
                var entity = E(item.Id);
                var body = em.GetComponentData<CombatBody>(entity);
                bound.HydratePresentation(em.GetComponentData<GameplayActor>(entity), body, new Vector2(item.ViewOffset.X, item.ViewOffset.Y), item.MaxHealth);
                if (bound is WorkerUnit worker && item.Worker is { } work)
                {
                    worker.RestoreSuspendedWork(View<TownHall>(work.Shelter), E(work.ResumeResource), E(work.ResumeConstruction));
                    if (body.Health > 0) worker.ApplyDotsWorkerPresentation();
                }
                if (bound is ProductionBuilding producer)
                {
                    producer.RestoreSpawnSequence(item.Producer.SpawnSequence);
                    foreach (var request in item.Producer.Queue)
                    {
                        var action = content.ResolveAction(request.ActionId);
                        if (!producer.TryGetTrainingDefinition(action, out var authored, out var message)
                            || content.DefinitionFor(authored) != request.PrefabId)
                            throw new InvalidOperationException("Restored producer differs from its catalog training definition.");
                        var prefab = content.ResolvePrefab(request.PrefabId);
                        var uiId = body.Health > 0 ? m_Game.EnqueueActionUI(action, producer) : null;
                        m_TrainingViews.Add(request.RequestId, new TrainingView { Building = producer, Prefab = prefab, Action = action, UiId = uiId, Message = message });
                        if (uiId != null && item.Producer.CurrentRequest == request.RequestId)
                            m_Game.UpdateActionUIProgress(uiId, item.Producer.Elapsed / request.Duration);
                    }
                }
                if (item.Construction?.RequestId > 0)
                {
                    var action = (BuildActionSo)content.ResolveAction(item.Construction.ActionId);
                    m_SaveConstructionActions[E(item.Id)] = action;
                    var construction = em.GetComponentData<GameplayConstruction>(entity);
                    if (construction.Active != 0 && body.Health > 0)
                        m_ConstructionViews.Add(construction.RequestId, new BuildingProcess(action, (StructureUnit)bound,
                            View<WorkerUnit>(item.Construction.Worker), m_Game, this, construction));
                    else
                        bound.SpriteRenderer.sprite = item.Construction.Finished ? action.CompleteSprite
                            : item.Construction.Middle ? action.MiddleSprite : action.FoundationSprite;
                }
            }
        }
        for (int i = 0; i < saved.Map.Placements.Length; i++)
            if (views.TryGetValue(saved.Map.Placements[i].ObjectId, out var view)) generator.BindSavedPlacement(i, view);
        ulong mask = 0;
        var technologies = content.Research.ToCatalog();
        for (int i = 0; i < technologies.Length; i++) if (saved.Player.UnlockedTechnologyIds.Contains(technologies[i].Id)) mask |= 1UL << i;
        int activeTechnology = Array.FindIndex(technologies, tech => tech.Id == saved.Player.ActiveTechnologyId);
        var research = new PlayerResearch { UnlockMask = mask, Unlocked = (byte)(saved.Player.UnlockedTechnologyIds.Contains(GameplaySimulationSystem.EconomyToolsId) ? 1 : 0),
            Elapsed = saved.Player.ResearchElapsed, Active = (byte)(activeTechnology >= 0 ? 1 : 0),
            TownHall = E(saved.Player.ResearchTownHall), Technology = Math.Max(0, activeTechnology) };
        Gameplay.ApplyImportedPlayer(new PlayerWallet { Wood = (int)saved.Player.Wallet.Wood, Gold = (int)saved.Player.Wallet.Gold, Meat = (int)saved.Player.Wallet.Meat },
            research, StatsFromSave(saved.Player.Statistics), saved.GameplayTicks);
        m_NextRequestId = saved.NextRequestId;
        RestoreEntitiesMilliseconds = timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        SynchronizeResourceClaims();
        Physics2D.SyncTransforms(); m_Map.ReinitializePathfinding(); RefreshNavigation(); UpdateGoal();
        Simulation.FinishSnapshotImport(saved.NextSaveId, saved.SwarmTicks, saved.TotalSpawned, saved.TotalHits);
        m_Game.RefreshDotsWallet(Gameplay.Wallet, resetPresentation: true);
        m_Game.RestoreLoadedSelection(saved.View.Selection.Select(id => ViewFor(E(id))));
        RestoreCachesMilliseconds = timer.Elapsed.TotalMilliseconds;
    }
    static float2 F(SaveVector v) => new(v.X, v.Y);
    static ProjectileParameters PF(ProjectileParametersData p) => new() { Speed = p.Speed, ArcHeight = p.ArcHeight, VisualScale = p.VisualScale,
        MinDuration = p.MinDuration, MaxDuration = p.MaxDuration, DurationFactor = p.DurationFactor, Arc = (byte)(p.Arc ? 1 : 0), Spinning = (byte)(p.Spinning ? 1 : 0) };
    static ResourceTotals TotalsFromSave(ResourceAmounts x) => new() { Wood = x.Wood, Gold = x.Gold, Meat = x.Meat };
    internal static MatchStatistics StatsFromSave(StatisticsSaveData s) => new() { Deposited = TotalsFromSave(s.Deposited), Spent = TotalsFromSave(s.Spent), Granted = TotalsFromSave(s.Granted),
        EnemiesKilled = s.EnemiesKilled, WorkersLost = s.WorkersLost,
        UnitsLost = s.UnitsLost, ResearchCompleted = s.ResearchCompleted, IssuedCrates = s.IssuedCrates, SupplyArrows = s.SupplyArrows, TownHallDamage = s.TownHallDamage };
}
