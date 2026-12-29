using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using Unity.Entities;
using RTS.DOTS;

public enum UnitState
{
    Idle, Moving, Attacking, Chopping, Mining, Building, Dead, Collecting
}
public enum UnitTask
{
    None, Build, Chop, Mine, Attack, ReturnResource, Collect
}
public enum DestinationSource
{
    CodeTriggered, PlayerClick
}
public abstract class Unit : MonoBehaviour, IPooledRuntimeObject
{
    [SerializeField] private ActionSO[] m_Actions;
    [SerializeField] private Sprite m_UnitIcon;
    [SerializeField] protected float m_ObjectDetectionRadius = 0.5f;
    [SerializeField] protected float m_UnitDetectionCheckRate = 0.5f;
    [SerializeField] protected float m_AttackRange = 1f;
    [SerializeField] protected float m_AutoAttackFrequency = 1.5f;
    [SerializeField] protected float m_AutoAttackDamageDelay = 0.5f;
    [SerializeField] protected int m_AutoAttackDamage = 10;
    [SerializeField] protected int m_Health = 100;
    [SerializeField] protected Color m_DamageFlashColor = new Color(1f, 0.27f, 0.25f, 1f);
    public bool isTargeted = false;
    protected GameManager m_GameManager;
    protected SwarmGameBridge m_Bridge;
    protected TilemapManager m_UnitMap;
    public bool IsSceneInitialized { get; private set; }
    public SwarmGameBridge SceneBridge => m_Bridge;

    public virtual void InitializeScene(GameManager game, TilemapManager map, SwarmGameBridge bridge)
    {
        if (game == null || map == null || game.gameObject.scene != gameObject.scene || map.gameObject.scene != gameObject.scene
            || (bridge != null && (!bridge.IsInitialized || bridge.gameObject != game.gameObject)))
            throw new System.ArgumentException("Unit requires dependencies from its owner scene.");
        if (IsSceneInitialized && (m_GameManager != game || m_UnitMap != map || m_Bridge != bridge))
            throw new System.InvalidOperationException("Unit already belongs to another scene context.");
        m_GameManager = game; m_UnitMap = map; m_Bridge = bridge; IsSceneInitialized = true;
        m_AIPawn?.Initialize(game, map);
        if (bridge != null && bridge.Fog != null)
            foreach (var affectable in GetComponentsInChildren<FogOfWarAffectable>(true)) affectable.Initialize(bridge.Fog);
    }

    internal void RegisterWithGame() => RegisterUnit(this);
    internal void UnregisterFromGame() => UnregisterUnit(this);
    internal void UnbindScene(SwarmGameBridge bridge)
    {
        if (m_Bridge != bridge) return;
        foreach (var affectable in GetComponentsInChildren<FogOfWarAffectable>(true)) affectable.Unbind();
        UnbindDots(); m_Bridge = null; m_GameManager = null; m_UnitMap = null;
        IsSceneInitialized = false; m_IsRegistered = false;
        m_AIPawn?.Unbind();
        if (this is WorkerUnit worker) worker.Inject(null, null, null);
    }
    protected Animator m_Animator;
    protected AIPawn m_AIPawn;
    protected SpriteRenderer m_SpriteRenderer;
    protected Color m_OriginalColor;
    protected Material m_OriginalMaterial;
    protected Material m_HighlightMaterial;
    protected CapsuleCollider2D m_Collider;
    protected float m_NextUnitDetectionTime = 0f;
    protected float m_NextAutoAttackTime;
    protected int m_CurrentHealth;
    private bool m_IsRegistered;
    protected UnitStance m_CurrentStance = UnitStance.Offensive;
    public UnitState CurrentState { get; protected set; } = UnitState.Idle;
    public UnitTask CurrentTask { get; protected set; } = UnitTask.None;
    public Unit Target { get; protected set; }
    public virtual bool IsPlayer => true;
    public virtual bool IsBuilding => false;
    public virtual bool IsSelectable => CurrentState != UnitState.Dead;
    public virtual bool IsTargetable => CurrentState != UnitState.Dead;
    public ActionSO[] Actions => m_Actions;
    public SpriteRenderer SpriteRenderer => m_SpriteRenderer;
    public bool hasTarget => Target != null;
    public int CurrentHealth => m_CurrentHealth;
    public int MaxHealth => m_Health;
    public int AttackDamage => m_AutoAttackDamage;
    public UnitStance CurrentStance => m_CurrentStance;
    public CapsuleCollider2D Collider => m_Collider;
    public Sprite UnitIcon => m_UnitIcon != null ? m_UnitIcon : (m_SpriteRenderer != null ? m_SpriteRenderer.sprite : null);
    public Entity DotsTarget { get; private set; }
    public Entity DotsEntity { get; private set; }
    public bool IsDotsControlled => DotsEntity != Entity.Null && m_Bridge != null;
    bool m_ApplyingDotsSnapshot;
    int m_DotsAttackSequence;
    float m_MoveTurnTime;
    public void BindDots(Entity entity)
    {
        if (!IsSceneInitialized || m_Bridge == null || !m_Bridge.Gameplay.EntityManager.Exists(entity))
            throw new System.InvalidOperationException("Inject scene dependencies before binding a Unit Entity.");
        m_AIPawn?.Stop();
        DotsEntity = entity;
        if (m_AIPawn != null) m_AIPawn.enabled = false;
    }
    float m_AppliedSize = 1;
    int m_PreUpgradeHealth;
    SpriteRenderer m_SkillEcho;

