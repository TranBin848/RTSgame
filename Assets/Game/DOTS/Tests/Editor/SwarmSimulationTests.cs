using NUnit.Framework;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;

namespace RTS.DOTS.Tests
{
    public class SwarmSimulationTests
    {
        World m_World;
        SwarmSimulationSystem m_Simulation;
        double m_Time;
        [SetUp]
        public void SetUp()
        {
            m_World = new World("Swarm tests");
            m_Simulation = m_World.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            byte[] grid = new byte[64 * 64]; System.Array.Fill(grid, (byte)1);
            m_Simulation.ConfigureGrid(new float2(-32), new int2(64), 1, grid);
            m_Time = 0;
        }
        [TearDown] public void TearDown() { m_World.Dispose(); }
        void Tick(int count = 1)
        {
            for (int i = 0; i < count; i++) { m_Time += 1.0 / 60; m_World.SetTime(new TimeData(m_Time, 1f / 60)); m_Simulation.Update(); }
        }
        Entity Enemy(float2 point, float speed = 0)
        { var settings = EnemySpawnSettings.Default; settings.Speed = speed; return m_Simulation.SpawnEnemy(point, settings); }

        [Test]
        public void ScoutStopsOutsideHallAndReturnsFireAtAttacker()
        {
            var hall = m_Simulation.CreateProxy(0, new float2(.5f), float2.zero, 100);
            m_Simulation.SetGoal(new float2(.5f), hall);
            m_Simulation.ConfigureOutpostRoutes(new[] { new float2(-20, .5f) });
            var scout = Enemy(new float2(-17, .5f), 3);
            var em = m_World.EntityManager;
            var agent = em.GetComponentData<SwarmAgent>(scout);
            agent.Order = OutpostOrder.Scout;
            agent.Target = Entity.Null; // Dispatch clears the default spawn target.
            agent.Home = new float2(-20, .5f);
            agent.OutpostId = 1;
            agent.Ranged = 0;
            agent.AttackRange = 1;
            agent.Damage = 10;
            em.SetComponentData(scout, agent);
            Tick(420);
            var pos = em.GetComponentData<CombatBody>(scout).Position;
            Assert.That(math.distance(pos, new float2(.5f)), Is.InRange(7f, 7.3f));
            Assert.That(em.GetComponentData<SwarmAgent>(scout).State, Is.EqualTo(SwarmState.Idle));
            var attacker = m_Simulation.CreateProxy(1, pos + new float2(.7f, 0), new float2(.1f), 100);
            m_Simulation.QueueDamage(scout, 1, attacker);
            Tick(180);
            Assert.That(em.GetComponentData<CombatBody>(attacker).Health, Is.EqualTo(90));
            Assert.That(em.GetComponentData<CombatBody>(hall).Health, Is.EqualTo(100));
            Assert.That(em.GetComponentData<SwarmAgent>(scout).Order, Is.EqualTo(OutpostOrder.Return));
        }

        [Test]
        public void CoincidentEnemiesWithSameSeedSeparateAndKeepMoving()
        {
            m_Simulation.SetGoal(new float2(20, .5f));
            var start = new float2(.5f);
            var first = Enemy(start, 2);
            var second = Enemy(start, 2);
            var em = m_World.EntityManager;
            var agent = em.GetComponentData<SwarmAgent>(second);
            agent.RandomSeed = em.GetComponentData<SwarmAgent>(first).RandomSeed;
            em.SetComponentData(second, agent);
            Tick(120);
            Assert.That(m_Simulation.TryGetBody(first, out var a), Is.True);
            Assert.That(m_Simulation.TryGetBody(second, out var b), Is.True);
            Assert.That(math.distance(a.Position, b.Position), Is.GreaterThanOrEqualTo(.67f));
            Assert.That(math.min(a.Position.x, b.Position.x), Is.GreaterThan(start.x + 2));
        }

        [Test]
        public void PackedEnemiesMoveThroughACorridorWithoutStacking()
        {
            var map = new byte[64 * 64];
            for (int x = 0; x < 64; x++) map[32 * 64 + x] = 1;
            m_Simulation.ConfigureGrid(new float2(-32), new int2(64), 1, map);
            m_Simulation.SetGoal(new float2(16, .5f));
            var agents = new Entity[6];
            for (int i = 0; i < agents.Length; i++) agents[i] = Enemy(new float2(-2 - i * .25f, .5f), 2);
            Tick(180);
            var positions = new float2[agents.Length];
            for (int i = 0; i < agents.Length; i++)
            {
                Assert.That(m_Simulation.TryGetBody(agents[i], out var body), Is.True);
                positions[i] = body.Position;
                Assert.That(body.Position.x, Is.GreaterThan(-1));
                Assert.That(body.Position.y, Is.InRange(.174f, .826f));
                for (int j = 0; j < i; j++)
                    Assert.That(math.distance(positions[i], positions[j]), Is.GreaterThanOrEqualTo(.65f));
            }
        }

        [Test]
        public void SkullDeathQueuesOneCueOnTheFirstDeathFrame()
        {
            m_Simulation.CapturePresentationImpacts = true;
            var enemy = Enemy(0);
            m_Simulation.QueueDamage(enemy, 200);
            Tick();
            Assert.That(m_Simulation.TryTakeCue(out _), Is.False);
            Tick();
            Assert.That(m_Simulation.TryTakeCue(out var cue), Is.True);
            Assert.That(cue.Kind, Is.EqualTo(SwarmCueKind.Death));
            Assert.That(cue.VisualId, Is.EqualTo(SkullAttackTiming.VisualId));
            Tick(6);
            Assert.That(m_Simulation.TryTakeCue(out _), Is.False);
        }

