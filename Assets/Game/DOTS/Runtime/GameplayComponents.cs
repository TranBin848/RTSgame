using Unity.Entities;
using Unity.Mathematics;

namespace RTS.DOTS
{
    public enum GameplayKind : byte { Worker, Soldier, Archer, Sheep, Building, Tower, Monk, TownHall }
    // Values deliberately match the presentation enums UnitState/UnitTask, without referencing Assembly-CSharp.
    public enum GameplayState : byte { Idle, Moving, Attacking, Chopping, Mining, Building, Dead, Collecting }
    public enum GameplayTask : byte { None, Build, Chop, Mine, Attack, ReturnResource, Collect }
    public enum WorkPhase : byte { None, Gathering, Depositing, Constructing, ReturningToShelter, Sheltered }
    public enum MonkCastKind : byte { None, Spell, Heal }

    public struct GameplayActor : IComponentData
    {
        public const float HitRecoilDistance = .2f, HitRecoilDuration = .12f;
        public GameplayKind Kind;
        public bool IsFighter => Kind is GameplayKind.Soldier or GameplayKind.Archer or GameplayKind.Tower or GameplayKind.Monk or GameplayKind.TownHall;
        public bool CanRecoil => Kind is GameplayKind.Worker or GameplayKind.Soldier or GameplayKind.Archer or GameplayKind.Monk;
        public GameplayState State;
        public GameplayTask Task;
        public Entity Target, LastDamager;
        public Entity MonkCastTarget;
        public MonkCastKind MonkCast;
        public byte MonkHealingEnabled, MonkHealNext;
        public float MonkImpactRadius;
        public float2 Destination, Facing, ProjectileOffset;
        // Transient pursuit applies only to targets acquired by the simulation.
        public float2 PursuitOrigin;
        public byte Pursuing;
        public float2 HitRecoilDirection;
        public float HitRecoilTime;
        public float HitRecoilDistanceOverride;
        public float CurrentRecoilDuration => HitRecoilDistanceOverride >= EnemyCombatVisuals.MinotaurKnockbackDistance
            ? .20f : HitRecoilDuration;
        public float WalkSpeed;
        public float Speed, Range, Detection, Interval, Delay, Cooldown, Windup, ThinkTimer, RepathTimer;
        public float MinIdle, MaxIdle, MinGraze, MaxGraze, GrazeTimer, FleeDistance, FleeJitter;
        public int Damage, AttackSequence, DamageSequence;
        public float HoldSeconds, QuietSeconds, MarkSeconds, BeaconCooldown;
        public int AmmoShots, LastBonusDay;
        public int BaseHealth, LegionStacks, Strikes;
        public float SkillTime, SkillCooldown, BarrageClock, ChargeRemaining;
        public float AppearanceScale;
        public byte Enraged;
        public bool HasPhantoms, HasGiantAxe, Rushing;
        public int MaxHealth, RandomSeed;
        public byte Moving, PathDirty, Offensive, SuppressAcquire, Grazing;
        public byte WarriorCombo, LancerThrust;
        public float LancerBackdash;
        public float RangedBackdash, RangedBackdashCooldown;
        public ProjectileParameters Projectile;
    }

    [InternalBufferCapacity(8)]
    public struct GameplayWaypoint : IBufferElementData { public float2 Position; }

    public struct GameplayWorker : IComponentData
    {
        public const float ConstructionReach = .75f;
        public Entity Node, Depot, Structure, Shelter;
        struct FailedRoute
        {
            public Entity Node;
            public double Until;
            public bool Matches(Entity node, double now) => Node == node && Until > now;
        }
        // A short FIFO can cycle forever when the closest grove has more blocked trees
        // than entries. Keep recent failures for the entire local search, per worker.
        Unity.Collections.FixedList512Bytes<FailedRoute> failedRoutes;

        public bool WaitingForRoute(Entity node, double now)
        {
            for (int i = failedRoutes.Length - 1; i >= 0; i--)
                if (failedRoutes[i].Matches(node, now)) return true;
            return false;
        }

        public void RememberFailure(Entity node, double now)
        {
            if (failedRoutes.Length == failedRoutes.Capacity) failedRoutes.RemoveAt(0);
            failedRoutes.Add(new FailedRoute { Node = node, Until = now + 20 });
        }
        public WorkPhase Phase;
        public int ResourceType, Carried;
        public float Timer;
    }

    [InternalBufferCapacity(3)]
    public struct GatheringProfileData : IBufferElementData
    {
        public int ResourceType, Amount, Capacity;
        public float TickTime;
        public GameplayState State;
        public GameplayTask Task;
    }

    public struct GameplayResource : IComponentData
    {
        public float2 Position;
        public float Radius;
        public int Type, Claims, Capacity, ExternalId;
        public int Harvests, GuardianDay;
        public int InitialStock, RemainingStock;
        public bool IsDepleted => InitialStock > 0 && RemainingStock == 0;
        public float GuardianCooldown;
        public byte RequiresKill, Richness;
    }

    public struct GameplayDepot : IComponentData { public int Stored, Crates, Rations, SupplyDay, RationsUsed, LastRepairDay, LastMealDay; public int ResourceMask; public byte TownHall; }

    public struct GameplayConstruction : IComponentData
    {
        public Entity Worker;
        public float2 FoundationCenter;
        public float FoundationRadius;
        public float Duration, Elapsed;
        public int RequestId;
        public byte Active, Middle, Finished, RequiredTechnology;
    }

    public struct GameplayProducer : IComponentData { public float Elapsed; public int CurrentRequest; public byte RequiresArchery; }

    [InternalBufferCapacity(4)]
    public struct TrainingRequest : IBufferElementData { public int RequestId; public float Duration; }

    public struct PlayerWallet : IComponentData
    {
        public int Wood, Gold, Meat;
        public int Get(int type) => type == 0 ? Wood : type == 1 ? Gold : Meat;
        public void Add(int type, int amount)
        {
            if (type == 0) Wood += amount;
            else if (type == 1) Gold += amount;
            else Meat += amount;
        }
    }

    public enum GameplayEventKind : byte { Deposit, TrainComplete, ConstructionMiddle, ConstructionComplete, Gather, ResearchComplete, BeaconMark, MonkHeal, Treasure, ExtraTree, ResourceExhausted, ResourceLow, ResourceDepleted, AttackImpact, ResourceUnreachable }
    public enum GameplayAttackCue : byte { Sword, SwordFollowup, Spear, Bow, Magic }
    public struct MonkHealRequest { public Entity Caster, Target; }
    public struct GameplayEvent
    {
        public GameplayEventKind Kind;
        public Entity Entity;
        public Entity ResourceNode, Source;
        public int RequestId, Amount, ResourceType;
        public GameplayAttackCue AttackCue;
        public float2 Position;
    }
}