    void ApplyEvolutionVisuals(in GameplayActor actor)
    {
        if (actor.BaseHealth > 0)
        {
            m_PreUpgradeHealth = actor.BaseHealth;
            m_Health = actor.MaxHealth;
        }
        float size = Mathf.Max(1, actor.AppearanceScale);
        if (actor.HasGiantAxe && actor.State == GameplayState.Chopping) size = 1.15f;
        if (m_AppliedSize != size)
        {
            transform.localScale *= size / m_AppliedSize;
            m_AppliedSize = size;
        }
        bool rage = actor.LegionStacks == 5 || actor.Kind == GameplayKind.Soldier && actor.SkillTime > 0;
        bool active = rage || actor.Rushing || actor.Kind == GameplayKind.Tower && actor.SkillTime > 0;
        if (m_SkillEcho != null) m_SkillEcho.enabled = false;
        if (!active || m_SpriteRenderer == null || !m_SpriteRenderer.enabled || actor.State == GameplayState.Dead) return;
        if (m_SkillEcho == null)
        {
            m_SkillEcho = new GameObject("Research aura").AddComponent<SpriteRenderer>();
            m_SkillEcho.transform.SetParent(transform, false);
        }
        m_SkillEcho.enabled = true;
        m_SkillEcho.sprite = m_SpriteRenderer.sprite;
        m_SkillEcho.flipX = m_SpriteRenderer.flipX;
        m_SkillEcho.sortingLayerID = m_SpriteRenderer.sortingLayerID;
        m_SkillEcho.sortingOrder = m_SpriteRenderer.sortingOrder - 1;
        m_SkillEcho.color = rage ? new Color(1, .08f, .03f, .7f) : new Color(1, .79f, .23f, .55f);
        m_SkillEcho.transform.localScale = Vector3.one * (1.1f + .03f * Mathf.Sin(Time.time * 10));
        m_SkillEcho.transform.localPosition = actor.Rushing ? new Vector3(-actor.Facing.x * .2f, 0) : Vector3.zero;
    }

