using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ResearchTreeNodeButton : Button
{
    public Action Pressed { private get; set; }
    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (eventData.button == PointerEventData.InputButton.Left && IsInteractable()) Pressed?.Invoke();
    }

    public Action<bool> HoverChanged { get; set; }
    public RectTransform Visual { private get; set; }
    bool m_Hovered;
    float m_HoverStart;
    Image m_ControlFace;
    Text m_ControlLabel;
    Color m_RestingFace, m_RestingLabel, m_HoverLabel;

    public void ConfigureControl(RectTransform visual, Image face, Text label, Color hoverLabel)
    {
        Visual = visual;
        m_ControlFace = face;
        m_ControlLabel = label;
        m_RestingFace = face.color;
        m_RestingLabel = label.color;
        m_HoverLabel = hoverLabel;
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        m_Hovered = true;
        m_HoverStart = Time.unscaledTime;
        HoverChanged?.Invoke(true);
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        base.OnPointerExit(eventData);
        m_Hovered = false;
        HoverChanged?.Invoke(false);
    }

    void LateUpdate()
    {
        if (Visual == null) return;
        float elapsed = Time.unscaledTime - m_HoverStart;
        if (m_ControlFace != null)
        {
            bool hover = m_Hovered && IsInteractable();
            float blendIn = 1 - Mathf.Exp(-36 * Time.unscaledDeltaTime);
            m_ControlFace.color = Color.Lerp(m_ControlFace.color, hover ? Color.white : m_RestingFace, blendIn);
            m_ControlLabel.color = Color.Lerp(m_ControlLabel.color, hover ? m_HoverLabel : m_RestingLabel, blendIn);
            float phase = Mathf.Clamp01(elapsed / .32f);
            float punch = Mathf.Sin(phase * 2 * Mathf.PI) * (1 - phase) * .16f;
            Visual.localScale = hover ? Vector3.one * (1 + punch) : Vector3.Lerp(Visual.localScale, Vector3.one, blendIn);
            return;
        }
        float spring = Mathf.Exp(-7 * elapsed) * Mathf.Sin(32 * elapsed);
        float tremor = Mathf.Sin(17 * elapsed) * .18f;
        float motion = m_Hovered ? spring + tremor : 0;
        float blend = 1 - Mathf.Exp(-22 * Time.unscaledDeltaTime);
        Visual.anchoredPosition = Vector2.Lerp(Visual.anchoredPosition, new Vector2(5 * motion, 0), blend);
        Visual.localRotation = Quaternion.Slerp(Visual.localRotation, Quaternion.Euler(0, 0, 8 * motion), blend);
        Visual.localScale = Vector3.Lerp(Visual.localScale, Vector3.one * (m_Hovered ? 1.07f : 1), blend);
    }

    protected override void OnDisable()
    {
        m_Hovered = false;
        if (m_ControlFace != null)
        {
            m_ControlFace.color = m_RestingFace;
            m_ControlLabel.color = m_RestingLabel;
        }
        if (Visual != null)
        {
            Visual.anchoredPosition = Vector2.zero;
            Visual.localRotation = Quaternion.identity;
            Visual.localScale = Vector3.one;
        }
        base.OnDisable();
    }
}
