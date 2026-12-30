using System.Collections.Generic;
using UnityEngine;
using RTS.DOTS;
using Unity.Entities;

public class WorkerUnit : HumanoidUnit
{
    [SerializeField] private WorkerUnitDefinition m_Definition;
    [SerializeField] private string m_AttackAnimatorBool = "isAttacking";

    private readonly Dictionary<ResourceType, int> m_CarriedResources = new();

    private IResourceNodeLocator m_ResourceNodeLocator;
    private IResourceDepotLocator m_ResourceDepotLocator;
    private IPlayerResourceWallet m_ResourceWallet;
    private IResourceNode m_AssignedResourceNode;
    private IResourceDepot m_AssignedDepot;
    private WorkerUnitDefinition.GatheringProfile m_ActiveProfile;
    private bool m_HasActiveProfile;
    private TownHall m_ShelterTownHall;
    private bool m_IsReturningToShelter;
    private bool m_IsSheltered;
    private bool m_WasDotsReturning, m_DotsEntering;
    private Vector3 m_LastVisiblePosition, m_EntryPosition;
    private float m_EntryElapsed;

    public bool IsHoldingResource => TryGetCurrentCarryType(out _);
    public bool IsIdleWorker => IsDotsControlled && m_Bridge.Gameplay.TryGetWorker(DotsEntity, out var dotsWorker)
        ? CurrentState != UnitState.Dead && dotsWorker.Phase == WorkPhase.None && dotsWorker.Carried == 0 && CurrentState != UnitState.Moving
        : CurrentState != UnitState.Dead
        && CurrentTask == UnitTask.None
        && !hasTarget
        && !IsHoldingResource
        && !m_IsSheltered
        && !m_IsReturningToShelter;
    public bool IsSheltered => IsDotsControlled && m_Bridge.Gameplay.TryGetWorker(DotsEntity, out var worker) ? worker.Phase == WorkPhase.Sheltered : m_IsSheltered;
    public override bool IsSelectable => base.IsSelectable && !IsSheltered;
    public override bool IsTargetable => base.IsTargetable && !IsSheltered;

    public GatheringProfileData[] GetDotsGatheringProfiles()
    {
        var profiles = new List<GatheringProfileData>();
        if (m_Definition == null) { Debug.LogError($"Worker '{name}' has no gathering definition.", this); return profiles.ToArray(); }
        for (int type = 0; type < 3; type++)
            if (m_Definition.TryGetProfile((ResourceType)type, out var p))
                profiles.Add(new GatheringProfileData { ResourceType = type, Amount = p.ResourcePerTick, Capacity = p.CarryCapacity,
                    TickTime = p.GatherTickTime, State = (GameplayState)p.GatherState, Task = (GameplayTask)p.GatherTask });
        return profiles.ToArray();
    }
    public void ApplyDotsWorkerPresentation()
    {
        if (!m_Bridge.Gameplay.TryGetWorker(DotsEntity, out var worker)) return;
        bool hidden = worker.Phase == WorkPhase.Sheltered;
        if (hidden && m_WasDotsReturning)
        {
            m_EntryPosition = m_LastVisiblePosition;
            m_EntryElapsed = 0;
            m_DotsEntering = true;
        }
        m_WasDotsReturning = worker.Phase == WorkPhase.ReturningToShelter;
        if (!hidden)
        {
            m_LastVisiblePosition = transform.position;
            m_DotsEntering = false;
        }
        if (m_DotsEntering)
        {
            m_EntryElapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(m_EntryElapsed / .20f);
            if (progress < 1)
                transform.position = Vector3.Lerp(m_EntryPosition, transform.position, .64f * progress);
            else
            {
                m_DotsEntering = false;
                m_ShelterTownHall?.PlayShelterEntry();
            }
        }
        m_SpriteRenderer.enabled = !hidden || m_DotsEntering;
        m_Collider.enabled = !hidden;
        m_Animator.SetBool("isBuilding", CurrentState == UnitState.Building);
        SetAttackAnimationActive(CurrentState == UnitState.Attacking);
        for (int type = 0; type < 3; type++)
            if (m_Definition != null && m_Definition.TryGetProfile((ResourceType)type, out var p) && !string.IsNullOrEmpty(p.GatherAnimationBool))
            {
                bool gathering = worker.ResourceType == type
                    && worker.Phase == WorkPhase.Gathering && CurrentState == p.GatherState;
                bool attackingTarget = CurrentState == UnitState.Attacking && p.GatherAnimationBool == m_AttackAnimatorBool;
                m_Animator.SetBool(p.GatherAnimationBool, gathering || attackingTarget);
            }
        float carry = 0;
        if (worker.Carried > 0 && m_Definition != null && m_Definition.TryGetProfile((ResourceType)worker.ResourceType, out var profile)) carry = profile.CarryAnimatorValue;
        m_Animator.SetFloat("CarryType", carry);
    }