    public void UnbindDots()
    {
        DotsEntity = Entity.Null;
        if (m_PreUpgradeHealth > 0) m_Health = m_PreUpgradeHealth;
        m_PreUpgradeHealth = 0;
        transform.localScale /= m_AppliedSize;
        m_AppliedSize = 1;
        if (m_SkillEcho != null) m_SkillEcho.enabled = false;
    }
    public void HydratePresentation(GameplayActor actor, CombatBody body, Vector2 offset, int maxHealth)
    {
        ApplyEvolutionVisuals(actor);
        m_Health = maxHealth; m_CurrentHealth = Mathf.Max(0, Mathf.CeilToInt(body.Health));
        CurrentState = (UnitState)actor.State; CurrentTask = (UnitTask)actor.Task; m_DotsAttackSequence = actor.AttackSequence;
        DotsTarget = actor.Target; Target = m_Bridge.ViewFor(actor.Target);
        transform.position = new Vector3(body.Position.x - offset.x, body.Position.y - offset.y, transform.position.z);
        if (body.Health <= 0 && m_Collider != null && this is not SheepUnit) m_Collider.enabled = false;
        if (m_SpriteRenderer != null && Mathf.Abs(actor.Facing.x) > .001f) m_SpriteRenderer.flipX = actor.Facing.x < 0;
        if (body.Health > 0 && this is MonkUnit monk && actor.Windup >= 0) monk.PlayDotsCast(actor);
        if (body.Health > 0) return;
        CurrentState = UnitState.Dead;
        UnregisterFromGame();
        string corpse = actor.Kind switch
        {
            GameplayKind.Sheep => "SheepDead",
            GameplayKind.Worker => "PawnDead",
            GameplayKind.Soldier => "WarriorDead",
            GameplayKind.Archer => "ArcherDead",
            GameplayKind.Monk => "MonkDead",
            _ => null
        };
        if (corpse != null && m_Animator != null && m_Animator.HasState(0, Animator.StringToHash("Base Layer." + corpse)))
        {
            m_Animator.Play("Base Layer." + corpse, 0, 1f);
            m_Animator.Update(0f);
        }
    }
    public void ApplyDotsSnapshot(GameplayActor actor, CombatBody body, Vector2 offset)
    {
        m_ApplyingDotsSnapshot = true;
        ApplyEvolutionVisuals(actor);
        transform.position = new Vector3(body.Position.x - offset.x, body.Position.y - offset.y, transform.position.z);
        int previousHealth = m_CurrentHealth;
        m_CurrentHealth = Mathf.Max(0, Mathf.CeilToInt(body.Health));
        // Death unregisters the unit from the scene services used by the damage popup.
        if (m_CurrentHealth < previousHealth) OnDamageReceived(previousHealth - m_CurrentHealth);
        CrownAudio.Actor(this, actor, m_CurrentHealth < previousHealth, body.Health <= 0, actor.AttackSequence != m_DotsAttackSequence);
        if (body.Health <= 0 && CurrentState != UnitState.Dead)
        {
            if (m_Collider != null && this is not SheepUnit) m_Collider.enabled = false;
            Die();
        }
        else if (CurrentState != UnitState.Dead)
        {
            CurrentState = (UnitState)actor.State; CurrentTask = (UnitTask)actor.Task;
            DotsTarget = actor.Target;
            Target = m_Bridge.ViewFor(actor.Target);
            if (m_SpriteRenderer != null)
            {
                if (actor.State == GameplayState.Moving && actor.WalkSpeed >= SwarmMath.WalkAnimationMinSpeed)
                    m_SpriteRenderer.flipX = SwarmMath.MovementFacing(m_SpriteRenderer.flipX ? -1 : 1,
                        actor.Facing.x, Time.deltaTime, ref m_MoveTurnTime) < 0;
                else
                {
                    m_MoveTurnTime = 0;
                    if ((actor.RangedBackdash > 0 || actor.State != GameplayState.Idle && actor.State != GameplayState.Moving) && Mathf.Abs(actor.Facing.x) > .001f)
                        m_SpriteRenderer.flipX = actor.Facing.x < 0;
                }
            }
            if (m_Animator != null)
            {
                m_Animator.SetFloat("Speed", actor.RangedBackdash > 0 ? 1 :
                    actor.WalkSpeed >= SwarmMath.WalkAnimationMinSpeed ? Mathf.Clamp01(actor.WalkSpeed) : 0);
                bool syncedArrow = actor.Kind == GameplayKind.Archer && this is RangerUnit archer && archer.ApplyDotsArrowTiming(actor);
                bool syncedCombo = this is WarriorUnit warrior && warrior.ApplyDotsComboTiming(actor);
                bool syncedThrust = actor.LancerThrust != 0 && this is LancerUnit;
                if (syncedThrust && this is LancerUnit lancer) lancer.ApplyThrust(actor, body);
                if (!syncedArrow && !syncedCombo && !syncedThrust && actor.Kind != GameplayKind.Sheep && actor.Kind != GameplayKind.Worker && actor.AttackSequence != m_DotsAttackSequence)
                {
                    if (this is MonkUnit monk) monk.PlayDotsCast(actor);
                    else PlayAttackTrigger(new Vector2(actor.Facing.x, actor.Facing.y));
                }
            }
            m_DotsAttackSequence = actor.AttackSequence;
            if (this is WorkerUnit worker) worker.ApplyDotsWorkerPresentation();
            if (this is SheepUnit sheep) sheep.ApplyDotsGrazing(actor.Grazing != 0);
        }
        if (m_CurrentHealth < previousHealth && m_SpriteRenderer != null)
        {
            if (ShouldFlashOnDamage())
            {
                if (m_FlashCoroutine != null) StopCoroutine(m_FlashCoroutine);
                m_FlashCoroutine = StartCoroutine(FlashEffect(m_DamageFlashColor, 0.2f));
            }
        }
        m_ApplyingDotsSnapshot = false;
    }
    private float m_DotsCooldown;
    private float m_DotsWindup = -1;
    public bool HasDotsTarget => DotsTarget != Entity.Null;

