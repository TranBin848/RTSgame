using NUnit.Framework;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;

namespace RTS.DOTS.Tests
{
    public class GameplaySimulationTests
    {
        World m_World;
        SwarmSimulationSystem m_Combat;
        GameplaySimulationSystem m_Gameplay;
        EntityManager EM => m_World.EntityManager;
        double m_Time;
        [SetUp] public void Setup()
        {
            m_World = new World("Gameplay ECS tests");
            m_Combat = m_World.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            m_Gameplay = m_World.GetOrCreateSystemManaged<GameplaySimulationSystem>();
            var map = new byte[32 * 32]; System.Array.Fill(map, (byte)1);
            Configure(map); m_Time = 0;
        }
        void Configure(byte[] map)
        { m_Combat.ConfigureGrid(0, new int2(32), 1, map); m_Gameplay.ConfigureGrid(0, new int2(32), 1, map); }
        [TearDown] public void Teardown() { m_World.Dispose(); }
        void Tick(int count = 1)
        {
            for (int i = 0; i < count; i++)
            { m_Time += 1.0 / 60; m_World.SetTime(new TimeData(m_Time, 1f / 60)); m_Gameplay.Update(); m_Combat.Update(); }
        }
        Entity Actor(GameplayKind kind, float2 position, float speed = 4, int woodCapacity = 4)
        {
            Entity entity = m_Combat.CreateActorBody(100 + kind.GetHashCode(), position, 0.2f, 100, kind == GameplayKind.Sheep ? 2 : 0);
            m_Gameplay.AttachActor(entity, new GameplayActor { Kind = kind, Speed = speed, Range = 1, Detection = 6,
                Interval = 0.25f, Delay = 0.05f, Damage = 10, Offensive = 1,
                MinIdle = 0.05f, MaxIdle = 0.1f, MinGraze = 0.05f, MaxGraze = 0.1f, GrazeTimer = 0.05f,
                FleeDistance = 2, Projectile = new ProjectileParameters { Speed = 20, VisualScale = 1 } });
            if (kind == GameplayKind.Worker)
                m_Gameplay.AttachWorker(entity, new[] {
                    new GatheringProfileData { ResourceType = 0, Amount = 2, Capacity = woodCapacity, TickTime = 0.05f, State = GameplayState.Chopping, Task = GameplayTask.Chop },
                    new GatheringProfileData { ResourceType = 1, Amount = 2, Capacity = 4, TickTime = 0.05f, State = GameplayState.Mining, Task = GameplayTask.Mine },
                    new GatheringProfileData { ResourceType = 2, Amount = 2, Capacity = 4, TickTime = 0.05f, State = GameplayState.Collecting, Task = GameplayTask.Collect }
                });
            return entity;
        }
        Entity Building(float2 position, bool production = false)
        { Entity e = Actor(GameplayKind.Building, position, 0); m_Gameplay.AttachBuilding(e, 7, true, production); return e; }
        Entity Resource(float2 position, int type = 0, int capacity = 4)
            => m_Gameplay.CreateResource(new GameplayResource { Position = position, Radius = 0.3f, Type = type, Capacity = capacity });
        Entity Enemy(float2 position)
        { var settings = EnemySpawnSettings.Default; settings.Speed = 0; settings.Damage = 0; return m_Combat.SpawnEnemy(position, settings); }

        void UnlockEffects(params string[] upgrades)
        {
            var hall = Building(new float2(20));
            var catalog = new System.Collections.Generic.List<ResearchDefinition>
            {
                new ResearchDefinition { Id = "economy_tools", Duration = .01f, WoodMultiplier = 1 }
            };
            foreach (string id in upgrades)
                catalog.Add(new ResearchDefinition { Id = id, Duration = .01f, WoodMultiplier = 1 });
            m_Gameplay.ConfigureResearchCatalog(catalog.ToArray());
            foreach (string id in upgrades)
            {
                Assert.That(m_Gameplay.StartResearch(id, hall), Is.EqualTo(ResearchResult.Started));
                Tick();
            }
        }

        [Test] public void ReplacementWorkRoutesRespectRangeAndSafeConnectedGround()
        {
            var map = new byte[32 * 32];
            System.Array.Fill(map, (byte)1);
            for (int y = 0; y < 14; y++) map[y * 32 + 8] = 0;
            Configure(map);
            var worker = Actor(GameplayKind.Worker, new float2(4.5f, 4.5f));
            var positions = new System.Collections.Generic.List<float2>
            {
                new(4.65f, 4.5f), new(6.5f, 4.5f), new(11.5f, 4.5f), new(8.5f, 4.5f)
            };
            var distances = new System.Collections.Generic.List<float>();

            m_Gameplay.MeasureWorkerRoutes(worker, positions, 12, _ => true, distances);
            Assert.That(distances[0], Is.EqualTo(.15f).Within(.001f));
            Assert.That(distances[1], Is.EqualTo(2f).Within(.001f));
            Assert.That(distances[2], Is.EqualTo(float.PositiveInfinity));
            Assert.That(distances[3], Is.EqualTo(float.PositiveInfinity));

            m_Gameplay.MeasureWorkerRoutes(worker, positions, 32, _ => true, distances);
            Assert.That(distances[2], Is.LessThan(32));
            m_Gameplay.MeasureWorkerRoutes(worker, positions, 32, point => point.x < 5 || point.x > 6, distances);
            Assert.That(distances[1], Is.EqualTo(float.PositiveInfinity));
            Assert.That(distances[2], Is.EqualTo(float.PositiveInfinity));
        }

        [Test] public void HighTechnologyBitsDoNotUnlockLowerNodes()
        {
            string[] ids = { "triple_shot",
                "piercing_arrow",
                "ricochet",
                "explosive_arrow",
                "arrow_rain",
                "arcane_split",
                "chain_magic",
                "arcane_giant",
                "gravity_orb",
                "magic_nova",
                "titan_blood",
                "wide_slash",
                "blade_wave",
                "earth_splitter",
                "berserker",
                "giant_spear",
                "skewer",
                "phantom_spear",
                "impaling_charge",
                "shockwave",
                "twin_turret",
                "giant_ballista",
                "frost_tower",
                "thunder_tower",
                "overdrive",
                "giant_axe",
                "golden_fever",
                "treasure_hunter",
                "adrenaline_rush",
                "battle_workers",
                "army_of_giants",
                "arcane_cataclysm",
                "endless_barrage",
                "crimson_legion",
                "natures_wrath" };
            var catalog = new ResearchDefinition[ids.Length + 1];
            catalog[0] = new ResearchDefinition { Id = "economy_tools", Duration = .01f, WoodMultiplier = 1 };
            for (int i = 0; i < ids.Length; i++)
                catalog[i + 1] = new ResearchDefinition { Id = ids[i], Duration = .01f, WoodMultiplier = 1 };
            m_Gameplay.ConfigureResearchCatalog(catalog);
            var hall = Building(new float2(20));
            Assert.That(m_Gameplay.StartResearch("natures_wrath", hall), Is.EqualTo(ResearchResult.Started));
            Tick();
            Assert.That(m_Gameplay.Research.UnlockMask, Is.EqualTo(1UL << 35));
            Assert.That(m_Gameplay.IsTechnologyUnlocked("ricochet"), Is.False);
        }

        [TestCase(GameplayKind.Archer, "triple_shot", 3)]
        [TestCase(GameplayKind.Monk, "arcane_split", 3)]
        [TestCase(GameplayKind.Tower, "twin_turret", 2)]
        public void UpgradedVolleyEmitsExpectedProjectileCount(GameplayKind kind, string id, int count)
        {
            UnlockEffects(id);
            var unit = Actor(kind, new float2(5), 0);
            var actor = EM.GetComponentData<GameplayActor>(unit);
            actor.Range = actor.Detection = 8;
            actor.Interval = 10;
            actor.Projectile.Speed = 1;
            EM.SetComponentData(unit, actor);
            for (int i = -1; i <= 1; i++) Enemy(new float2(10, 5 + i));
            for (int i = 0; i < 180 && m_Combat.ProjectileCount == 0; i++) Tick();
            Assert.That(m_Combat.ProjectileCount, Is.EqualTo(count));
        }

        [Test] public void GiantsApplyOnceToCurrentAndNewSoldiers()
        {
            var first = ComboWarrior(new float2(4));
            UnlockEffects("titan_blood", "giant_spear", "army_of_giants");
            var second = ComboWarrior(new float2(6));
            Tick(10);
            foreach (var unit in new[] { first, second })
            {
                Assert.That(EM.GetComponentData<CombatBody>(unit).Health, Is.EqualTo(140));
                Assert.That(EM.GetComponentData<GameplayActor>(unit).AppearanceScale, Is.EqualTo(1.5f));
            }
        }

        [Test] public void PiercingShotsAreBoundedAndDoNotHitTheSameEnemyTwice()
        {
            var enemies = new Entity[5];
            for (int i = 0; i < enemies.Length; i++) enemies[i] = Enemy(new float2(6 + i * 1.5f, 5));
            m_Combat.SpawnProjectile(new ProjectileRequest { Position = new float2(4,5), Target = enemies[0],
                Aim = new float2(6,5), VisualId = 2, Speed = 14, Damage = 20, Pierce = 3 });
            Tick(90);
            for (int i = 0; i < enemies.Length; i++)
                Assert.That(EM.GetComponentData<CombatBody>(enemies[i]).Health, Is.EqualTo(new[] { 80,85,89,92,100 }[i]));
            Assert.That(m_Combat.ProjectileCount, Is.Zero);
        }

        [Test] public void GravityAndChillExpireAndCollapseOnlyOnce()
        {
            var owner = Actor(GameplayKind.Worker, new float2(3,5), 0);
            var enemy = Enemy(new float2(6,5));
            var side = Enemy(new float2(6,6));
            m_Combat.SpawnProjectile(new ProjectileRequest { Owner = owner, Position = new float2(4,5), Target = enemy,
                Aim = new float2(6,5), VisualId = 2, Speed = 12, Damage = 10,
                Effects = ShotEffect.Frost | ShotEffect.Gravity | ShotEffect.Collapse });
            Tick(20);
            var agent = EM.GetComponentData<SwarmAgent>(side);
            Assert.That(agent.Chill, Is.Positive);
            Assert.That(agent.PullTime, Is.Positive);
            Tick(120);
            Assert.That(EM.GetComponentData<SwarmAgent>(side).PullTime, Is.Zero);
            Assert.That(EM.GetComponentData<CombatBody>(side).Health, Is.EqualTo(90));
        }

        Entity ComboWarrior(float2 position)
        {
            var entity = Actor(GameplayKind.Soldier, position, 0);
            var actor = EM.GetComponentData<GameplayActor>(entity);
            actor.WarriorCombo = 1; actor.Interval = 10;
            EM.SetComponentData(entity, actor);
            return entity;
        }

        [TestCase(1, false)]
        [TestCase(-1, false)]
        [TestCase(1, true)]
        public void MinotaurSweepLaunchesUnitsAtContact(int facing, bool wall)
        {
            var start = new float2(10, 10);
            if (wall)
            {
                var map = new byte[32 * 32]; System.Array.Fill(map, (byte)1);
                for (int y = 0; y < 32; y++) map[y * 32 + 12] = 0;
                Configure(map);
            }
            var victim = Actor(GameplayKind.Worker, start, 0);
            var origin = start - new float2(facing, 0);
            var settings = EnemySpawnSettings.Default;
            settings.VisualId = EnemyCombatVisuals.Minotaur;
            settings.AttackRange = 1.45f; settings.AttackInterval = 2.5f;
            settings.Damage = 28; settings.Speed = 0;
            m_Combat.SetGoal(start, victim);
            m_Combat.SpawnEnemy(origin, settings);
            Tick(36);
            Assert.That(EM.GetComponentData<CombatBody>(victim).Position, Is.EqualTo(start));
            Assert.That(EM.GetComponentData<CombatBody>(victim).Health, Is.EqualTo(100));
            Tick(2);
            Assert.That(EM.GetComponentData<CombatBody>(victim).Health, Is.EqualTo(72));
            Tick(12);
            float travel = (EM.GetComponentData<CombatBody>(victim).Position.x - start.x) * facing;
            TestContext.WriteLine($"Displacement {travel:F3} (wall={wall}, facing={facing})");
            if (wall) Assert.That(travel, Is.InRange(1.5f, 1.86f));
            else Assert.That(travel, Is.EqualTo(2.4f).Within(.001f));
        }

        [TestCase(GameplayKind.Worker)]
        [TestCase(GameplayKind.Soldier)]
        [TestCase(GameplayKind.Archer)]
        [TestCase(GameplayKind.Monk)]
        public void ShamanBlastPushesPlayerUnitsAwayFromCenter(GameplayKind kind)
        {
            var primary = Actor(kind, new float2(10, 10), 0);
            var secondary = Actor(kind, new float2(10, 11.3f), 0);
            var building = Actor(GameplayKind.Building, new float2(10, 9), 0);
            var outside = Actor(kind, new float2(10, 13), 0);
            m_Combat.SpawnProjectile(new ProjectileRequest { Position = new float2(6, 10),
                Aim = new float2(10, 10), Target = primary, Faction = 1, Speed = 12,
                Damage = 12, VisualId = EnemyCombatVisuals.ShamanBolt });
            Tick(40);
            Assert.That(EM.GetComponentData<CombatBody>(primary).Position.x, Is.EqualTo(11.2f).Within(.001f));
            Assert.That(EM.GetComponentData<CombatBody>(secondary).Position.y, Is.EqualTo(12.5f).Within(.001f));
            Assert.That(EM.GetComponentData<CombatBody>(building).Position, Is.EqualTo(new float2(10, 9)));
            Assert.That(EM.GetComponentData<CombatBody>(outside).Position, Is.EqualTo(new float2(10, 13)));
            foreach (var target in new[] { primary, secondary, building })
                Assert.That(EM.GetComponentData<CombatBody>(target).Health, Is.EqualTo(88));
            Assert.That(EM.GetComponentData<CombatBody>(outside).Health, Is.EqualTo(100));
            var enemy = Enemy(new float2(14, 10));
            m_Combat.QueueDamage(primary, 10, enemy);
            Tick(10);
            Assert.That(EM.GetComponentData<CombatBody>(primary).Position.x, Is.EqualTo(11f).Within(.001f));
        }

        [Test]
        public void ShamanKnockbackStopsBeforeBlockedCell()
        {
            var map = new byte[32 * 32]; System.Array.Fill(map, (byte)1);
            for (int y = 0; y < 32; y++) map[y * 32 + 11] = 0;
            Configure(map);
            var target = Actor(GameplayKind.Soldier, new float2(10, 10), 0);
            m_Combat.SpawnProjectile(new ProjectileRequest { Position = new float2(6, 10),
                Aim = new float2(10, 10), Target = target, Faction = 1, Speed = 12,
                Damage = 12, VisualId = EnemyCombatVisuals.ShamanBolt });
            Tick(40);
            var body = EM.GetComponentData<CombatBody>(target);
            Assert.That(body.Position.x, Is.InRange(10.5f, 10.85f));
            Assert.That(body.Health, Is.EqualTo(88));
        }