    public void Inject(
        IResourceNodeLocator resourceNodeLocator,
        IResourceDepotLocator resourceDepotLocator,
        IPlayerResourceWallet resourceWallet)
    {
        m_ResourceNodeLocator = resourceNodeLocator;
        m_ResourceDepotLocator = resourceDepotLocator;
        m_ResourceWallet = resourceWallet;
    }

    public override void OnReturnedToPool()
    {
        if (IsSceneInitialized) CancelActiveWork();
        m_CarriedResources.Clear(); m_AssignedResourceNode = null; m_AssignedDepot = null;
        m_ActiveProfile = default; m_HasActiveProfile = false;
        m_ShelterTownHall = null; m_IsReturningToShelter = false; m_IsSheltered = false;
        m_WasDotsReturning = m_DotsEntering = false;
        m_ResumeResource = m_ResumeConstruction = Entity.Null;
        base.OnReturnedToPool();
    }

    protected override void UpdateBehaviour()
    {
        if (m_IsSheltered)
        {
            return;
        }

        if (!HasGatheringDefinition())
        {
            return;
        }

        if (CurrentTask == UnitTask.Build && hasTarget)
        {
            CheckForConstruction();
        }
        else if (IsInResourceCombat(out var resourceUnit))
        {
            HandleResourceCombat(resourceUnit);
        }
        else if (IsAssignedToResourceNode() && GetCarriedAmount(m_ActiveProfile.ResourceType) < m_ActiveProfile.CarryCapacity)
        {
            HandleGatheringTask();
        }
        else if (CurrentTask == UnitTask.ReturnResource && m_AssignedDepot != null && IsHoldingResource)
        {
            HandleDepositTask();
        }

        if (m_HasActiveProfile && CurrentState == m_ActiveProfile.GatherState && GetCarriedAmount(m_ActiveProfile.ResourceType) < m_ActiveProfile.CarryCapacity)
        {
            SetGatherAnimationActive(true);
        }

        HandleResourcePlay();
    }

    protected override void OnSetDestination(DestinationSource source)
    {
        SetState(UnitState.Moving);
        SetAttackAnimationActive(false);
        if (source == DestinationSource.PlayerClick)
        {
            CancelActiveWork();
        }
    }

    protected override void Die()
    {
        ReleaseAssignedResourceNode();
        base.Die();
    }

    protected override void PerformAttackAnimation()
    {
        if (Target == null)
        {
            return;
        }

        Vector3 direction = (Target.transform.position - transform.position).normalized;
        m_SpriteRenderer.flipX = direction.x < 0;
    }

    public void OnBuildingFinished()
    {
        if (IsDotsControlled) return;
        CancelActiveWork();
    }

    public void SetWoodStorage(StructureUnit storage)
    {
        if (IsDotsControlled) { m_Bridge.Gameplay.SetDepot(DotsEntity, m_Bridge.ProxyFor(storage)); return; }
        m_AssignedDepot = storage;
    }