    public EnemySpawnSettings GetDotsSettings()
    {
        var pawn = GetComponent<AIPawn>();
        var collider = GetComponent<CapsuleCollider2D>();
        var projectile = this is EnemyRangerUnit ranged ? ranged.DotsProjectilePrefab : null;
        return new EnemySpawnSettings
        {
            Speed = pawn != null ? pawn.Speed : 2,
            Radius = collider != null ? Mathf.Max(0.15f, collider.size.x * transform.lossyScale.x * 0.5f) : 0.25f,
            Health = m_Health, AttackRange = m_AttackRange, DetectionRange = m_ObjectDetectionRadius,
            AttackInterval = m_AutoAttackFrequency, AttackDelay = m_AutoAttackDamageDelay,
            Damage = m_AutoAttackDamage, Ranged = this is EnemyRangerUnit, VisualScale = Mathf.Abs(transform.lossyScale.x),
            Projectile = projectile != null ? SwarmGameBridge.ProjectileSettings(projectile) : EnemySpawnSettings.Default.Projectile
        };
    }
    public void SetDotsTarget(Entity entity)
    {
        if (IsDotsControlled) { m_Bridge.Gameplay.Attack(DotsEntity, entity); return; }
        if (this is not WarriorUnit && this is not TowerUnit) return;
        Target = null; DotsTarget = entity; m_DotsWindup = -1;
        SetTask(UnitTask.Attack);
        if (this is HumanoidUnit && m_Bridge != null && m_Bridge.TryGetEnemy(entity, out var position, out _)) MoveTo(position);
    }
    protected void ClearDotsTarget() { DotsTarget = Entity.Null; m_DotsWindup = -1; }
    protected bool UpdateDotsCombat(bool acquire, bool chase)
    {
        var bridge = m_Bridge;
        if (bridge == null || CurrentState == UnitState.Dead) return false;
        m_DotsCooldown = Mathf.Max(0, m_DotsCooldown - Time.deltaTime);
        if (DotsTarget == Entity.Null && acquire && Target == null && Time.time >= m_NextUnitDetectionTime)
        {
            if (bridge.TryFindEnemy(transform.position, m_ObjectDetectionRadius, out var enemy)) DotsTarget = enemy;
            // Preserve the legacy detector's opportunity to find a GameObject when ECS has no target.
            if (DotsTarget != Entity.Null) m_NextUnitDetectionTime = Time.time + m_UnitDetectionCheckRate;
        }
        if (DotsTarget == Entity.Null) return false;
        if (!bridge.TryGetEnemy(DotsTarget, out var position, out float radius))
        { ClearDotsTarget(); SetTask(UnitTask.None); SetState(UnitState.Idle); return false; }
        bool inRange = Vector2.Distance(transform.position, position) - radius <= m_AttackRange;
        if (m_DotsWindup >= 0)
        {
            m_DotsWindup -= Time.deltaTime;
            if (m_DotsWindup <= 0)
            {
                m_DotsWindup = -1;
                if (inRange)
                {
                    if (this is RangerUnit archer) bridge.Fire(this, DotsTarget, m_AutoAttackDamage, archer.DotsProjectileSpawnPosition, archer.DotsProjectilePrefab);
                    else if (this is TowerUnit tower) bridge.Fire(this, DotsTarget, m_AutoAttackDamage, transform.position, tower.DotsProjectilePrefab);
                    else bridge.Simulation.QueueDamage(DotsTarget, m_AutoAttackDamage, bridge.ProxyFor(this));
                }
            }
        }
        if (inRange)
        {
            StopMovement();
            if (CurrentState != UnitState.Attacking) SetState(UnitState.Attacking);
            SetTask(UnitTask.Attack);
            if (m_DotsCooldown <= 0 && m_DotsWindup < 0)
            {
                m_DotsCooldown = m_AutoAttackFrequency; m_DotsWindup = m_AutoAttackDamageDelay;
                if (m_SpriteRenderer != null) m_SpriteRenderer.flipX = position.x < transform.position.x;
                if (m_Animator != null) PlayAttackTrigger(position - transform.position);
            }
        }
        else if (chase && this is HumanoidUnit) { MoveTo(position); SetState(UnitState.Moving); }
        else { ClearDotsTarget(); SetState(UnitState.Idle); }
        return true;
    }

