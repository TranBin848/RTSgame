using UnityEngine;
using RTS.DOTS;

public class WarriorUnit : HumanoidUnit
{
    static readonly int Attack1State = Animator.StringToHash("Base Layer.WarriorAttack1");
    static readonly int Attack2State = Animator.StringToHash("Base Layer.WarriorAttack2");
    bool m_DotsComboPlaying;

    internal bool ApplyDotsComboTiming(in GameplayActor actor)
    {
        if (actor.WarriorCombo == 0) return false;
        if (actor.Windup >= 0 && actor.State == GameplayState.Attacking)
        {
            float elapsed = WarriorMelee.Duration - actor.Windup;
            bool second = elapsed >= WarriorMelee.ClipDuration;
            m_Animator.Play(second ? Attack2State : Attack1State, 0,
                (elapsed - (second ? WarriorMelee.ClipDuration : 0)) / WarriorMelee.ClipDuration);
            m_Animator.Update(0);
            m_DotsComboPlaying = true;
        }
        else if (m_DotsComboPlaying)
        {
            m_Animator.Play(actor.Moving != 0 ? "Base Layer.WarriorRun" : "Base Layer.WarriorIdle", 0, 0);
            m_Animator.Update(0);
            m_DotsComboPlaying = false;
        }
        return true;
    }

    private bool m_IsRetreating = false;
    public override void SetStance(UnitStanceActionSO stance)
    {
        base.SetStance(stance);
        if (IsDotsControlled) return;
        if (CurrentStance == UnitStance.Defensive)
        {
            SetState(UnitState.Idle);
            StopMovement();
            m_IsRetreating = false;
        }
    }
    protected override void OnSetState(UnitState oldState, UnitState newState)
    {
        if (newState == UnitState.Attacking)
        {
            m_NextAutoAttackTime = Time.time + m_AutoAttackFrequency / 2f;
        }
        base.OnSetState(oldState, newState);
    }

    protected override void OnSetTask(UnitTask oldTask, UnitTask newTask)
    {
        if (newTask == UnitTask.Attack && hasTarget)
        {
            MoveTo(Target.transform.position);
        }
        base.OnSetTask(oldTask, newTask);
    }

    protected override void OnSetDestination(DestinationSource source)
    {
        if (source == DestinationSource.PlayerClick && HasDotsTarget)
        {
            ClearDotsTarget(); m_IsRetreating = true; SetTask(UnitTask.None); SetState(UnitState.Moving);
        }
        if (hasTarget && source == DestinationSource.PlayerClick && (CurrentTask == UnitTask.Attack || CurrentState == UnitState.Attacking))
        {
            m_IsRetreating = true;
            SetTask(UnitTask.None);
            SetTarget(null);
        }
    }
    protected override void OnDestinationReached()
    {
        m_IsRetreating = false;
    }
    protected override void UpdateBehaviour()
    {
        if (UpdateDotsCombat(!m_IsRetreating && CurrentStance == UnitStance.Offensive, CurrentStance == UnitStance.Offensive)) return;
        if (CurrentState == UnitState.Idle || CurrentState == UnitState.Moving)
        {
            if (hasTarget)
            {
                if (IsTargetInRange(Target))
                {
                    StopMovement();
                    SetState(UnitState.Attacking);
                }
                else if (CurrentStance == UnitStance.Offensive)
                {
                    MoveTo(Target.transform.position);
                }
            }
            else
            {
                if (CurrentStance == UnitStance.Offensive)
                {
                    if (!m_IsRetreating && TryFindClosetFoe(out var foe))
                    {
                        SetTarget(foe);
                        SetTask(UnitTask.Attack);
                    }
                }
            }
        }
        else if (CurrentState == UnitState.Attacking)
        {
            if (hasTarget)
            {
                if (IsTargetInRange(Target))
                {
                    TryAttackCurrentTarget();
                    StopMovement();
                }
                else
                {
                    if (CurrentStance == UnitStance.Defensive)
                    {
                        SetTarget(null);
                        SetState(UnitState.Idle);
                    }
                    else
                    {
                        MoveTo(Target.transform.position);
                    }
                }
            }
            else
            {
                SetState(UnitState.Idle);
            }
        }
    }
}