        [Test]
        public void GuardPatrolsReservedPostAndStopsBetweenTrips()
        {
            var home = new float2(.5f);
            m_Simulation.ConfigureOutpostRoutes(new[] { home });
            var entity = Enemy(home + new float2(-2, -1), 3);
            var em = m_World.EntityManager;
            var guard = em.GetComponentData<SwarmAgent>(entity);
            guard.Order = OutpostOrder.Guard;
            guard.Home = home;
            guard.OutpostId = 1;
            guard.RandomSeed = 0;
            guard.GuardPost = new float2(-3.84f, 0);
            em.SetComponentData(entity, guard);
            Tick(360);
            var first = em.GetComponentData<CombatBody>(entity).Position;
            Tick(30);
            Assert.That(math.distance(first, em.GetComponentData<CombatBody>(entity).Position), Is.LessThan(.05f));
            Tick(400);
            Assert.That(math.distance(first, em.GetComponentData<CombatBody>(entity).Position), Is.InRange(.55f, 1.3f));
        }

        [Test]
        public void GuardRoutesAroundKeepToOppositePost()
        {
            var home = new float2(.5f);
            m_Simulation.ConfigureOutpostRoutes(new[] { home });
            var entity = Enemy(home + new float2(-6, 0), 3);
            var em = m_World.EntityManager;
            var guard = em.GetComponentData<SwarmAgent>(entity);
            guard.Order = OutpostOrder.Guard;
            guard.Home = home;
            guard.OutpostId = 1;
            guard.GuardPost = new float2(5.76f, 0);
            em.SetComponentData(entity, guard);
            for (int i = 0; i < 720; i++)
            {
                Tick();
                float2 p = em.GetComponentData<CombatBody>(entity).Position - home;
                Assert.That(CampLayout.Clearance(p), Is.GreaterThanOrEqualTo(-.001f));
            }
            Assert.That(math.distance(em.GetComponentData<CombatBody>(entity).Position, home + guard.GuardPost), Is.LessThan(.75f));
        }

        [Test]
        public void ReturningRaidersUseTheirOwnFieldAndStayAtHome()
        {
            var homes = new[] { new float2(-12, .5f), new float2(12, .5f) };
            m_Simulation.ConfigureOutpostRoutes(homes);
            m_Simulation.SetGoal(new float2(0, 17));
            var troops = new[] { Enemy(new float2(-1, .5f), 3), Enemy(new float2(1, .5f), 3) };
            var em = m_World.EntityManager;
            for (int i = 0; i < 2; i++)
            {
                var agent = em.GetComponentData<SwarmAgent>(troops[i]);
                agent.Order = OutpostOrder.Return;
                agent.OutpostId = i + 1;
                agent.Home = homes[i];
                em.SetComponentData(troops[i], agent);
            }
            Tick(360);
            for (int i = 0; i < 2; i++)
            {
                Assert.That(m_Simulation.TryGetBody(troops[i], out var body), Is.True);
                Assert.That(math.distance(body.Position, homes[i]), Is.LessThan(3));
                Assert.That(em.GetComponentData<SwarmAgent>(troops[i]).Order, Is.EqualTo(OutpostOrder.Guard));
            }
        }