    protected void Awake()
    {
        if (TryGetComponent<Animator>(out var animator))
        {
            m_Animator = animator;
        }
        if (TryGetComponent<AIPawn>(out var aiPawn))
        {
            m_AIPawn = aiPawn;
            m_AIPawn.OnNewPositionSelected += TurnToPosition;
            m_AIPawn.OnDestinationReached += OnDestinationReached;
        }
        if (TryGetComponent<SpriteRenderer>(out var spriteRenderer))
        {
            m_SpriteRenderer = spriteRenderer;
            m_OriginalColor = m_SpriteRenderer.color;
        }
        if (TryGetComponent<CapsuleCollider2D>(out var collider))
        {
            m_Collider = collider;
        }
        if (m_SpriteRenderer != null)
        {
            m_OriginalMaterial = m_SpriteRenderer.material;
        }
        m_HighlightMaterial = Resources.Load<Material>("Materials/Outline");
        m_CurrentHealth = m_Health;
    }
    protected virtual void Start()
    {
    }
    protected virtual void OnDestroy()
    {
        var bridge = m_Bridge;
        UnregisterUnit(this);
        bridge?.Unregister(this);
        if (m_AIPawn != null)
        {
            m_AIPawn.OnNewPositionSelected -= TurnToPosition;
            m_AIPawn.OnDestinationReached -= OnDestinationReached;
        }
    }

