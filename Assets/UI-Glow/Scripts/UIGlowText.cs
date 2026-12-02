using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RTS.UIGlow
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class UIGlowText : MonoBehaviour, IMaterialModifier
    {
        [SerializeField] UIGlowPreset m_Preset;
        [SerializeField, Min(0)] float m_IntensityMultiplier = 1;
        TMP_Text m_Text;
        Material m_SourceMaterial;
        Material m_GlowMaterial;
        Color m_AppliedColor;
        Vector3 m_AppliedSettings;

        void OnEnable()
        {
            m_Text = GetComponent<TextMeshProUGUI>();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update += RefreshIfChanged;
#endif
            Apply();
        }

        Color PresetColor => m_Preset != null ? m_Preset.Color : Color.white;

        Vector3 Settings => m_Preset != null
            ? new Vector3(Mathf.Clamp01(m_Preset.CurrentIntensity * m_IntensityMultiplier), m_Preset.TextSpread, m_Preset.TextSoftness)
            : Vector3.zero;

#if !UNITY_EDITOR
        void LateUpdate() => RefreshIfChanged();
#endif

        // Watch the shared asset even when Unity skips frames in Edit Mode.
        void RefreshIfChanged()
        {
            if (m_AppliedColor != PresetColor || m_AppliedSettings != Settings) Apply();
        }

        [ContextMenu("Refresh Glow")]
        public void Apply()
        {
            m_AppliedColor = PresetColor;
            m_AppliedSettings = Settings;
            if (m_Text != null) m_Text.SetMaterialDirty();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        // Apply after TMP has set up the UI material, including any stencil mask.
        public Material GetModifiedMaterial(Material baseMaterial)
        {
            if (!isActiveAndEnabled || baseMaterial == null || !baseMaterial.HasProperty("_GlowOuter")
                || !baseMaterial.HasProperty("_UnderlaySoftness")) return baseMaterial;

            if (m_GlowMaterial == null || m_SourceMaterial != baseMaterial || m_GlowMaterial.shader != baseMaterial.shader)
            {
                ReleaseMaterial();
                m_SourceMaterial = baseMaterial;
                m_GlowMaterial = new Material(baseMaterial)
                {
                    name = baseMaterial.name + " (UI Glow)",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            else m_GlowMaterial.CopyPropertiesFromMaterial(baseMaterial);

            m_AppliedColor = PresetColor;
            m_AppliedSettings = Settings;
            var color = m_AppliedColor;
            float strength = m_AppliedSettings.x * color.a;
            color.a = strength * .38f;
            m_GlowMaterial.SetColor("_GlowColor", color);
            m_GlowMaterial.SetFloat("_GlowOffset", 0);
            m_GlowMaterial.SetFloat("_GlowInner", .02f);
            m_GlowMaterial.SetFloat("_GlowOuter", m_AppliedSettings.y);
            m_GlowMaterial.SetFloat("_GlowPower", .30f);
            color.a = strength;
            m_GlowMaterial.SetColor("_UnderlayColor", color);
            m_GlowMaterial.SetFloat("_UnderlayOffsetX", 0);
            m_GlowMaterial.SetFloat("_UnderlayOffsetY", 0);
            m_GlowMaterial.SetFloat("_UnderlayDilate", .01f);
            m_GlowMaterial.SetFloat("_UnderlaySoftness", m_AppliedSettings.z);
            m_GlowMaterial.DisableKeyword("UNDERLAY_INNER");
            if (strength > 0)
            {
                m_GlowMaterial.EnableKeyword("GLOW_ON");
                m_GlowMaterial.EnableKeyword("UNDERLAY_ON");
            }
            else
            {
                m_GlowMaterial.DisableKeyword("GLOW_ON");
                m_GlowMaterial.DisableKeyword("UNDERLAY_ON");
            }
            return m_GlowMaterial;
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= RefreshIfChanged;
#endif
            ReleaseMaterial();
            if (m_Text != null) m_Text.SetMaterialDirty();
        }

        void ReleaseMaterial()
        {
            if (m_GlowMaterial == null) return;
            if (Application.IsPlaying(gameObject)) Destroy(m_GlowMaterial);
            else DestroyImmediate(m_GlowMaterial);
            m_GlowMaterial = null;
            m_SourceMaterial = null;
        }
    }
}