    public void SendToBuild(StructureUnit structure)
    {
        if (IsDotsControlled) { m_Bridge.Gameplay.AssignConstruction(DotsEntity, m_Bridge.ProxyFor(structure)); return; }
        CancelActiveWork();
        MoveTo(structure.transform.position);
        SetTarget(structure);
        SetTask(UnitTask.Build);
    }

    Entity m_ResumeResource, m_ResumeConstruction;
    public Entity SaveResumeResource => m_ResumeResource;
    public Entity SaveResumeConstruction => m_ResumeConstruction;
    internal void RestoreSuspendedWork(TownHall shelter, Entity resource, Entity construction)
    {
        m_ShelterTownHall = shelter;
        m_ResumeResource = resource;
        m_ResumeConstruction = construction;
    }
    public bool IsReturningToShelter => IsDotsControlled && m_Bridge.Gameplay.TryGetWorker(DotsEntity, out var worker)
        ? worker.Phase == WorkPhase.ReturningToShelter : m_IsReturningToShelter;
    public GroupCommandResult TryRecallNearestShelter()
    {
        if (!IsDotsControlled) return GroupCommandResult.InvalidActor;
        StructureUnit best = null;
        float nearest = float.MaxValue;
        foreach (var building in m_GameManager.GetPlayerStructures())
        {
            if (building == null || !building.IsDotsControlled) continue;
            var status = m_Bridge.Gameplay.CanRecallWorker(DotsEntity, building.DotsEntity, out float distance);
            if (status == GroupCommandResult.AlreadyReturning) return status;
            if (status != GroupCommandResult.Accepted || distance >= nearest) continue;
            nearest = distance;
            best = building;
        }
        return TryRecallToShelter(best);
    }

    GroupCommandResult TryRecallToShelter(StructureUnit townHall)
    {
        if (!IsDotsControlled || townHall == null || !townHall.IsDotsControlled) return GroupCommandResult.InvalidTarget;
        var result = m_Bridge.Gameplay.CanRecallWorker(DotsEntity, townHall.DotsEntity);
        if (result != GroupCommandResult.Accepted) return result;
        m_Bridge.Gameplay.TryGetWorker(DotsEntity, out var worker);
        if (worker.Phase != WorkPhase.ReturningToShelter && worker.Phase != WorkPhase.Sheltered)
        { m_ResumeResource = worker.Node; m_ResumeConstruction = worker.Structure; }
        m_ShelterTownHall = townHall as TownHall;
        m_Bridge.Gameplay.Shelter(DotsEntity, townHall.DotsEntity);
        return GroupCommandResult.Accepted;
    }

    internal bool TryShelterNewRecruit(TownHall hall)
    {
        m_ShelterTownHall = hall;
        if (!IsDotsControlled)
        {
            EnterShelter();
            return true;
        }
        if (!m_Bridge.Gameplay.ShelterNewWorker(DotsEntity, hall.DotsEntity)) return false;
        ApplyDotsWorkerPresentation();
        return true;
    }

    public void ReturnToTownHall(TownHall townHall)
    {
        if (IsDotsControlled)
        { TryRecallToShelter(townHall); return; }
        if (townHall == null)
        {
            CancelActiveWork();
            return;
        }

        CancelActiveWork();
        ShowFromShelter();
        m_ShelterTownHall = townHall;
        m_IsReturningToShelter = true;
        Vector3 destination = townHall.Collider != null
            ? townHall.Collider.ClosestPoint(transform.position)
            : townHall.transform.position;
        MoveTo(destination);
    }