    public void SetTask(UnitTask task)
    {
        if (IsDotsControlled && !m_ApplyingDotsSnapshot)
        {
            var em = m_Bridge.Gameplay.EntityManager;
            var actor = em.GetComponentData<GameplayActor>(DotsEntity); actor.Task = (GameplayTask)task; em.SetComponentData(DotsEntity, actor); return;
        }
        OnSetTask(CurrentTask, task);
    }
    public void SetState(UnitState state)
    {
        if (IsDotsControlled && !m_ApplyingDotsSnapshot) return;
        OnSetState(CurrentState, state);
    }
    public void SetTarget(Unit target)
    {
        if (IsDotsControlled && !m_ApplyingDotsSnapshot)
        { m_Bridge.Gameplay.Attack(DotsEntity, m_Bridge.ProxyFor(target)); return; }
        ClearDotsTarget();
        Target = target;
    }
    public virtual void SetStance(UnitStanceActionSO stance)
    {
        m_CurrentStance = stance.UnitStance;
        if (IsDotsControlled) m_Bridge.Gameplay.SetStance(DotsEntity, m_CurrentStance == UnitStance.Offensive);
    }
    public void MoveTo(Vector3 destination, DestinationSource source = DestinationSource.CodeTriggered)
    {
        if (IsDotsControlled && !m_ApplyingDotsSnapshot)
        { m_Bridge.MoveActor(this, destination, source == DestinationSource.PlayerClick); return; }
        if (m_AIPawn != null)
        {
            m_AIPawn.SetDestination(destination);
        }
        OnSetDestination(source);
    }
    public void Select()
    {
        HighLight();
        isTargeted = true;
    }
    public void Deselect()
    {
        UnHighlight();
        isTargeted = false;
    }
    public void StopMovement()
    {
        m_AIPawn?.Stop();
    }
    public Vector3 GetTopPosition()
    {
        return transform.position + Vector3.up * m_Collider.size.y / 2;
    }
    protected virtual void OnSetDestination(DestinationSource source)
    {

    }
    protected virtual void OnSetTask(UnitTask oldTask, UnitTask newTask)
    {
        CurrentTask = newTask;
    }
    protected virtual void OnSetState(UnitState oldState, UnitState newState)
    {
        CurrentState = newState;
    }
    protected virtual void RegisterUnit(Unit unit)
    {
        if (!IsSceneInitialized) return;
        if (m_IsRegistered)
        {
            return;
        }

        m_GameManager.RegisterUnit(unit);
        m_IsRegistered = true;
    }
    protected virtual void UnregisterUnit(Unit unit)
    {
        if (!m_IsRegistered)
        {
            return;
        }

        m_IsRegistered = false;
        m_GameManager?.UnregisterUnit(unit);
    }
    protected virtual bool TryFindClosetFoe(out Unit foe)
    {
        if (Time.time >= m_NextUnitDetectionTime)
        {
            m_NextUnitDetectionTime = Time.time + m_UnitDetectionCheckRate;
            foe = m_GameManager.FindClosetUnit(transform.position, m_ObjectDetectionRadius, !IsPlayer);
            //Debug.Log($"Found closet foe: {foe?.name ?? "None"}");
            return foe != null;
        }
        else
        {
            foe = null;
            return false;
        }
    }
    protected virtual void OnAttackReady(Unit target)
    {
        PerformAttackAnimation();
        StartCoroutine(DelayDamage(m_AutoAttackDamageDelay, m_AutoAttackDamage, Target));
    }
    protected virtual bool TryAttackCurrentTarget()
    {
        if (Target == null || !Target.IsTargetable)
        {
            SetTarget(null);
            return false;
        }
        if (Time.time >= m_NextAutoAttackTime)
        {
            m_NextAutoAttackTime = Time.time + m_AutoAttackFrequency;
            OnAttackReady(Target);
            return true;
        }

        //Debug.Log("Attack is on CD");
        return false;
    }
    protected virtual void PerformAttackAnimation()
    {

    }
    protected virtual void PlayAttackTrigger(Vector2 facing)
    {
        m_Animator.SetTrigger("Attack");
    }
    protected virtual void RunDeadEffect()
    {

    }
    protected virtual void Die()
    {
        SetState(UnitState.Dead);

        if (m_AIPawn != null)
        {
            StopMovement();
        }
        RunDeadEffect();
        UnregisterUnit(this);
    }

    public virtual void OnSpawnedFromPool(bool isReused)
    {
        ResetRuntimeState();
    }

    public virtual void OnReturnedToPool()
    {
        StopMovement();
        var bridge = m_Bridge;
        UnregisterUnit(this);
        bridge?.Unregister(this);
        if (IsSceneInitialized) UnbindScene(bridge);
        SetTarget(null);
        CurrentTask = UnitTask.None;
        CurrentState = UnitState.Idle;

        if (m_FlashCoroutine != null)
        {
            StopCoroutine(m_FlashCoroutine);
            m_FlashCoroutine = null;
        }

        if (m_SpriteRenderer != null)
        {
            m_SpriteRenderer.color = m_OriginalColor;
            m_SpriteRenderer.enabled = true;
        }

        if (m_Collider != null)
        {
            m_Collider.enabled = true;
        }
    }

    public void DespawnToPool()
    {
        UnregisterUnit(this);
        gameObject.SetActive(false);
        RuntimeObjectPool.Release(gameObject);
    }

