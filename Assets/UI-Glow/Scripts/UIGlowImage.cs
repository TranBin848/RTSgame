using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RTS.UIGlow
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class UIGlowImage : BaseMeshEffect, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] UIGlowPreset m_Preset;
        [SerializeField] UIGlowPreset m_FocusPreset;
        [SerializeField, Min(0)] float m_IntensityMultiplier = 1;
        [SerializeField, Tooltip("Use the Image tint as the glow color.")]
        bool m_FollowImageColor;
        Image m_View;
        RectTransform m_Target;
        Graphic m_Source;
        Selectable m_Selectable;
        bool m_Hovered, m_Selected;
        float m_PaddingMultiplier = 1;
        Sprite m_SlicedGlowSprite;
        float m_SlicedGlowInset;
        bool m_UseSourceShape;

        public void Configure(UIGlowPreset normal, UIGlowPreset focus, bool followImageColor = false,
            float paddingMultiplier = 1, Sprite slicedGlowSprite = null, float slicedGlowInset = 0, bool useSourceShape = false)
        {
            m_Preset = normal;
            m_FocusPreset = focus;
            m_FollowImageColor = followImageColor;
            m_PaddingMultiplier = paddingMultiplier;
            m_SlicedGlowSprite = slicedGlowSprite;
            m_SlicedGlowInset = slicedGlowInset;
            m_UseSourceShape = useSourceShape;
            if (isActiveAndEnabled) SyncGlow();
        }
        readonly List<UIVertex> m_SourceVertices = new();
        readonly List<UIVertex> m_GlowVertices = new();
        float m_SourceRadius;
        Color m_SourceColor;

        UIGlowPreset CurrentPreset => (m_Hovered || m_Selected) && m_FocusPreset != null
            && (m_Selectable == null || m_Selectable.IsInteractable()) ? m_FocusPreset : m_Preset;

        protected override void OnEnable()
        {
            base.OnEnable();
            m_Source = GetComponent<Image>();
            m_Target = m_Source.rectTransform;
            m_Selectable = GetComponent<Selectable>();
            SyncGlow();
        }

        void CreateSpriteView()
        {
            var glow = new GameObject("UI Glow", typeof(RectTransform), typeof(LayoutElement), typeof(Image));
            glow.hideFlags = HideFlags.DontSave;
            glow.GetComponent<LayoutElement>().ignoreLayout = true;
            m_View = glow.GetComponent<Image>();
            m_View.raycastTarget = false;
        }

        void LateUpdate() => SyncGlow();

        void SyncGlow()
        {
            var preset = CurrentPreset;
            var color = preset != null ? preset.Color : Color.clear;
            if (preset != null && m_FollowImageColor)
            {
                var tint = m_Source.color;
                color = new Color(tint.r, tint.g, tint.b, color.a);
            }
            float disabled = m_Selectable != null && !m_Selectable.IsInteractable() ? .42f : 1;
            if (preset != null) color.a *= Mathf.Clamp01(preset.CurrentIntensity * m_IntensityMultiplier * disabled);

            bool useSource = preset != null && (m_UseSourceShape || preset.UseSourceShape);
            float padding = preset != null ? Mathf.Max(0, preset.ImagePadding - m_SlicedGlowInset) * m_PaddingMultiplier : 0;
            float radius = useSource ? padding : 0;
            Color sourceColor = useSource ? color : Color.clear;
            if (m_SourceRadius != radius || m_SourceColor != sourceColor)
            {
                m_SourceRadius = radius;
                m_SourceColor = sourceColor;
                m_Source.SetVerticesDirty();
            }

            if (useSource || preset == null || preset.GlowSprite == null || m_Target.parent == null)
            {
                if (m_View != null) m_View.enabled = false;
                return;
            }

            if (m_View == null) CreateSpriteView();
            var parent = m_Target.parent;
            var rect = m_View.rectTransform;
            if (rect.parent != parent) rect.SetParent(parent, false);
            int targetIndex = m_Target.GetSiblingIndex();
            int glowIndex = rect.GetSiblingIndex();
            if (glowIndex != targetIndex - 1)
                rect.SetSiblingIndex(glowIndex < targetIndex ? targetIndex - 1 : targetIndex);

            m_View.enabled = m_Source.enabled;
            if (!m_View.enabled) return;

            rect.anchorMin = m_Target.anchorMin;
            rect.anchorMax = m_Target.anchorMax;
            rect.pivot = m_Target.pivot;
            rect.localRotation = m_Target.localRotation;
            rect.localScale = m_Target.localScale;
            var visibleSize = m_Target.rect.size;
            Vector2 fillOffset = Vector2.zero;
            var image = (Image)m_Source;
            if (image.type == Image.Type.Filled && image.fillMethod == Image.FillMethod.Horizontal)
            {
                float width = visibleSize.x * image.fillAmount;
                fillOffset.x = image.fillOrigin == (int)Image.OriginHorizontal.Left
                    ? (width - visibleSize.x) * m_Target.pivot.x
                    : (visibleSize.x - width) * (1 - m_Target.pivot.x);
                visibleSize.x = width;
                if (image.fillAmount <= .001f) { m_View.enabled = false; return; }
            }
            else if (image.type == Image.Type.Filled && image.fillMethod == Image.FillMethod.Vertical)
            {
                float height = visibleSize.y * image.fillAmount;
                fillOffset.y = image.fillOrigin == (int)Image.OriginVertical.Bottom
                    ? (height - visibleSize.y) * m_Target.pivot.y
                    : (visibleSize.y - height) * (1 - m_Target.pivot.y);
                visibleSize.y = height;
                if (image.fillAmount <= .001f) { m_View.enabled = false; return; }
            }
            var size = visibleSize + Vector2.one * (2 * padding);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            rect.localPosition = m_Target.localPosition + m_Target.localRotation * Vector3.Scale(
                fillOffset + (Vector2.one - 2 * m_Target.pivot) * -padding, m_Target.localScale);

            var glowSprite = m_SlicedGlowSprite != null ? m_SlicedGlowSprite : preset.GlowSprite;
            m_View.sprite = glowSprite;
            m_View.type = glowSprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            m_View.pixelsPerUnitMultiplier = m_SlicedGlowSprite != null ? 1 / m_PaddingMultiplier : 1;
            m_View.color = color;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            const int directions = 8;
            const int rings = 3;
            // Limit the expanded triangle stream to UGUI's 16-bit vertex range.
            if (!IsActive() || m_SourceRadius <= 0 || m_SourceColor.a <= 0 ||
                mesh.currentIndexCount == 0 || mesh.currentIndexCount >= 65000 / (1 + directions * rings)) return;

            m_SourceVertices.Clear();
            mesh.GetUIVertexStream(m_SourceVertices);
            m_GlowVertices.Clear();
            Color32 tint = m_SourceColor;
            for (int ring = rings; ring > 0; ring--)
            {
                float distance = m_SourceRadius * ring / rings;
                float opacity = (rings + 1f - ring) / (directions * rings);
                for (int direction = 0; direction < directions; direction++)
                {
                    float angle = (direction + (ring % 2) * .5f) * (2f * Mathf.PI / directions);
                    var offset = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance);
                    foreach (var original in m_SourceVertices)
                    {
                        UIVertex vertex = original;
                        vertex.position += offset;
                        tint.a = (byte)Mathf.RoundToInt(original.color.a * m_SourceColor.a * opacity);
                        vertex.color = tint;
                        m_GlowVertices.Add(vertex);
                    }
                }
            }

            m_GlowVertices.AddRange(m_SourceVertices);
            mesh.Clear();
            mesh.AddUIVertexTriangleStream(m_GlowVertices);
        }

        public void OnPointerEnter(PointerEventData eventData) => m_Hovered = true;
        public void OnPointerExit(PointerEventData eventData) => m_Hovered = false;
        public void OnSelect(BaseEventData eventData) => m_Selected = true;
        public void OnDeselect(BaseEventData eventData) => m_Selected = false;

        protected override void OnDisable()
        {
            base.OnDisable();
            m_Hovered = m_Selected = false;
            if (m_View == null) return;
            var view = m_View.gameObject;
            m_View = null;
            view.SetActive(false);
#if UNITY_EDITOR
            // A prefab preview may still be deactivating the parent hierarchy.
            if (!Application.IsPlaying(gameObject))
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (view) DestroyImmediate(view);
                };
                return;
            }
#endif
            Destroy(view);
        }
    }
}