        [TestCase(false)] [TestCase(true)]
        public void WarriorComboHitsEachNearbyEnemyOncePerSlashAndMirrors(bool left)
        {
            var origin = new float2(10);
            var warrior = ComboWarrior(origin);
            float sign = left ? -1 : 1;
            var primary = Enemy(origin + new float2(sign * .7f, 0));
            var nearby = Enemy(origin + new float2(sign * .65f, -.45f));
            var far = Enemy(origin + new float2(sign * 3, 0));
            var ally = Actor(GameplayKind.Building, origin + new float2(sign * .65f, .2f), 0);
            var sheep = Actor(GameplayKind.Sheep, origin + new float2(sign * .6f, -.3f), 0);
            m_Gameplay.Attack(warrior, primary);
            Tick(11);
            Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
            Assert.That(EM.GetComponentData<CombatBody>(primary).Health, Is.EqualTo(100));
            Tick(4);
            Assert.That(m_Gameplay.TryTakeEvent(out var firstCue), Is.True);
            Assert.That(firstCue.Kind, Is.EqualTo(GameplayEventKind.AttackImpact));
            Assert.That(firstCue.Entity, Is.EqualTo(warrior));
            Assert.That(firstCue.AttackCue, Is.EqualTo(GameplayAttackCue.Sword));
            Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
            Assert.That(EM.GetComponentData<CombatBody>(primary).Health, Is.EqualTo(90));
            Assert.That(EM.GetComponentData<CombatBody>(nearby).Health, Is.EqualTo(90));
            Tick(23);
            Assert.That(m_Gameplay.TryTakeEvent(out var followupCue), Is.True);
            Assert.That(followupCue.Kind, Is.EqualTo(GameplayEventKind.AttackImpact));
            Assert.That(followupCue.AttackCue, Is.EqualTo(GameplayAttackCue.SwordFollowup));
            Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
            Assert.That(EM.GetComponentData<CombatBody>(primary).Health, Is.EqualTo(80));
            Assert.That(EM.GetComponentData<CombatBody>(nearby).Health, Is.EqualTo(80));
            Tick(25);
            foreach (var e in new[] { primary, nearby }) Assert.That(EM.GetComponentData<CombatBody>(e).Health, Is.EqualTo(80));
            foreach (var e in new[] { far, ally, sheep }) Assert.That(EM.GetComponentData<CombatBody>(e).Health, Is.EqualTo(100));
            Assert.That(EM.GetComponentData<GameplayActor>(warrior).AttackSequence, Is.EqualTo(1));
        }

        [Test] public void WarriorFinishesSecondSlashAfterPrimaryTargetDies()
        {
            var warrior = ComboWarrior(new float2(10));
            var primary = Enemy(new float2(10.7f, 10));
            var body = EM.GetComponentData<CombatBody>(primary); body.Health = 10; EM.SetComponentData(primary, body);
            var nearby = Enemy(new float2(10.7f, 9.5f));
            m_Gameplay.Attack(warrior, primary); Tick(40);
            Assert.That(EM.GetComponentData<CombatBody>(nearby).Health, Is.EqualTo(80));
            Assert.That(EM.GetComponentData<GameplayActor>(warrior).AttackSequence, Is.EqualTo(1));
        }

        [TestCase(false)] [TestCase(true)]
        public void WarriorCommandCancelsRemainingSlash(bool stance)
        {
            var warrior = ComboWarrior(new float2(10));
            var enemy = Enemy(new float2(10.7f, 10));
            m_Gameplay.Attack(warrior, enemy); Tick(16);
            if (stance) m_Gameplay.SetStance(warrior, false);
            else
            {
                var actor = EM.GetComponentData<GameplayActor>(warrior); actor.Speed = 4; EM.SetComponentData(warrior, actor);
                m_Gameplay.SetDestination(warrior, new float2(12), true);
            }
            Tick(50);
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(90));
            Assert.That(EM.GetComponentData<GameplayActor>(warrior).Windup, Is.LessThan(0));
        }

        [Test] public void WarriorSecondSlashUsesCurrentEnemyPositions()
        {
            var warrior = ComboWarrior(new float2(10));
            var primary = Enemy(new float2(10.7f, 10));
            var entrant = Enemy(new float2(14, 10));
            m_Gameplay.Attack(warrior, primary); Tick(16);
            var body = EM.GetComponentData<CombatBody>(primary); body.Position = body.PreviousPosition = new float2(14, 10); EM.SetComponentData(primary, body);
            body = EM.GetComponentData<CombatBody>(entrant); body.Position = body.PreviousPosition = new float2(10.7f, 10); EM.SetComponentData(entrant, body);
            Tick(25);
            Assert.That(EM.GetComponentData<CombatBody>(primary).Health, Is.EqualTo(90));
            Assert.That(EM.GetComponentData<CombatBody>(entrant).Health, Is.EqualTo(90));
        }

        [TestCase(1)] [TestCase(-1)]
        public void LancerStepsBackAndPushesAllEnemiesAtTheSpearTip(int side)
        {
            var origin = new float2(10);
            var lancer = Actor(GameplayKind.Soldier, origin);
            var actor = EM.GetComponentData<GameplayActor>(lancer);
            actor.LancerThrust = 1;
            actor.Interval = 10;
            EM.SetComponentData(lancer, actor);
            var primaryPosition = origin + new float2(.55f * side, -.28f);
            var secondPosition = primaryPosition + new float2(.1f * side, .22f);
            var primary = Enemy(primaryPosition);
            var secondary = Enemy(secondPosition);
            var outside = Enemy(primaryPosition + new float2(0, 1.25f));
            m_Gameplay.Attack(lancer, primary);
            Tick();
            var dash = EM.GetComponentData<GameplayActor>(lancer);
            Assert.That(dash.LancerBackdash, Is.Positive);
            Tick(3);
            Assert.That(EM.GetComponentData<GameplayActor>(lancer).LancerBackdash, Is.Positive);
            Assert.That(EM.GetComponentData<GameplayActor>(lancer).Facing, Is.EqualTo(dash.Facing));
            Assert.That(EM.GetComponentData<GameplayActor>(lancer).AttackSequence, Is.Zero);
            Assert.That((EM.GetComponentData<CombatBody>(lancer).Position.x - origin.x) * side, Is.Negative);
            for (int i = 0; i < 100 && EM.GetComponentData<GameplayActor>(lancer).AttackSequence == 0; i++) Tick();
            actor = EM.GetComponentData<GameplayActor>(lancer);
            Assert.That(actor.AttackSequence, Is.EqualTo(1));
            var tip = EM.GetComponentData<CombatBody>(lancer).Position + LancerThrust.Tip(actor.Facing, LancerThrust.ExtendedFrame);
            Assert.That(math.distance(tip, primaryPosition + new float2(0, LancerThrust.HeadHeight)), Is.LessThanOrEqualTo(.141f));
            var expectedPush = LancerThrust.Direction(actor.Facing) * 1.35f;
            Tick(75);
            foreach (var enemy in new[] { primary, secondary })
            {
                var body = EM.GetComponentData<CombatBody>(enemy);
                var start = enemy == primary ? primaryPosition : secondPosition;
                Assert.That(body.Health, Is.EqualTo(90));
                Assert.That(math.distance(body.Position - start, expectedPush), Is.LessThan(.02f));
            }
            Assert.That(EM.GetComponentData<CombatBody>(outside).Health, Is.EqualTo(100));
        }