    public void LeaveTownHallAtDaybreak()
    {
        if (IsDotsControlled)
        {
            if (!m_Bridge.Gameplay.TryGetActor(DotsEntity, out _, out var self) || self.Health <= 0 || !m_Bridge.Gameplay.TryGetWorker(DotsEntity, out var worker)
                || (worker.Phase != WorkPhase.Sheltered && worker.Phase != WorkPhase.ReturningToShelter)) return;
            if (worker.Phase == WorkPhase.Sheltered && m_ShelterTownHall != null)
            {
                var exit = m_ShelterTownHall.ChooseDoorDestination(this, m_ShelterTownHall.GetSpawnExitDestination());
                m_Bridge.Gameplay.LeaveShelter(DotsEntity, (Vector2)m_ShelterTownHall.GetSpawnOrigin(), (Vector2)exit);
            }
            else m_Bridge.Gameplay.CancelWork(DotsEntity);
            if (m_ResumeConstruction != Entity.Null && m_Bridge.Gameplay.TryGetActor(m_ResumeConstruction, out _, out var buildBody) && buildBody.Health > 0
                && m_Bridge.Gameplay.EntityManager.HasComponent<GameplayConstruction>(m_ResumeConstruction)
                && m_Bridge.Gameplay.EntityManager.GetComponentData<GameplayConstruction>(m_ResumeConstruction).Active != 0)
                m_Bridge.Gameplay.AssignConstruction(DotsEntity, m_ResumeConstruction);
            else if (m_ResumeResource != Entity.Null) m_Bridge.Gameplay.AssignResource(DotsEntity, m_ResumeResource);
            m_ResumeResource = m_ResumeConstruction = Entity.Null;
            return;
        }
        if (m_ShelterTownHall == null)
        {
            return;
        }

        ShowFromShelter();
        m_IsReturningToShelter = false;
        transform.position = m_ShelterTownHall.GetSpawnOrigin();
        MoveTo(m_ShelterTownHall.ChooseDoorDestination(this, m_ShelterTownHall.GetSpawnExitDestination()));
    }

    public bool TryAssignResourceNode(IResourceNode resourceNode)
    {
        if (IsDotsControlled) return m_Bridge.AssignResource(this, resourceNode);
        if (resourceNode == null || !HasGatheringDefinition())
        {
            return false;
        }

        if (ReferenceEquals(m_AssignedResourceNode, resourceNode))
        {
            return true;
        }

        if (!m_Definition.TryGetProfile(resourceNode.ResourceType, out var profile))
        {
            return false;
        }

        if (!resourceNode.TryClaim())
        {
            return false;
        }

        CancelActiveWork();

        m_AssignedResourceNode = resourceNode;
        m_ActiveProfile = profile;
        m_HasActiveProfile = true;
        m_AssignedDepot = null;

        if (resourceNode is Unit resourceUnit && resourceUnit.CurrentState != UnitState.Dead)
        {
            SetTarget(resourceUnit);
            SetTask(UnitTask.Attack);
            MoveTo(resourceUnit.transform.position);
        }
        else
        {
            Vector3 gatherPoint = resourceNode.GetInteractionPoint(transform.position);
            Debug.Log($"Worker '{name}' assigned to gather. gatherPoint={gatherPoint}, interactionRadius={resourceNode.InteractionRadius}, resourceNode={resourceNode}");
            MoveTo(gatherPoint);
            SetTask(profile.GatherTask);
        }

        return true;
    }

