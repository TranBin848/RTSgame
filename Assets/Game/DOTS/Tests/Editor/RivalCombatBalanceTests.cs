using NUnit.Framework;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;

namespace RTS.DOTS.Tests
{
    public class RivalCombatBalanceTests
    {
        [TestCase(1, 1, 4)]
        [TestCase(1, 3, 6)]
        [TestCase(1, 5, 5)]
        [TestCase(2, 6, 7)]
        [TestCase(3, 7, 9)]
        [TestCase(3, 8, 0)]
        [TestCase(4, 12, 10)]
        public void ScheduledRaidsRotate(int rival, int day, int size)
            => Assert.That(RivalCombatBalance.NightRaidSize(rival, day), Is.EqualTo(size));

        [TestCase(2, OutpostOrder.Raid, 13, 35)]
        [TestCase(3, OutpostOrder.Raid, 13, 45)]
        [TestCase(3, OutpostOrder.Raid, 12, 0)]
        [TestCase(4, OutpostOrder.Raid, 13, 0)]
        [TestCase(2, OutpostOrder.Guard, 13, 0)]
        public void MarchArmorEndsAtPerimeter(int rival, OutpostOrder order, int distance, int expected)
        {
            var agent = new SwarmAgent { OutpostId = rival, Order = order };
            Assert.That(RivalCombatBalance.MarchProtection(agent, distance * distance), Is.EqualTo(expected));
        }

        [TestCase(2, 5, 0, 5)]
        [TestCase(2, 5, 1, 4)]
        [TestCase(3, 10, 5, 7)]
        [TestCase(4, 15, 8, 11)]
        [TestCase(4, 15, 14, 15)]
        public void ConquestCanAdvanceButNeverDelayArrival(int rival, int scheduled, int capture, int expected)
            => Assert.That(RivalCombatBalance.ArrivalDay(rival, scheduled, capture), Is.EqualTo(expected));

        [TestCase(2, OutpostOrder.Raid, GameplayKind.TownHall, true, false, 32)]
        [TestCase(3, OutpostOrder.Ambush, GameplayKind.TownHall, true, false, 56)]
        [TestCase(4, OutpostOrder.Raid, GameplayKind.TownHall, true, false, 60)]
        [TestCase(4, OutpostOrder.Guard, GameplayKind.TownHall, true, false, 20)]
        [TestCase(4, OutpostOrder.Raid, GameplayKind.Building, true, false, 20)]
        [TestCase(4, OutpostOrder.Raid, GameplayKind.TownHall, false, false, 20)]
        [TestCase(1, OutpostOrder.Guard, GameplayKind.Soldier, true, true, 19)]
        [TestCase(2, OutpostOrder.Guard, GameplayKind.Soldier, true, false, 27)]
        [TestCase(3, OutpostOrder.Guard, GameplayKind.Archer, true, false, 31)]
        [TestCase(4, OutpostOrder.Guard, GameplayKind.Monk, true, false, 35)]
        [TestCase(4, OutpostOrder.Raid, GameplayKind.Soldier, true, true, 23)]
        [TestCase(4, OutpostOrder.Guard, GameplayKind.Soldier, true, true, 33)]
        [TestCase(4, OutpostOrder.Guard, GameplayKind.Archer, true, true, 33)]
        [TestCase(4, OutpostOrder.Guard, GameplayKind.Monk, true, true, 33)]
        [TestCase(4, OutpostOrder.Guard, GameplayKind.Worker, true, true, 20)]
        [TestCase(4, OutpostOrder.Guard, GameplayKind.Soldier, false, true, 18)]
        [TestCase(4, OutpostOrder.Raid, GameplayKind.TownHall, true, true, 60)]
        [TestCase(2, OutpostOrder.Raid, GameplayKind.Worker, true, false, 26)]
        [TestCase(3, OutpostOrder.Ambush, GameplayKind.Worker, true, true, 26)]
        [TestCase(3, OutpostOrder.Raid, GameplayKind.Worker, false, false, 20)]
        [TestCase(3, OutpostOrder.Ambush, GameplayKind.Archer, true, false, 24)]
        [TestCase(3, OutpostOrder.Raid, GameplayKind.Soldier, false, false, 20)]
        public void ResolvesCampaignSiegePressureAndMilitaryProtection(
            int outpost, OutpostOrder order, GameplayKind targetKind, bool campaign, bool siegeRank, int expected)
        {
            using var world = new World("Four Rivals siege pressure");
            var swarm = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            var gameplay = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
            var grid = new byte[64 * 64];
            System.Array.Fill(grid, (byte)1);
            swarm.ConfigureGrid(new float2(-32), new int2(64), 1, grid);
            swarm.ConfigureOutpostRoutes(new[] { new float2(16), new float2(16), new float2(16), new float2(16) });
            ConfigureResearch(gameplay, campaign, siegeRank);
            var target = swarm.CreateProxy(0, new float2(-16), float2.zero, 100);
            world.EntityManager.AddComponentData(target, new GameplayActor { Kind = targetKind });
            var settings = EnemySpawnSettings.Default;
            settings.Speed = 0;
            var source = swarm.SpawnEnemy(new float2(16), settings);
            var agent = world.EntityManager.GetComponentData<SwarmAgent>(source);
            agent.OutpostId = outpost;
            agent.Order = order;
            agent.Home = new float2(16);
            world.EntityManager.SetComponentData(source, agent);
            swarm.QueueDamage(target, 20, source);
            world.SetTime(new TimeData(1.0 / 60, 1f / 60));
            swarm.Update();
            Assert.That(swarm.TryGetBody(target, out var damaged), Is.True);
            Assert.That(100 - damaged.Health, Is.EqualTo(expected));
        }