        [Test] public void LancerDashesDiagonallyWhenStraightRetreatIsBlocked()
        {
            var map = new byte[32 * 32];
            System.Array.Fill(map, (byte)1);
            map[10 * 32 + 8] = 0;
            Configure(map);
            var origin = new float2(10.5f);
            var lancer = Actor(GameplayKind.Soldier, origin);
            var actor = EM.GetComponentData<GameplayActor>(lancer);
            actor.LancerThrust = 1;
            actor.Interval = 10;
            EM.SetComponentData(lancer, actor);
            var enemy = Enemy(origin + new float2(.55f, -.28f));
            m_Gameplay.Attack(lancer, enemy);
            Tick();
            actor = EM.GetComponentData<GameplayActor>(lancer);
            Assert.That(actor.LancerBackdash, Is.Positive);
            Assert.That(math.abs(actor.Destination.y - origin.y), Is.GreaterThan(.5f));
            Tick(72);
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(90));
        }

        [TestCase(.61f, .57f)]
        [TestCase(1.8f, -.28f)]
        public void LancerMovesToCatchTheWholeCluster(float enemyX, float enemyY)
        {
            var origin = new float2(10, 10);
            var lancer = Actor(GameplayKind.Soldier, origin);
            var actor = EM.GetComponentData<GameplayActor>(lancer);
            actor.LancerThrust = 1;
            actor.Interval = 10;
            EM.SetComponentData(lancer, actor);
            var primary = Enemy(origin + new float2(.55f, -.28f));
            var secondary = Enemy(origin + new float2(enemyX, enemyY));
            m_Gameplay.Attack(lancer, primary);
            Tick(50);
            Assert.That(EM.GetComponentData<CombatBody>(primary).Health, Is.EqualTo(90));
            Assert.That(EM.GetComponentData<CombatBody>(secondary).Health, Is.EqualTo(90));
        }

        [Test] public void LancerLeavesExtraRoomForAnApproachingEnemy()
        {
            var origin = new float2(10);
            var lancer = Actor(GameplayKind.Soldier, origin);
            var actor = EM.GetComponentData<GameplayActor>(lancer);
            actor.LancerThrust = 1;
            actor.Interval = 10;
            EM.SetComponentData(lancer, actor);
            var enemy = Enemy(origin + new float2(1, -.28f));
            var body = EM.GetComponentData<CombatBody>(enemy);
            var stationaryLanding = body.Position + LancerThrust.HeadOffset - LancerThrust.Tip(new float2(1, 0), LancerThrust.ExtendedFrame);
            for (int i = 0; i < 28; i++)
            {
                body = EM.GetComponentData<CombatBody>(enemy);
                if (body.Health < 100) break;
                body.PreviousPosition = body.Position;
                body.Position.x -= .025f;
                EM.SetComponentData(enemy, body);
                Tick();
                if (i == 0)
                {
                    actor = EM.GetComponentData<GameplayActor>(lancer);
                    Assert.That(actor.LancerBackdash, Is.Positive);
                    Assert.That(actor.Destination.x, Is.LessThan(stationaryLanding.x - .3f));
                }
            }
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(90));
        }

        [Test] public void LancerCancelsBeforeExtensionWhenTheTargetEscapes()
        {
            var origin = new float2(10);
            var lancer = Actor(GameplayKind.Soldier, origin, 0);
            var actor = EM.GetComponentData<GameplayActor>(lancer);
            actor.LancerThrust = 1;
            actor.Interval = 10;
            EM.SetComponentData(lancer, actor);
            var enemy = Enemy(origin + LancerThrust.Tip(new float2(1, 0), LancerThrust.ExtendedFrame) - LancerThrust.HeadOffset);
            m_Gameplay.Attack(lancer, enemy);
            Tick();
            Assert.That(EM.GetComponentData<GameplayActor>(lancer).Windup, Is.EqualTo(LancerThrust.Duration));
            var body = EM.GetComponentData<CombatBody>(enemy);
            body.Position = body.PreviousPosition = origin + new float2(4, 2);
            EM.SetComponentData(enemy, body);
            Tick(9);
            actor = EM.GetComponentData<GameplayActor>(lancer);
            Assert.That(actor.Windup, Is.LessThan(0));
            Assert.That(actor.Cooldown, Is.Zero);
            Assert.That(actor.AttackSequence, Is.EqualTo(1));
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(100));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MonkCastsAtTheClusterThenHealsOnlyWhenEnabled(bool healingEnabled)
        {
            var monk = Actor(GameplayKind.Monk, new float2(10), 0);
            var actor = EM.GetComponentData<GameplayActor>(monk);
            actor.Range = 4.5f;
            actor.Interval = .6f;
            actor.Damage = 12;
            actor.MonkHealingEnabled = (byte)(healingEnabled ? 1 : 0);
            EM.SetComponentData(monk, actor);
            var near = Enemy(new float2(8, 10));
            var middle = Enemy(new float2(13, 10));
            var neighbour = Enemy(new float2(13, 11));
            var ally = Actor(GameplayKind.Soldier, new float2(10, 11), 0);
            var lower = Actor(GameplayKind.Worker, new float2(10, 9), 0);
            var recipient = EM.GetComponentData<CombatBody>(lower);
            recipient.Health = 30;
            EM.SetComponentData(lower, recipient);
            recipient = EM.GetComponentData<CombatBody>(ally);
            recipient.Health = 40;
            EM.SetComponentData(ally, recipient);
            Tick();
            actor = EM.GetComponentData<GameplayActor>(monk);
            Assert.That(actor.MonkCast, Is.EqualTo(MonkCastKind.Spell));
            Assert.That(actor.MonkCastTarget == middle || actor.MonkCastTarget == neighbour, Is.True);
            Tick(40);
            Assert.That(EM.GetComponentData<CombatBody>(near).Health, Is.EqualTo(100));
            Assert.That(EM.GetComponentData<CombatBody>(middle).Health, Is.EqualTo(88));
            Assert.That(EM.GetComponentData<CombatBody>(neighbour).Health, Is.EqualTo(88));
            Assert.That(EM.GetComponentData<CombatBody>(ally).Health, Is.EqualTo(40));
            Assert.That(EM.GetComponentData<CombatBody>(lower).Health, Is.EqualTo(healingEnabled ? 46 : 30));
            Assert.That(EM.GetComponentData<GameplayActor>(monk).MonkCast,
                Is.EqualTo(healingEnabled ? MonkCastKind.Heal : MonkCastKind.Spell));
            Assert.That(m_Gameplay.TryTakeEvent(out var spell), Is.True);
            Assert.That(spell.Kind, Is.EqualTo(GameplayEventKind.AttackImpact));
            Assert.That(spell.AttackCue, Is.EqualTo(GameplayAttackCue.Magic));
            Assert.That(spell.Entity, Is.EqualTo(monk));
            Assert.That(m_Gameplay.TryTakeEvent(out var followup), Is.True);
            Assert.That(followup.Kind, Is.EqualTo(healingEnabled ? GameplayEventKind.MonkHeal : GameplayEventKind.AttackImpact));
            if (healingEnabled) Assert.That(followup.Entity, Is.EqualTo(lower));
            else Assert.That(followup.AttackCue, Is.EqualTo(GameplayAttackCue.Magic));
            Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
            Tick(40);
            Assert.That(EM.GetComponentData<GameplayActor>(monk).MonkCast, Is.EqualTo(MonkCastKind.Spell));
        }

        [Test] public void MonkCastsAgainWhenNoOtherAllyNeedsHealing()
        {
            var monk = Actor(GameplayKind.Monk, new float2(10), 0);
            var actor = EM.GetComponentData<GameplayActor>(monk);
            actor.Range = 4.5f;
            actor.Interval = .6f;
            actor.MonkHealingEnabled = 1;
            EM.SetComponentData(monk, actor);
            var caster = EM.GetComponentData<CombatBody>(monk);
            caster.Health = 50;
            EM.SetComponentData(monk, caster);
            var enemy = Enemy(new float2(12, 10));
            Tick(54);
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(80));
            Assert.That(EM.GetComponentData<CombatBody>(monk).Health, Is.EqualTo(50));
            for (int cast = 0; cast < 2; cast++)
            {
                Assert.That(m_Gameplay.TryTakeEvent(out var spell), Is.True);
                Assert.That(spell.Kind, Is.EqualTo(GameplayEventKind.AttackImpact));
                Assert.That(spell.AttackCue, Is.EqualTo(GameplayAttackCue.Magic));
            }
            Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
        }

        [TestCase(GameplayKind.Archer)]
        [TestCase(GameplayKind.Monk)]
        public void RangedBackdashCreatesSpaceWithoutPreventingDamage(GameplayKind kind)
        {
            var start = new float2(10);
            var ally = Actor(kind, start);
            var enemy = Enemy(start + new float2(.6f, 0));
            Tick();
            Assert.That(EM.GetComponentData<GameplayActor>(ally).RangedBackdash, Is.Positive);
            m_Combat.QueueDamage(ally, 10, enemy);
            Tick();
            Assert.That(EM.GetComponentData<CombatBody>(ally).Health, Is.EqualTo(90));
            for (int i = 0; i < 20 && EM.GetComponentData<GameplayActor>(ally).RangedBackdash > 0; i++)
                Tick();
            var landing = EM.GetComponentData<CombatBody>(ally).Position;
            Assert.That(landing.x, Is.EqualTo(start.x - .96f).Within(.02f));
            var threat = EM.GetComponentData<CombatBody>(enemy);
            threat.Position = threat.PreviousPosition = landing + new float2(.6f, 0);
            EM.SetComponentData(enemy, threat);
            Tick(3);
            var actor = EM.GetComponentData<GameplayActor>(ally);
            Assert.That(actor.RangedBackdash, Is.Zero);
            Assert.That(actor.RangedBackdashCooldown, Is.Positive);
        }

        [TestCase(GameplayKind.Worker)]
        [TestCase(GameplayKind.Soldier)]
        [TestCase(GameplayKind.Archer)]
        [TestCase(GameplayKind.Monk)]
        [TestCase(GameplayKind.Building)]
        public void EnemyDamagePushesMobilePlayerUnits(GameplayKind kind)
        {
            var origin = new float2(10);
            var target = Actor(kind, origin, 0);
            var enemy = Enemy(origin + new float2(2, 0));
            m_Combat.QueueDamage(target, 10, enemy);
            Tick(10);
            var body = EM.GetComponentData<CombatBody>(target);
            Assert.That(body.Health, Is.EqualTo(90));
            float recoil = kind == GameplayKind.Building ? 0 : .2f;
            Assert.That(math.distance(body.Position, origin - new float2(recoil, 0)), Is.LessThan(.02f));
        }

        [Test] public void CrowdedMoveOrdersFinishAtASharedDestination()
        {
            var units = new System.Collections.Generic.List<Entity>();
            var destination = new float2(17.3f, 14.3f);
            for (int y = 0; y < 7; y++)
            for (int x = 0; x < 7; x++)
            {
                var body = m_Combat.CreateActorBody(0, new float2(7 + x * .5f, 12 + y * .53f), .42f, 100, 0);
                m_Gameplay.AttachActor(body, new GameplayActor { Kind = GameplayKind.Soldier, Speed = 3, Interval = 1.5f });
                m_Gameplay.SetDestination(body, destination, true);
                units.Add(body);
            }
            Tick(600);
            foreach (var entity in units)
            {
                var actor = EM.GetComponentData<GameplayActor>(entity);
                Assert.That(actor.Moving, Is.Zero);
                Assert.That(actor.WalkSpeed, Is.Zero);
                Assert.That(math.distance(EM.GetComponentData<CombatBody>(entity).Position, destination), Is.LessThan(.081f));
            }
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void LancerStopsAtClickWithoutDoublingBackInsideFinalCell(int side)
        {
            var origin = new float2(10.5f, 10.5f);
            var goal = origin + new float2(3.7f * side, 0);
            var lancer = Actor(GameplayKind.Soldier, origin);
            var actor = EM.GetComponentData<GameplayActor>(lancer);
            actor.LancerThrust = 1;
            EM.SetComponentData(lancer, actor);
            m_Gameplay.SetDestination(lancer, goal, true);
            for (int tick = 0; tick < 100; tick++)
            {
                Tick();
                var body = EM.GetComponentData<CombatBody>(lancer);
                Assert.That((body.Position.x - goal.x) * side, Is.LessThan(.001f));
            }
            Assert.That(math.distance(EM.GetComponentData<CombatBody>(lancer).Position, goal), Is.LessThan(.081f));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void CrowdedLancersKeepFacingAlongTheirRoute(int side)
        {
            const int count = 32;
            var units = new Entity[count];
            var facing = new float[count];
            var turnTime = new float[count];
            var flips = new int[count];
            for (int i = 0; i < count; i++)
            {
                float x = 9.6f + i % 4 * .32f;
                units[i] = m_Combat.CreateActorBody(100 + i, new float2(side > 0 ? x : 32 - x, 5 + i / 4 * .32f), .4f, 100, 0);
                m_Gameplay.AttachActor(units[i], new GameplayActor { Kind = GameplayKind.Soldier, Speed = 3,
                    Interval = 2, Windup = -1, Facing = new float2(side, 0), LancerThrust = 1 });
                m_Gameplay.SetDestination(units[i], new float2(side > 0 ? 15.2f : 16.8f, 22), true);
                facing[i] = side;
            }
            for (int tick = 0; tick < 420; tick++)
            {
                Tick();
                for (int i = 0; i < count; i++)
                {
                    var actor = EM.GetComponentData<GameplayActor>(units[i]);
                    if (actor.State != GameplayState.Moving || actor.WalkSpeed < SwarmMath.WalkAnimationMinSpeed)
                    { turnTime[i] = 0; continue; }
                    float next = SwarmMath.MovementFacing(facing[i], actor.Facing.x, 1f / 60, ref turnTime[i]);
                    if (next != facing[i]) { flips[i]++; facing[i] = next; }
                }
            }
            for (int i = 0; i < count; i++)
            {
                Assert.That(flips[i], Is.LessThanOrEqualTo(1), $"Lancer {i} repeatedly reversed while following its route.");
                Assert.That(EM.GetComponentData<CombatBody>(units[i]).Position.y, Is.GreaterThan(15));
            }
        }

        [Test] public void SoldierWithoutWarriorFlagKeepsSingleTargetAttack()
        {
            var lancer = Actor(GameplayKind.Soldier, new float2(10), 0);
            var actor = EM.GetComponentData<GameplayActor>(lancer); actor.Interval = 10; EM.SetComponentData(lancer, actor);
            var primary = Enemy(new float2(10.7f, 10));
            var nearby = Enemy(new float2(10.7f, 9.5f));
            m_Gameplay.Attack(lancer, primary); Tick(45);
            Assert.That(EM.GetComponentData<CombatBody>(primary).Health, Is.EqualTo(90));
            Assert.That(EM.GetComponentData<CombatBody>(nearby).Health, Is.EqualTo(100));
        }

        [Test] public void WarriorApproachesUntilPrimaryTargetTouchesTheSlashArea()
        {
            var warrior = ComboWarrior(new float2(10));
            var actor = EM.GetComponentData<GameplayActor>(warrior); actor.Speed = 4; EM.SetComponentData(warrior, actor);
            var enemy = Enemy(new float2(10, 11.3f));
            m_Gameplay.Attack(warrior, enemy); Tick();
            actor = EM.GetComponentData<GameplayActor>(warrior);
            Assert.That(actor.AttackSequence, Is.Zero);
            Assert.That(actor.Moving, Is.EqualTo(1));
            Tick(70);
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.LessThan(100));
        }

        [Test] public void WarriorPauseAndDeathPreventRemainingSlash()
        {
            var warrior = ComboWarrior(new float2(10));
            var enemy = Enemy(new float2(10.7f, 10));
            m_Gameplay.Attack(warrior, enemy); Tick(16);
            float remaining = EM.GetComponentData<GameplayActor>(warrior).Windup;
            m_Combat.Paused = true; Tick(60);
            Assert.That(EM.GetComponentData<GameplayActor>(warrior).Windup, Is.EqualTo(remaining));
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(90));
            m_Combat.Paused = false;
            var body = EM.GetComponentData<CombatBody>(warrior); body.Health = 0; EM.SetComponentData(warrior, body);
            Tick(45);
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(90));
        }

        [Test] public void DepotRouteCreditsCargoOnceAndSpendsOnlyOnReadyNearbyTower()
        {
            var hall = Building(new float2(20));
            var depot = Actor(GameplayKind.Building, new float2(5), 0);
            m_Gameplay.AttachBuilding(depot, 7, false, false);
            var tower = Actor(GameplayKind.Tower, new float2(8, 5), 0);
            // Keep the supply test target in range after three stronger hit reactions.
            var towerActor = EM.GetComponentData<GameplayActor>(tower); towerActor.Range = 3; EM.SetComponentData(tower, towerActor);
            m_Gameplay.AttachBuilding(tower, 0, false, false);
            ResearchDefinition Tech(string id, string first = null, string second = null) =>
                new ResearchDefinition { Id = id, Prerequisite = first, SecondPrerequisite = second, Duration = .01f, WoodMultiplier = 1 };
            m_Gameplay.ConfigureResearchCatalog(new[] {
                Tech("economy_tools"), Tech("economy_cargo", "economy_tools"), Tech("expansion_tower"),
                Tech("expansion_supply", "expansion_tower"), Tech("combo_ammo", "economy_cargo", "expansion_supply"),
                Tech("combo_focus", "expansion_supply", "economy_cargo"), Tech("economy_dusk", "economy_tools") });
            void Buy(string id)
            {
                Assert.That(m_Gameplay.StartResearch(id, hall), Is.EqualTo(ResearchResult.Started)); Tick();
            }
            Buy("economy_tools"); Buy("economy_cargo");
            Assert.That(m_Gameplay.StartResearch("combo_ammo", hall), Is.EqualTo(ResearchResult.MissingPrerequisite));
            Buy("expansion_tower"); Buy("expansion_supply"); Buy("combo_ammo"); Buy("economy_dusk");
            Assert.That(m_Gameplay.StartResearch("combo_focus", hall), Is.EqualTo(ResearchResult.MissingPrerequisite));
            m_Gameplay.ResearchPhase = 1;
            var worker = Actor(GameplayKind.Worker, new float2(5));
            void Deposit()
            {
                EM.SetComponentData(worker, new GameplayWorker { Depot = depot, Phase = WorkPhase.Depositing, Carried = 40 });
                Tick();
            }
            Deposit(); Deposit();
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(90));
            Assert.That(EM.GetComponentData<GameplayDepot>(depot).Crates, Is.EqualTo(2));
            Assert.That(m_Gameplay.IssueArrows(depot), Is.True);
            Assert.That(m_Gameplay.IssueArrows(depot), Is.False);
            Assert.That(EM.GetComponentData<GameplayDepot>(depot).Crates, Is.EqualTo(1));
            Assert.That(EM.GetComponentData<GameplayActor>(tower).AmmoShots, Is.EqualTo(3));
            Enemy(new float2(8.5f, 5)); Tick(90);
            Assert.That(m_Gameplay.Statistics.IssuedCrates, Is.EqualTo(1));
            Assert.That(m_Gameplay.Statistics.SupplyArrows, Is.EqualTo(3));
        }

        [Test] public void DuskRationsAndDawnRepairsAreConsumedOncePerPhase()
        {
            var hall = Building(new float2(20));
            var depot = Actor(GameplayKind.Building, new float2(5), 0);
            m_Gameplay.AttachBuilding(depot, 7, false, false);
            var soldier = Actor(GameplayKind.Soldier, new float2(6, 5));
            foreach (var entity in new[] { depot, soldier })
            {
                var actor = EM.GetComponentData<GameplayActor>(entity); actor.MaxHealth = 100; EM.SetComponentData(entity, actor);
                var body = EM.GetComponentData<CombatBody>(entity); body.Health = 50; EM.SetComponentData(entity, body);
            }
            m_Gameplay.ConfigureResearchCatalog(new[] {
                new ResearchDefinition { Id = "economy_tools", Duration = .01f, WoodMultiplier = 1 },
                new ResearchDefinition { Id = "combo_rations", Duration = .01f, WoodMultiplier = 1 },
                new ResearchDefinition { Id = "expansion_supply", Duration = .01f, WoodMultiplier = 1 } });
            foreach (var id in new[] { "combo_rations", "expansion_supply" })
            { Assert.That(m_Gameplay.StartResearch(id, hall), Is.EqualTo(ResearchResult.Started)); Tick(); }
            var worker = Actor(GameplayKind.Worker, new float2(5));
            EM.SetComponentData(worker, new GameplayWorker { Depot = depot, ResourceType = 2, Phase = WorkPhase.Depositing, Carried = 40 });
            Tick(); m_Gameplay.ResearchPhase = 1; Tick(2);
            Assert.That(EM.GetComponentData<CombatBody>(soldier).Health, Is.EqualTo(70));
            m_Gameplay.ResearchDay++; m_Gameplay.ResearchPhase = 0; Tick(2);
            Assert.That(EM.GetComponentData<CombatBody>(depot).Health, Is.EqualTo(60));
            Assert.That(EM.GetComponentData<GameplayDepot>(depot).Crates, Is.Zero);
        }

        [Test] public void MarkedEnemyDrawsOpeningVolleyAndStationarySoldierAbsorbsDamage()
        {
            var hall = Building(new float2(20));
            var ids = new[] { "economy_tools", "military_volley", "expansion_beacon", "military_hold", "combo_focus" };
            m_Gameplay.ConfigureResearchCatalog(System.Array.ConvertAll(ids, id => new ResearchDefinition {
                Id = id, Duration = .01f, WoodMultiplier = 1,
                Prerequisite = id == "combo_focus" ? "military_volley" : null,
                SecondPrerequisite = id == "combo_focus" ? "expansion_beacon" : null }));
            foreach (var id in ids) { Assert.That(m_Gameplay.StartResearch(id, hall), Is.EqualTo(ResearchResult.Started)); Tick(); }
            var archer = Actor(GameplayKind.Archer, new float2(5, 5), 0);
            var tower = Actor(GameplayKind.Tower, new float2(7, 5), 0);
            m_Gameplay.AttachBuilding(tower, 0, false, false);
            var bow = EM.GetComponentData<GameplayActor>(archer); bow.Range = 4; bow.Interval = 10; bow.Delay = .25f;
            EM.SetComponentData(archer, bow);
            var sentry = EM.GetComponentData<GameplayActor>(tower); sentry.Damage = 0; EM.SetComponentData(tower, sentry);
            Tick(310);
            var decoy = Enemy(new float2(4, 5)); var marked = Enemy(new float2(7.5f, 5));
            Tick(95);
            Assert.That(EM.GetComponentData<GameplayActor>(archer).Target, Is.EqualTo(marked));
            Assert.That(EM.GetComponentData<CombatBody>(marked).Health, Is.EqualTo(74));
            Assert.That(EM.GetComponentData<CombatBody>(decoy).Health, Is.EqualTo(100));
            var guard = Actor(GameplayKind.Soldier, new float2(4.5f, 5), 0);
            var soldier = EM.GetComponentData<GameplayActor>(guard); soldier.Damage = 0; EM.SetComponentData(guard, soldier);
            Tick(145); m_Combat.QueueDamage(guard, 20); Tick();
            Assert.That(EM.GetComponentData<CombatBody>(guard).Health, Is.EqualTo(84));
        }

        [Test] public void FeedbackGatherAndDepositEventsFollowAuthoritativeTransactionsOnce()
        {
            var worker = Actor(GameplayKind.Worker, new float2(10), woodCapacity: 3);
            var node = Resource(new float2(10.4f, 10));
            var hall = Building(new float2(10, 10.4f));
            Assert.That(m_Gameplay.AssignResource(worker, node), Is.True);
            Tick(40);
            int gathers = 0, deposits = 0, income = 0;
            while (m_Gameplay.TryTakeEvent(out var evt))
            {
                if (evt.Kind == GameplayEventKind.Gather)
                {
                    gathers++;
                    Assert.That(evt.ResourceNode, Is.EqualTo(node));
                    Assert.That(evt.Position, Is.EqualTo(new float2(10.4f, 10)));
                    Assert.That(evt.Amount, Is.EqualTo(gathers % 2 == 1 ? 2 : 1));
                }
                if (evt.Kind == GameplayEventKind.Deposit) { deposits++; income += evt.Amount; Assert.That(evt.Position, Is.EqualTo(new float2(10, 10.4f))); }
            }
            Assert.That(gathers, Is.GreaterThanOrEqualTo(2)); Assert.That(deposits, Is.GreaterThan(0));
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(income));
            Assert.That(m_Gameplay.Statistics.Deposited.Wood, Is.EqualTo(income));
            Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
            m_Combat.Paused = true; Tick(20); Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FiniteResourceClampsFinalHitAndRejectsNewClaims(bool onImpact)
        {
            m_Gameplay.GatherOnImpact = onImpact;
            var first = Actor(GameplayKind.Worker, new float2(10, 10), woodCapacity: 8);
            var second = Actor(GameplayKind.Worker, new float2(10.8f, 10), woodCapacity: 8);
            var node = Resource(new float2(10.4f, 10));
            var stock = EM.GetComponentData<GameplayResource>(node);
            stock.InitialStock = stock.RemainingStock = 3;
            EM.SetComponentData(node, stock);
            Assert.That(m_Gameplay.AssignResource(first, node), Is.True);
            Assert.That(m_Gameplay.AssignResource(second, node), Is.True);
            Tick(40);
            if (onImpact)
            {
                Assert.That(m_Gameplay.TryGatherAtImpact(first, 0, out var a), Is.True);
                Assert.That(m_Gameplay.TryGatherAtImpact(second, 0, out var b), Is.True);
                Assert.That(a.Amount + b.Amount, Is.EqualTo(3));
                Assert.That(m_Gameplay.TryGatherAtImpact(first, 0, out _), Is.False);
                Tick(1);
            }
            Assert.That(EM.GetComponentData<GameplayResource>(node).RemainingStock, Is.Zero);
            Assert.That(m_Gameplay.AssignResource(first, node), Is.False);
            Assert.That(EM.GetComponentData<GameplayWorker>(first).Carried
                + EM.GetComponentData<GameplayWorker>(second).Carried, Is.EqualTo(3));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void LastPartialLoadCreditsReceivingDepotOnce(int type)
        {
            var worker = Actor(GameplayKind.Worker, new float2(10));
            var depot = Building(new float2(10, 10.6f));
            var node = Resource(new float2(10.4f, 10), type);
            var stock = EM.GetComponentData<GameplayResource>(node);
            stock.InitialStock = stock.RemainingStock = 3;
            EM.SetComponentData(node, stock);
            Assert.That(m_Gameplay.AssignResource(worker, node), Is.True);
            Tick(90);
            int receipts = 0;
            while (m_Gameplay.TryTakeEvent(out var e))
            {
                if (e.Kind != GameplayEventKind.Deposit) continue;
                Assert.That(e.Source, Is.EqualTo(depot));
                Assert.That(e.Amount, Is.EqualTo(3));
                Assert.That(e.ResourceType, Is.EqualTo(type));
                receipts++;
            }
            Assert.That(receipts, Is.EqualTo(1));
            Assert.That(type == 1 ? m_Gameplay.Wallet.Gold : m_Gameplay.Wallet.Meat, Is.EqualTo(3));
            Assert.That(m_Gameplay.TryClaim(node), Is.False);
            Assert.That(EM.GetComponentData<GameplayResource>(node).Claims, Is.Zero);
        }

        [Test] public void FeedbackResearchCompletionOnceAndHallDeathDoesNotComplete()
        {
            ConfigureResearch(); var hall = Building(new float2(15)); m_Gameplay.AddResources(100, 100, 0);
            Assert.That(m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall), Is.EqualTo(ResearchResult.Started));
            Tick(30); int count = 0;
            while (m_Gameplay.TryTakeEvent(out var evt)) if (evt.Kind == GameplayEventKind.ResearchComplete)
            { count++; Assert.That(evt.Entity, Is.EqualTo(hall)); Assert.That(m_Gameplay.GetTechnologyId(evt.RequestId), Is.EqualTo(GameplaySimulationSystem.EconomyToolsId)); }
            Assert.That(count, Is.EqualTo(1)); Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(60));
            Tick(30); Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
            m_Gameplay.ResetGameplay(); m_Combat.ResetSimulation();
            ConfigureResearch(1); hall = Building(new float2(15)); m_Gameplay.AddResources(100, 100, 0);
            m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall);
            var body = EM.GetComponentData<CombatBody>(hall); body.Health = 0; EM.SetComponentData(hall, body);
            Tick(90); Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False); Assert.That(m_Gameplay.Research.UnlockMask, Is.Zero);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void GatherOnImpactOnlyCreditsMatchingContacts(int resourceType)
        {
            m_Gameplay.GatherOnImpact = true;
            var worker = Actor(GameplayKind.Worker, new float2(10));
            var node = Resource(new float2(10.4f, 10), resourceType);
            Assert.That(m_Gameplay.AssignResource(worker, node), Is.True);
            Tick(60);
            Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
            Assert.That(m_Gameplay.TryGetWorker(worker, out var data), Is.True);
            Assert.That(data.Carried, Is.Zero);

            Assert.That(m_Gameplay.TryGatherAtImpact(worker, (resourceType + 1) % 3, out _), Is.False);
            m_Combat.Paused = true;
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, resourceType, out _), Is.False);
            m_Combat.Paused = false;

            for (int hit = 0; hit < 2; hit++)
            {
                Assert.That(m_Gameplay.TryGatherAtImpact(worker, resourceType, out var gather), Is.True);
                Assert.That(gather.Amount, Is.EqualTo(2));
                Assert.That(gather.ResourceNode, Is.EqualTo(node));
                Assert.That(m_Gameplay.TryTakeEvent(out var published), Is.True);
                Assert.That(published.Kind, Is.EqualTo(GameplayEventKind.Gather));
                Assert.That(published.Amount, Is.EqualTo(gather.Amount));
            }
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, resourceType, out _), Is.False);
            Assert.That(m_Gameplay.TryTakeEvent(out _), Is.False);
            Assert.That(m_Gameplay.TryGetWorker(worker, out data), Is.True);
            Assert.That(data.Carried, Is.EqualTo(4));
            Assert.That(data.Phase, Is.EqualTo(WorkPhase.Depositing));
        }

        [Test] public void WorkerWalksAroundBlockedGroveToAnAxeContact()
        {
            var map = new byte[32 * 32];
            System.Array.Fill(map, (byte)1);
            // Only a detour above the grove connects the start to the right-hand contact.
            for (int y = 0; y < 13; y++) map[y * 32 + 10] = 0;
            map[10 * 32 + 10] = 1;
            map[10 * 32 + 9] = 0;
            map[10 * 32 + 11] = 0;
            Configure(map);
            m_Gameplay.GatherOnImpact = true;
            var worker = Actor(GameplayKind.Worker, new float2(8.5f, 10.5f));
            var tree = m_Gameplay.CreateResource(new GameplayResource
            {
                Type = 0, Position = new float2(11.36f, 10.5f), Radius = .8f, Capacity = 1
            });

            Assert.That(m_Gameplay.AssignResource(worker, tree), Is.True);
            Tick(450);
            Assert.That(m_Gameplay.TryGetActor(worker, out var actor, out var body), Is.True);
            Assert.That(body.Position.x, Is.GreaterThan(11));
            Assert.That(actor.State, Is.EqualTo(GameplayState.Chopping));
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, 0, out var gather), Is.True);
            Assert.That(gather.Amount, Is.GreaterThan(0));
        }

        [Test] public void AxeRequiresSideContactBeforeCreditingWood()
        {
            m_Gameplay.GatherOnImpact = true;
            var worker = Actor(GameplayKind.Worker, new float2(10.5f, 10.1f));
            var tree = Resource(new float2(10.5f, 10.5f));
            Assert.That(m_Gameplay.AssignResource(worker, tree), Is.True);
            Tick();
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, 0, out _), Is.False);
            Tick(60);
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, 0, out _), Is.True);
            Assert.That(math.abs(EM.GetComponentData<CombatBody>(worker).Position.x - 10.5f), Is.GreaterThanOrEqualTo(.15f));
        }

        [Test] public void WorkerReachesValidDestinationWhenItsCellCenterIsBlocked()
        {
            var map = new byte[32 * 32];
            System.Array.Fill(map, (byte)1);
            map[11 * 32 + 12] = 0;
            Configure(map);
            var worker = Actor(GameplayKind.Worker, new float2(10.5f, 10.5f));
            var body = EM.GetComponentData<CombatBody>(worker);
            body.Radius = .8f;
            EM.SetComponentData(worker, body);
            float2 workPosition = new float2(11.1f, 10.3f);
            m_Gameplay.SetDestination(worker, workPosition, true);
            Tick(60);
            Assert.That(math.distance(EM.GetComponentData<CombatBody>(worker).Position, workPosition), Is.LessThan(.1f));
        }

        [TestCase(GameplayKind.Worker)]
        [TestCase(GameplayKind.Soldier)]
        [TestCase(GameplayKind.Archer)]
        [TestCase(GameplayKind.Monk)]
        public void MobileUnitLeavesNewBlockerAndKeepsPlayerOrder(GameplayKind kind)
        {
            var worker = Actor(kind, new float2(10.5f));
            var map = new byte[32 * 32]; System.Array.Fill(map, (byte)1);
            map[10 * 32 + 10] = 0;
            Configure(map);
            float2 goal = new float2(13.5f, 10.5f);
            m_Gameplay.SetDestination(worker, goal, true);
            Tick(120);
            Assert.That(math.distance(EM.GetComponentData<CombatBody>(worker).Position, goal), Is.LessThan(.1f));
        }

        [Test] public void FeedbackImpactsFollowHitsWithoutAddingDamageAndResetClearsThem()
        {
            m_Combat.CapturePresentationImpacts = true;
            var enemy = Enemy(new float2(10.8f, 10));
            for (int i = 0; i < 3; i++) m_Combat.QueueDamage(enemy, 10);
            Tick(); int impacts = 0;
            while (m_Combat.TryTakePresentationImpact(out var impact))
            {
                impacts++; Assert.That(impact.Faction, Is.EqualTo(1));
                Assert.That(impact.Amount, Is.EqualTo(10)); Assert.That(impact.ExternalId, Is.Zero);
            }
            Assert.That(impacts, Is.GreaterThan(0)); Assert.That(impacts, Is.EqualTo(m_Combat.TotalHits));
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(100 - 10 * impacts));
            Assert.That(m_Combat.TryTakePresentationImpact(out _), Is.False);
            m_Combat.QueueDamage(enemy, 1); Tick(); m_Combat.ResetSimulation(); Assert.That(m_Combat.TryTakePresentationImpact(out _), Is.False);
        }

        [Test] public void MatchLedgerSeparatesGrantsDepositsAndCostsAndResets()
        {
            m_Gameplay.AddResources(100, 100, 100); m_Gameplay.AddResources(-20, -10, -5);
            ConfigureResearch(); var hall = Building(new float2(15));
            Assert.That(m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall), Is.EqualTo(ResearchResult.Started));
            Tick(10);
            var s = m_Gameplay.Statistics;
            Assert.That(s.Granted.Wood, Is.EqualTo(100)); Assert.That(s.Deposited.Wood, Is.Zero);
            Assert.That(s.Spent.Wood, Is.EqualTo(60)); Assert.That(s.Spent.Gold, Is.EqualTo(25)); Assert.That(s.Spent.Meat, Is.EqualTo(5));
            Assert.That(s.ResearchCompleted, Is.EqualTo(1));
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(s.Granted.Wood + s.Deposited.Wood - s.Spent.Wood));
            m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall); Tick(10);
            Assert.That(m_Gameplay.Statistics.Equals(s), Is.True, "rejected/repeated request changed ledger");
            m_Gameplay.ResetGameplay(); Assert.That(m_Gameplay.Statistics.Equals(default(MatchStatistics)), Is.True);
        }

        [Test] public void MatchLedgerCountsResolvedDamageAndDeathsDespiteHealingOrVisualDrops()
        {
            var enemy = Enemy(new float2(25));
            m_Combat.QueueDamage(enemy, 10000);
            var hall = Building(new float2(15)); var worker = Actor(GameplayKind.Worker, new float2(5));
            m_Combat.QueueDamage(hall, 30); m_Combat.QueueDamage(worker, 120); Tick();
            Assert.That(m_Gameplay.Statistics.TownHallDamage, Is.EqualTo(30)); Assert.That(m_Gameplay.Statistics.UnitsLost, Is.EqualTo(1));
            var body = EM.GetComponentData<CombatBody>(hall); body.Health = 100; EM.SetComponentData(hall, body);
            m_Combat.QueueDamage(hall, 20); m_Combat.QueueDamage(worker, 10); Tick();
            Assert.That(m_Gameplay.Statistics.EnemiesKilled, Is.EqualTo(1));
            Assert.That(m_Gameplay.Statistics.WorkersLost, Is.EqualTo(1));
            Assert.That(m_Gameplay.Statistics.TownHallDamage, Is.EqualTo(50)); Assert.That(m_Gameplay.Statistics.UnitsLost, Is.EqualTo(1));
            m_Combat.QueueDamage(hall, 1000); Tick();
            Assert.That(m_Gameplay.Statistics.TownHallDamage, Is.EqualTo(130), "overkill must be capped to pre-hit HP");
            Assert.That(m_Combat.TryTakePresentationImpact(out _), Is.False, "visual capture is optional and must not own statistics");
        }

        [Test] public void LogisticsPreviewHonoursWallsRadiusAndPlannedFootprintWithoutChangingActor()
        {
            var actor = Actor(GameplayKind.Soldier, new float2(4.5f, 4.5f));
            var before = EM.GetComponentData<CombatBody>(actor); var data = EM.GetComponentData<GameplayActor>(actor);
            var target = new CombatBody { Position = new float2(8.5f, 4.5f) };
            Assert.That(m_Gameplay.TryLogisticsRoute(before.Position, .2f, target, 0, out float distance, out _), Is.True);
            Assert.That(distance, Is.EqualTo(4));
            Assert.That(m_Gameplay.TryLogisticsRoute(before.Position, .2f, target, 0, out float detour, out _, new float2(6, 3), new float2(7, 6)), Is.True);
            Assert.That(detour, Is.GreaterThan(distance));
            var map = new byte[32 * 32]; System.Array.Fill(map, (byte)1);
            for (int y = 0; y < 32; y++) map[y * 32 + 6] = 0;
            Configure(map);
            Assert.That(m_Gameplay.TryLogisticsRoute(before.Position, .2f, target, 0, out _, out _), Is.False);
            Assert.That(EM.GetComponentData<CombatBody>(actor).Equals(before), Is.True);
            Assert.That(EM.GetComponentData<GameplayActor>(actor).Equals(data), Is.True);
            Assert.That(m_Gameplay.Wallet.Wood, Is.Zero);
        }
        [Test] public void RecallRejectsDeadBlockedAndDuplicateCommandsWithoutLosingCargo()
        {
            var worker = Actor(GameplayKind.Worker, new float2(4.5f, 4.5f)); var hall = Building(new float2(8.5f, 4.5f));
            var cargo = EM.GetComponentData<GameplayWorker>(worker); cargo.Carried = 3; EM.SetComponentData(worker, cargo);
            Assert.That(m_Gameplay.CanRecallWorker(worker, hall), Is.EqualTo(GroupCommandResult.Accepted));
            m_Gameplay.Shelter(worker, hall);
            var current = EM.GetComponentData<GameplayWorker>(worker);
            Assert.That(m_Gameplay.CanRecallWorker(worker, hall), Is.EqualTo(GroupCommandResult.AlreadyReturning));
            m_Gameplay.Shelter(worker, hall); Assert.That(EM.GetComponentData<GameplayWorker>(worker).Equals(current), Is.True);
            Assert.That(current.Carried, Is.EqualTo(3));
            var position = EM.GetComponentData<CombatBody>(worker).Position;
            m_Gameplay.LeaveShelter(worker, new float2(20), new float2(21));
            Assert.That(EM.GetComponentData<CombatBody>(worker).Position, Is.EqualTo(position), "returning worker must not teleport on dawn");
            var body = EM.GetComponentData<CombatBody>(worker); body.Health = 0; EM.SetComponentData(worker, body);
            Assert.That(m_Gameplay.CanRecallWorker(worker, hall), Is.EqualTo(GroupCommandResult.InvalidActor));
            m_Combat.Paused = true; Assert.That(m_Gameplay.CanRecallWorker(worker, hall), Is.EqualTo(GroupCommandResult.Unavailable));
        }
        [Test] public void RallyValidatesReachabilityFactionPauseAndDeathBeforeCancellingAttack()
        {
            var soldier = Actor(GameplayKind.Soldier, new float2(4.5f, 4.5f)); var enemy = Enemy(new float2(5));
            m_Gameplay.Attack(soldier, enemy);
            var map = new byte[32 * 32]; System.Array.Fill(map, (byte)1); for (int y = 0; y < 32; y++) map[y * 32 + 6] = 0; Configure(map);
            Assert.That(m_Gameplay.TryRallyActor(soldier, new float2(8.5f, 4.5f)), Is.EqualTo(GroupCommandResult.Unreachable));
            Assert.That(EM.GetComponentData<GameplayActor>(soldier).Target, Is.EqualTo(enemy));
            Assert.That(m_Gameplay.TryRallyActor(soldier, new float2(3.5f, 4.5f)), Is.EqualTo(GroupCommandResult.Accepted));
            Assert.That(EM.GetComponentData<GameplayActor>(soldier).Target, Is.EqualTo(Entity.Null));
            m_Combat.Paused = true; Assert.That(m_Gameplay.TryRallyActor(soldier, new float2(3.5f)), Is.EqualTo(GroupCommandResult.Unavailable));
            m_Combat.Paused = false; var body = EM.GetComponentData<CombatBody>(soldier); body.Health = 0; EM.SetComponentData(soldier, body);
            Assert.That(m_Gameplay.TryRallyActor(soldier, new float2(3.5f)), Is.EqualTo(GroupCommandResult.InvalidActor));
        }

        void ConfigureResearch(float duration = 0.05f)
            => m_Gameplay.ConfigureResearch(new ResearchDefinition { Wood = 40, Gold = 15, Duration = duration, WoodMultiplier = 1.25f });

        [Test]
        public void TutorialRootsAreFreeAndIdempotent()
        {
            m_Gameplay.ConfigureResearchCatalog(System.Array.ConvertAll(new[] { "military_archery", "economy_tools", "expansion_tower", "economy_cargo" },
                id => new ResearchDefinition { Id = id, Wood = 10, Duration = 1, WoodMultiplier = 1,
                    Prerequisite = id == "economy_cargo" ? "economy_tools" : null }));
            Assert.That(m_Gameplay.CanUseArchery, Is.False);
            m_Gameplay.GrantTutorialRoots();
            m_Gameplay.GrantTutorialRoots();
            Assert.That(m_Gameplay.Research.UnlockMask, Is.EqualTo(7UL));
            Assert.That(m_Gameplay.Research.Unlocked, Is.EqualTo(1));
            Assert.That(m_Gameplay.Statistics.ResearchCompleted, Is.EqualTo(3));
            Assert.That(m_Gameplay.Wallet.Wood, Is.Zero);
            Assert.That(m_Gameplay.CanUseArchery && m_Gameplay.CanUseTowers, Is.True);
        }

        ResearchDefinition[] ResearchCatalog() => new[] {
            new ResearchDefinition { Id="economy_cargo",Prerequisite="economy_tools",Wood=80,Gold=30,Duration=0.05f,WoodMultiplier=1 },
            new ResearchDefinition { Id="economy_tools",Wood=40,Gold=15,Duration=0.05f,WoodMultiplier=1.25f }
        };
        [TestCase(true, MatchOutcome.Victory)]
        [TestCase(false, MatchOutcome.Defeat)]
        public void ConquestRequiresFinalCoreAndLivingHall(bool hallSurvives, MatchOutcome expected)
        {
            var hall = Building(new float2(15));
            m_Gameplay.ConfigureMatch(5);
            m_Gameplay.SetOutpostProgress(4, 1);
            Assert.That(m_Gameplay.EvaluateMatch(12), Is.EqualTo(MatchOutcome.Running));
            if (!hallSurvives) m_Gameplay.Remove(hall);
            m_Gameplay.SetOutpostProgress(4, 0);
            Assert.That(m_Gameplay.EvaluateMatch(12), Is.EqualTo(expected));
        }

        [Test] public void MatchSurvivesFiveNightsAndOutcomeCannotChange()
        {
            var hall = Building(new float2(15)); m_Gameplay.ConfigureMatch(5);
            Assert.That(m_Gameplay.EvaluateMatch(5), Is.EqualTo(MatchOutcome.Running));
            Assert.That(m_Gameplay.EvaluateMatch(6), Is.EqualTo(MatchOutcome.Victory));
            m_Gameplay.Remove(hall);
            Assert.That(m_Gameplay.EvaluateMatch(6), Is.EqualTo(MatchOutcome.Victory));
        }
        [Test] public void MatchIgnoresDeadAndEnemyHallsAndPrioritizesDefeatAtDawn()
        {
            var hall = Building(new float2(15)); var other = Building(new float2(20));
            var body = EM.GetComponentData<CombatBody>(hall); body.Health = 0; EM.SetComponentData(hall, body);
            body = EM.GetComponentData<CombatBody>(other); body.Faction = 1; EM.SetComponentData(other, body);
            m_Gameplay.ConfigureMatch(5);
            Assert.That(m_Gameplay.EvaluateMatch(6), Is.EqualTo(MatchOutcome.Defeat));
        }
        [Test] public void MatchRemainsRunningWhileAnyPlayerHallLivesAndResetClearsResult()
        {
            var first = Building(new float2(15)); Building(new float2(20)); m_Gameplay.ConfigureMatch(5);
            m_Gameplay.Remove(first);
            Assert.That(m_Gameplay.EvaluateMatch(2), Is.EqualTo(MatchOutcome.Running));
            m_Gameplay.EvaluateMatch(6); m_Gameplay.ResetGameplay(); m_Combat.ResetSimulation();
            Assert.That(m_Gameplay.Outcome, Is.EqualTo(MatchOutcome.Running));
            Assert.That(m_Gameplay.SurvivalNights, Is.Zero);
            Assert.That(m_Gameplay.Wallet.Wood, Is.Zero);
            Assert.That(m_Gameplay.EvaluateMatch(1), Is.EqualTo(MatchOutcome.Running));
            m_Gameplay.ConfigureMatch(5);
            Assert.That(m_Gameplay.EvaluateMatch(1), Is.EqualTo(MatchOutcome.Defeat));
        }
        [Test] public void MatchValidatesConfigurationAndKeepsLegacyScenesOptIn()
        {
            Assert.That(m_Gameplay.EvaluateMatch(9), Is.EqualTo(MatchOutcome.Running));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => m_Gameplay.ConfigureMatch(0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => m_Gameplay.EvaluateMatch(0));
            m_Gameplay.ConfigureMatch(5); m_Gameplay.ConfigureMatch(5);
            Assert.Throws<System.InvalidOperationException>(() => m_Gameplay.ConfigureMatch(3));
        }
        [Test] public void TerminalMatchRejectsCommandsAndFreezesSimulationEvenIfUnpaused()
        {
            ConfigureResearch(20); var hall = Building(new float2(15), true);
            var worker = Actor(GameplayKind.Worker, new float2(16)); var node = Resource(new float2(17));
            m_Gameplay.AddResources(100,100,100);
            Assert.That(m_Gameplay.StartResearch("economy_tools",hall),Is.EqualTo(ResearchResult.Started));
            m_Gameplay.ConfigureMatch(5); m_Gameplay.EvaluateMatch(6);
            Assert.That(m_Gameplay.Research.Active, Is.Zero);
            Assert.That(m_Gameplay.Research.UnlockMask, Is.Zero);
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(60)); // No refund at match end.
            m_Gameplay.AddResources(-60,0,0);
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(60));
            Assert.That(m_Gameplay.StartResearch("economy_tools",hall),Is.EqualTo(ResearchResult.Unavailable));
            Assert.That(m_Gameplay.EnqueueTraining(hall,1,1), Is.False);
            Assert.That(m_Gameplay.BeginConstruction(hall,1,1), Is.False);
            Assert.That(m_Gameplay.AssignResource(worker,node), Is.False);
            Assert.That(m_Gameplay.TryClaim(node), Is.False);
            m_Gameplay.SetDestination(worker,new float2(20),true); m_Gameplay.Attack(worker,hall);
            m_Gameplay.AssignConstruction(worker,hall); m_Gameplay.Shelter(worker,hall);
            Assert.That(EM.GetComponentData<GameplayActor>(worker).Moving, Is.Zero);
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Phase, Is.EqualTo(WorkPhase.None));
            Assert.That(m_Combat.SpawnEnemy(new float2(10),EnemySpawnSettings.Default),Is.EqualTo(Entity.Null));
            Assert.That(m_Combat.SpawnProjectile(new ProjectileRequest()),Is.EqualTo(Entity.Null));
            m_Combat.QueueDamage(hall,999); var ticks = m_Gameplay.TickCount; var combatTicks=m_Combat.TickCount;
            m_Combat.Paused=false; Tick(10);
            Assert.That(m_Gameplay.TickCount,Is.EqualTo(ticks));
            Assert.That(m_Combat.TickCount,Is.EqualTo(combatTicks));
            Assert.That(EM.GetComponentData<CombatBody>(hall).Health,Is.EqualTo(100));
        }
        [TestCase(false, 35, 10, 3)]
        [TestCase(true, 20, 4, 2)]
        public void ResearchPriceUsesMatchModeAndMatchesWalletDebit(bool conquest, int wood, int gold, int meat)
        {
            var definition = new ResearchDefinition
            { Id = "economy_tools", Wood = 35, Gold = 10, Meat = 3, Duration = 20, WoodMultiplier = 1 };
            m_Gameplay.ConfigureResearchCatalog(new[] { definition }, conquest);
            var price = m_Gameplay.GetResearchDefinition(definition.Id);
            Assert.That((price.Wood, price.Gold, price.Meat, price.Duration), Is.EqualTo((wood, gold, meat, 20f)));
            m_Gameplay.AddResources(wood, gold, meat);
            Assert.That(m_Gameplay.StartResearch(definition.Id, Building(new float2(15))), Is.EqualTo(ResearchResult.Started));
            Assert.That((m_Gameplay.Wallet.Wood, m_Gameplay.Wallet.Gold, m_Gameplay.Wallet.Meat), Is.EqualTo((0, 0, 0)));
        }

        [Test]
        public void CampaignResearchQuotesAndChargesTheSameProgressivePrice()
        {
            var definitions = new ResearchDefinition[6];
            string[] ids = { "economy_tools", "economy_cargo", "military_archery", "military_training", "expansion_tower", "expansion_fortify" };
            for (int i = 0; i < definitions.Length; i++)
                definitions[i] = new ResearchDefinition
                { Id = ids[i], Wood = i == 5 ? 100 : 0, Duration = .01f, WoodMultiplier = 1 };
            m_Gameplay.ConfigureResearchCatalog(definitions, campaignPricing: true);
            var hall = Building(new float2(15));
            for (int i = 0; i < 5; i++)
            {
                Assert.That(m_Gameplay.StartResearch(definitions[i].Id, hall), Is.EqualTo(ResearchResult.Started));
                Tick(3);
            }
            Assert.That(m_Gameplay.GetResearchDefinition(ids[5]).Wood, Is.EqualTo(110));
            m_Gameplay.ChooseRegionalReward(4, 1);
            m_Gameplay.ChooseRegionalReward(4, 2);
            Assert.That(m_Gameplay.RegionalChoice(4), Is.EqualTo(1));
            Assert.That(m_Gameplay.GetResearchDefinition(ids[5]).Wood, Is.EqualTo(99));
            m_Gameplay.AddResources(99, 0, 0);
            Assert.That(m_Gameplay.StartResearch(ids[5], hall), Is.EqualTo(ResearchResult.Started));
            Assert.That(m_Gameplay.Wallet.Wood, Is.Zero);
        }

        [Test]
        public void ConquestCanResearchHaulRoadsWithWoodWhenGoldIsExhausted()
        {
            m_Gameplay.ConfigureResearchCatalog(new[]
            {
                new ResearchDefinition { Id = "economy_tools", WoodMultiplier = 1, Duration = .01f },
                new ResearchDefinition { Id = "economy_road", Prerequisite = "economy_tools", Wood = 55, Gold = 25, WoodMultiplier = 1, Duration = .01f }
            }, conquest: true);
            var hall = Building(new float2(20));
            Unlock("economy_tools", hall);
            m_Gameplay.AddResources(67, 0, 0);
            Assert.That(m_Gameplay.StartResearch("economy_road", hall), Is.EqualTo(ResearchResult.Started));
            Tick();
            Assert.That(m_Gameplay.IsTechnologyUnlocked("economy_road"), Is.True);
            Assert.That(m_Gameplay.Wallet.Wood, Is.Zero);
            Assert.That(m_Gameplay.Wallet.Gold, Is.Zero);
        }

        [TestCase(false, 1f)]
        [TestCase(true, 1.75f)]
        public void CapturedOutpostsAccelerateResearchInConquest(bool conquest, float rate)
        {
            var definition = new ResearchDefinition
            { Id = "economy_tools", Duration = 4, WoodMultiplier = 1 };
            m_Gameplay.ConfigureResearchCatalog(new[] { definition }, conquest);
            m_Gameplay.SetOutpostProgress(4, 1);
            Assert.That(m_Gameplay.StartResearch(definition.Id, Building(new float2(15))), Is.EqualTo(ResearchResult.Started));
            Tick(60);
            Assert.That(m_Gameplay.Research.Elapsed, Is.EqualTo(rate).Within(.001f));
            Assert.That(m_Gameplay.ResearchDuration, Is.EqualTo(4f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ConquestResearchRanksStrengthenCombatAndUnlockStrongholdOnlyWithSynergy(bool finishAtThreshold)
        {
            string[] normal = { "economy_tools", "economy_cargo", "military_archery", "military_training", "expansion_tower",
                "expansion_fortify", "economy_road", "economy_dusk", "military_hold", "military_volley", "expansion_beacon", "expansion_supply",
                "triple_shot", "piercing_arrow", "arcane_split", "chain_magic", "titan_blood", "giant_spear",
                "wide_slash", "blade_wave", "twin_turret", "frost_tower", "giant_axe", "ricochet" };
            var catalog = new System.Collections.Generic.List<ResearchDefinition>();
            foreach (var id in normal) catalog.Add(new ResearchDefinition { Id = id, WoodMultiplier = 1, Duration = .01f });
            catalog.Add(new ResearchDefinition { Id = "combo_ammo", Prerequisite = "economy_cargo", SecondPrerequisite = "expansion_beacon",
                WoodMultiplier = 1, Duration = .01f });
            m_Gameplay.ConfigureResearchCatalog(catalog.ToArray(), conquest: true);
            var hall = Building(new float2(20));
            var soldier = Actor(GameplayKind.Soldier, new float2(20, 21), 0);
            var keep = Enemy(new float2(5));
            var guard = Enemy(new float2(5, 6));
            m_Combat.ConfigureOutpostRoutes(new[] { new float2(5), new float2(5), new float2(5), new float2(5) });
            var coreAgent = EM.GetComponentData<SwarmAgent>(keep);
            coreAgent.OutpostId = ConquestResearchProgress.StrongholdId; coreAgent.Order = OutpostOrder.Core;
            EM.SetComponentData(keep, coreAgent);
            var guardAgent = EM.GetComponentData<SwarmAgent>(guard);
            guardAgent.OutpostId = ConquestResearchProgress.StrongholdId; guardAgent.Order = OutpostOrder.Guard;
            EM.SetComponentData(guard, guardAgent);
            var keepHealth = EM.GetComponentData<CombatBody>(keep).Health;
            var guardHealth = EM.GetComponentData<CombatBody>(guard).Health;
            var soldierHealth = EM.GetComponentData<CombatBody>(soldier).Health;
            Assert.That(m_Gameplay.ConquestResearch.StrongholdProtected, Is.True);
            int firstRank = ConquestResearchProgress.TechnologiesPerRank;
            for (int i = 0; i < firstRank; i++) Unlock(normal[i], hall);
            m_Combat.QueueDamage(keep, 1000, soldier);
            m_Combat.QueueDamage(guard, 20, soldier);
            m_Combat.QueueDamage(soldier, 20, guard);
            Tick();
            Assert.That(EM.GetComponentData<CombatBody>(keep).Health, Is.EqualTo(keepHealth));
            Assert.That(EM.GetComponentData<CombatBody>(guard).Health, Is.EqualTo(guardHealth - 25));
            Assert.That(EM.GetComponentData<CombatBody>(soldier).Health, Is.EqualTo(soldierHealth - 18));
            int threshold = ConquestResearchProgress.StrongholdTechnologies;
            for (int i = firstRank; i < threshold - 1; i++) Unlock(normal[i], hall);
            if (!finishAtThreshold) Unlock(normal[threshold - 1], hall);
            Assert.That(m_Gameplay.ConquestResearch.StrongholdProtected, Is.True);
            Unlock("combo_ammo", hall);
            Assert.That(m_Gameplay.ConquestResearch.Completed, Is.EqualTo(finishAtThreshold ? threshold : threshold + 1));
            Assert.That(m_Gameplay.ConquestResearch.StrongholdProtected, Is.False);
            m_Combat.QueueDamage(keep, 20, soldier);
            Tick();
            Assert.That(EM.GetComponentData<CombatBody>(keep).Health, Is.EqualTo(keepHealth - 35));
        }

        [Test] public void ResearchCatalogPrerequisitesRejectWithoutDebitAndUnlockInAnyCatalogOrder()
        {
            var catalog=ResearchCatalog(); m_Gameplay.ConfigureResearchCatalog(catalog);
            catalog[0].Wood=9999; // Configuration is copied at the trust boundary.
            var hall=Building(new float2(15));m_Gameplay.AddResources(200,200,0);
            Assert.That(m_Gameplay.StartResearch("economy_cargo",hall),Is.EqualTo(ResearchResult.MissingPrerequisite));
            Assert.That(m_Gameplay.Wallet.Wood,Is.EqualTo(200));
            m_Gameplay.StartResearch("economy_tools",hall);Tick(10);
            Assert.That(m_Gameplay.IsTechnologyUnlocked("economy_tools"),Is.True);
            Assert.That(m_Gameplay.StartResearch("economy_cargo",hall),Is.EqualTo(ResearchResult.Started));
            Assert.That(m_Gameplay.Wallet.Wood,Is.EqualTo(80));Tick(10);
            Assert.That(m_Gameplay.IsTechnologyUnlocked("economy_cargo"),Is.True);
            Assert.That(m_Gameplay.Research.Unlocked,Is.EqualTo(1));
        }
        [Test] public void CancelledChildResearchPreservesPreviouslyUnlockedParent()
        {
            m_Gameplay.ConfigureResearchCatalog(ResearchCatalog());var hall=Building(new float2(15));m_Gameplay.AddResources(200,200,0);
            m_Gameplay.StartResearch("economy_tools",hall);Tick(10);m_Gameplay.StartResearch("economy_cargo",hall);
            m_Gameplay.Remove(hall);Tick();
            Assert.That(m_Gameplay.IsTechnologyUnlocked("economy_tools"),Is.True);
            Assert.That(m_Gameplay.IsTechnologyUnlocked("economy_cargo"),Is.False);
            Assert.That(m_Gameplay.Research.Active,Is.Zero);
        }
        [TestCase("duplicate")] [TestCase("missing")] [TestCase("cycle")] [TestCase("unsupported")]
        public void InvalidResearchGraphIsRejectedBeforeConfiguration(string kind)
        {
            var catalog=ResearchCatalog();
            if(kind=="duplicate") catalog[0].Id="economy_tools";
            if(kind=="missing") catalog[0].Prerequisite="missing-id";
            if(kind=="cycle") catalog[1].Prerequisite="economy_cargo";
            if(kind=="unsupported") catalog[0].Id="unsupported-effect";
            Assert.Throws<System.ArgumentException>(()=>m_Gameplay.ConfigureResearchCatalog(catalog));
            ConfigureResearch(); // Failed validation must leave the system unconfigured.
        }
        [Test] public void AllSixPlannedTechnologyIdsCanBeValidatedAndResearched()
        {
            var ids=new[]{"economy_tools","economy_cargo","military_archery","military_training","expansion_tower","expansion_fortify"};
            var catalog=new ResearchDefinition[6];
            for(int i=0;i<6;i++)catalog[i]=new ResearchDefinition {Id=ids[i],Prerequisite=i%2==1?ids[i-1]:null,Duration=0.01f,WoodMultiplier=1};
            m_Gameplay.ConfigureResearchCatalog(catalog);var hall=Building(new float2(15));
            foreach(var id in ids){Assert.That(m_Gameplay.StartResearch(id,hall),Is.EqualTo(ResearchResult.Started));Tick(2);}
            Assert.That(m_Gameplay.Research.UnlockMask,Is.EqualTo(63u));
        }
        Entity ConfigureAllEffects()
        {
            var ids=new[]{"economy_tools","economy_cargo","military_archery","military_training","expansion_tower","expansion_fortify"};
            var definitions=new ResearchDefinition[6];
            for(int i=0;i<6;i++)definitions[i]=new ResearchDefinition {Id=ids[i],Prerequisite=i%2==1?ids[i-1]:null,Duration=0.01f,WoodMultiplier=1};
            definitions[1].CargoMultiplier=1.5f;definitions[3].TrainingMultiplier=0.8f;definitions[5].TowerMultiplier=1.25f;
            m_Gameplay.ConfigureResearchCatalog(definitions);return Building(new float2(20));
        }
        void Unlock(string id,Entity hall)
        {Assert.That(m_Gameplay.StartResearch(id,hall),Is.EqualTo(ResearchResult.Started));Tick(2);}
        [Test] public void CargoUpgradeUsesEffectiveCapacityForExistingAndNewWorkers()
        {
            var hall=ConfigureAllEffects();var old=Actor(GameplayKind.Worker,new float2(4),0);
            Unlock("economy_tools",hall);Unlock("economy_cargo",hall);var added=Actor(GameplayKind.Worker,new float2(8),0);
            foreach(var worker in new[]{old,added})m_Gameplay.AssignResource(worker,Resource(EM.GetComponentData<CombatBody>(worker).Position));
            Tick(12);
            foreach(var worker in new[]{old,added})
            {Assert.That(EM.GetComponentData<GameplayWorker>(worker).Carried,Is.EqualTo(6));Assert.That(EM.GetBuffer<GatheringProfileData>(worker)[0].Capacity,Is.EqualTo(4));}
        }
        [Test] public void TrainingUpgradeSnapshotsNewRequestsWithoutChangingOldQueue()
        {
            var hall=ConfigureAllEffects();var producer=Building(new float2(15),true);
            m_Gameplay.EnqueueTraining(producer,1,10);Unlock("military_archery",hall);Unlock("military_training",hall);
            m_Gameplay.EnqueueTraining(producer,2,10);var queue=EM.GetBuffer<TrainingRequest>(producer);
            Assert.That(queue[0].Duration,Is.EqualTo(10));Assert.That(queue[1].Duration,Is.EqualTo(8));
        }
        [Test] public void FortifyAffectsOldAndNewTowerShotsWithoutMutatingBaseDamage()
        {
            var hall=ConfigureAllEffects();var old=Actor(GameplayKind.Tower,new float2(4),0);
            Unlock("expansion_tower",hall);Unlock("expansion_fortify",hall);var added=Actor(GameplayKind.Tower,new float2(8),0);
            var a=Enemy(new float2(4.8f,4));var b=Enemy(new float2(8.8f,8));m_Gameplay.Attack(old,a);m_Gameplay.Attack(added,b);Tick(12);
            Assert.That(EM.GetComponentData<CombatBody>(a).Health,Is.EqualTo(87));Assert.That(EM.GetComponentData<CombatBody>(b).Health,Is.EqualTo(87));
            Assert.That(EM.GetComponentData<GameplayActor>(old).Damage,Is.EqualTo(10));
        }
        [TestCase(false, 96)]
        [TestCase(true, 95)]
        public void TownHallAutomaticallyFiresWithinRangeWithFortify(bool fortify, int health)
        {
            var researchHall = ConfigureAllEffects();
            if (fortify)
            {
                Unlock("expansion_tower", researchHall);
                Unlock("expansion_fortify", researchHall);
            }

            var hall = Actor(GameplayKind.TownHall, new float2(10), 0);
            var actor = EM.GetComponentData<GameplayActor>(hall);
            actor.Damage = 4;
            actor.Interval = 2.25f;
            EM.SetComponentData(hall, actor);
            var near = Enemy(new float2(10.8f, 10));
            var far = Enemy(new float2(10, 13));
            Tick(30);

            Assert.That(EM.GetComponentData<CombatBody>(near).Health, Is.EqualTo(health));
            Assert.That(EM.GetComponentData<CombatBody>(far).Health, Is.EqualTo(100));
            Assert.That(EM.GetComponentData<GameplayActor>(hall).Damage, Is.EqualTo(4));
        }

        [Test] public void TowerDropsOutOfRangeTargetAndHitsEnemyInRange()
        {
            var tower = Actor(GameplayKind.Tower, new float2(10), 0);
            var actor = EM.GetComponentData<GameplayActor>(tower);
            actor.Range = 2;
            EM.SetComponentData(tower, actor);
            var far = Enemy(new float2(10, 13));
            var near = Enemy(new float2(10.8f, 10));
            m_Gameplay.Attack(tower, far);
            Tick(30);

            Assert.That(EM.GetComponentData<CombatBody>(near).Health, Is.LessThan(100));
            Assert.That(EM.GetComponentData<CombatBody>(far).Health, Is.EqualTo(100));
        }

        [Test] public void CapabilityChecksProtectDirectConstructionAndTrainingCommands()
        {
            var hall=ConfigureAllEffects();var range=Actor(GameplayKind.Building,new float2(12),0);
            m_Gameplay.AttachBuilding(range,7,false,true,1);
            Assert.That(m_Gameplay.EnqueueTraining(range,1,10),Is.False);Assert.That(m_Gameplay.BeginConstruction(range,10,1),Is.False);
            Assert.That(EM.GetBuffer<TrainingRequest>(range).Length,Is.Zero);
            Unlock("military_archery",hall);
            Assert.That(m_Gameplay.EnqueueTraining(range,1,10),Is.True);Assert.That(m_Gameplay.BeginConstruction(range,10,1),Is.True);
        }
        [Test] public void LegacyWithoutResearchKeepsCapabilitiesAvailable()
        {Assert.That(m_Gameplay.CanUseArchery,Is.True);Assert.That(m_Gameplay.CanUseTowers,Is.True);Assert.That(m_Gameplay.TrainingMultiplier,Is.EqualTo(1));}
        [TestCase(-0.1f)] [TestCase(1.1f)] [TestCase(float.NaN)]
        public void InvalidTrainingModifiersAreRejected(float value)
            => Assert.Throws<System.ArgumentException>(()=>new ResearchDefinition {Duration=1,WoodMultiplier=1,TrainingMultiplier=value}.Validate());

        [Test] public void ResearchDebitsOnceCompletesOnceAndResetClearsUnlock()
        {
            ConfigureResearch(); var hall = Building(new float2(15)); m_Gameplay.AddResources(100, 100, 100);
            Assert.That(m_Gameplay.StartResearch("bad-id", hall), Is.EqualTo(ResearchResult.InvalidTechnology));
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(100));
            Assert.That(m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall), Is.EqualTo(ResearchResult.Started));
            Assert.That(m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall), Is.EqualTo(ResearchResult.Busy));
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(60)); Assert.That(m_Gameplay.Wallet.Gold, Is.EqualTo(85));
            Tick(10); Assert.That(m_Gameplay.Research.Unlocked, Is.EqualTo(1));
            Assert.That(m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall), Is.EqualTo(ResearchResult.AlreadyUnlocked));
            Tick(10); Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(60));
            m_Gameplay.ResetGameplay(); Assert.That(m_Gameplay.Research.Unlocked, Is.Zero);
        }
        [Test] public void ResearchRejectsPoorWalletAndUnfinishedOrEnemyHall()
        {
            ConfigureResearch(); var hall = Building(new float2(15));
            Assert.That(m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall), Is.EqualTo(ResearchResult.InsufficientResources));
            m_Gameplay.AddResources(100, 100, 0); m_Gameplay.BeginConstruction(hall, 10, 1);
            Assert.That(m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall), Is.EqualTo(ResearchResult.InvalidTownHall));
            EM.SetComponentData(hall, new GameplayConstruction()); var body=EM.GetComponentData<CombatBody>(hall); body.Faction=1; EM.SetComponentData(hall,body);
            Assert.That(m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId, hall), Is.EqualTo(ResearchResult.InvalidTownHall));
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(100));
        }
        [Test] public void ResearchPauseFreezesAndHallRemovalCancelsWithoutRefund()
        {
            ConfigureResearch(1); var hall=Building(new float2(15)); m_Gameplay.AddResources(100,100,0);
            m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId,hall); m_Combat.Paused=true;
            Tick(10); Assert.That(m_Gameplay.Research.Elapsed,Is.Zero);
            m_Combat.Paused=false; Tick(); Assert.That(m_Gameplay.Research.Elapsed,Is.GreaterThan(0));
            m_Gameplay.Remove(hall); Tick(); Assert.That(m_Gameplay.Research.Active,Is.Zero); Assert.That(m_Gameplay.Research.Unlocked,Is.Zero);
            Assert.That(m_Gameplay.Wallet.Wood,Is.EqualTo(60));
        }
        [TestCase(-1, 1)] [TestCase(1, float.NaN)] [TestCase(0, 0)]
        public void ResearchRejectsInvalidDefinition(int wood,float duration)
            => Assert.Throws<System.ArgumentException>(()=>m_Gameplay.ConfigureResearch(new ResearchDefinition {Wood=wood,Duration=duration,WoodMultiplier=1.25f}));

        [TestCase(0, 5)] [TestCase(1, 4)] [TestCase(2, 4)]
        public void ResearchMultiplierAffectsExistingAndNewWorkersWithoutChangingProfiles(int type, int expected)
        {
            ConfigureResearch(); var hall=Building(new float2(20)); m_Gameplay.AddResources(100,100,0);
            var existing=Actor(GameplayKind.Worker,new float2(4),0);
            m_Gameplay.StartResearch(GameplaySimulationSystem.EconomyToolsId,hall); Tick(10);
            var added=Actor(GameplayKind.Worker,new float2(8),0);
            foreach(var worker in new[]{existing,added})
            {
                var p=EM.GetBuffer<GatheringProfileData>(worker); var profile=p[type]; profile.Amount=4;profile.Capacity=100;p[type]=profile;
                var body=EM.GetComponentData<CombatBody>(worker); var node=Resource(body.Position,type);
                Assert.That(m_Gameplay.AssignResource(worker,node),Is.True);
            }
            Tick(4);
            foreach(var worker in new[]{existing,added})
            {
                Assert.That(EM.GetComponentData<GameplayWorker>(worker).Carried,Is.EqualTo(expected));
                Assert.That(EM.GetBuffer<GatheringProfileData>(worker)[type].Amount,Is.EqualTo(4));
            }
            Assert.That(GameplaySimulationSystem.EffectiveGatherAmount(2,1.25f),Is.EqualTo(3));
            Assert.That(GameplaySimulationSystem.EffectiveGatherAmount(4,1),Is.EqualTo(4));
        }

        [Test] public void AllRolesUseTheSameAuthoritativeHealthWithoutExternalDamageEcho()
        {
            foreach (GameplayKind kind in System.Enum.GetValues(typeof(GameplayKind)))
            {
                Entity e = Actor(kind, new float2(2 + (int)kind * 3, 2), 0);
                m_Combat.QueueDamage(e, 13);
            }
            Tick();
            using var query = EM.CreateEntityQuery(typeof(GameplayActor));
            using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            foreach (var e in entities) Assert.That(EM.GetComponentData<CombatBody>(e).Health, Is.EqualTo(87));
            Assert.That(m_Combat.TryTakeExternalDamage(out _), Is.False);
            Tick(); foreach (var e in entities) Assert.That(EM.GetComponentData<CombatBody>(e).Health, Is.EqualTo(87));
        }
        [Test] public void GroupPathsKeepIndividualSlotsAndRespectWall()
        {
            var map = new byte[1024]; System.Array.Fill(map, (byte)1);
            for (int y=0; y<16; y++) map[15+32*y] = 0;
            Configure(map);
            var units = new Entity[6];
            for (int i=0; i<units.Length; i++)
            {
                units[i] = Actor(i%2 == 0 ? GameplayKind.Soldier : GameplayKind.Archer, new float2(3.5f, 4.5f+i), 10);
                m_Gameplay.SetDestination(units[i], new float2(25.5f, 4.5f+i), true);
            }
            Tick();
            var stats = m_Gameplay.LastPathStats;
            Assert.That(stats.Fields, Is.EqualTo(1));
            Assert.That(stats.Guided, Is.EqualTo(6));
            Assert.That(stats.Direct, Is.GreaterThan(0));
            for (int i=0; i<units.Length; i++)
            {
                var path = EM.GetBuffer<GameplayWaypoint>(units[i]);
                Assert.That(path.Length, Is.EqualTo(22 + 2*(16-4-i) + 1));
                Assert.That(path[path.Length-1].Position, Is.EqualTo(new float2(25.5f,4.5f+i)));
                for (int j=0; j<path.Length; j++)
                    Assert.That(map[(int)path[j].Position.x + 32*(int)path[j].Position.y], Is.EqualTo(1));
            }
            for (int y=0; y<16; y++) map[15+32*y] = 1;
            Configure(map);
            Tick();
            foreach (var unit in units)
                Assert.That(EM.GetBuffer<GameplayWaypoint>(unit).Length, Is.EqualTo(23));
        }

        [Test] public void GroupPathsFallBackWhenTheFinalApproachIsBlocked()
        {
            var map = new byte[1024]; System.Array.Fill(map, (byte)1);
            for (int y = 0; y < 14; y++) map[26 + 32 * y] = 0;
            Configure(map);
            var units = new Entity[5];
            for (int i = 0; i < units.Length; i++)
            {
                units[i] = Actor(GameplayKind.Soldier, new float2(3.5f, 5.5f + i));
                m_Gameplay.SetDestination(units[i], new float2(i < 3 ? 24.5f : 28.5f, 5.5f + i), true);
            }
            Tick();
            Assert.That(m_Gameplay.LastPathStats.Fields, Is.EqualTo(1));
            Assert.That(m_Gameplay.LastPathStats.Guided, Is.EqualTo(3));
            Assert.That(m_Gameplay.LastPathStats.Searches, Is.GreaterThan(0));
            for (int i = 0; i < units.Length; i++)
            {
                var path = EM.GetBuffer<GameplayWaypoint>(units[i]);
                var end = new float2(i < 3 ? 24.5f : 28.5f, 5.5f + i);
                Assert.That(path[path.Length - 1].Position, Is.EqualTo(end));
                for (int j = 0; j < path.Length; j++)
                    Assert.That(map[(int)path[j].Position.x + 32 * (int)path[j].Position.y], Is.EqualTo(1));
            }
        }

        [Test] public void SplitFormationUsesTwoFields()
        {
            var map = new byte[1024]; System.Array.Fill(map, (byte)1);
            for (int y=0; y<18; y++) map[26+32*y] = 0;
            Configure(map);
            for (int i=0; i<8; i++)
            {
                var unit = Actor(GameplayKind.Soldier, new float2(3.5f, 5.5f+i));
                m_Gameplay.SetDestination(unit, new float2(i%2 == 0 ? 24.5f : 28.5f, 5.5f+i%4), true);
            }
            Tick();
            Assert.That(m_Gameplay.LastPathStats.Fields, Is.EqualTo(2));
            Assert.That(m_Gameplay.LastPathStats.Guided, Is.EqualTo(8));
        }

        [Test] public void PathStampsIsolateRequestsAcrossBudgetAndTicks()
        {
            m_Gameplay.PathBudget = 2;
            var units = new Entity[5];
            for (int i=0; i<units.Length; i++)
            {
                units[i] = Actor(GameplayKind.Worker, new float2(2.5f, 5.5f+i));
                m_Gameplay.SetDestination(units[i], new float2(26.5f,9.5f-i), true);
            }
            Tick();
            Assert.That(m_Gameplay.LastPathStats.Searches, Is.EqualTo(2));
            Tick(2);
            Assert.That(m_Gameplay.LastPathStats.Generation, Is.EqualTo(5));
            Assert.That(m_Gameplay.LastPathStats.Fields, Is.Zero);
            for (int i=0; i<units.Length; i++)
            {
                var path = EM.GetBuffer<GameplayWaypoint>(units[i]);
                Assert.That(path[path.Length-1].Position, Is.EqualTo(new float2(26.5f,9.5f-i)));
            }
        }

        [Test] public void PlayerNavigationRoutesAroundWallAndStops()
        {
            var map = new byte[1024]; System.Array.Fill(map, (byte)1);
            for (int y = 0; y < 10; y++) map[y * 32 + 8] = 0;
            Configure(map); Entity soldier = Actor(GameplayKind.Soldier, new float2(4.5f, 4.5f), 8);
            m_Gameplay.SetDestination(soldier, new float2(12.5f, 4.5f), true);
            Tick(240);
            Assert.That(math.distance(EM.GetComponentData<CombatBody>(soldier).Position, new float2(12.5f, 4.5f)), Is.LessThan(0.2f));
            Assert.That(EM.GetComponentData<GameplayActor>(soldier).Moving, Is.Zero);
        }
        [Test] public void SoldiersAcquireAndAttackAnEntityEnemy()
        {
            Entity soldier = Actor(GameplayKind.Soldier, new float2(4, 4)); Entity enemy = Enemy(new float2(4.8f, 4));
            Tick(12); Assert.That(EM.GetComponentData<GameplayActor>(soldier).Target, Is.EqualTo(enemy));
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.LessThan(100));
        }
        [Test] public void AutoPursuitReturnsButExplicitAttackCanLeavePost()
        {
            float2 post = new float2(4.5f);
            var soldier = Actor(GameplayKind.Soldier, post);
            var enemy = Enemy(post + new float2(5, 0));
            Tick(37);
            Assert.That(EM.GetComponentData<CombatBody>(soldier).Position.x, Is.GreaterThan(5));
            var body = EM.GetComponentData<CombatBody>(enemy);
            body.Position = body.PreviousPosition = post + new float2(15, 0);
            EM.SetComponentData(enemy, body);
            Tick(100);
            Assert.That(math.distance(post, EM.GetComponentData<CombatBody>(soldier).Position), Is.LessThan(.25f));
            m_Gameplay.Attack(soldier, enemy);
            Tick(200);
            Assert.That(EM.GetComponentData<CombatBody>(soldier).Position.x, Is.GreaterThan(15));
        }

        [Test] public void FailedTreeReleasesClaimAndAllowsAlternative()
        {
            var map = new byte[1024];
            System.Array.Fill(map, (byte)1);
            for (int y = 0; y < 32; y++) map[y * 32 + 9] = 0;
            Configure(map);
            m_Gameplay.GatherOnImpact = true;
            var worker = Actor(GameplayKind.Worker, new float2(5.5f));
            var blocked = Resource(new float2(13, 5));
            var reachable = Resource(new float2(7, 5));
            Assert.That(m_Gameplay.AssignResource(worker, blocked), Is.True);
            Tick(60);
            Assert.That(EM.GetComponentData<GameplayResource>(blocked).Claims, Is.Zero);
            Assert.That(m_Gameplay.AssignResource(worker, blocked), Is.False);
            Assert.That(m_Gameplay.AssignResource(worker, reachable), Is.True);
            Tick(90);
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, 0, out _), Is.True);
            m_Time += 21; Tick();
            Assert.That(m_Gameplay.AssignResource(worker, blocked), Is.True);
        }

        [Test] public void BlockedGroveDoesNotCycleThroughTheSameFourTrees()
        {
            var worker = Actor(GameplayKind.Worker, new float2(5.5f));
            var state = EM.GetComponentData<GameplayWorker>(worker);
            var trees = new Entity[12];
            for (int i = 0; i < trees.Length; i++)
            {
                trees[i] = Resource(new float2(10 + i, 5));
                state.RememberFailure(trees[i], i);
            }
            EM.SetComponentData(worker, state);
            m_Time = 12;
            Tick();
            foreach (var tree in trees) Assert.That(m_Gameplay.AssignResource(worker, tree), Is.False);
            Assert.That(m_Gameplay.AssignResource(worker, Resource(new float2(6, 5))), Is.True);
            m_Time = 21;
            Tick();
            Assert.That(m_Gameplay.AssignResource(worker, trees[0]), Is.True);
            Assert.That(m_Gameplay.AssignResource(worker, trees[11]), Is.False);
        }

        [Test] public void PendingNavigationKeepsTreeClaimUntilGridRefresh()
        {
            var map = new byte[1024];
            System.Array.Fill(map, (byte)1);
            for (int y = 0; y < 32; y++) map[y * 32 + 9] = 0;
            Configure(map);
            var worker = Actor(GameplayKind.Worker, new float2(8.5f, 5.5f));
            var tree = Resource(new float2(11, 5.5f));
            m_Gameplay.GatherOnImpact = true;
            m_Gameplay.UsesClaimColliders = true;
            Assert.That(m_Gameplay.AssignResource(worker, tree), Is.True);
            Assert.That(m_Gameplay.NavigationPending, Is.True);
            Tick(60);
            Assert.That(EM.GetComponentData<GameplayResource>(tree).Claims, Is.EqualTo(1));
            System.Array.Fill(map, (byte)1);
            Configure(map);
            m_Gameplay.NavigationPending = false;
            Tick(90);
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, 0, out _), Is.True);
        }

        [Test] public void StackedMinersSeparateWithoutLosingImpact()
        {
            m_Gameplay.GatherOnImpact = true;
            var ore = Resource(new float2(5.5f), 1);
            var a = Actor(GameplayKind.Worker, new float2(5.2f, 5.5f));
            var b = Actor(GameplayKind.Worker, new float2(5.2f, 5.5f));
            m_Gameplay.AssignResource(a, ore);
            m_Gameplay.AssignResource(b, ore);
            Tick(15);
            Assert.That(math.distance(EM.GetComponentData<CombatBody>(a).Position,
                EM.GetComponentData<CombatBody>(b).Position), Is.GreaterThan(.15f));
            Assert.That(m_Gameplay.TryGatherAtImpact(a, 1, out _), Is.True);
            Assert.That(m_Gameplay.TryGatherAtImpact(b, 1, out _), Is.True);
        }

        [Test] public void DefensiveStanceDoesNotChaseOutOfRangeTarget()
        {
            Entity soldier = Actor(GameplayKind.Soldier, new float2(4, 4)); Entity enemy = Enemy(new float2(7, 4));
            m_Gameplay.SetStance(soldier, false); m_Gameplay.Attack(soldier, enemy); Tick(45);
            Assert.That(EM.GetComponentData<CombatBody>(soldier).Position.x, Is.EqualTo(4));
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.EqualTo(100));
        }
        [TestCase(GameplayKind.Archer)] [TestCase(GameplayKind.Tower)]
        public void RangedPlayerActorsLaunchEcsProjectiles(GameplayKind kind)
        {
            Entity actor = Actor(kind, new float2(4, 4), 0); Entity enemy = Enemy(new float2(5, 4));
            m_Gameplay.Attack(actor, enemy); Tick(12);
            Assert.That(EM.GetComponentData<GameplayActor>(actor).AttackSequence, Is.GreaterThan(0));
            Assert.That(EM.GetComponentData<CombatBody>(enemy).Health, Is.LessThan(100));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void WorkersGatherAndDepositToNativeWallet(int type)
        {
            Entity worker = Actor(GameplayKind.Worker, new float2(4, 4));
            Building(new float2(4.2f, 4)); Entity node = Resource(new float2(4, 4.1f), type);
            Assert.That(m_Gameplay.AssignResource(worker, node), Is.True); Tick(30);
            Assert.That(m_Gameplay.Wallet.Get(type), Is.GreaterThanOrEqualTo(4));
            Assert.That(m_Gameplay.Wallet.Get((type + 1) % 3), Is.Zero);
        }
        [TestCase(0)] [TestCase(1)]
        public void WorkersApproachResourceInteractionPerimeterAfterClaimOpensTile(int type)
        {
            var map = new byte[32 * 32]; System.Array.Fill(map, (byte)1);
            for (int y = 3; y <= 4; y++)
                for (int x = 3; x <= 4; x++) map[y * 32 + x] = 0;
            Configure(map);
            Entity worker = Actor(GameplayKind.Worker, new float2(8.5f, 4.5f));
            Entity node = Resource(new float2(4, 4), type);

            Assert.That(m_Gameplay.AssignResource(worker, node), Is.True);
            System.Array.Fill(map, (byte)1);
            Configure(map); // The bridge refreshes navigation after the claim disables the physical collider.
            Tick();
            var destination = EM.GetComponentData<GameplayActor>(worker).Destination;
            Assert.That(math.distance(destination, new float2(4, 4)), Is.EqualTo(0.3f).Within(0.001f));
            Tick(180);

            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Carried, Is.GreaterThan(0));
        }
        [Test] public void SimultaneousDepositsKeepAllTransactions()
        {
            Building(new float2(4, 4)); Entity node = Resource(new float2(4.1f, 4));
            for (int i = 0; i < 3; i++) m_Gameplay.AssignResource(Actor(GameplayKind.Worker, new float2(4, 4)), node);
            Tick(8); Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(12));
        }
        [Test] public void ClaimCapacityCancellationAndWorkerDeathReleaseSlots()
        {
            Entity node = Resource(new float2(4), capacity: 1);
            Entity first = Actor(GameplayKind.Worker, new float2(4)); Entity second = Actor(GameplayKind.Worker, new float2(4));
            Assert.That(m_Gameplay.AssignResource(first, node), Is.True);
            Assert.That(m_Gameplay.AssignResource(second, node), Is.False);
            m_Gameplay.SetDestination(first, new float2(8), true);
            Assert.That(m_Gameplay.AssignResource(second, node), Is.True);
            m_Combat.QueueDamage(second, 1000); Tick(2);
            Assert.That(EM.GetComponentData<GameplayResource>(node).Claims, Is.Zero);
        }
        [TestCase(0)]
        [TestCase(1)]
        public void WorkerMustReachResourceBeforeImpact(int type)
        {
            m_Gameplay.GatherOnImpact = true;
            var worker = Actor(GameplayKind.Worker, new float2(9, 10));
            var node = Resource(new float2(10), type);
            Assert.That(m_Gameplay.AssignResource(worker, node), Is.True);
            Tick();
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, type, out _), Is.False);
            Tick(60);
            var workerBody = EM.GetComponentData<CombatBody>(worker);
            var rockOrTree = EM.GetComponentData<GameplayResource>(node);
            Assert.That(math.distance(workerBody.Position, rockOrTree.Position),
                Is.LessThanOrEqualTo(rockOrTree.Radius + workerBody.Radius * .55f + .081f));
            Assert.That(m_Gameplay.TryGatherAtImpact(worker, type, out _), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BuilderClosesGapUntilContactOrBlockedCell(bool blocked)
        {
            var map = new byte[32 * 32];
            System.Array.Fill(map, (byte)1);
            if (blocked) map[10 * 32 + 10] = 0;
            Configure(map);
            var building = Building(new float2(10.5f));
            var worker = Actor(GameplayKind.Worker, new float2(9.5f, 10.5f));
            m_Gameplay.BeginConstruction(building, 5, 1);
            m_Gameplay.AssignConstruction(worker, building);
            Tick();
            Assert.That(EM.GetComponentData<GameplayConstruction>(building).Elapsed, Is.Zero);
            Tick(60);
            Assert.That(EM.GetComponentData<GameplayConstruction>(building).Elapsed, Is.Positive);
            float x = EM.GetComponentData<CombatBody>(worker).Position.x;
            Assert.That(x, Is.GreaterThan(blocked ? 9.75f : 9.99f));
            if (blocked) Assert.That(x, Is.LessThan(10));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BuilderReachesTimberAndLeavesReservedCells(bool cancel)
        {
            var grid = new byte[32 * 32];
            System.Array.Fill(grid, (byte)1);
            for (int y = 9; y < 13; y++)
            for (int x = 9; x < 13; x++) grid[y * 32 + x] = 0;
            Configure(grid);
            var site = m_Combat.CreateProxy(77, new float2(11), new float2(1.45f), 100);
            m_Gameplay.AttachActor(site, new GameplayActor { Kind = GameplayKind.Building });
            m_Gameplay.AttachBuilding(site, 7, false, false);
            var worker = Actor(GameplayKind.Worker, new float2(9.5f, 13.25f));
            m_Gameplay.BeginConstruction(site, 2, 45);
            var build = EM.GetComponentData<GameplayConstruction>(site);
            build.FoundationCenter = new float2(11, 9.82f);
            build.FoundationRadius = .68f;
            EM.SetComponentData(site, build);
            m_Gameplay.AssignConstruction(worker, site);
            Tick(10);
            Assert.That(EM.GetComponentData<GameplayConstruction>(site).Elapsed, Is.Zero);
            Tick(70);
            Assert.That(EM.GetComponentData<GameplayConstruction>(site).Elapsed, Is.Positive);
            Assert.That(math.distance(EM.GetComponentData<CombatBody>(worker).Position, build.FoundationCenter), Is.InRange(.87f, .93f));
            if (cancel) m_Gameplay.CancelWork(worker);
            else Tick(130);
            var p = EM.GetComponentData<CombatBody>(worker).Position;
            Assert.That(math.cmax(math.abs(p - 11)), Is.GreaterThan(2.19f));
        }

        [Test] public void BuilderAtBlockedFootprintCanReachTimberOutsideColliderReach()
        {
            var grid = new byte[32 * 32];
            System.Array.Fill(grid, (byte)1);
            for (int y = 10; y <= 13; y++)
            for (int x = 9; x <= 13; x++) grid[y * 32 + x] = 0;
            Configure(grid);

            var center = new float2(11.5f, 11.9f);
            var site = m_Combat.CreateProxy(77, center, new float2(1.2f), 100);
            m_Gameplay.AttachActor(site, new GameplayActor { Kind = GameplayKind.Building });
            m_Gameplay.AttachBuilding(site, 7, false, false);
            var worker = Actor(GameplayKind.Worker, new float2(11.5f, 9.5f));
            m_Gameplay.BeginConstruction(site, 2, 45);
            var build = EM.GetComponentData<GameplayConstruction>(site);
            build.FoundationCenter = new float2(11.5f, 10.65f);
            build.FoundationRadius = .55f;
            EM.SetComponentData(site, build);
            var body = EM.GetComponentData<CombatBody>(worker);
            Assert.That(GameplayMath.DistanceToBody(body.Position, EM.GetComponentData<CombatBody>(site)) - body.Radius,
                Is.GreaterThan(GameplayWorker.ConstructionReach));

            m_Gameplay.AssignConstruction(worker, site);
            Tick();
            Assert.That(EM.GetComponentData<GameplayConstruction>(site).Elapsed, Is.Zero);
            Tick(150);
            Assert.That(EM.GetComponentData<GameplayConstruction>(site).Finished, Is.EqualTo(1));
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Phase, Is.EqualTo(WorkPhase.None));
        }

        [Test] public void ConstructionPausesWithoutBuilderAndCompletesOnceAfterReassignment()
        {
            Entity building = Building(new float2(4)); m_Gameplay.BeginConstruction(building, 0.3f, 11);
            Entity worker = Actor(GameplayKind.Worker, new float2(4.5f, 4)); m_Gameplay.AssignConstruction(worker, building);
            Tick(5); float progress = EM.GetComponentData<GameplayConstruction>(building).Elapsed;
            m_Gameplay.CancelWork(worker); Tick(10);
            Assert.That(EM.GetComponentData<GameplayConstruction>(building).Elapsed, Is.EqualTo(progress));
            Entity replacement = Actor(GameplayKind.Worker, new float2(4, 4.6f));
            m_Gameplay.AssignConstruction(replacement, building); Tick(30);
            Assert.That(EM.GetComponentData<GameplayConstruction>(building).Finished, Is.EqualTo(1));
            int completed = 0; while (m_Gameplay.TryTakeEvent(out var evt)) if (evt.Kind == GameplayEventKind.ConstructionComplete) completed++;
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Phase, Is.EqualTo(WorkPhase.None));
            Assert.That(EM.GetComponentData<GameplayWorker>(replacement).Phase, Is.EqualTo(WorkPhase.None));
        }
        [Test] public void TrainingQueueIsOrderedAndBlockedDuringConstruction()
        {
            Entity building = Building(new float2(4), true); m_Gameplay.BeginConstruction(building, 1, 7);
            m_Gameplay.EnqueueTraining(building, 21, 0.05f); m_Gameplay.EnqueueTraining(building, 22, 0.05f);
            Tick(10); Assert.That(EM.GetBuffer<TrainingRequest>(building).Length, Is.EqualTo(2));
            var build = EM.GetComponentData<GameplayConstruction>(building); build.Active = 0; EM.SetComponentData(building, build);
            Tick(8); var ids = new System.Collections.Generic.List<int>();
            while (m_Gameplay.TryTakeEvent(out var evt)) if (evt.Kind == GameplayEventKind.TrainComplete) ids.Add(evt.RequestId);
            CollectionAssert.AreEqual(new[] { 21, 22 }, ids);
        }
        [Test] public void TrainingRejectsInvalidDurationAndDeadProducerWithoutAppending()
        {
            var producer = Building(new float2(4), true);
            foreach (float duration in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
                Assert.That(m_Gameplay.EnqueueTraining(producer, 1, duration), Is.False);
            Assert.That(EM.GetBuffer<TrainingRequest>(producer).Length, Is.Zero);
            var body = EM.GetComponentData<CombatBody>(producer); body.Health = 0; EM.SetComponentData(producer, body);
            Assert.That(m_Gameplay.EnqueueTraining(producer, 2, 1), Is.False);
            Assert.That(EM.GetBuffer<TrainingRequest>(producer).Length, Is.Zero);
            body.Health = 100; EM.SetComponentData(producer, body);
            Assert.That(m_Gameplay.EnqueueTraining(producer, 3, 1), Is.True);
            Assert.That(EM.GetBuffer<TrainingRequest>(producer).Length, Is.EqualTo(1));
        }
        [Test] public void SheepGrazesAndFleesOnNativeDamage()
        {
            Entity sheep = Actor(GameplayKind.Sheep, new float2(8, 8)); Entity hunter = Actor(GameplayKind.Worker, new float2(7, 8), 0);
            Tick(4); Assert.That(EM.GetComponentData<GameplayActor>(sheep).Grazing, Is.EqualTo(1));
            m_Combat.QueueDamage(sheep, 1, hunter); Tick(60);
            Assert.That(EM.GetComponentData<CombatBody>(sheep).Position.x, Is.GreaterThan(9));
        }
        [Test] public void KnifeContactsReplaceTimedDamageOnLiveSheep()
        {
            m_Gameplay.GatherOnImpact = true;
            var sheep = Actor(GameplayKind.Sheep, new float2(4), 0);
            EM.AddComponentData(sheep, new GameplayResource { Type = 2, Radius = .3f, Capacity = 1, RequiresKill = 1 });
            var worker = Actor(GameplayKind.Worker, new float2(4.5f, 4));
            Assert.That(m_Gameplay.AssignResource(worker, sheep), Is.True);
            Tick(45);
            m_Gameplay.TryGatherAtImpact(worker, 1, out _);
            Tick();
            Assert.That(EM.GetComponentData<CombatBody>(sheep).Health, Is.EqualTo(100));
            for (int i = 1; i <= 2; i++)
            {
                Assert.That(m_Gameplay.TryGatherAtImpact(worker, 2, out _), Is.False);
                Tick(24);
                Assert.That(EM.GetComponentData<CombatBody>(sheep).Health, Is.EqualTo(100 - 10 * i));
                Assert.That(EM.GetComponentData<GameplayWorker>(worker).Carried, Is.Zero);
            }
        }

        [TestCase(3)]
        [TestCase(4)]
        public void StorageSheltersWorkersUntilDestroyed(int mask)
        {
            var store = Actor(GameplayKind.Building, new float2(4), 0);
            m_Gameplay.AttachBuilding(store, mask, false, false);
            var other = Actor(GameplayKind.Building, new float2(7), 0);
            m_Gameplay.AttachBuilding(other, 0, false, false);
            var worker = Actor(GameplayKind.Worker, new float2(4.4f, 4));
            Assert.That(m_Gameplay.CanRecallWorker(worker, other), Is.EqualTo(GroupCommandResult.InvalidTarget));
            m_Gameplay.Shelter(worker, store);
            Tick(2);
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Phase, Is.EqualTo(WorkPhase.Sheltered));
            m_Combat.QueueDamage(store, 1000);
            Tick(3);
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Shelter, Is.EqualTo(Entity.Null));
            Assert.That(EM.GetComponentData<CombatBody>(worker).Targetable, Is.EqualTo(1));
        }

        [Test] public void WorkerCanHuntSheepSpawnedInBlockedTile()
        {
            var map = new byte[32 * 32];
            System.Array.Fill(map, (byte)1);
            map[8 * 32 + 8] = 0;
            Configure(map);
            var sheep = Actor(GameplayKind.Sheep, new float2(8.5f), 0);
            EM.AddComponentData(sheep, new GameplayResource { Type = 2, Radius = .4f, Capacity = 1, RequiresKill = 1 });
            var worker = Actor(GameplayKind.Worker, new float2(8.5f, 10.5f));
            var hunter = EM.GetComponentData<GameplayActor>(worker);
            hunter.Range = .4f;
            EM.SetComponentData(worker, hunter);

            Assert.That(m_Gameplay.AssignResource(worker, sheep), Is.True);
            Tick(420);

            Assert.That(EM.GetComponentData<CombatBody>(sheep).Health, Is.LessThanOrEqualTo(0));
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Carried, Is.GreaterThan(0));
        }

        [Test] public void HuntingSheepKeepsCorpseAsMeatResource()
        {
            Entity sheep = Actor(GameplayKind.Sheep, new float2(4), 0);
            EM.AddComponentData(sheep, new GameplayResource { Type = 2, Radius = 0.3f, Capacity = 1, RequiresKill = 1 });
            Entity worker = Actor(GameplayKind.Worker, new float2(4.5f, 4)); Building(new float2(4.2f, 4));
            m_Gameplay.AssignResource(worker, sheep); m_Combat.QueueDamage(sheep, 1000, worker); Tick(30);
            Assert.That(EM.Exists(sheep), Is.True); Assert.That(m_Gameplay.Wallet.Meat, Is.GreaterThan(0));
        }
        [Test] public void ShelterPreventsDamageAndDaybreakRestoresMovement()
        {
            Entity hall = Building(new float2(4)); Entity worker = Actor(GameplayKind.Worker, new float2(4.4f, 4));
            m_Gameplay.Shelter(worker, hall); Tick(2);
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Phase, Is.EqualTo(WorkPhase.Sheltered));
            m_Combat.QueueDamage(worker, 50); Tick(); Assert.That(EM.GetComponentData<CombatBody>(worker).Health, Is.EqualTo(100));
            m_Gameplay.LeaveShelter(worker, new float2(6.5f, 4.5f), new float2(8.5f, 4.5f)); Tick(60);
            Assert.That(EM.GetComponentData<CombatBody>(worker).Targetable, Is.EqualTo(1));
            Assert.That(EM.GetComponentData<CombatBody>(worker).Position.x, Is.GreaterThan(8));
        }
        [Test] public void NightRecruitStartsShelteredAndCanExitAtDaybreak()
        {
            Entity hall = Actor(GameplayKind.TownHall, new float2(4), 0);
            m_Gameplay.AttachBuilding(hall, 7, true, true);
            Entity worker = Actor(GameplayKind.Worker, new float2(5));
            Assert.That(m_Gameplay.ShelterNewWorker(worker, hall), Is.True);
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Phase, Is.EqualTo(WorkPhase.Sheltered));
            var body = EM.GetComponentData<CombatBody>(worker);
            Assert.That(body.Targetable, Is.Zero);
            Assert.That(body.Position, Is.EqualTo(EM.GetComponentData<CombatBody>(hall).Position));
            Tick(5);
            m_Gameplay.LeaveShelter(worker, new float2(6.5f, 4.5f), new float2(8.5f, 4.5f));
            Tick(60);
            Assert.That(EM.GetComponentData<CombatBody>(worker).Targetable, Is.EqualTo(1));
            Assert.That(EM.GetComponentData<CombatBody>(worker).Position.x, Is.GreaterThan(8));
        }

        [Test] public void RemovedResourceInvalidatesWorkerAssignmentWithoutStaleEntityAccess()
        {
            Entity node = Resource(new float2(4)); Entity worker = Actor(GameplayKind.Worker, new float2(4));
            m_Gameplay.AssignResource(worker, node); m_Gameplay.Remove(node); Tick(3);
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Node, Is.EqualTo(Entity.Null));
        }
        [Test] public void SwitchingResourceTypeDepositsOldCargoWithoutRelabellingIt()
        {
            Entity worker = Actor(GameplayKind.Worker, new float2(4));
            Entity wood = Resource(new float2(4), 0); Entity gold = Resource(new float2(4), 1);
            m_Gameplay.AssignResource(worker, wood); Tick(4);
            int carried = EM.GetComponentData<GameplayWorker>(worker).Carried;
            Assert.That(carried, Is.GreaterThan(0));
            m_Gameplay.AssignResource(worker, gold); Building(new float2(4.2f, 4)); Tick();
            Assert.That(m_Gameplay.Wallet.Wood, Is.EqualTo(carried));
            Assert.That(m_Gameplay.Wallet.Gold, Is.Zero);
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).ResourceType, Is.EqualTo(1));
        }
        [Test] public void DestroyedShelterEjectsWorkerOntoWalkableGrid()
        {
            Entity hall = Building(new float2(4.5f)); Entity worker = Actor(GameplayKind.Worker, new float2(4.8f, 4.5f));
            m_Gameplay.Shelter(worker, hall); Tick(2);
            var map = new byte[1024]; System.Array.Fill(map, (byte)1); map[4 * 32 + 4] = 0;
            Configure(map); m_Gameplay.Remove(hall); Tick();
            var body = EM.GetComponentData<CombatBody>(worker);
            Assert.That(body.Targetable, Is.EqualTo(1));
            Assert.That(math.all((int2)math.floor(body.Position) == new int2(4)), Is.False);
            Assert.That(EM.GetComponentData<GameplayWorker>(worker).Phase, Is.EqualTo(WorkPhase.None));
        }
    }
}