        [Test]
        public void SpawnResolverMovesBlockedAuthoringPositionToNearestValidCell()
        {
            byte[] map = new byte[64 * 64]; System.Array.Fill(map, (byte)1);
            map[32 * 64 + 32] = 0;
            m_Simulation.ConfigureGrid(new float2(-32), new int2(64), 1, map);
            Assert.That(m_Simulation.TryResolveSpawnPosition(new float2(0.5f), 0.25f, out var resolved), Is.True);
            Assert.That(math.all((int2)math.floor(resolved) == 0), Is.False);
            Assert.That(m_Simulation.SpawnEnemy(resolved, EnemySpawnSettings.Default), Is.Not.EqualTo(Entity.Null));
            System.Array.Fill(map, (byte)0);
            m_Simulation.ConfigureGrid(new float2(-32), new int2(64), 1, map);
            Assert.That(m_Simulation.TryResolveSpawnPosition(0, 0.25f, out _), Is.False);
        }
        [Test]
        public void FlowFieldFindsRouteAroundWallAndDoesNotCutCorner()
        {
            const int size = 24;
            byte[] map = new byte[size * size];
            System.Array.Fill(map, (byte)1);
            for (int y = 0; y < 20; y++) map[y * size + 10] = 0;
            using var walkable = new NativeArray<byte>(map, Allocator.TempJob);
            using var costs = new NativeArray<int>(size * size, Allocator.TempJob);
            using var queue = new NativeArray<int>(size * size, Allocator.TempJob);
            using var directions = new NativeArray<float2>(size * size, Allocator.TempJob);
            var job = new FlowFieldJob { Walkable = walkable, Costs = costs, Queue = queue, Directions = directions, Size = new int2(size), Goal = new int2(18, 4) };
            job.Execute();
            Assert.That(costs[4 * size + 4], Is.LessThan(int.MaxValue));
            float2 p = new float2(4.5f, 4.5f);
            for (int i = 0; i < 1000 && math.distance(p, new float2(18.5f, 4.5f)) > 1; i++)
            {
                int2 cell = (int2)math.floor(p);
                float2 steering = SwarmMath.FlowDirection(p, directions[cell.y * size + cell.x], 0, 1);
                p = SwarmMath.MoveOnGrid(p, steering * 0.1f, 0.2f, 0, 1, new int2(size), walkable);
                Assert.That(SwarmMath.Fits(p, 0.2f, 0, 1, new int2(size), walkable), Is.True);
            }
            Assert.That(math.distance(p, new float2(18.5f, 4.5f)), Is.LessThan(2));
        }
        [Test] public void DamageIsAggregatedAndAppliedExactlyOnce()
        {
            Entity enemy = Enemy(new float2(8, 8));
            m_Simulation.QueueDamage(enemy, 10); m_Simulation.QueueDamage(enemy, 20); Tick();
            Assert.That(m_Simulation.TryGetBody(enemy, out var body), Is.True); Assert.That(body.Health, Is.EqualTo(70));
            Tick(); m_Simulation.TryGetBody(enemy, out body); Assert.That(body.Health, Is.EqualTo(70));
        }
        [TestCase(1f / 60)] [TestCase(.05f)]
        public void SkullDamageMatchesFourthSpriteAndDoesNotLoopBetweenAttacks(float dt)
        {
            var target = m_Simulation.CreateProxy(0, new float2(.5f, 0), new float2(.2f), 100, 0);
            m_Simulation.SetGoal(new float2(.5f, 0), target);
            var settings = EnemySpawnSettings.Default; settings.Speed = 0; settings.AttackDelay = .5f;
            var enemy = m_Simulation.SpawnEnemy(0, settings);
            var visual = UnityEngine.Resources.Load<SwarmVisualLibrary>("DOTS/SwarmVisualLibrary").Visuals[0];
            Assert.That(visual.FramesPerSecond, Is.EqualTo(SkullAttackTiming.FramesPerSecond));
            m_Simulation.CapturePresentationImpacts = true;
            int contacts = 0; float previousHealth = 100;
            for (int i = 0; i < (int)(2.2f / dt); i++)
            {
                m_Time += dt; m_World.SetTime(new TimeData(m_Time, dt)); m_Simulation.Update();
                var agent = m_World.EntityManager.GetComponentData<SwarmAgent>(enemy);
                var render = m_Simulation.RenderData[0];
                m_Simulation.TryGetBody(target, out var body);
                var sprite = visual.Frame(render.State, render.Age, 0);
                Assert.That(m_Simulation.TryTakeCue(out var cue), Is.EqualTo(body.Health < previousHealth));
                if (body.Health < previousHealth)
                {
                    Assert.That(cue.Kind, Is.EqualTo(SwarmCueKind.Attack));
                    Assert.That(cue.VisualId, Is.EqualTo(SkullAttackTiming.VisualId));
                    Assert.That(m_Simulation.TryTakeCue(out _), Is.False);
                    contacts++;
                    Assert.That(previousHealth - body.Health, Is.EqualTo(10));
                    Assert.That(sprite.name, Is.EqualTo("Skull_Attack_3"), "HP must change on the fourth rendered frame.");
                }
                if (render.Age < SkullAttackTiming.ImpactTime) Assert.That(body.Health, Is.EqualTo(previousHealth));
                if (render.Age >= .7f) Assert.That(sprite, Is.EqualTo(visual.Attack[visual.Attack.Length - 1]));
                Assert.That(agent.AttackDelay, Is.EqualTo(.3f), "Older authored or restored Skull delays must normalize.");
                previousHealth = body.Health;
            }
            Assert.That(contacts, Is.EqualTo(2));
        }

        [Test] public void SkullReenteringRangeWaitsForARealThrust()
        {
            var warrior = m_Simulation.CreateActorBody(0, new float2(.5f, 0), .535f, 200, 0);
            m_Simulation.SetGoal(new float2(.5f, 0), warrior);
            var skull = Enemy(0);
            var em = m_World.EntityManager;
            void Place(float x)
            {
                var body = em.GetComponentData<CombatBody>(warrior);
                body.PreviousPosition = body.Position = new float2(x, 0);
                em.SetComponentData(warrior, body);
            }
            Tick(24);
            Assert.That(em.GetComponentData<CombatBody>(warrior).Health, Is.EqualTo(190));
            Place(2); Tick(); Place(.5f);
            var visual = UnityEngine.Resources.Load<SwarmVisualLibrary>("DOTS/SwarmVisualLibrary").Visuals[0];
            for (int i = 0; i < 100; i++)
            {
                Tick();
                var render = m_Simulation.RenderData[0];
                float hp = em.GetComponentData<CombatBody>(warrior).Health;
                if (visual.Frame(render.State, render.Age, 0) == visual.Attack[3])
                {
                    Assert.That(hp, Is.EqualTo(180));
                    return;
                }
                Assert.That(hp, Is.EqualTo(190));
                if (i < 40) Assert.That(render.State, Is.EqualTo(SwarmState.Idle));
            }
            Assert.Fail("Skull never resumed its attack.");
        }