    void HandleGatheringTask()
    {
        if (CurrentState == UnitState.Moving)
        {
            return;
        }

        Vector3 interactionPoint = m_AssignedResourceNode.GetInteractionPoint(transform.position);
        Vector3 workerClosestPoint = Collider.ClosestPoint(interactionPoint);
        float distance = Vector3.Distance(workerClosestPoint, interactionPoint);

        // Thêm sai số 0.5f (tolerance) tương tự như khi nộp tài nguyên (HandleDepositTask). 
        // Lý do: Thuật toán A* chỉ cho phép Unit dừng lại ở TÂM của ô lưới, 
        // trong khi InteractionPoint có thể nằm lệch ở góc hoặc mép của tài nguyên.
        float allowedDistance = m_AssignedResourceNode.InteractionRadius + 0.5f;

        if (distance <= allowedDistance)
        {
            StopMovement();

            // Quay mặt Worker về phía cây/bãi vàng
            if (m_AssignedResourceNode is Component resourceComponent)
            {
                Vector3 direction = resourceComponent.transform.position - transform.position;
                if (Mathf.Abs(direction.x) > 0.01f)
                {
                    m_SpriteRenderer.flipX = direction.x < 0;
                }
            }

            SetTask(m_ActiveProfile.GatherTask);
            SetState(m_ActiveProfile.GatherState);
        }
        else
        {
            // Worker bị kẹt xa hơn mức cho phép, tự động tìm đường lại hoặc sửa lỗi
            Debug.LogWarning($"[Worker] Stopped near resource but distance ({distance}) > allowed ({allowedDistance}).");
            MoveTo(interactionPoint); // Thử ép đi tiếp
        }
    }

    void HandleResourceCombat(Unit resourceUnit)
    {
        if (resourceUnit.CurrentState == UnitState.Dead)
        {
            SetAttackAnimationActive(false);
            SetTarget(null);
            MoveTo(m_AssignedResourceNode.GetInteractionPoint(transform.position));
            SetTask(m_ActiveProfile.GatherTask);
            SetState(m_ActiveProfile.GatherState);
            return;
        }

        if (Target != resourceUnit)
        {
            SetTarget(resourceUnit);
        }

        if (IsTargetInRange(resourceUnit))
        {
            StopMovement();
            SetState(UnitState.Attacking);
            SetAttackAnimationActive(true);
            TryAttackCurrentTarget();
        }
        else
        {
            SetAttackAnimationActive(false);
            MoveTo(resourceUnit.transform.position);
        }
    }

    void HandleDepositTask()
    {
        Vector3 deliveryPoint = m_AssignedDepot.GetDeliveryPoint(transform.position);
        Vector3 workerClosestPoint = Collider.ClosestPoint(deliveryPoint);
        float distance = Vector3.Distance(workerClosestPoint, deliveryPoint);

        // Add 1.0f tolerance to allow depositing from the adjacent walkable tile
        if (distance > 0.5f)
        {
            return;
        }

        if (!TryGetCurrentCarryType(out var carryType) || !m_Definition.TryGetProfile(carryType, out var profile))
        {
            return;
        }

        int amount = GetCarriedAmount(carryType);
        if (amount <= 0)
        {
            return;
        }

        m_ResourceWallet?.AddResource(carryType, amount);
        SetCarriedAmount(carryType, 0);

        if (m_AssignedResourceNode != null)
        {
            m_AssignedDepot = null;
            MoveTo(m_AssignedResourceNode.GetInteractionPoint(transform.position));
            SetTask(profile.GatherTask);
            return;
        }

        if (!TryAssignClosestResourceNode(carryType))
        {
            m_AssignedDepot = null;
            SetTask(UnitTask.None);
            SetState(UnitState.Idle);
        }
    }

    // Visual-only hook used by the resource flash validation.
    public void TriggerGatherHit()
    {
        if (IsDotsControlled)
        {
            m_Bridge.FlashWorkerResource(this);
            return;
        }
        if (m_HasActiveProfile && m_AssignedResourceNode != null)
        {
            m_AssignedResourceNode.Hit();
        }
    }

    // PawnInteractBuild calls this once when the hammer reaches the timber.
    public void TriggerHammerImpact()
    {
        if (Time.timeScale <= 0 || !IsSceneInitialized || CurrentState != UnitState.Building
            || ProceduralMapRuntime.IsCompositionBlocked) return;
        StructureUnit site = Target as StructureUnit;
        if (IsDotsControlled)
        {
            if (!m_Bridge.Gameplay.TryGetWorker(DotsEntity, out var worker)
                || worker.Phase != WorkPhase.Constructing) return;
            site = m_Bridge.ViewFor(worker.Structure) as StructureUnit;
        }
        if (site == null || !site.isUnderConstruction || !site.SpriteRenderer.enabled) return;
        var feedback = site.GetComponent<ConstructionFeedback>();
        if (!feedback) feedback = site.gameObject.AddComponent<ConstructionFeedback>();
        feedback.Strike(site, transform.position);
    }

