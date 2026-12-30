using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class SharedCommandButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] ActionSO m_Action;
    [SerializeField] KeyCode m_Key;
    [SerializeField] TMP_Text m_KeyLabel;
    [SerializeField] Image m_ActionIcon;
    [SerializeField] TMP_Text m_NameLabel;
    [SerializeField] Color m_AffordableColor = new Color32(130, 223, 147, 255);
    [SerializeField] Color m_AffordableNameColor = Color.black;
    [SerializeField] Material m_AffordableTextMaterial;
    [SerializeField] RTS.UIGlow.UIGlowPreset m_GlowPreset;
    [SerializeField, Min(0)] float m_GlowPadding = 8;
    [SerializeField, Range(0, 1)] float m_GlowIntensity = .4f;
    [SerializeField] Image m_ProgressFill;
    [SerializeField] CanvasGroup m_RevealGroup;

    SharedActionBar m_Bar;
    CommandPlate m_Plate;
    Color m_DarkColor, m_NameColor, m_DarkGlowColor;
    Material m_NameMaterial;
    bool? m_Affordable;
    Vector3 m_BaseScale;
    float m_Blend, m_StatePulse, m_ClickPulse;
    bool m_Hovered, m_Rejected;
    float m_RevealTime = .28f;

    public ActionSO Action => m_Action;
    public KeyCode Key => m_Key;
    internal ProductionBuilding Producer { get; set; }
    internal int Gold => m_Action is BuildActionSo build && m_Bar != null
        ? m_Bar.QuoteConstruction(build).Gold : (m_Action as IResourceCostAction)?.GoldCost ?? 0;
    internal int Wood => m_Action is BuildActionSo build && m_Bar != null
        ? m_Bar.QuoteConstruction(build).Wood : (m_Action as IResourceCostAction)?.WoodCost ?? 0;
    internal int Meat => (m_Action as IResourceCostAction)?.MeatCost ?? 0;

    internal void Bind(SharedActionBar bar)
    {
        m_Bar = bar;
        m_Plate = GetComponent<CommandPlate>();
        m_BaseScale = transform.localScale;
        m_DarkColor = m_Plate.color;
        m_DarkGlowColor = m_Plate.GlowColor;
        if (m_NameLabel != null)
        {
            m_NameColor = m_NameLabel.color;
            m_NameMaterial = m_NameLabel.fontSharedMaterial;
        }
        if (m_ActionIcon != null && m_Action != null) m_ActionIcon.sprite = m_Action.Icon;
        if (m_KeyLabel != null)
        {
            m_KeyLabel.transform.parent.gameObject.SetActive(m_Key != KeyCode.None);
            m_KeyLabel.text = KeyName(m_Key);
        }
        GetComponent<Button>().onClick.AddListener(() => bar.InvokeCommand(this));
    }

    internal void RefreshAffordability(bool affordable)
    {
        if (m_Affordable == affordable) return;
        bool initial = !m_Affordable.HasValue;
        m_Affordable = affordable;
        if (initial) m_Blend = affordable ? 1 : 0;
        else m_StatePulse = 1;
        if (m_NameLabel == null) return;
        m_NameLabel.fontSharedMaterial = affordable ? m_AffordableTextMaterial : m_NameMaterial;
    }

    internal void PlayFeedback(bool accepted)
    {
        m_Rejected = !accepted;
        m_ClickPulse = 1;
    }

    internal void ReplayReveal(float delay)
    {
        m_RevealTime = -delay;
        if (m_RevealGroup != null) m_RevealGroup.alpha = 0;
        transform.localScale = m_BaseScale * .85f;
    }

    internal void SetProgress(bool active, float progress)
    {
        if (m_ProgressFill == null) return;
        m_ProgressFill.enabled = active;
        m_ProgressFill.fillAmount = 1 - Mathf.Clamp01(progress);
    }

    void LateUpdate()
    {
        if (m_Plate == null) return;
        float dt = Time.unscaledDeltaTime;
        m_RevealTime = Mathf.Min(.28f, m_RevealTime + dt);
        float reveal = Mathf.SmoothStep(0, 1, Mathf.Clamp01(m_RevealTime / .28f));
        if (m_RevealGroup != null) m_RevealGroup.alpha = reveal;
        m_Blend = Mathf.MoveTowards(m_Blend, m_Affordable == true ? 1 : 0, dt / .22f);
        m_StatePulse = Mathf.MoveTowards(m_StatePulse, 0, dt / .45f);
        m_ClickPulse = Mathf.MoveTowards(m_ClickPulse, 0, dt / .3f);
        float click = Mathf.Sin(m_ClickPulse * Mathf.PI);
        float pulse = Mathf.Sin(m_StatePulse * Mathf.PI);
        Color tint = Color.Lerp(m_DarkColor, m_AffordableColor, m_Blend);
        tint = Color.Lerp(tint, m_Rejected ? new Color(1, .3f, .25f) : Color.white, click * .45f);
        m_Plate.color = Color.Lerp(tint, Color.white, (pulse * .18f) + (m_Hovered ? .045f : 0));
        float intensity = (m_GlowPreset != null ? m_GlowPreset.CurrentIntensity : .53f) * m_GlowIntensity;
        m_Plate.GlowWidth = m_GlowPadding;
        m_Plate.GlowSprite = m_GlowPreset != null ? m_GlowPreset.GlowSprite : null;
        Color light = Color.Lerp(m_DarkGlowColor, m_AffordableColor, m_Blend);
        light.a = .48f * intensity * m_Blend * (1 + pulse * .6f + (m_Hovered ? .11f : 0));
        if (m_Plate.GlowColor != light)
        {
            m_Plate.GlowColor = light;
            m_Plate.SetVerticesDirty();
        }
        if (m_NameLabel != null) m_NameLabel.color = Color.Lerp(m_NameColor, m_AffordableNameColor, m_Blend);
        transform.localScale = m_BaseScale * (Mathf.Lerp(.85f, 1, reveal)
            + pulse * .045f + (m_Hovered ? .025f : 0) - click * .085f);
    }

    void OnDisable()
    {
        m_Hovered = false;
        m_ClickPulse = m_StatePulse = 0;
        if (m_Plate != null) transform.localScale = m_BaseScale;
    }

    static string KeyName(KeyCode key)
    {
        if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return (key - KeyCode.Alpha0).ToString();
        return key.ToString();
    }

    public void OnPointerEnter(PointerEventData data) { m_Hovered = true; m_Bar?.Hover(this, true); }
    public void OnPointerExit(PointerEventData data) { m_Hovered = false; m_Bar?.Hover(this, false); }
}