    protected virtual void ResetRuntimeState()
    {
        ClearDotsTarget();
        CurrentState = UnitState.Idle;
        CurrentTask = UnitTask.None;
        Target = null;
        m_CurrentHealth = m_Health;
        m_NextAutoAttackTime = 0f;
        isTargeted = false;

        if (m_SpriteRenderer != null)
        {
            m_SpriteRenderer.enabled = true;
            Color restoredColor = m_OriginalColor;
            restoredColor.a = m_SpriteRenderer.color.a;
            m_SpriteRenderer.color = restoredColor;
        }

        if (m_Collider != null)
        {
            m_Collider.enabled = true;
        }
    }
    private Coroutine m_FlashCoroutine;
    bool ShouldFlashOnDamage()
    {
        if (this is TownHall && m_SpriteRenderer != null && m_SpriteRenderer.sharedMaterial != null &&
            m_SpriteRenderer.sharedMaterial.HasProperty("_FlashAmount")) return false;
        return this is not SheepUnit || !TryGetComponent<SpriteHitFlash>(out var flash) || !flash.PlayedRecently;
    }
    public virtual void TakeDamage(int dmg, Unit damager)
    {
        if (IsDotsControlled && !m_ApplyingDotsSnapshot)
        { m_Bridge.Simulation.QueueDamage(DotsEntity, dmg, m_Bridge.ProxyFor(damager)); return; }
        if (!gameObject.activeInHierarchy || !IsTargetable)
        {
            return;
        }
        m_CurrentHealth -= dmg;

        if (!hasTarget)
        {
            SetTarget(damager);
        }

        if (dmg > 0) OnDamageReceived(dmg);

        if (m_FlashCoroutine != null)
        {
            StopCoroutine(m_FlashCoroutine);
            m_FlashCoroutine = null;
            Color resetColor = m_OriginalColor;
            resetColor.a = m_SpriteRenderer.color.a;
            m_SpriteRenderer.color = resetColor;
        }
        if (ShouldFlashOnDamage()) m_FlashCoroutine = StartCoroutine(FlashEffect(m_DamageFlashColor, 0.2f));

        if (m_CurrentHealth <= 0)
        {
            Die();
        }
    }

    protected virtual void OnDamageReceived(int damage)
    {
        if (!GameFlowMenu.DamageNumbers) return;
        m_GameManager?.ShowAmountPopup(damage, Color.red, GetTopPosition(), transform.position, this, sizeScale: 0.85f);
    }

    private IEnumerator FlashEffect(Color color, float duration)
    {
        color.a = m_SpriteRenderer.color.a;
        m_SpriteRenderer.color = color;
        yield return new WaitForSeconds(duration);

        Color finalColor = m_OriginalColor;
        finalColor.a = m_SpriteRenderer.color.a;
        m_SpriteRenderer.color = finalColor;
        m_FlashCoroutine = null;
    }

    protected IEnumerator DelayDamage(float delay, int damage, Unit target)
    {
        yield return new WaitForSeconds(delay);
        if (target != null)
        {
            if (target.CurrentState == UnitState.Dead)
            {
                SetTarget(null);
            }
            else
            {
                target.TakeDamage(damage, this);
            }
        }
    }

    protected bool IsTargetInRange(Unit target)
    {
        if (target == null || !target.IsTargetable || target.Collider == null)
        {
            return false;
        }

        var targetCollider = target.Collider;
        var targetClosetPoint = targetCollider.ClosestPoint(transform.position);

        return Vector3.Distance(targetClosetPoint, transform.position) <= m_AttackRange;
    }
    protected Collider2D[] RunProximityObjectDetection()
    {
        return Physics2D.OverlapCircleAll(transform.position, m_ObjectDetectionRadius);
    }
    void TurnToPosition(Vector3 position)
    {
        var direction = (position - transform.position).normalized;
        if (Mathf.Abs(direction.x) < .18f)
        {
            return;
        }

        m_SpriteRenderer.flipX = direction.x < 0;
    }
    protected virtual void OnDestinationReached()
    {
        // This can be overridden by child classes to implement behavior when reaching destination
    }
    void HighLight()
    {
        if (m_SpriteRenderer != null && m_HighlightMaterial != null)
        {
            m_SpriteRenderer.material = m_HighlightMaterial;
        }
    }
    void UnHighlight()
    {
        if (m_SpriteRenderer != null && m_OriginalMaterial != null)
        {
            m_SpriteRenderer.material = m_OriginalMaterial;
        }
    }
    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, m_ObjectDetectionRadius);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, m_AttackRange);
    }
}
