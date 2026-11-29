using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RTS.UIGlow
{
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class UIGlowImage : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] UIGlowPreset m_Preset;
        [SerializeField] UIGlowPreset m_FocusPreset;
        [SerializeField, Min(0)] float m_IntensityMultiplier = 1;
        Image m_View;
        RectTransform m_Target;
        Graphic m_Source;
        Selectable m_Selectable;
        bool m_Hovered, m_Selected;

        void OnEnable()
        {
            m_Source = GetComponent<Image>();
            m_Target = m_Source.rectTransform;
            m_Selectable = GetComponent<Selectable>();
            if (m_Target.parent == null) return;
            var glow = new GameObject("UI Glow", typeof(RectTransform), typeof(LayoutElement), typeof(Image));
            glow.hideFlags = HideFlags.DontSave;
            glow.GetComponent<LayoutElement>().ignoreLayout = true;
            m_View = glow.GetComponent<Image>();
            m_View.raycastTarget = false;
            SyncGlow();
        }

        void LateUpdate() => SyncGlow();

        void SyncGlow()
        {
            if (m_View == null) return;
            var parent = m_Target.parent;
            var rect = m_View.rectTransform;
            if (rect.parent != parent) rect.SetParent(parent, false);
            int targetIndex = m_Target.GetSiblingIndex();
            int glowIndex = rect.GetSiblingIndex();
            if (glowIndex != targetIndex - 1)
                rect.SetSiblingIndex(glowIndex < targetIndex ? targetIndex - 1 : targetIndex);

            var preset = (m_Hovered || m_Selected) && m_FocusPreset != null
                && (m_Selectable == null || m_Selectable.IsInteractable()) ? m_FocusPreset : m_Preset;
            m_View.enabled = m_Source.enabled && preset != null && preset.GlowSprite != null;
            if (!m_View.enabled) return;

            rect.anchorMin = m_Target.anchorMin;
            rect.anchorMax = m_Target.anchorMax;
            rect.pivot = m_Target.pivot;
            rect.localRotation = m_Target.localRotation;
            rect.localScale = m_Target.localScale;
            var size = m_Target.rect.size + Vector2.one * (2 * preset.ImagePadding);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            rect.localPosition = m_Target.localPosition + m_Target.localRotation * Vector3.Scale(
                (Vector2.one - 2 * m_Target.pivot) * -preset.ImagePadding, m_Target.localScale);

            m_View.sprite = preset.GlowSprite;
            var color = preset.Color;
            float disabled = m_Selectable != null && !m_Selectable.IsInteractable() ? .42f : 1;
            color.a *= Mathf.Clamp01(preset.Intensity * m_IntensityMultiplier * disabled);
            m_View.color = color;
        }

        public void OnPointerEnter(PointerEventData eventData) => m_Hovered = true;
        public void OnPointerExit(PointerEventData eventData) => m_Hovered = false;
        public void OnSelect(BaseEventData eventData) => m_Selected = true;
        public void OnDeselect(BaseEventData eventData) => m_Selected = false;

        void OnDisable()
        {
            m_Hovered = m_Selected = false;
            if (m_View == null) return;
            m_View.gameObject.SetActive(false);
            Destroy(m_View.gameObject);
            m_View = null;
        }
    }
}