    // Called on the contact frame of the chop, mine and knife clips.
    public void TriggerGatherImpact(int resourceType)
    {
        if (IsDotsControlled)
        {
            m_Bridge.ApplyGatherImpact(this, resourceType);
            return;
        }
        if (!IsSceneInitialized || Time.timeScale <= 0f || ProceduralMapRuntime.IsCompositionBlocked
            || !m_HasActiveProfile || CurrentState != m_ActiveProfile.GatherState
            || (int)m_ActiveProfile.ResourceType != resourceType
            || m_AssignedResourceNode is not Component node || node == null) return;

        int previous = GetCarriedAmount(m_ActiveProfile.ResourceType);
        int updated = Mathf.Min(previous + m_ActiveProfile.ResourcePerTick, m_ActiveProfile.CarryCapacity);
        SetCarriedAmount(m_ActiveProfile.ResourceType, updated);
        m_AssignedResourceNode.Hit();
        m_GameManager.ShowGatherPopup(updated - previous, m_ActiveProfile.ResourceType, node.transform.position, this);
        if (updated >= m_ActiveProfile.CarryCapacity) HandleGatheringFinished();
    }

    void HandleGatheringFinished()
    {
        SetGatherAnimationActive(false);

        if (m_ResourceDepotLocator != null &&
            m_ResourceDepotLocator.TryFindClosestDepot(transform.position, m_ActiveProfile.ResourceType, out var depot))
        {
            m_AssignedDepot = depot;
            MoveTo(depot.GetDeliveryPoint(transform.position));
            SetState(UnitState.Idle);
            SetTask(UnitTask.ReturnResource);
            return;
        }

        m_AssignedDepot = null;
        SetState(UnitState.Idle);
        SetTask(UnitTask.None);
    }

    void CheckForConstruction()
    {
        if (Target is not StructureUnit structure)
        {
            return;
        }

        float distanceToTarget = Vector2.Distance(transform.position, Target.transform.position);
        if (distanceToTarget <= RTS.DOTS.GameplayWorker.ConstructionReach)
        {
            StartedBuilding(structure);
        }
    }

    void StartedBuilding(StructureUnit structure)
    {
        SetState(UnitState.Building);
        m_Animator.SetBool("isBuilding", true);
        structure.AssignWorkerToBuildProcess(this);
    }

    bool TryAssignClosestResourceNode(ResourceType resourceType)
    {
        return m_ResourceNodeLocator != null
            && m_ResourceNodeLocator.TryFindClosestAvailable(transform.position, resourceType, out var resourceNode)
            && TryAssignResourceNode(resourceNode);
    }

    bool HasGatheringDefinition()
    {
        if (m_Definition != null)
        {
            return true;
        }

        Debug.LogError($"WorkerUnit '{name}' is missing a WorkerUnitDefinition reference.");
        return false;
    }

    bool IsAssignedToResourceNode()
    {
        return m_HasActiveProfile
            && m_AssignedResourceNode != null
            && CurrentTask == m_ActiveProfile.GatherTask;
    }

    bool IsInResourceCombat(out Unit resourceUnit)
    {
        resourceUnit = m_AssignedResourceNode as Unit;
        return m_HasActiveProfile
            && resourceUnit != null
            && CurrentTask == UnitTask.Attack;
    }

    bool IsHoldingCurrentResource()
    {
        return m_HasActiveProfile && GetCarriedAmount(m_ActiveProfile.ResourceType) > 0;
    }

