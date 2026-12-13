using UnityEngine;
using RTS.DOTS;

public sealed class LancerUnit : WarriorUnit
{
    static readonly int AttackDirectionId = Animator.StringToHash("AttackDirection");
    static readonly string[] Directions = { "Down", "DownRight", "Right", "UpRight", "Up" };
    static readonly int[] DefenceStates = System.Array.ConvertAll(Directions, d => Animator.StringToHash("Base Layer.Lancer" + d + "Defence"));
    static readonly int[] AttackStates = System.Array.ConvertAll(Directions, d => Animator.StringToHash("Base Layer.Lancer" + d + "Attack"));
    static readonly int RunState = Animator.StringToHash("Base Layer.LancerRun");
    static readonly int IdleState = Animator.StringToHash("Base Layer.LancerIdle");

    [SerializeField] Sprite m_ThrustSprite;
    SpriteRenderer m_ThrustEffect;
    bool m_ThrustPlaying;
    SpriteRenderer m_LeftSpear, m_RightSpear;

    internal void ApplyThrust(in GameplayActor actor, in CombatBody body)
    {
        if (actor.LancerBackdash > 0 || m_ThrustPlaying && actor.State == GameplayState.Moving && actor.Moving == 0)
        {
            HideThrust();
            m_ThrustPlaying = true;
            m_SpriteRenderer.flipX = actor.Facing.x < 0;
            m_Animator.Play(DefenceStates[LancerThrust.Angle(actor.Facing) + 2], 0, 0);
            m_Animator.Update(0);
            return;
        }
        if (actor.Windup < 0 || actor.State != GameplayState.Attacking)
        {
            HideThrust();
            if (m_ThrustPlaying)
            {
                m_Animator.Play(actor.WalkSpeed >= SwarmMath.WalkAnimationMinSpeed ? RunState : IdleState, 0, 0);
                m_Animator.Update(0);
            }
            m_ThrustPlaying = false;
            return;
        }

        m_ThrustPlaying = true;
        float elapsed = LancerThrust.Duration - actor.Windup;
        float thrustTime = elapsed - LancerThrust.Defence;
        int angle = LancerThrust.Angle(actor.Facing) + 2;
        m_SpriteRenderer.flipX = actor.Facing.x < 0;
        if (thrustTime < 0)
        {
            m_Animator.Play(DefenceStates[angle], 0, elapsed / LancerThrust.Defence);
            m_Animator.Update(0);
            HideThrust();
            return;
        }

        // Sample the same boundary the simulation used to commit damage.
        bool contact = actor.Windup <= LancerThrust.Duration - LancerThrust.Impact;
        // Keep the spear drawn back until the simulation confirms contact.
        int frame = contact ? LancerThrust.ExtendedFrame : 2;
        m_Animator.Play(AttackStates[angle], 0, (frame + .25f) / 3f);
        m_Animator.Update(0);
        if (!contact || m_ThrustSprite == null)
        {
            HideThrust();
            return;
        }
        float reach = actor.AppearanceScale >= 1.5f ? 1.5f : actor.AppearanceScale > 1 ? 1.4f : 1;
        var tip = body.Position + LancerThrust.Tip(actor.Facing, frame) * reach;
        Vector3 position = new(tip.x, tip.y, transform.position.z);
        if (SceneBridge?.Fog != null && !SceneBridge.Fog.IsWorldPositionVisible(position))
        {
            HideThrust();
            return;
        }
        if (m_ThrustEffect == null)
        {
            var effect = new GameObject("Lancer spear slash");
            effect.transform.SetParent(transform, false);
            m_ThrustEffect = effect.AddComponent<SpriteRenderer>();
            m_ThrustEffect.sprite = m_ThrustSprite;
            m_ThrustEffect.sortingLayerID = m_SpriteRenderer.sortingLayerID;
        }
        var direction = LancerThrust.Direction(actor.Facing);
        var size = m_ThrustSprite.bounds.size;
        m_ThrustEffect.transform.SetPositionAndRotation(position,
            Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        m_ThrustEffect.transform.localScale = new Vector3(LancerThrust.Length / size.x / Mathf.Max(1, actor.AppearanceScale), LancerThrust.Width / size.y / Mathf.Max(1, actor.AppearanceScale), 1);
        m_ThrustEffect.sortingOrder = (int)Mathf.Min(short.MaxValue, m_SpriteRenderer.sortingOrder + 1);
        m_ThrustEffect.color = new Color(1, 1, 1, Mathf.Clamp01(actor.Windup / (LancerThrust.Duration - LancerThrust.Impact - Time.fixedDeltaTime)));
        m_ThrustEffect.enabled = true;
        if (actor.HasPhantoms)
        {
            var offset = new Vector3(-direction.y, direction.x) * 1.05f;
            DrawPhantom(ref m_LeftSpear, position - offset);
            DrawPhantom(ref m_RightSpear, position + offset);
        }
    }

    void DrawPhantom(ref SpriteRenderer phantom, Vector3 position)
    {
        if (phantom == null)
        {
            phantom = new GameObject("Phantom spear").AddComponent<SpriteRenderer>();
            phantom.transform.SetParent(transform, false);
            phantom.sprite = m_ThrustSprite;
            phantom.sortingLayerID = m_ThrustEffect.sortingLayerID;
        }
        phantom.transform.SetPositionAndRotation(position, m_ThrustEffect.transform.rotation);
        phantom.transform.localScale = m_ThrustEffect.transform.localScale;
        phantom.sortingOrder = m_ThrustEffect.sortingOrder;
        phantom.color = new Color(.35f, .86f, 1, .72f * m_ThrustEffect.color.a);
        phantom.enabled = SceneBridge?.Fog == null || SceneBridge.Fog.IsWorldPositionVisible(position);
    }

    void HideThrust()
    {
        if (m_ThrustEffect != null) m_ThrustEffect.enabled = false;
        if (m_LeftSpear != null) m_LeftSpear.enabled = false;
        if (m_RightSpear != null) m_RightSpear.enabled = false;
    }

    protected override void RunDeadEffect()
    {
        HideThrust();
        m_ThrustPlaying = false;
        base.RunDeadEffect();
    }

    protected override void PlayAttackTrigger(Vector2 facing)
    {
        // The Animator uses five angles from down to up. Existing sprite mirroring handles left.
        float angle = Mathf.Atan2(facing.y, Mathf.Abs(facing.x)) * Mathf.Rad2Deg;
        int direction = Mathf.RoundToInt(angle / 45f);
        m_Animator.SetInteger(AttackDirectionId, direction);
        base.PlayAttackTrigger(facing);
    }
}