        [Test] public void ImpactNumbersKeepEachHitIncludingTheKillingHitAndDoNotRepeat()
        {
            m_Simulation.CapturePresentationImpacts = true;
            var enemy = Enemy(new float2(2));
            m_Simulation.QueueDamage(enemy, 10); m_Simulation.QueueDamage(enemy, 20); Tick();
            Assert.That(m_Simulation.TryTakePresentationImpact(out var first), Is.True);
            Assert.That(m_Simulation.TryTakePresentationImpact(out var second), Is.True);
            Assert.That(first.Amount + second.Amount, Is.EqualTo(30));
            Assert.That(first.Target, Is.EqualTo(enemy));
            Assert.That(second.Target, Is.EqualTo(enemy));
            Assert.That(first.Faction, Is.EqualTo(1)); Assert.That(first.ExternalId, Is.Zero);
            Tick(); Assert.That(m_Simulation.TryTakePresentationImpact(out _), Is.False);
            m_Simulation.QueueDamage(enemy, 100); Tick();
            Assert.That(m_Simulation.TryTakePresentationImpact(out var killing), Is.True);
            Assert.That(killing.Amount, Is.EqualTo(100));
            Assert.That(killing.Target, Is.EqualTo(enemy));
            m_Simulation.QueueDamage(enemy, 10); Tick();
            Assert.That(m_Simulation.TryTakePresentationImpact(out _), Is.False);
        }

        [TestCase(false)] [TestCase(true)]
        public void EnemyHitLandsAwayFromTheImpactAndHoldsItsLandingPosition(bool projectile)
        {
            m_Simulation.EnemiesHoldPosition = true;
            Entity enemy = Enemy(new float2(2, 2));
            Entity attacker = m_Simulation.CreateProxy(0, new float2(2, -3), new float2(.2f), 100, 0);
            if (projectile)
                m_Simulation.SpawnProjectile(new ProjectileRequest
                {
                    Position = new float2(4, 2), Aim = new float2(2, 2), Owner = attacker, Target = enemy,
                    Faction = 0, Damage = 10, Speed = 200
                });
            else
                m_Simulation.QueueDamage(enemy, 10, attacker);

            Tick();
            Assert.That(m_Simulation.RenderData[0].HitFlash, Is.EqualTo(1));
            var hit = m_Simulation.RenderData[0];
            Assert.That(hit.HitPose, Is.EqualTo(1));
            Assert.That(hit.HitDirection, Is.EqualTo(projectile ? new float2(-1, 0) : new float2(0, 1)));
            Tick(14);
            Assert.That(m_Simulation.RenderData[0].HitFlash, Is.Zero);
            Assert.That(m_Simulation.TryGetBody(enemy, out var body), Is.True);
            Assert.That(body.Health, Is.EqualTo(90));
            Assert.That(m_Simulation.RenderData[0].HitPose, Is.Zero);
            float2 expected = new float2(2, 2) + hit.HitDirection * SwarmAgent.HitTravelDistance;
            Assert.That(math.distance(body.Position, expected), Is.LessThan(.01f));
            Tick(4);
            Assert.That(m_Simulation.TryGetBody(enemy, out body), Is.True);
            Assert.That(math.distance(body.Position, expected), Is.LessThan(.01f));
        }

        [TestCase(-1)] [TestCase(1)]
        public void EnemyKeepsAttackFacingDuringHitReaction(int facing)
        {
            Entity enemy = Enemy(0);
            Entity target = m_Simulation.CreateProxy(0, new float2(facing * .5f, 0), new float2(.2f), 100, 0);
            m_Simulation.SetGoal(new float2(facing * .5f, 0), target);
            Tick(4);
            var before = m_Simulation.RenderData[0];
            Assert.That(before.State, Is.EqualTo(SwarmState.Attacking));
            Assert.That(math.sign(before.Direction.x), Is.EqualTo(facing));
            m_Simulation.QueueDamage(enemy, 10, target);
            Tick();
            var impact = m_Simulation.RenderData[0];
            Tick(4);
            var recoil = m_Simulation.RenderData[0];
            Assert.That(recoil.HitPose, Is.Positive);
            Assert.That(math.sign(recoil.HitDirection.x), Is.EqualTo(-facing));
            Assert.That(math.sign(recoil.Direction.x), Is.EqualTo(facing));
            Assert.That(recoil.State, Is.EqualTo(SwarmState.Attacking));
            Assert.That(recoil.Age, Is.EqualTo(impact.Age));
        }

        [Test]
        public void EnemyWalksTowardItsTargetAfterLanding()
        {
            m_Simulation.EnemiesHoldPosition = true;
            Entity enemy = Enemy(new float2(2, 0), speed: 3);
            Entity attacker = m_Simulation.CreateProxy(0, 0, new float2(.2f), 100, 0);
            m_Simulation.SetGoal(0, attacker);
            m_Simulation.QueueDamage(enemy, 10, attacker);
            Tick(15);
            Assert.That(m_Simulation.TryGetBody(enemy, out var landed), Is.True);
            Assert.That(landed.Position.x, Is.EqualTo(2 + SwarmAgent.HitTravelDistance).Within(.01f));

            m_Simulation.EnemiesHoldPosition = false;
            Tick();
            Assert.That(m_Simulation.TryGetBody(enemy, out var firstStep), Is.True);
            Assert.That(firstStep.Position.x, Is.InRange(landed.Position.x - .05f, landed.Position.x));
            Tick(8);
            Assert.That(m_Simulation.TryGetBody(enemy, out var walking), Is.True);
            Assert.That(walking.Position.x, Is.LessThan(firstStep.Position.x - .1f));
        }