    int GetCarriedAmount(ResourceType resourceType)
    {
        return m_CarriedResources.TryGetValue(resourceType, out var amount) ? amount : 0;
    }

    void SetCarriedAmount(ResourceType resourceType, int amount)
    {
        if (amount <= 0)
        {
            m_CarriedResources.Remove(resourceType);
            return;
        }

        m_CarriedResources[resourceType] = amount;
    }

    void SetGatherAnimationActive(bool isActive)
    {
        if (!string.IsNullOrWhiteSpace(m_ActiveProfile.GatherAnimationBool))
        {
            m_Animator.SetBool(m_ActiveProfile.GatherAnimationBool, isActive);
        }
    }

    void SetAttackAnimationActive(bool isActive)
    {
        if (!string.IsNullOrWhiteSpace(m_AttackAnimatorBool))
        {
            m_Animator.SetBool(m_AttackAnimatorBool, isActive);
        }
    }

    void HandleResourcePlay()
    {
        if (TryGetCurrentCarryType(out var carryType) && m_Definition.TryGetProfile(carryType, out var profile))
        {
            m_Animator.SetFloat("CarryType", profile.CarryAnimatorValue);
            return;
        }

        m_Animator.SetFloat("CarryType", 0f);
    }

    public bool TryGetCurrentCarryType(out ResourceType resourceType)
    {
        if (IsDotsControlled && m_Bridge.Gameplay.TryGetWorker(DotsEntity, out var worker))
        { resourceType = (ResourceType)worker.ResourceType; return worker.Carried > 0; }
        if (m_HasActiveProfile && GetCarriedAmount(m_ActiveProfile.ResourceType) > 0)
        {
            resourceType = m_ActiveProfile.ResourceType;
            return true;
        }

        foreach (var resourceEntry in m_CarriedResources)
        {
            if (resourceEntry.Value > 0)
            {
                resourceType = resourceEntry.Key;
                return true;
            }
        }

        resourceType = default;
        return false;
    }

    public void CancelActiveWork()
    {
        if (IsDotsControlled) { m_Bridge.Gameplay.CancelWork(DotsEntity); return; }
        SetTask(UnitTask.None);
        SetState(UnitState.Idle);
        m_Animator.SetBool("isBuilding", false);
        SetAttackAnimationActive(false);
        SetGatherAnimationActive(false);
        ReleaseAssignedResourceNode();
        m_AssignedDepot = null;
        CleanUpTarget();
    }

    void ReleaseAssignedResourceNode()
    {
        if (m_AssignedResourceNode != null)
        {
            m_AssignedResourceNode.Release();
            m_AssignedResourceNode = null;
        }

        m_HasActiveProfile = false;
    }

    void CleanUpTarget()
    {
        if (Target is StructureUnit structure)
        {
            structure.UnassignWorkerFromBuildProcess();
        }

        SetTarget(null);
    }

    protected override void OnDestinationReached()
    {
        base.OnDestinationReached();

        if (m_IsReturningToShelter)
        {
            EnterShelter();
            m_ShelterTownHall?.PlayShelterEntry();
        }
    }

    void EnterShelter()
    {
        m_IsReturningToShelter = false;
        m_IsSheltered = true;
        StopMovement();
        SetTask(UnitTask.None);
        SetState(UnitState.Idle);

        if (m_ShelterTownHall != null)
        {
            transform.position = m_ShelterTownHall.transform.position;
        }

        if (m_SpriteRenderer != null)
        {
            m_SpriteRenderer.enabled = false;
        }

        if (m_Collider != null)
        {
            m_Collider.enabled = false;
        }
    }

    void ShowFromShelter()
    {
        m_IsSheltered = false;

        if (m_SpriteRenderer != null)
        {
            m_SpriteRenderer.enabled = true;
        }

        if (m_Collider != null)
        {
            m_Collider.enabled = true;
        }
    }
}
