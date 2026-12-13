using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace RTS.DOTS
{
    [System.Flags]
    public enum ShotEffect : byte
    {
        Blast = 1, Frost = 2, Heavy = 4, Lightning = 8, Gravity = 16, Collapse = 32, Wave = 64, Rain = 128
    }

    internal static class EvolutionTargets
    {
        public static TargetSnapshot Nearest(NativeParallelMultiHashMap<int2, TargetSnapshot> grid, float2 point,
            float radius, FixedList64Bytes<Entity> skip, out int count)
        {
            count = 0;
            TargetSnapshot result = default;
            float best = float.MaxValue;
            int2 min = SwarmMath.SpatialCell(point - radius), max = SwarmMath.SpatialCell(point + radius);
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                int2 cell = new int2(x, y);
                if (!grid.TryGetFirstValue(cell, out var t, out var iterator)) continue;
                do
                {
                    var body = t.Body;
                    if (body.Faction != 1 || body.Health <= 0 || body.Targetable == 0 || skip.Contains(t.Entity)) continue;
                    int2 first = math.max(min, SwarmMath.SpatialCell(math.min(body.Position, body.PreviousPosition) - body.Radius));
                    if (!math.all(cell == first)) continue;
                    float distance = math.distance(body.Position, point) - body.Radius;
                    if (distance > radius) continue;
                    count++;
                    if (distance > best || distance == best && t.Entity.Index >= result.Entity.Index) continue;
                    best = distance;
                    result = t;
                } while (grid.TryGetNextValue(out t, ref iterator));
            }
            return result;
        }
    }

    public partial struct GameplayActorJob
    {
        public Evolution Effects;
        float SpearScale => Effects.Has(Evolution.ArmyOfGiants) ? 1.5f : Effects.Has(Evolution.GiantSpear) ? 1.4f : 1;
        float SlashScale => (Effects.Has(Evolution.ArmyOfGiants) ? 1.5f : Effects.Has(Evolution.TitanBlood) ? 1.2f : 1)
            * (Effects.Has(Evolution.WideSlash) ? 1.4f : 1);

        void UpdateSkills(Entity entity, ref GameplayActor actor, ref CombatBody body)
        {
            actor.SkillTime = math.max(0, actor.SkillTime - DeltaTime);
            actor.SkillCooldown = math.max(0, actor.SkillCooldown - DeltaTime);
            if (actor.Kind == GameplayKind.Soldier)
            {
                bool giant = Effects.Has(Evolution.ArmyOfGiants);
                bool titan = actor.WarriorCombo != 0 && Effects.Has(Evolution.TitanBlood);
                actor.HasPhantoms = actor.LancerThrust != 0 && Effects.Has(Evolution.PhantomSpear);
                actor.AppearanceScale = giant ? 1.5f : titan ? 1.25f : actor.LancerThrust != 0 && Effects.Has(Evolution.GiantSpear) ? 1.2f : 1;
                if (giant || titan)
                {
                    if (actor.BaseHealth == 0) actor.BaseHealth = math.max(actor.MaxHealth, body.HealCapacity);
                    int maximum = (int)math.round(actor.BaseHealth * (giant ? 1.4f : 1.3f));
                    body.Health += math.max(0, maximum - body.HealCapacity);
                    actor.MaxHealth = body.HealCapacity = maximum;
                }
                if (actor.WarriorCombo != 0 && Effects.Has(Evolution.Berserker))
                {
                    if (body.Health >= actor.MaxHealth * .35f) actor.Enraged = 0;
                    else if (actor.Enraged == 0) { actor.SkillTime = 5; actor.Enraged = 1; }
                }
                if (actor.ChargeRemaining > 0)
                {
                    float step = math.min(actor.ChargeRemaining, 12 * DeltaTime);
                    body.Position = SwarmMath.MoveOnGrid(body.Position, actor.Facing * step, body.Radius, Origin, CellSize, Size, Walkable);
                    actor.ChargeRemaining -= step;
                }
            }
            if (actor.Kind == GameplayKind.Worker)
            {
                actor.HasGiantAxe = Effects.Has(Evolution.GiantAxe);
                actor.Rushing = Effects.Has(Evolution.AdrenalineRush) &&
                    EvolutionTargets.Nearest(Grid, body.Position, 3, default, out _).Entity != Entity.Null;
                if (Effects.Has(Evolution.BattleWorkers) && actor.SkillCooldown <= 0 &&
                    Targets.TryGetValue(actor.LastDamager, out var foe) && foe.Body.Faction == 1 &&
                    GameplayMath.DistanceToBody(body.Position, foe.Body) <= 1.35f)
                {
                    Damage.Enqueue(new DamageEvent { Source = entity, Target = foe.Entity, Amount = 8, KnockbackDistance = .7f });
                    actor.LastDamager = Entity.Null;
                    actor.SkillCooldown = 1;
                }
            }
            if (actor.Kind == GameplayKind.Tower && Effects.Has(Evolution.Overdrive) && actor.SkillCooldown <= 0)
            {
                EvolutionTargets.Nearest(Grid, body.Position, actor.Range, default, out int count);
                actor.SkillCooldown = count >= 9 ? 15 : .3f;
                if (count >= 9) actor.SkillTime = 5;
            }
            if (actor.Kind is GameplayKind.Archer or GameplayKind.Tower && Effects.Has(Evolution.EndlessBarrage))
                actor.BarrageClock = (actor.BarrageClock + DeltaTime) % 10;
            if (actor.Kind == GameplayKind.Monk && Effects.Has(Evolution.MagicNova) && actor.SkillCooldown <= 0 &&
                EvolutionTargets.Nearest(Grid, body.Position, 1.8f, default, out _).Entity != Entity.Null)
            {
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * math.PI / 4;
                    Shots.Enqueue(new ProjectileRequest { Owner = entity, Position = body.Position,
                        Aim = body.Position + 4 * new float2(math.cos(angle), math.sin(angle)), Speed = 8,
                        VisualId = MonkSpellVisuals.Bolt, Damage = math.max(1, actor.Damage / 2), MonkImpactRadius = .65f });
                }
                actor.SkillCooldown = 12;
            }
        }

        float AttackSpeed(GameplayActor actor)
        {
            float speed = 1 + .05f * actor.LegionStacks;
            if (actor.SkillTime > 0) speed += actor.Kind == GameplayKind.Tower ? .6f : .4f;
            if (actor.BarrageClock >= 8) speed += .6f;
            return speed;
        }

        void MultiTarget(ProjectileRequest shot, int total, float range, float2 origin, float ratio)
        {
            FixedList64Bytes<Entity> skip = default;
            skip.Add(shot.Target);
            shot.Damage = math.max(1, (int)math.round(shot.Damage * ratio));
            shot.Effects &= ~(ShotEffect.Gravity | ShotEffect.Collapse | ShotEffect.Lightning);
            for (int i = 1; i < total; i++)
            {
                var next = EvolutionTargets.Nearest(Grid, origin, range, skip, out _);
                if (next.Entity == Entity.Null) break;
                skip.Add(next.Entity);
                shot.Target = next.Entity;
                shot.Aim = next.Body.Position;
                Shots.Enqueue(shot);
            }
        }

        void Cast(ref GameplayActor actor, CombatBody body, ProjectileRequest bolt)
        {
            actor.Strikes++;
            if (Effects.Has(Evolution.ArcaneGiant))
            {
                bolt.VisualScale *= 1.8f;
                bolt.MonkImpactRadius = math.min(5, MonkSpellVisuals.ImpactRadiusOrDefault(bolt.MonkImpactRadius) * 1.4f);
            }
            if (Effects.Has(Evolution.ChainMagic)) bolt.Bounces = 2;
            if (Effects.Has(Evolution.GravityOrb) && actor.Strikes % 6 == 0)
            {
                bolt.Effects |= ShotEffect.Gravity;
                if (Effects.Has(Evolution.ArcaneCataclysm)) bolt.Effects |= ShotEffect.Collapse;
            }
            Shots.Enqueue(bolt);
            if (Effects.Has(Evolution.ArcaneSplit))
                MultiTarget(bolt, Effects.Has(Evolution.ArcaneCataclysm) ? 5 : 3, actor.Range, body.Position, .5f);
        }

        void Fire(ref GameplayActor actor, CombatBody body, ref ProjectileRequest shot)
        {
            actor.Strikes++;
            if (actor.Kind == GameplayKind.Tower)
            {
                if (Effects.Has(Evolution.GiantBallista))
                {
                    shot.VisualScale = math.max(1, shot.VisualScale) * 1.75f;
                    shot.Pierce = 3;
                    shot.Effects |= ShotEffect.Heavy;
                }
                if (Effects.Has(Evolution.FrostTower)) shot.Effects |= ShotEffect.Frost;
                if (Effects.Has(Evolution.ThunderTower) && actor.Strikes % 5 == 0) shot.Effects |= ShotEffect.Lightning;
                if (Effects.Has(Evolution.TwinTurret))
                    MultiTarget(shot, Effects.Has(Evolution.EndlessBarrage) ? 3 : 2, actor.Range, body.Position, 1);
            }
            else
            {
                if (Effects.Has(Evolution.PiercingArrow)) shot.Pierce = 3;
                if (Effects.Has(Evolution.Ricochet)) shot.Bounces = 1;
                if (Effects.Has(Evolution.TripleShot))
                {
                    var extra = shot;
                    extra.Target = Entity.Null;
                    extra.Damage = math.max(1, shot.Damage / 2);
                    int sides = Effects.Has(Evolution.EndlessBarrage) ? 2 : 1;
                    float2 dir = math.normalizesafe(shot.Aim - shot.Position);
                    for (int i = -sides; i <= sides; i++)
                    {
                        if (i == 0) continue;
                        extra.Aim = shot.Position + actor.Range * (dir * math.cos(i * .2f) + new float2(-dir.y, dir.x) * math.sin(i * .2f));
                        Shots.Enqueue(extra);
                    }
                }
                if (Effects.Has(Evolution.ExplosiveArrow) && actor.Strikes % 5 == 0) shot.Effects |= ShotEffect.Blast;
                if (Effects.Has(Evolution.ArrowRain) && actor.Strikes % 8 == 0)
                {
                    var cluster = FindMonkTarget(body, actor.Range, false, 1.4f);
                    if (cluster.Entity != Entity.Null)
                    for (int i = 0; i < 6; i++)
                    {
                        float2 aim = cluster.Body.Position + new float2(math.sin(i * 2.4f), math.cos(i * 2.4f)) * (.23f * i);
                        Shots.Enqueue(new ProjectileRequest { Owner = shot.Owner, Position = aim + new float2(.3f, 4 + i * .38f),
                            Aim = aim, VisualId = 2, Effects = ShotEffect.Rain, Speed = 9, Damage = math.max(1, shot.Damage / 2) });
                    }
                }
            }
            Shots.Enqueue(shot);
            shot.Effects &= ~(ShotEffect.Lightning | ShotEffect.Blast);
        }
    }
}
