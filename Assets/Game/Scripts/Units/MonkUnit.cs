using System.Collections;
using RTS.DOTS;
using UnityEngine;

public sealed class MonkUnit : RangerUnit
{
    static readonly int CastHeal = Animator.StringToHash("Base Layer.MonkCastHeal");
    static readonly int CastSpell = Animator.StringToHash("Base Layer.MonkCastSpell");
    [SerializeField] bool m_HealingEnabled;
    [SerializeField, Range(MonkSpellVisuals.MinImpactRadius, MonkSpellVisuals.MaxImpactRadius)]
    [Tooltip("Bán kính sát thương và hiệu ứng vụ nổ, tính từ tâm mục tiêu trúng phép.")]
    float m_SpellImpactRadius = MonkSpellVisuals.DefaultImpactRadius;
    [SerializeField] Sprite[] m_HealEffectFrames;
    internal bool HealingEnabled => m_HealingEnabled;
    internal float SpellImpactRadius => MonkSpellVisuals.ImpactRadiusOrDefault(m_SpellImpactRadius);

    internal void PlayDotsCast(in GameplayActor actor)
    {
        if (m_Animator == null || actor.MonkCast == MonkCastKind.None) return;
        float elapsed = Mathf.Max(0, actor.Delay - actor.Windup);
        m_Animator.Play(actor.MonkCast == MonkCastKind.Heal ? CastHeal : CastSpell, 0, Mathf.Clamp01(elapsed / 1.1f));
        m_Animator.Update(0);
    }

    internal void PlayHealEffect(Unit recipient)
    {
        if (m_HealEffectFrames == null || m_HealEffectFrames.Length == 0 || recipient.SpriteRenderer == null) return;
        var effect = new GameObject("Monk heal effect");
        effect.transform.SetParent(recipient.transform, false);
        var sprite = effect.AddComponent<SpriteRenderer>();
        sprite.sortingLayerID = recipient.SpriteRenderer.sortingLayerID;
        Destroy(effect, m_HealEffectFrames.Length * .1f);
        recipient.StartCoroutine(AnimateHeal(recipient, sprite));
    }

    IEnumerator AnimateHeal(Unit recipient, SpriteRenderer sprite)
    {
        float start = Time.time;
        while (sprite != null && recipient != null && recipient.CurrentState != UnitState.Dead)
        {
            int index = (int)((Time.time - start) * 10);
            if (index >= m_HealEffectFrames.Length) break;
            var body = recipient.SpriteRenderer;
            sprite.sprite = m_HealEffectFrames[index];
            sprite.sortingOrder = Mathf.Min(short.MaxValue, body.sortingOrder + 1);
            sprite.enabled = body.enabled && (SceneBridge?.Fog == null || SceneBridge.Fog.IsWorldPositionVisible(recipient.transform.position));
            yield return null;
        }
        if (sprite != null) sprite.enabled = false;
    }
}
