using TMPro;
using UnityEngine;

public class TextPopup : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_Text;
    [SerializeField] private Font m_SourceFont;
    [SerializeField, Min(0.01f)] private float m_Duration = 0.65f;

    private static readonly System.Random PopupRandom = new();
    private TextPopupController m_Owner;
    private TMP_FontAsset m_DefaultFont;
    private Material m_DefaultMaterial;
    private Vector3 m_InitialTextScale;
    private Quaternion m_InitialTextRotation;
    private Vector3 m_Origin;
    private float m_ElapsedTime;
    private float m_Size;
    private float m_Travel;
    private float m_Tilt;
    private Color m_Color;
    UnityEngine.UI.Image m_Icon;
    internal TextPopupController.Priority DisplayPriority { get; private set; }

    void Awake()
    {
        m_DefaultFont = m_Text.font;
        m_DefaultMaterial = m_Text.fontSharedMaterial;
        if (m_DefaultMaterial == null || m_DefaultMaterial.shader == null
            || !m_DefaultMaterial.shader.isSupported || m_DefaultMaterial.mainTexture != m_DefaultFont.atlasTexture)
            m_DefaultMaterial = m_DefaultFont.material;
        m_InitialTextScale = m_Text.rectTransform.localScale;
        m_InitialTextRotation = m_Text.rectTransform.localRotation;
    }

    int m_Deposited;
    internal bool TryCombine(Vector3 position, Sprite icon, int amount)
    {
        if (!m_Icon || !m_Icon.enabled || m_Icon.sprite != icon || m_Origin != position ||
            m_ElapsedTime >= m_Duration * .65f) return false;
        m_ElapsedTime = 0;
        SetReceipt(m_Deposited + amount);
        Animate(0);
        return true;
    }

    void SetReceipt(int amount)
    {
        m_Deposited = amount;
        m_Text.SetText("+{0}", amount);
        m_Icon.rectTransform.anchoredPosition = Vector2.right * (.5f * m_Text.preferredWidth + .56f * m_Text.fontSize);
    }

    internal void Show(TextPopupController owner, TextPopupController.Priority priority,
        string text, Color color, Vector3 position, float sizeScale = 1f, Sprite icon = null, int deposited = 0)
    {
        m_Owner = owner;
        DisplayPriority = priority;
        m_ElapsedTime = 0f;
        m_Origin = position;
        m_Color = color;
        var font = m_DefaultFont;
        if (priority == TextPopupController.Priority.Command && m_SourceFont != null
            && !string.IsNullOrEmpty(text) && !font.HasCharacters(text))
            font = owner.GetExtendedFont(m_SourceFont, m_DefaultFont, m_DefaultMaterial) ?? m_DefaultFont;
        var material = font == m_DefaultFont ? m_DefaultMaterial : font.material;
        if (m_Text.font != font) m_Text.font = font;
        if (m_Text.fontSharedMaterial != material) m_Text.fontSharedMaterial = material;
        m_Text.text = text;
        m_Size = sizeScale * (0.85f + 0.30f * (float)PopupRandom.NextDouble());
        m_Travel = (PopupRandom.Next(2) == 0 ? -1f : 1f)
            * (0.44f + 0.27f * (float)PopupRandom.NextDouble());
        m_Tilt = Mathf.Sign(m_Travel) * (12f + 9f * (float)PopupRandom.NextDouble());
        if (icon)
        {
            if (!m_Icon)
            {
                m_Icon = new GameObject("Deposit icon", typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
                m_Icon.rectTransform.SetParent(m_Text.rectTransform, false);
                m_Icon.rectTransform.sizeDelta = Vector2.one * m_Text.fontSize;
                m_Icon.preserveAspect = true;
                m_Icon.raycastTarget = false;
            }
            m_Icon.sprite = icon;
            SetReceipt(deposited);
            m_Travel = m_Tilt = 0;
            m_Size = sizeScale;
        }
        if (m_Icon) m_Icon.enabled = icon != null;
        Animate(0f);
        gameObject.SetActive(true);
    }

    private void Update()
    {
        m_ElapsedTime += Time.deltaTime;
        float progress = m_ElapsedTime / m_Duration;
        if (progress >= 1f)
        {
            m_Owner.Release(this);
            return;
        }
        Animate(progress);
    }

    private void Animate(float progress)
    {
        float remaining = 1f - progress;
        float rise = progress * (2.85f - 2.1f * progress);
        float travel = 1f - remaining * remaining * remaining;
        transform.position = m_Origin + new Vector3(m_Travel * travel, rise, 0f);
        float popScale = progress < 0.12f
            ? Mathf.Lerp(0.74f, 1.24f, progress / 0.12f)
            : 1f + 0.24f * Mathf.Cos((progress - 0.12f) * 12f) * Mathf.Exp(-(progress - 0.12f) * 7f);
        m_Text.rectTransform.localScale = m_InitialTextScale * (m_Size * popScale);
        float tilt = m_Tilt * Mathf.Cos(progress * 5f) * remaining;
        m_Text.rectTransform.localRotation = m_InitialTextRotation * Quaternion.Euler(0f, 0f, -tilt);
        var color = m_Color;
        color.a *= Mathf.Clamp01(remaining / 0.40f);
        m_Text.color = color;
        if (m_Icon && m_Icon.enabled) m_Icon.color = new Color(1, 1, 1, color.a);
    }
}