        [TestCase(GameplayKind.Soldier, true, EnemyCombatVisuals.Troll, 1, OutpostOrder.Guard, true, false, 26)]
        [TestCase(GameplayKind.Soldier, false, EnemyCombatVisuals.Troll, 1, OutpostOrder.Guard, true, false, 20)]
        [TestCase(GameplayKind.Soldier, false, EnemyCombatVisuals.Gnoll, 2, OutpostOrder.Guard, true, false, 26)]
        [TestCase(GameplayKind.Archer, false, 14, 1, OutpostOrder.Guard, true, false, 26)]
        [TestCase(GameplayKind.Monk, false, EnemyCombatVisuals.Turtle, 3, OutpostOrder.Guard, true, false, 26)]
        [TestCase(GameplayKind.Tower, false, 14, 1, OutpostOrder.Guard, true, false, 20)]
        [TestCase(GameplayKind.Monk, false, EnemyCombatVisuals.Shaman, 4, OutpostOrder.Supply, true, false, 20)]
        [TestCase(GameplayKind.Archer, false, 14, 1, OutpostOrder.Guard, false, false, 20)]
        [TestCase(GameplayKind.Monk, false, EnemyCombatVisuals.Shaman, 4, OutpostOrder.Raid, true, false, 12)]
        [TestCase(GameplayKind.Soldier, false, 14, 2, OutpostOrder.Guard, true, true, 22)]
        [TestCase(GameplayKind.Soldier, false, 14, 2, OutpostOrder.Guard, false, true, 25)]
        [TestCase(GameplayKind.Soldier, false, 14, 1, OutpostOrder.Guard, true, true, 25)]
        [TestCase(GameplayKind.Soldier, false, 14, 2, OutpostOrder.Supply, true, true, 25)]
        public void ResolvesCampaignUnitCountersAndVanguardArmor(GameplayKind kind, bool lancer, int visual,
            int outpost, OutpostOrder order, bool campaign, bool siegeRank, int expected)
        {
            using var world = new World("Four Rivals damage");
            var swarm = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            var gameplay = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
            var grid = new byte[64 * 64];
            System.Array.Fill(grid, (byte)1);
            swarm.ConfigureGrid(new float2(-32), new int2(64), 1, grid);
            swarm.ConfigureOutpostRoutes(new[] { new float2(16), new float2(16), new float2(16), new float2(16) });
            ConfigureResearch(gameplay, campaign, siegeRank);
            var source = swarm.CreateProxy(0, new float2(-16), float2.zero, 100);
            world.EntityManager.AddComponentData(source, new GameplayActor { Kind = kind, LancerThrust = (byte)(lancer ? 1 : 0) });
            var settings = EnemySpawnSettings.Default;
            settings.Speed = 0;
            settings.VisualId = visual;
            var target = swarm.SpawnEnemy(new float2(16), settings);
            var agent = world.EntityManager.GetComponentData<SwarmAgent>(target);
            agent.OutpostId = outpost;
            agent.Order = order;
            agent.Home = new float2(16);
            world.EntityManager.SetComponentData(target, agent);
            Assert.That(swarm.TryGetBody(target, out var initial), Is.True);
            swarm.QueueDamage(target, 20, source);
            world.SetTime(new TimeData(1.0 / 60, 1f / 60));
            swarm.Update();
            Assert.That(swarm.TryGetBody(target, out var damaged), Is.True);
            Assert.That(initial.Health - damaged.Health, Is.EqualTo(expected));
        }

