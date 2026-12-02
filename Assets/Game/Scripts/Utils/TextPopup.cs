using TMPro;
using UnityEngine;

public class TextPopup : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_Text;
    [SerializeField] private TMP_FontAsset m_GatherFont;
    [SerializeField] private Material m_GatherMaterial;
    [SerializeField] private float m_Duration = 1f;
    [SerializeField] private AnimationCurve m_FontSizeCurve;
    [SerializeField] private AnimationCurve m_XOffsetCurve;
    [SerializeField] private AnimationCurve m_YOffsetCurve;
    [SerializeField] private AnimationCurve m_AlphaCurve;
    private float elapsedTime = 0f;
    private int m_RandomXDirection = 1;
    private TextPopupController m_Owner;
    private float m_InitialFontSize;
    private TMP_FontAsset m_InitialFont;
    private Material m_InitialMaterial;
    private Vector3 m_InitialTextScale;
    private Quaternion m_InitialTextRotation;
    private Vector3 m_GatherOrigin;
    private float m_GatherSize;
    private float m_GatherTravel;
    private float m_GatherTilt;
    private bool m_IsGather;
    private static readonly System.Random GatherRandom = new();
    internal TextPopupController.Priority DisplayPriority { get; private set; }

    void Awake()
    {
        m_InitialFontSize = m_Text.fontSize;
        m_InitialFont = m_Text.font;
        m_InitialMaterial = m_Text.fontSharedMaterial;
        m_InitialTextScale = m_Text.rectTransform.localScale;
        m_InitialTextRotation = m_Text.rectTransform.localRotation;
    }

    internal void Show(TextPopupController owner, TextPopupController.Priority priority,
        string text, Color color, Vector3 position, bool gather = false)
    {
        m_Owner = owner;
        DisplayPriority = priority;
        elapsedTime = 0f;
        m_IsGather = gather;
        var font = gather && m_GatherFont != null ? m_GatherFont : m_InitialFont;
        var material = m_InitialMaterial;
        if (gather && m_GatherFont != null)
            material = m_GatherMaterial != null && m_GatherMaterial.shader != null
                && m_GatherMaterial.shader.isSupported && m_GatherMaterial.mainTexture == m_GatherFont.atlasTexture
                ? m_GatherMaterial : m_GatherFont.material;
        if (m_Text.font != font) m_Text.font = font;
        if (m_Text.fontSharedMaterial != material) m_Text.fontSharedMaterial = material;
        transform.position = position;
        m_Text.fontSize = gather ? m_InitialFontSize * 1.25f : m_InitialFontSize;
        m_Text.text = text;
        m_Text.color = color;
        m_Text.rectTransform.localScale = m_InitialTextScale;
        m_Text.rectTransform.localRotation = m_InitialTextRotation;
        if (gather)
        {
            m_GatherOrigin = position;
            m_GatherSize = 0.85f + 0.30f * (float)GatherRandom.NextDouble();
            m_GatherTravel = (GatherRandom.Next(2) == 0 ? -1f : 1f)
                * (0.44f + 0.27f * (float)GatherRandom.NextDouble());
            m_GatherTilt = Mathf.Sign(m_GatherTravel) * (12f + 9f * (float)GatherRandom.NextDouble());
            AnimateGather(0f);
        }
        else
        {
            m_RandomXDirection = Random.Range(-1, 2);
        }
        gameObject.SetActive(true);
    }
    private void Update()
    {
        elapsedTime += Time.deltaTime;
        var normalizedTime = elapsedTime / (m_IsGather ? 0.65f : m_Duration);
        if (normalizedTime >= 1f)
        {
            m_Owner.Release(this);
            return;
        }
        if (m_IsGather)
        {
            AnimateGather(normalizedTime);
            return;
        }
        var alpha = m_AlphaCurve.Evaluate(normalizedTime);
        m_Text.fontSize += m_FontSizeCurve.Evaluate(normalizedTime) / 6;
        m_Text.color = new Color(m_Text.color.r, m_Text.color.g, m_Text.color.b, alpha);
        float xOffset = m_XOffsetCurve.Evaluate(normalizedTime) * m_RandomXDirection;
        float yOffset = m_YOffsetCurve.Evaluate(normalizedTime);

        transform.position += new Vector3(xOffset, yOffset, 0f) * Time.deltaTime;
    }

    private void AnimateGather(float progress)
    {
        float remaining = 1f - progress;
        float rise = progress * (2.85f - 2.1f * progress);
        float travel = 1f - remaining * remaining * remaining;
        transform.position = m_GatherOrigin + new Vector3(m_GatherTravel * travel, rise, 0f);
        float popScale = progress < 0.12f
            ? Mathf.Lerp(0.74f, 1.24f, progress / 0.12f)
            : 1f + 0.24f * Mathf.Cos((progress - 0.12f) * 12f) * Mathf.Exp(-(progress - 0.12f) * 7f);
        m_Text.rectTransform.localScale = m_InitialTextScale * (m_GatherSize * popScale);
        float tilt = m_GatherTilt * Mathf.Cos(progress * 5f) * remaining;
        m_Text.rectTransform.localRotation = m_InitialTextRotation * Quaternion.Euler(0f, 0f, -tilt);
        var color = m_Text.color;
        color.a = Mathf.Clamp01(remaining / 0.40f);
        m_Text.color = color;
    }
}