        [Test] public void FastProjectileSweepsThroughTargetWithoutTunnelling()
        {
            Entity enemy = Enemy(new float2(8, 0));
            m_Simulation.SpawnProjectile(new ProjectileRequest { Position = new float2(-8, 0), Aim = new float2(8, 0), Target = enemy,
                Faction = 0, Damage = 17, Speed = 200 });
            Tick(10); m_Simulation.TryGetBody(enemy, out var body);
            Assert.That(body.Health, Is.EqualTo(83)); Assert.That(m_Simulation.ProjectileCount, Is.Zero);
        }
        [TestCase(1)] [TestCase(-1)]
        public void ArcProjectileRenderDirectionFollowsItsParabola(int facing)
        {
            var shot = m_Simulation.SpawnProjectile(new ProjectileRequest
            {
                Position = new float2(-4 * facing, 0), Aim = new float2(4 * facing, 0), Faction = 0,
                Speed = 8, Arc = 1, ArcHeight = 1.5f, VisualId = 2
            });
            Tick(15);
            var rising = m_Simulation.RenderData[0];
            Tick(15);
            var apex = m_Simulation.RenderData[0];
            Tick(15);
            var falling = m_Simulation.RenderData[0];
            Assert.That(rising.Entity, Is.EqualTo(shot));
            Assert.That(rising.Direction.x * facing, Is.Positive);
            Assert.That(rising.Direction.y, Is.Positive);
            Assert.That(apex.Height, Is.EqualTo(1.5f).Within(.001f));
            Assert.That(apex.Direction.y, Is.EqualTo(0).Within(.001f));
            Assert.That(falling.Direction.x * facing, Is.Positive);
            Assert.That(falling.Direction.y, Is.Negative);
        }

        [Test] public void StaticObstacleConsumesProjectileBeforeEnemy()
        {
            Entity enemy = Enemy(new float2(8, 0));
            m_Simulation.CreateProxy(0, 0, new float2(0.5f, 3), float.MaxValue, -1);
            m_Simulation.SpawnProjectile(new ProjectileRequest { Position = new float2(-8, 0), Aim = new float2(8, 0), Target = enemy,
                Faction = 0, Damage = 17, Speed = 200 });
            Tick(10); m_Simulation.TryGetBody(enemy, out var body);
            Assert.That(body.Health, Is.EqualTo(100)); Assert.That(m_Simulation.ProjectileCount, Is.Zero);
        }
        [Test]
        public void ArcherArcDamagesItsTargetOnLanding()
        {
            Entity enemy = Enemy(new float2(2, 0));
            m_Simulation.SpawnProjectile(new ProjectileRequest
            {
                Position = 0, Aim = new float2(2, 0), Target = enemy, Faction = 0,
                Speed = 2, Damage = 17, Arc = 1, ArcHeight = 1.5f, VisualId = 2
            });
            Tick(58);
            Assert.That(m_Simulation.ProjectileCount, Is.EqualTo(1));
            m_Simulation.TryGetBody(enemy, out var body);
            Assert.That(body.Health, Is.EqualTo(100));
            Tick(4);
            m_Simulation.TryGetBody(enemy, out body);
            Assert.That(body.Health, Is.EqualTo(83));
            Assert.That(m_Simulation.ProjectileCount, Is.Zero);
        }
        [TestCase(false)] [TestCase(true)]
        public void MonkBoltOnlyExplodesOnEnemySweptContact(bool blocked)
        {
            Entity enemy = Enemy(new float2(8, 0));
            if (blocked) m_Simulation.CreateProxy(0, 0, new float2(0.5f, 3), float.MaxValue, -1);
            m_Simulation.SpawnProjectile(new ProjectileRequest
            {
                Position = new float2(-8, 0), Aim = new float2(8, 0), Target = enemy,
                Faction = 0, Damage = 12, Speed = 200, VisualId = MonkSpellVisuals.Bolt
            });
            Tick();
            Assert.That(MonkImpacts(), Is.Zero);
            Tick(9);
            Assert.That(m_Simulation.ProjectileCount, Is.Zero);
            Assert.That(m_Simulation.TryGetBody(enemy, out var body), Is.True);
            Assert.That(body.Health, Is.EqualTo(blocked ? 100 : 88));
            Assert.That(MonkImpacts(), Is.EqualTo(blocked ? 0 : 1));
            Tick(60);
            Assert.That(MonkImpacts(), Is.Zero);
            Assert.That(m_Simulation.TryGetBody(enemy, out body), Is.True);
            Assert.That(body.Health, Is.EqualTo(blocked ? 100 : 88));
        }

        [Test]
        public void MonkBoltUsesConfiguredRadiusAndPushesEnemiesAwayFromImpact()
        {
            const float radius = 2.5f;
            var target = Enemy(new float2(8, 0));
            var inside = Enemy(new float2(8, 2.4f));
            var opposite = Enemy(new float2(8, -2.4f));
            var outside = Enemy(new float2(8, 3.5f));
            m_Simulation.SpawnProjectile(new ProjectileRequest
            {
                Position = new float2(-8, 0), Target = target, Faction = 0, Damage = 12,
                Speed = 200, VisualId = MonkSpellVisuals.Bolt, MonkImpactRadius = radius
            });
            Tick(10);
            Assert.That(m_Simulation.TryGetBody(inside, out var hit), Is.True);
            Assert.That(hit.Health, Is.EqualTo(88));
            Assert.That(m_Simulation.TryGetBody(outside, out var untouched), Is.True);
            Assert.That(untouched.Health, Is.EqualTo(100));
            Assert.That(MonkImpacts(), Is.EqualTo(1));
            foreach (var item in m_Simulation.RenderData)
                if (item.VisualId == MonkSpellVisuals.Impact)
                    Assert.That(item.VisualScale, Is.EqualTo(radius * 2));
            Tick(15);
            Assert.That(m_Simulation.TryGetBody(target, out var centerHit), Is.True);
            Assert.That(m_Simulation.TryGetBody(inside, out hit), Is.True);
            Assert.That(m_Simulation.TryGetBody(opposite, out var oppositeHit), Is.True);
            Assert.That(math.distance(centerHit.Position, new float2(9.7f, 0)), Is.LessThan(.02f));
            Assert.That(math.distance(hit.Position, new float2(8, 4.1f)), Is.LessThan(.02f));
            Assert.That(math.distance(oppositeHit.Position, new float2(8, -4.1f)), Is.LessThan(.02f));
        }

