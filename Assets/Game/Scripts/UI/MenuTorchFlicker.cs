using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
public sealed class MenuTorchFlicker : MonoBehaviour
{
    [SerializeField, Range(0, 1)] float m_MinBrightness = .45f;
    [SerializeField, Range(0, 1)] float m_MaxBrightness = .95f;
    [SerializeField] Vector2 m_ChangeInterval = new(.045f, .19f);
    [SerializeField, Range(0, .15f)] float m_SizeVariation = .045f;
    CanvasGroup m_Group;
    Vector3 m_BaseScale;
    float m_BaseAlpha, m_Target, m_NextChange;
    System.Random m_Random;

    void OnEnable()
    {
        m_Group = GetComponent<CanvasGroup>();
        m_BaseScale = transform.localScale;
        m_BaseAlpha = m_Group.alpha;
        m_Random = new System.Random(unchecked(GetInstanceID() ^ System.Environment.TickCount));
        m_Target = m_MaxBrightness;
        m_NextChange = 0;
    }

    void Update()
    {
        m_NextChange -= Time.unscaledDeltaTime;
        if (m_NextChange <= 0)
        {
            m_Target = Mathf.Lerp(m_MinBrightness, m_MaxBrightness, (float)m_Random.NextDouble());
            m_NextChange = Mathf.Max(.02f, Mathf.Lerp(m_ChangeInterval.x, m_ChangeInterval.y, (float)m_Random.NextDouble()));
        }
        m_Group.alpha = Mathf.Lerp(m_Group.alpha, m_Target, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
        transform.localScale = m_BaseScale * (1 + (m_Group.alpha - .7f) * m_SizeVariation);
    }

    void OnDisable()
    {
        if (m_Group == null) return;
        m_Group.alpha = m_BaseAlpha;
        transform.localScale = m_BaseScale;
    }
}
