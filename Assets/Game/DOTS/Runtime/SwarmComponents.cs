using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

namespace RTS.DOTS
{
    public static class SkullAttackTiming
    {
        public const int VisualId = 0, ImpactFrame = 3;
        public const float FramesPerSecond = 10, ImpactTime = ImpactFrame / FramesPerSecond;
    }

    public static class MonkSpellVisuals
    {
        public const int Bolt = 4, Impact = 5;
        public const int ImpactFrames = 18, ImpactFramesPerSecond = 20;
        public const float ImpactDuration = (float)ImpactFrames / ImpactFramesPerSecond;
        public const float DefaultImpactRadius = 1.8f, BoltScale = 1.3f;
        public const float ImpactKnockbackDistance = 1.7f;
        public const float MinImpactRadius = .1f, MaxImpactRadius = 5f;
        public const int HealAmount = 16;
        public static float ImpactRadiusOrDefault(float radius) =>
            radius > 0 ? math.clamp(radius, MinImpactRadius, MaxImpactRadius) : DefaultImpactRadius;
    }

    public static class EnemyCombatVisuals
    {
        public const int Gnoll = 1, Lancer = 6, Shaman = 7, ShamanBolt = 8, ShamanImpact = 9;
        public const float GnollRelease = .5f;
        public const float LancerContact = .4f, ShamanRelease = .5f;
        public const float ShamanRadius = 1.6f, ShamanImpactDuration = .9f;
        public const float ShamanKnockbackDistance = 1.2f;
        public const int Minotaur = 10;
        public const int Bear = 11, Troll = 12, Turtle = 18;
        public const int Harpoon = 22;
        public const float TurtleShellStart = .35f, TurtleShellEnd = .78f, TurtleContact = 1.4f;
        public const float MinotaurContact = .6f;
        public const float MinotaurKnockbackDistance = 2.4f;
    }

    // Simulation coordinates are XY. Visual Z and ballistic height never enter collision queries.
    public struct CombatBody : IComponentData
    {
        public float2 Position, PreviousPosition;
        public float Radius, Health;
        public int Faction, ExternalId;
        public int HealCapacity;
        public byte Targetable;
        public BlobAssetReference<Collider> Collider;
    }

    public enum SwarmState : byte { Moving, Attacking, Dead, Retreating, Idle }
    public struct ProjectileParameters
    {
        public float Speed, ArcHeight, VisualScale, MinDuration, MaxDuration, DurationFactor;
        public byte Arc, Spinning;
    }

    // Shared local coordinates keep the guard stops aligned with the camp art.
    public static class CampLayout
    {
        public static float2 Station(int index) => index switch
        {
            0 => new float2(-3.35f, 2.15f),
            1 => new float2(3.35f, 2.15f),
            _ => new float2(0, -3.15f)
        };

        // Coordinates are relative to the keep. Include the sprite above its pivot.
        public static float Clearance(float2 p)
        {
            float gap = math.cmax(math.abs(p - new float2(0, .4f)) - new float2(1.85f, 1.65f));
            for (int i = 0; i < 3; i++)
            {
                float2 half = i == 2 ? new float2(1, .85f) : new float2(1.5f, 1.1f);
                gap = math.min(gap, math.cmax(math.abs(p - Station(i) - new float2(0, .3f)) - half));
            }
            return gap;
        }

        public static float2 PatrolOffset(int seed, float time)
        {
            int visit = (int)math.floor((time + seed % 13 * .63f) / (7.5f + seed % 5 * .7f));
            float angle = seed * 2.4f + visit * 2.8f;
            return new float2(math.cos(angle), math.sin(angle)) * .48f;
        }
    }

    public enum OutpostOrder : byte { None, Core, Guard, Rally, Raid, Return, Scout, AmbushRally, Ambush, Supply }

