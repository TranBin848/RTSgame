using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class MenuVignetteActor : MonoBehaviour
{
    [SerializeField] Sprite[] m_Frames;
    [SerializeField] float m_FramesPerSecond = 8;
    [SerializeField] Vector2 m_Travel;
    [SerializeField] float m_TravelSeconds = 5;
    [SerializeField] float m_Offset;
    [SerializeField] Graphic m_HitTarget;
    [SerializeField] Material m_HitFlashMaterial;
    [SerializeField] float m_HitTime;
    [SerializeField] float m_ClipDuration;

    [SerializeField] SpriteHitFlash m_SpriteHitTarget;
    int m_LastHitCycle = int.MinValue;
    Image m_View;
    Vector2 m_Origin;
    Material m_Flash;
    Material m_OriginalMaterial;
    static readonly int FlashAmount = Shader.PropertyToID("_FlashAmount");

    void Awake()
    {
        m_View = GetComponent<Image>();
        m_Origin = m_View.rectTransform.anchoredPosition;
        if (m_HitTarget != null && m_HitFlashMaterial != null)
        {
            m_OriginalMaterial = m_HitTarget.material;
            var material = m_OriginalMaterial != null && m_OriginalMaterial.HasProperty(FlashAmount)
                ? m_OriginalMaterial : m_HitFlashMaterial;
            m_Flash = new Material(material);
            m_HitTarget.material = m_Flash;
        }
    }

    void Update()
    {
        float time = Time.unscaledTime + m_Offset;
        if (m_Frames.Length > 0)
            m_View.sprite = m_Frames[(int)(time * m_FramesPerSecond) % m_Frames.Length];
        if (m_SpriteHitTarget != null && m_ClipDuration > 0)
        {
            int cycle = Mathf.FloorToInt((time - m_HitTime) / m_ClipDuration);
            if (cycle != m_LastHitCycle) { m_LastHitCycle = cycle; m_SpriteHitTarget.Play(); }
        }
        if (m_Flash != null && m_ClipDuration > 0)
        {
            m_Flash.CopyPropertiesFromMaterial(m_OriginalMaterial != null && m_OriginalMaterial.HasProperty(FlashAmount)
                ? m_OriginalMaterial : m_HitFlashMaterial);
            float sinceHit = Mathf.Repeat(time - m_HitTime, m_ClipDuration);
            m_Flash.SetFloat(FlashAmount, Mathf.Clamp01(1 - sinceHit / .15f));
        }
        if (m_Travel == Vector2.zero) return;

        float leg = time / m_TravelSeconds;
        m_View.rectTransform.anchoredPosition = m_Origin + m_Travel * Mathf.PingPong(leg, 1);
        bool returning = Mathf.Repeat(leg, 2) >= 1;
        m_View.rectTransform.localScale = new Vector3(returning == (m_Travel.x > 0) ? -1 : 1, 1, 1);
    }

    void OnDestroy()
    {
        if (m_Flash == null) return;
        if (m_HitTarget != null) m_HitTarget.material = m_OriginalMaterial;
        Destroy(m_Flash);
    }
}
