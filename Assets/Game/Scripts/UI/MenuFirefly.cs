using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public sealed class MenuFirefly : MonoBehaviour
{
    [SerializeField] float m_Offset;
    [SerializeField, Min(1)] float m_CycleSeconds = 10;
    CanvasGroup m_Glow;
    RectTransform m_Rect;
    Vector2 m_Origin;

    void Awake()
    {
        m_Glow = GetComponent<CanvasGroup>();
        m_Rect = (RectTransform)transform;
        m_Origin = m_Rect.anchoredPosition;
    }

    void Update()
    {
        float time = Time.unscaledTime + m_Offset;
        float phase = Mathf.Repeat(time, m_CycleSeconds);
        float fade = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / 3.25f));
        m_Glow.alpha = fade * fade * (.73f + .27f * Mathf.Sin(time * 4));
        m_Rect.anchoredPosition = m_Origin + new Vector2(Mathf.Sin(time * .72f) * 36, Mathf.Sin(time * 1.03f) * 23);
    }
}