        [TestCase(2, true, 1f, true, true)]
        [TestCase(3, true, 1f, false, false)]
        [TestCase(3, true, 5f, true, false)]
        [TestCase(4, true, 1f, true, false)]
        [TestCase(2, true, 1f, true, true, 3)]
        [TestCase(3, true, 1f, true, true, 4)]
        [TestCase(3, true, 1f, true, false, 0)]
        public void LaterRaidsDivertToNearbyWorkersOrStorage(
            int outpost, bool campaign, float workerDistance, bool targetable, bool divert, int mask = -1)
        {
            using var world = new World("Raid targets");
            var swarm = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            var gameplay = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
            var grid = new byte[64 * 64];
            System.Array.Fill(grid, (byte)1);
            swarm.ConfigureGrid(new float2(-32), new int2(64), 1, grid);
            ConfigureResearch(gameplay, campaign, false);
            var hallPosition = new float2(-12, 0);
            var hall = swarm.CreateProxy(0, hallPosition, float2.zero, 100);
            var worker = swarm.CreateProxy(0, new float2(workerDistance, 0), float2.zero, 100);
            if (mask < 0) world.EntityManager.AddComponentData(worker, new GameplayWorker());
            else world.EntityManager.AddComponentData(worker, new GameplayDepot { ResourceMask = mask });
            var workerBody = world.EntityManager.GetComponentData<CombatBody>(worker);
            workerBody.Targetable = targetable ? (byte)1 : (byte)0;
            world.EntityManager.SetComponentData(worker, workerBody);
            swarm.SetGoal(hallPosition, hall);

            var settings = EnemySpawnSettings.Default;
            settings.DetectionRange = 10;
            var enemy = swarm.SpawnEnemy(float2.zero, settings);
            var agent = world.EntityManager.GetComponentData<SwarmAgent>(enemy);
            agent.OutpostId = outpost;
            agent.Order = OutpostOrder.Raid;
            agent.ThinkTimer = 0;
            world.EntityManager.SetComponentData(enemy, agent);
            world.SetTime(new TimeData(1.0 / 60, 1f / 60));
            swarm.Update();

            Assert.That(world.EntityManager.GetComponentData<SwarmAgent>(enemy).Target,
                Is.EqualTo(divert ? worker : hall));
        }

        [TestCase(1, false, false, true)]
        [TestCase(2, false, true, true)]
        [TestCase(2, true, false, true)]
        [TestCase(3, false, false, true)]
        [TestCase(1, false, false, false)]
        [TestCase(2, false, true, false)]
        public void RaidersTravelTogetherThenFanOutOnOpenGround(int day, bool corridor, bool split, bool campaign)
        {
            using var world = new World("Raid approach");
            var swarm = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            var gameplay = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
            var grid = new byte[64 * 64];
            for (int i = 0; i < grid.Length; i++) grid[i] = (byte)(!corridor || i / 64 == 32 ? 1 : 0);
            swarm.ConfigureGrid(new float2(-32), new int2(64), 1, grid);
            ConfigureResearch(gameplay, campaign, false);
            gameplay.ResearchDay = day;
            float2 goal = new float2(.5f);
            swarm.SetGoal(goal);
            var settings = EnemySpawnSettings.Default;
            settings.Speed = 3;
            var group = new Entity[3];
            for (int i = 0; i < 3; i++)
            {
                float2 start = new float2(-19.5f - i, .5f);
                var e = group[i] = swarm.SpawnEnemy(start, settings);
                var a = world.EntityManager.GetComponentData<SwarmAgent>(e);
                if (campaign)
                {
                    a.Home = start;
                    a.Order = OutpostOrder.Raid;
                    a.OutpostId = 1;
                }
                a.RandomSeed = i + 3;
                world.EntityManager.SetComponentData(e, a);
            }
            float low = 0, high = 0;
            for (int tick = 1; tick <= 360; tick++)
            {
                world.SetTime(new TimeData(tick / 30d, 1f / 30));
                swarm.Update();
                foreach (var e in group)
                {
                    Assert.That(swarm.TryGetBody(e, out var body), Is.True);
                    float y = body.Position.y - goal.y;
                    if (tick == 40 || corridor) Assert.That(math.abs(y), Is.LessThan(.4f));
                    if (tick <= 170)
                    {
                        low = math.min(low, y);
                        high = math.max(high, y);
                    }
                    if (tick == 360) Assert.That(math.distance(body.Position, goal), Is.LessThan(3));
                }
            }
            Assert.That(low < -2 && high > 2, Is.EqualTo(split));
        }

        static void ConfigureResearch(GameplaySimulationSystem gameplay, bool campaign, bool siegeRank)
        {
            string[] technologies = { "economy_tools", "economy_cargo", "economy_road",
                "military_archery", "military_training", "expansion_tower" };
            gameplay.ConfigureResearchCatalog(System.Array.ConvertAll(technologies,
                id => new ResearchDefinition { Id = id, Duration = 1, WoodMultiplier = 1 }),
                conquest: true, campaignPricing: campaign);
            if (siegeRank)
            {
                var research = gameplay.Research;
                research.UnlockMask = (1UL << technologies.Length) - 1;
                gameplay.EntityManager.SetComponentData(gameplay.WalletEntity, research);
            }
        }
    }
}