    public struct SwarmAgent : IComponentData
    {
        public int OutpostId;
        public OutpostOrder Order;
        public float2 Home;
        public float2 LastApproachPosition;
        public float2 CampWaypoint;
        public float CampRepath;
        public sbyte ScoutWing; // Reassigned per patrol and when restoring its roster.
        public float2 GuardPost; // Relative to Home, reassigned from the roster on load.
        public float RecruitmentTimer;
        public const float HitReactionSeconds = .20f;
        public const float HitTravelSeconds = .16f;
        public const float HitTravelDistance = .40f;
        public Entity Target;
        public float2 Velocity, RetreatGoal;
        public float FacingX;
        public float TurnTime;
        public float WalkSpeed;
        public float2 HitDirection;
        public float HitDistance;
        public float HitTimeRemaining, Chill, PullTime;
        public float2 PullCenter;
        public int CollapseDamage;
        public float Speed, AttackRange, DetectionRange, AttackInterval, AttackDelay;
        public float Cooldown, Windup, ThinkTimer, StateTimer, VisualScale;
        public int Damage, VisualId, ProjectileVisualId;
        public int RandomSeed;
        public byte Ranged;
        public ProjectileParameters Projectile;
        public SwarmState State;
    }

    public struct SwarmProjectile : IComponentData
    {
        public Entity Owner, Target;
        public float2 Position, Start, Aim, PreviousPosition;
        public float Speed, Radius, Lifetime, Age, Duration, ArcHeight, VisualScale, MonkImpactRadius;
        public int Damage, Faction, VisualId;
        public ShotEffect Effects;
        public byte Pierce, Bounces;
        public Entity PreviousHit, EarlierHit, FirstHit;
        public byte Arc, Consumed, Spinning;
    }

    public enum SwarmCueKind : byte { Attack, Death, Projectile, SpellImpact }
    public struct SwarmCue
    {
        public SwarmCueKind Kind;
        public float2 Position;
        public int VisualId;
        public ShotEffect Effects;
    }

    public struct TargetSnapshot
    {
        public Entity Entity;
        public CombatBody Body;
        public byte Passive;
    }

    public struct DamageEvent
    {
        public Entity Target, Source;
        public int Amount;
        public float2 IncomingDirection;
        public float KnockbackDistance, Chill, Pull;
        public float2 PullCenter;
        public int CollapseDamage;
        public byte EnemyAttack;
    }

    public struct ProjectileRequest
    {
        public byte SupplyArrow;
        public Entity Owner, Target;
        public float2 Position, Aim;
        public int Damage, Faction, VisualId;
        public ShotEffect Effects;
        public byte Pierce, Bounces;
        public Entity PreviousHit, EarlierHit, FirstHit;
        public float Speed, ArcHeight, VisualScale, MonkImpactRadius;
        public byte Arc;
        public byte Spinning;
        public float MinDuration, MaxDuration, DurationFactor;
    }

    public struct SwarmRenderData
    {
        public Entity Entity;
        public float2 Position, Direction;
        public float Height, Age, Health, VisualScale;
        public ShotEffect Effects;
        public float HitFlash;
        public float HitPose;
        public float2 HitDirection;
        public int VisualId, Faction;
        public SwarmState State;
        public byte Projectile;
        public byte Spinning;
    }

    public struct EnemySpawnSettings
    {
        public float Speed, Radius, Health, AttackRange, DetectionRange, AttackInterval, AttackDelay, VisualScale;
        public int Damage, VisualId, ProjectileVisualId;
        public bool Ranged;
        public ProjectileParameters Projectile;
        public static EnemySpawnSettings Default => new EnemySpawnSettings
        {
            Speed = 3f, Radius = 0.25f, Health = 100, AttackRange = 0.65f,
            DetectionRange = 5, AttackInterval = 1.5f, AttackDelay = 0.4f, Damage = 10, VisualScale = 1,
            Projectile = new ProjectileParameters { Speed = 10, ArcHeight = 0.8f, VisualScale = 1, Arc = 1 }
        };
    }
}
