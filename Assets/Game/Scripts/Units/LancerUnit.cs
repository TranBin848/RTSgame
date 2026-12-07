using UnityEngine;

public sealed class LancerUnit : WarriorUnit
{
    static readonly int AttackDirectionId = Animator.StringToHash("AttackDirection");

    protected override void PlayAttackTrigger(Vector2 facing)
    {
        // The Animator uses five angles from down to up. Existing sprite mirroring handles left.
        float angle = Mathf.Atan2(facing.y, Mathf.Abs(facing.x)) * Mathf.Rad2Deg;
        int direction = Mathf.RoundToInt(angle / 45f);
        m_Animator.SetInteger(AttackDirectionId, direction);
        base.PlayAttackTrigger(facing);
    }
}
