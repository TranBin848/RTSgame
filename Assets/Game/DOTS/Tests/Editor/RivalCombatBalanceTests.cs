using NUnit.Framework;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;

namespace RTS.DOTS.Tests
{
    public class RivalCombatBalanceTests
    {
        [TestCase(2, OutpostOrder.Raid, GameplayKind.TownHall, true, 32)]
        [TestCase(3, OutpostOrder.Ambush, GameplayKind.TownHall, true, 56)]
        [TestCase(4, OutpostOrder.Raid, GameplayKind.TownHall, true, 60)]
        [TestCase(4, OutpostOrder.Guard, GameplayKind.TownHall, true, 20)]
        [TestCase(4, OutpostOrder.Raid, GameplayKind.Building, true, 20)]
        [TestCase(4, OutpostOrder.Raid, GameplayKind.TownHall, false, 20)]
        public void OnlyActiveCampaignSiegesIncreaseTownHallDamage(
            int outpost, OutpostOrder order, GameplayKind targetKind, bool campaign, int expected)
        {
            using var world = new World("Four Rivals siege pressure");
            var swarm = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            var gameplay = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
            var grid = new byte[64 * 64];
            System.Array.Fill(grid, (byte)1);
            swarm.ConfigureGrid(new float2(-32), new int2(64), 1, grid);
            swarm.ConfigureOutpostRoutes(new[] { new float2(16), new float2(16), new float2(16), new float2(16) });
            gameplay.ConfigureResearchCatalog(new[] { new ResearchDefinition
            {
                Id = GameplaySimulationSystem.EconomyToolsId, Duration = 1, WoodMultiplier = 1
            } }, conquest: true, campaignPricing: campaign);
            var target = swarm.CreateProxy(0, new float2(-16), float2.zero, 100);
            world.EntityManager.AddComponentData(target, new GameplayActor { Kind = targetKind });
            var settings = EnemySpawnSettings.Default;
            settings.Speed = 0;
            var source = swarm.SpawnEnemy(new float2(16), settings);
            var agent = world.EntityManager.GetComponentData<SwarmAgent>(source);
            agent.OutpostId = outpost;
            agent.Order = order;
            world.EntityManager.SetComponentData(source, agent);
            swarm.QueueDamage(target, 20, source);
            world.SetTime(new TimeData(1.0 / 60, 1f / 60));
            swarm.Update();
            Assert.That(swarm.TryGetBody(target, out var damaged), Is.True);
            Assert.That(100 - damaged.Health, Is.EqualTo(expected));
        }

        [TestCase(GameplayKind.Soldier, true, EnemyCombatVisuals.Troll, 1, OutpostOrder.Guard, true, 26)]
        [TestCase(GameplayKind.Soldier, false, EnemyCombatVisuals.Troll, 1, OutpostOrder.Guard, true, 20)]
        [TestCase(GameplayKind.Soldier, false, EnemyCombatVisuals.Gnoll, 2, OutpostOrder.Guard, true, 26)]
        [TestCase(GameplayKind.Archer, false, 14, 1, OutpostOrder.Guard, true, 26)]
        [TestCase(GameplayKind.Monk, false, EnemyCombatVisuals.Turtle, 3, OutpostOrder.Guard, true, 26)]
        [TestCase(GameplayKind.Tower, false, 14, 1, OutpostOrder.Guard, true, 20)]
        [TestCase(GameplayKind.Monk, false, EnemyCombatVisuals.Shaman, 4, OutpostOrder.Supply, true, 20)]
        [TestCase(GameplayKind.Archer, false, 14, 1, OutpostOrder.Guard, false, 20)]
        [TestCase(GameplayKind.Monk, false, EnemyCombatVisuals.Shaman, 4, OutpostOrder.Raid, true, 12)]
        public void ResolvesCampaignUnitCountersAndVanguardArmor(GameplayKind kind, bool lancer, int visual,
            int outpost, OutpostOrder order, bool campaign, int expected)
        {
            using var world = new World("Four Rivals damage");
            var swarm = world.GetOrCreateSystemManaged<SwarmSimulationSystem>();
            var gameplay = world.GetOrCreateSystemManaged<GameplaySimulationSystem>();
            var grid = new byte[64 * 64];
            System.Array.Fill(grid, (byte)1);
            swarm.ConfigureGrid(new float2(-32), new int2(64), 1, grid);
            swarm.ConfigureOutpostRoutes(new[] { new float2(16), new float2(16), new float2(16), new float2(16) });
            gameplay.ConfigureResearchCatalog(new[] { new ResearchDefinition
            {
                Id = GameplaySimulationSystem.EconomyToolsId, Duration = 1, WoodMultiplier = 1
            } }, conquest: true, campaignPricing: campaign);
            var source = swarm.CreateProxy(0, new float2(-16), float2.zero, 100);
            world.EntityManager.AddComponentData(source, new GameplayActor { Kind = kind, LancerThrust = (byte)(lancer ? 1 : 0) });
            var settings = EnemySpawnSettings.Default;
            settings.Speed = 0;
            settings.VisualId = visual;
            var target = swarm.SpawnEnemy(new float2(16), settings);
            var agent = world.EntityManager.GetComponentData<SwarmAgent>(target);
            agent.OutpostId = outpost;
            agent.Order = order;
            world.EntityManager.SetComponentData(target, agent);
            Assert.That(swarm.TryGetBody(target, out var initial), Is.True);
            swarm.QueueDamage(target, 20, source);
            world.SetTime(new TimeData(1.0 / 60, 1f / 60));
            swarm.Update();
            Assert.That(swarm.TryGetBody(target, out var damaged), Is.True);
            Assert.That(initial.Health - damaged.Health, Is.EqualTo(expected));
        }
    }
}
