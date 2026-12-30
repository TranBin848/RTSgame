using Unity.Mathematics;

namespace RTS.DOTS
{
    public static class RivalCombatBalance
    {
        public static int ArrivalDay(int rival, int scheduled, int previousConquest)
        {
            if (rival < 2 || previousConquest <= 0) return scheduled;
            return math.min(scheduled, math.max(4 * (rival - 1) - (rival >= 3 ? 1 : 0), previousConquest + 1));
        }

        // Alternate camps after the opening nights. The manager checks hostility and available guards.
        public static int NightRaidSize(int rival, int day)
        {
            if (day < 1) return 0;
            if (rival == 1 && day <= 4) return math.min(6, day + 3);
            if (day < 5 || day % 4 != rival % 4) return 0;
            return rival switch { 1 => 5, 2 => 7, 3 => 9, 4 => 10, _ => 0 };
        }

        // March protection ends inside the defensive perimeter. Crown has its own armor.
        public static int MarchProtection(in SwarmAgent agent, float distanceSq) =>
            agent.Order == OutpostOrder.Raid && distanceSq > 12 * 12
                ? agent.OutpostId switch { 2 => 35, 3 => 45, _ => 0 } : 0;

        public static int ApproachWing(in SwarmAgent agent, int day)
        {
            if (agent.Order == OutpostOrder.None && agent.OutpostId == 0)
            {
                if (day % 3 != 2) return 0;
            }
            else if (agent.OutpostId <= 0 || agent.Order is not (OutpostOrder.Raid or OutpostOrder.Ambush)
                || (day + 2 * agent.OutpostId) % 3 != 1) return 0;
            // Stable across ticks and save/load. The middle column keeps the original field.
            return (int)((uint)agent.RandomSeed % 3) - 1;
        }

        public const int CounterBonusPercent = 30;
        public const float RaidWorkerRange = 3.5f;

        internal static int WorkerRaidBonusPercent(in SwarmAgent agent) =>
            agent.OutpostId is > 0 and <= ConquestResearchProgress.StrongholdId &&
            agent.Order is OutpostOrder.Raid or OutpostOrder.Ambush ? 30 : 0;
        public const int GarrisonSiegeDamagePercentPerRank = 10;
        public const int VanguardProtectionPercent = 55;
        public const float VanguardMoveFactor = 1.35f;
        public const float VanguardKnockbackFactor = .5f;
        public const float OpeningRaidMoveFactor = 1.2f;
        public const float IronmawRaidMoveFactor = 1.12f;

        // Roster IDs come from the campaign prefab and the swarm visual library.
        const int Thief = 13, Spider = 14, Snake = 15, Lizard = 16, Gnome = 17;
        const int PaddleFish = 19, HarpoonFish = 20, Panda = 21;

        public static bool Counters(GameplayKind attacker, bool lancer, int enemyVisualId) => attacker switch
        {
            GameplayKind.Soldier when lancer => enemyVisualId is
                EnemyCombatVisuals.Bear or EnemyCombatVisuals.Troll or Panda or EnemyCombatVisuals.Minotaur,
            GameplayKind.Soldier => enemyVisualId is Lizard or Thief or Gnome or EnemyCombatVisuals.Gnoll,
            GameplayKind.Archer => enemyVisualId is Spider or Snake or PaddleFish or HarpoonFish,
            GameplayKind.Monk => enemyVisualId is
                EnemyCombatVisuals.Turtle or SkullAttackTiming.VisualId or EnemyCombatVisuals.Lancer or EnemyCombatVisuals.Shaman,
            _ => false
        };

        public static bool IsVanguard(in SwarmAgent agent) =>
            agent.OutpostId == ConquestResearchProgress.StrongholdId && agent.Order == OutpostOrder.Raid;

        public static bool IsOpeningRaid(in SwarmAgent agent) =>
            agent.OutpostId is >= 2 and <= ConquestResearchProgress.StrongholdId && agent.Order == OutpostOrder.Raid;

        internal static int TownHallBonusPercent(in SwarmAgent agent)
        {
            if (agent.Order is not (OutpostOrder.Raid or OutpostOrder.Ambush)) return 0;
            return agent.OutpostId switch
            {
                2 => 60,
                3 => 180,
                ConquestResearchProgress.StrongholdId => 200,
                _ => 0
            };
        }

        internal static bool HasGarrisonCombatBonus(in SwarmAgent agent) =>
            agent.Order == OutpostOrder.Guard && agent.OutpostId is >= 2 and <= ConquestResearchProgress.StrongholdId;

        internal static int MilitaryDamageBonusPercent(in SwarmAgent agent)
        {
            if (agent.OutpostId is >= 2 and <= ConquestResearchProgress.StrongholdId &&
                agent.Order is OutpostOrder.Raid or OutpostOrder.Ambush)
                return 20;
            if (!HasGarrisonCombatBonus(agent)) return 0;
            return agent.OutpostId switch
            {
                2 => 35,
                3 => 55,
                ConquestResearchProgress.StrongholdId => 75,
                _ => 0
            };
        }

        internal static int AdjustDamage(int amount, int percent) =>
            math.max(1, (int)math.round(amount * (1 + percent * .01f)));
    }
}