        int MonkImpacts()
        {
            int count = 0;
            foreach (var item in m_Simulation.RenderData)
                if (item.VisualId == MonkSpellVisuals.Impact) count++;
            return count;
        }
        [TestCase(2.8f, 100)]
        [TestCase(1.9f, 86)]
        public void SpearOnlyDamagesHallWithinVerticalReach(float y, int expected)
        {
            var hall = m_Simulation.CreateProxy(1, new float2(.75f, y), new float2(1, 1.5f), 100);
            var settings = EnemySpawnSettings.Default;
            settings.VisualId = EnemyCombatVisuals.Lancer;
            settings.AttackRange = 1.4f;
            settings.AttackInterval = 2;
            settings.Speed = 0;
            settings.Damage = 14;
            m_Simulation.SetGoal(0, hall);
            m_Simulation.SpawnEnemy(0, settings);
            Tick(28);
            m_Simulation.TryGetBody(hall, out var result);
            Assert.That(result.Health, Is.EqualTo(expected));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void EnemyLancerDamagesTheSweepOnTheContactFrame(int facing)
        {
            var primary = m_Simulation.CreateActorBody(1, new float2(.9f * facing, 0), .2f, 100, 0);
            var secondary = m_Simulation.CreateActorBody(2, new float2(1.2f * facing, .55f), .2f, 100, 0);
            var behind = m_Simulation.CreateActorBody(3, new float2(-1.2f * facing, 0), .2f, 100, 0);
            var settings = EnemySpawnSettings.Default;
            settings.VisualId = EnemyCombatVisuals.Lancer;
            settings.AttackRange = 1.4f;
            settings.AttackInterval = 2;
            settings.Speed = 0;
            settings.Damage = 14;
            m_Simulation.SetGoal(0, primary);
            m_Simulation.SpawnEnemy(0, settings);
            Tick(24);
            m_Simulation.TryGetBody(primary, out var first);
            Assert.That(first.Health, Is.EqualTo(100));
            Tick(2);
            m_Simulation.TryGetBody(primary, out first);
            m_Simulation.TryGetBody(secondary, out var second);
            m_Simulation.TryGetBody(behind, out var untouched);
            Assert.That(first.Health, Is.EqualTo(86));
            Assert.That(second.Health, Is.EqualTo(86));
            Assert.That(untouched.Health, Is.EqualTo(100));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void MinotaurHammerHitsOnceOnContactAndMirrors(int facing)
        {
            var primary = m_Simulation.CreateActorBody(1, new float2(facing, 0), .2f, 100, 0);
            var secondary = m_Simulation.CreateActorBody(2, new float2(1.9f * facing, .65f), .2f, 100, 0);
            var behind = m_Simulation.CreateActorBody(3, new float2(-1.2f * facing, 0), .2f, 100, 0);
            var settings = EnemySpawnSettings.Default;
            settings.VisualId = EnemyCombatVisuals.Minotaur;
            settings.AttackRange = 1.45f;
            settings.AttackInterval = 2.5f;
            settings.Speed = 0;
            settings.Damage = 28;
            m_Simulation.SetGoal(0, primary);
            m_Simulation.SpawnEnemy(0, settings);
            Tick(36);
            m_Simulation.TryGetBody(primary, out var body);
            Assert.That(body.Health, Is.EqualTo(100));
            Tick(2);
            m_Simulation.TryGetBody(primary, out body);
            Assert.That(body.Health, Is.EqualTo(72));
            Tick(45);
            m_Simulation.TryGetBody(primary, out body);
            m_Simulation.TryGetBody(secondary, out var nearby);
            m_Simulation.TryGetBody(behind, out var untouched);
            Assert.That(body.Health, Is.EqualTo(72));
            Assert.That(nearby.Health, Is.EqualTo(72));
            Assert.That(untouched.Health, Is.EqualTo(100));
        }

        [TestCase(EnemyCombatVisuals.Bear, .70f)]
        [TestCase(EnemyCombatVisuals.Troll, .95f)]
        [TestCase(EnemyCombatVisuals.Turtle, EnemyCombatVisuals.TurtleContact)]
        public void RivalLeaderSweepUsesTheVisibleWindup(int visual, float windup)
        {
            var primary = m_Simulation.CreateActorBody(1, new float2(.8f, 0), .2f, 100, 0);
            var side = m_Simulation.CreateActorBody(2, new float2(1.2f, .45f), .2f, 100, 0);
            var settings = EnemySpawnSettings.Default;
            settings.VisualId = visual;
            settings.AttackRange = 1;
            settings.AttackDelay = windup;
            settings.AttackInterval = 3;
            settings.Speed = 0;
            settings.Damage = 20;
            m_Simulation.SetGoal(0, primary);
            m_Simulation.SpawnEnemy(0, settings);
            Tick((int)(windup * 60) - 1);
            Assert.That(m_Simulation.TryGetBody(primary, out var before) && before.Health == 100);
            Tick(5);
            Assert.That(m_Simulation.TryGetBody(primary, out var after) && after.Health == 80);
            Assert.That(m_Simulation.TryGetBody(side, out var near) && near.Health == 80);
        }

        [Test]
        public void TurtleShellReducesDamageOnlyDuringItsTuck()
        {
            var target = m_Simulation.CreateActorBody(1, new float2(.8f, 0), .2f, 100, 0);
            var settings = EnemySpawnSettings.Default;
            settings.VisualId = EnemyCombatVisuals.Turtle;
            settings.Health = 100;
            settings.AttackRange = 1;
            settings.AttackDelay = EnemyCombatVisuals.TurtleContact;
            settings.Speed = 0;
            m_Simulation.SetGoal(0, target);
            var turtle = m_Simulation.SpawnEnemy(0, settings);
            Tick(29);
            m_Simulation.QueueDamage(turtle, 20, target);
            Tick();
            Assert.That(m_Simulation.TryGetBody(turtle, out var tucked) && tucked.Health == 90);
            Tick(50);
            m_Simulation.QueueDamage(turtle, 20, target);
            Tick();
            Assert.That(m_Simulation.TryGetBody(turtle, out var exposed) && exposed.Health == 70);
        }

        [Test]
        public void ShamanBoltExplodesOnceAgainstNearbyPlayerUnits()
        {
            m_Simulation.CapturePresentationImpacts = true;
            m_Simulation.EnemiesHoldPosition = true;
            var primary = m_Simulation.CreateActorBody(1, new float2(4, 0), .2f, 100, 0);
            var secondary = m_Simulation.CreateActorBody(2, new float2(4, 1.45f), .2f, 100, 0);
            var outside = m_Simulation.CreateActorBody(3, new float2(4, 2), .2f, 100, 0);
            var passive = EnemySpawnSettings.Default;
            passive.Speed = 0;
            passive.Damage = 0;
            var friendly = m_Simulation.SpawnEnemy(new float2(4, -.8f), passive);
            m_Simulation.SpawnProjectile(new ProjectileRequest { Position = 0, Aim = new float2(4, 0),
                Target = primary, Faction = 1, Speed = 12, Damage = 12, VisualId = EnemyCombatVisuals.ShamanBolt });
            Tick(25);
            m_Simulation.TryGetBody(primary, out var first);
            m_Simulation.TryGetBody(secondary, out var second);
            m_Simulation.TryGetBody(outside, out var away);
            m_Simulation.TryGetBody(friendly, out var alliedEnemy);
            Assert.That(first.Health, Is.EqualTo(88));
            Assert.That(second.Health, Is.EqualTo(88));
            Assert.That(away.Health, Is.EqualTo(100));
            Assert.That(alliedEnemy.Health, Is.EqualTo(100));
            int explosions = 0;
            foreach (var item in m_Simulation.RenderData)
                if (item.VisualId == EnemyCombatVisuals.ShamanImpact) explosions++;
            Assert.That(explosions, Is.EqualTo(1));
            Assert.That(m_Simulation.TryTakeCue(out var impact), Is.True);
            Assert.That(impact.Kind, Is.EqualTo(SwarmCueKind.SpellImpact));
            Assert.That(impact.VisualId, Is.EqualTo(EnemyCombatVisuals.ShamanImpact));
            Assert.That(m_Simulation.TryTakeCue(out _), Is.False);
            Tick(4);
            Assert.That(m_Simulation.TryTakeCue(out _), Is.False);
        }

        [Test]
        public void GnollReleasesBoneOnFrameSix()
        {
            var target = m_Simulation.CreateActorBody(1, new float2(4, 0), .2f, 100, 0);
            m_Simulation.SetGoal(new float2(4, 0), target);
            var settings = EnemySpawnSettings.Default;
            settings.VisualId = EnemyCombatVisuals.Gnoll;
            settings.Ranged = true;
            settings.AttackRange = 4.5f;
            settings.ProjectileVisualId = 3;
            settings.Projectile = new ProjectileParameters { Speed = 12.5f };
            m_Simulation.SpawnEnemy(0, settings);
            Tick(30);
            Assert.That(m_Simulation.ProjectileCount, Is.Zero);
            Tick(2);
            Assert.That(m_Simulation.ProjectileCount, Is.EqualTo(1));
            Tick(24);
            m_Simulation.TryGetBody(target, out var body);
            Assert.That(body.Health, Is.EqualTo(90));
        }

        [Test] public void FriendlyProjectileDoesNotDamageSameFaction()
        {
            Entity enemy = Enemy(new float2(8, 0));
            m_Simulation.SpawnProjectile(new ProjectileRequest { Position = new float2(-8, 0), Aim = new float2(8, 0), Target = enemy,
                Faction = 1, Damage = 17, Speed = 200 });
            Tick(10); m_Simulation.TryGetBody(enemy, out var body); Assert.That(body.Health, Is.EqualTo(100));
        }
        [Test] public void DestroyedTargetInvalidatesProjectileAndEntityHandle()
        {
            Entity enemy = Enemy(new float2(8, 0));
            m_Simulation.SpawnProjectile(new ProjectileRequest { Position = 0, Aim = new float2(8, 0), Target = enemy, Speed = 10 });
            m_Simulation.Remove(enemy); Tick(); Assert.That(m_Simulation.ProjectileCount, Is.Zero);
            Assert.That(m_Simulation.TryGetBody(enemy, out _), Is.False);
        }
        [Test] public void ExternalDamageCanBeDrainedOnce()
        {
            Entity proxy = m_Simulation.CreateProxy(77, 0, new float2(0.3f), 100);
            m_Simulation.QueueDamage(proxy, 25); Tick();
            Assert.That(m_Simulation.TryTakeExternalDamage(out var damage), Is.True);
            Assert.That(damage.ExternalId, Is.EqualTo(77)); Assert.That(damage.Amount, Is.EqualTo(25));
            Assert.That(m_Simulation.TryTakeExternalDamage(out _), Is.False);
        }
        [Test] public void RangedAttackUsesConfiguredProjectileInsteadOfHardcodedTrajectory()
        {
            Entity goal = m_Simulation.CreateProxy(0, new float2(3, 0), new float2(0.3f), 1000);
            m_Simulation.SetGoal(new float2(3, 0), goal);
            var settings = EnemySpawnSettings.Default;
            settings.Speed = 0; settings.Ranged = true; settings.AttackRange = 6; settings.AttackDelay = 0.01f;
            settings.Projectile = new ProjectileParameters { Speed = 2, Arc = 0, Spinning = 1, VisualScale = 0.75f };
            m_Simulation.SpawnEnemy(0, settings); Tick(2);
            using var query = m_World.EntityManager.CreateEntityQuery(typeof(SwarmProjectile));
            Assert.That(query.CalculateEntityCount(), Is.EqualTo(1));
            var projectile = query.GetSingleton<SwarmProjectile>();
            Assert.That(projectile.Speed, Is.EqualTo(2)); Assert.That(projectile.Arc, Is.Zero);
            Assert.That(projectile.Spinning, Is.EqualTo(1)); Assert.That(projectile.VisualScale, Is.EqualTo(0.75f));
        }
        [Test] public void CombatArenaHoldKeepsEnemiesIdleUntilReleased()
        {
            var goalPosition = new float2(5, 0);
            Entity goal = m_Simulation.CreateProxy(0, goalPosition, new float2(.5f), 1000);
            m_Simulation.SetGoal(goalPosition, goal);
            Entity enemy = Enemy(new float2(1, 0), 3);
            m_Simulation.EnemiesHoldPosition = true;
            Tick(80);
            Assert.That(m_Simulation.TryGetBody(enemy, out var body), Is.True);
            Assert.That(body.Position.x, Is.EqualTo(1));
            Assert.That(m_Simulation.RenderData[0].State, Is.EqualTo(SwarmState.Idle));
            Assert.That(m_Simulation.TryGetBody(goal, out var hall), Is.True);
            Assert.That(hall.Health, Is.EqualTo(1000));

            m_Simulation.EnemiesHoldPosition = false;
            Tick(230);
            Assert.That(m_Simulation.TryGetBody(enemy, out body), Is.True);
            Assert.That(body.Position.x, Is.GreaterThan(1));
            Assert.That(m_Simulation.TryGetBody(goal, out hall), Is.True);
            Assert.That(hall.Health, Is.LessThan(1000));
        }
        [Test] public void RetreatingEnemiesCannotBeTargetedAndEventuallyDespawn()
        {
            Entity enemy = Enemy(new float2(4, 0), 4); m_Simulation.Retreat(0, 6);
            Assert.That(m_Simulation.TryGetBody(enemy, out _), Is.False);
            Tick(120); Assert.That(m_Simulation.AgentCount, Is.Zero);
        }
        [Test] public void EnemyAcquisitionDoesNotTreatNeutralSheepAsPlayerUnits()
        {
            Entity player = m_Simulation.CreateProxy(0, new float2(8, 0), new float2(0.3f), 1000);
            m_Simulation.CreateProxy(0, new float2(1, 0), new float2(0.3f), 1000, 2);
            m_Simulation.SetGoal(new float2(8, 0), player);
            Entity enemy = Enemy(0); Tick(30);
            Assert.That(m_World.EntityManager.GetComponentData<SwarmAgent>(enemy).Target, Is.EqualTo(player));
        }
        [Test] public void ResetRemovesAllAgentAndProjectileState()
        {
            Entity enemy = Enemy(new float2(8, 0)); Tick();
            m_Simulation.SpawnProjectile(new ProjectileRequest { Target = enemy, Aim = new float2(8, 0), Speed = 10 });
            m_Simulation.ResetSimulation(); Tick();
            Assert.That(m_Simulation.AgentCount, Is.Zero); Assert.That(m_Simulation.ProjectileCount, Is.Zero);
            Assert.That(m_Simulation.RenderData.Length, Is.Zero); Assert.That(m_Simulation.TryFindEnemy(new float2(8, 0), 10, out _), Is.False);
        }
        [Test] public void FiveThousandAgentsAndTwoThousandProjectilesStayFinite()
        {
            Entity goal = m_Simulation.CreateProxy(0, 0, new float2(1), 1000000000); m_Simulation.SetGoal(0, goal);
            Entity[] enemies = new Entity[5000];
            for (int i = 0; i < enemies.Length; i++)
                enemies[i] = Enemy(new float2(-25 + (i % 100) * 0.5f, -25 + (i / 100) * 0.5f), 2);
            for (int i = 0; i < 2000; i++) m_Simulation.SpawnProjectile(new ProjectileRequest
                { Owner = goal, Target = enemies[i], Position = 0, Aim = new float2(-25, -25), Damage = 1, Faction = 0, Speed = 10 });
            Tick(10);
            Assert.That(m_Simulation.AgentCount, Is.EqualTo(5000));
            foreach (var render in m_Simulation.RenderData) Assert.That(math.all(math.isfinite(render.Position)), Is.True);
        }
    }
}
