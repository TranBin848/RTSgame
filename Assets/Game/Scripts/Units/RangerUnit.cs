using UnityEngine;
using System.Collections;
using RTS.DOTS;
public class RangerUnit : WarriorUnit
{
    static readonly int ArcherAttackState = Animator.StringToHash("Base Layer.ArcherAttack");
    static readonly int ArcherIdleState = Animator.StringToHash("Base Layer.ArcherIdle");
    [SerializeField] private Projectile m_ProjectilePrefab;
    public Projectile DotsProjectilePrefab => m_ProjectilePrefab;
    public Vector3 DotsProjectileSpawnPosition => GetProjectileSpawnPosition();
    [SerializeField] private Transform m_ProjectileSpawnPoint;
    [SerializeField] private bool m_MirrorSpawnPointWithFacing = true;
    [SerializeField] private bool m_FireByAnimationEvent = true;
    [SerializeField] private float m_FallbackShootDelay = 0.4f;
    private Unit m_PendingShotTarget;
    private int m_PendingShotDamage;
    private bool m_HasPendingShot;
    private Vector3 m_ProjectileSpawnLocalOffset;
    private bool m_HasProjectileSpawnOffset;
    private float m_DotsReleaseTime;
    private float m_DotsAttackClipLength;
    private bool m_DotsDrawingBow;

    internal float ConfigureDotsArrowTiming(float fallbackDelay)
    {
        m_DotsDrawingBow = false;
        m_DotsAttackClipLength = 0;
        if (m_Animator == null || m_Animator.runtimeAnimatorController == null ||
            !m_Animator.HasState(0, ArcherAttackState)) return fallbackDelay;

        foreach (var clip in m_Animator.runtimeAnimatorController.animationClips)
        {
            foreach (var animationEvent in clip.events)
            {
                if (animationEvent.functionName != nameof(FireArrowFromAnimationEvent) ||
                    animationEvent.time <= 0 || clip.length <= 0) continue;

                m_DotsReleaseTime = animationEvent.time;
                m_DotsAttackClipLength = clip.length;
                return m_DotsReleaseTime;
            }
        }
        return fallbackDelay;
    }

    internal bool ApplyDotsArrowTiming(in GameplayActor actor)
    {
        if (m_DotsAttackClipLength <= 0 || !m_Animator.isActiveAndEnabled) return false;

        bool attacking = actor.State == GameplayState.Attacking;
        bool drawing = attacking && actor.Windup >= 0;
        if (drawing || (attacking && m_DotsDrawingBow))
        {
            // The final windup tick creates the arrow. Sample the release pose on that same frame.
            float progress = drawing && actor.Delay > 0 ? 1 - Mathf.Clamp01(actor.Windup / actor.Delay) : 1;
            m_Animator.Play(ArcherAttackState, 0, progress * m_DotsReleaseTime / m_DotsAttackClipLength);
            m_Animator.Update(0);
        }
        else if (m_DotsDrawingBow && m_Animator.HasState(0, ArcherIdleState))
        {
            m_Animator.Play(ArcherIdleState, 0, 0);
            m_Animator.Update(0);
        }
        m_DotsDrawingBow = drawing;
        return true;
    }

    protected override void Start()
    {
        base.Start();
        CacheProjectileSpawnOffset();
    }

    protected override void OnAttackReady(Unit target)
    {
        m_PendingShotTarget = target;
        m_PendingShotDamage = m_AutoAttackDamage;
        m_HasPendingShot = true;
        PerformAttackAnimation();

        if (!m_FireByAnimationEvent)
        {
            StartCoroutine(ShootProjectile(m_FallbackShootDelay));
        }
    }

    public void FireArrowFromAnimationEvent()
    {
        if (IsDotsControlled) return;
        if (!m_FireByAnimationEvent)
        {
            return;
        }

        TryFirePendingShot();
    }

    private IEnumerator ShootProjectile(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (CurrentState == UnitState.Dead)
        {
            yield break;
        }

        TryFirePendingShot();
    }

    private void TryFirePendingShot()
    {
        if (!m_HasPendingShot)
        {
            return;
        }

        Unit target = m_PendingShotTarget;
        int damage = m_PendingShotDamage;
        m_HasPendingShot = false;
        m_PendingShotTarget = null;

        if (target != null && target.IsTargetable)
        {
            Vector3 spawnPosition = GetProjectileSpawnPosition();
            m_GameManager?.TrySpawnProjectile(m_ProjectilePrefab, this, target, damage, spawnPosition);
        }
    }

    private void CacheProjectileSpawnOffset()
    {
        if (m_ProjectileSpawnPoint == null)
        {
            return;
        }

        m_ProjectileSpawnLocalOffset = transform.InverseTransformPoint(m_ProjectileSpawnPoint.position);
        m_HasProjectileSpawnOffset = true;
    }

    private Vector3 GetProjectileSpawnPosition()
    {
        if (m_ProjectileSpawnPoint == null)
        {
            return transform.position;
        }

        if (!m_MirrorSpawnPointWithFacing || !m_HasProjectileSpawnOffset || m_SpriteRenderer == null)
        {
            return m_ProjectileSpawnPoint.position;
        }

        Vector3 localOffset = m_ProjectileSpawnLocalOffset;
        localOffset.x = Mathf.Abs(localOffset.x) * (m_SpriteRenderer.flipX ? -1f : 1f);
        return transform.TransformPoint(localOffset);
    }
}
