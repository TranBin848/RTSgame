using UnityEngine;
using UnityEngine.Rendering;

namespace RTS.WorldGlow
{
    [ExecuteAlways, DefaultExecutionOrder(175)]
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteGlow : MonoBehaviour
    {
        public enum GlowColorMode { SpriteColor, CustomColor }

        [SerializeField] GlowColorMode m_ColorMode;
        [SerializeField, ColorUsage(false, true)] Color m_Color = new(1, .65f, .25f);
        [SerializeField, Min(0)] float m_Intensity = .9f;
        [SerializeField, Min(0)] float m_Radius = .28f;

        [SerializeField] Material m_EmissionMaterial;
        [SerializeField] RTS.Glow.GlowRhythm m_Rhythm;
        public Material EmissionMaterial => m_EmissionMaterial;
        static void Release(Object value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }

        static Material s_Material;
        static int s_Users;
        bool m_HasMaterial;
        bool m_ShaderUnavailable;
        SpriteRenderer m_Source;
        MeshRenderer m_View;
        Mesh m_Mesh;
        MaterialPropertyBlock m_Block;
        MaterialPropertyBlock m_SourceProperties;
        readonly Vector3[] m_Vertices = new Vector3[4];
        Sprite m_Sprite;
        float m_BuiltRadius;
        bool m_FlipX, m_FlipY, m_ValidSprite;
        Vector4 m_UvRect;
        Vector2 m_SpriteSize;
        Texture m_Fog;
        Vector4 m_FogBounds;
        Vector2 m_Foot;
        bool m_UseDepth, m_MaskFog, m_Visible = true;
        bool m_OutsideOnly;
        float m_HaloRadiusPixels;

        void OnEnable()
        {
            m_Source = GetComponent<SpriteRenderer>();
            m_ShaderUnavailable = false;
        }

        void CreateView()
        {
            if (s_Material == null)
            {
                var shader = Resources.Load<Shader>("WorldSpriteGlow");
                if (shader == null || !shader.isSupported)
                {
                    Debug.LogWarning("World Sprite Glow shader is unavailable.", this);
                    m_ShaderUnavailable = true;
                    return;
                }
                s_Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            s_Users++;
            m_HasMaterial = true;

            var view = new GameObject("Sprite Glow View", typeof(MeshFilter), typeof(MeshRenderer));
            view.hideFlags = HideFlags.DontSave;
            view.transform.SetParent(transform, false);
            m_Mesh = new Mesh { name = "Padded sprite glow", hideFlags = HideFlags.HideAndDontSave };
            m_Mesh.MarkDynamic();
            m_Mesh.vertices = m_Vertices;
            m_Mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            m_Mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            view.GetComponent<MeshFilter>().sharedMesh = m_Mesh;
            m_View = view.GetComponent<MeshRenderer>();
            m_View.sharedMaterial = s_Material;
            m_View.shadowCastingMode = ShadowCastingMode.Off;
            m_View.receiveShadows = false;
            m_Block = new MaterialPropertyBlock();
            m_SourceProperties = new MaterialPropertyBlock();
            m_Sprite = null;
            m_View.enabled = false;
        }

        public void SetDepthContext(Vector2 foot, Texture fog, Vector4 bounds, bool maskFog, bool visible)
        {
            m_UseDepth = true;
            m_Foot = foot;
            m_Fog = fog;
            m_FogBounds = bounds;
            m_MaskFog = maskFog;
            m_Visible = visible;
        }

        public void ClearDepthContext()
        {
            m_UseDepth = m_MaskFog = false;
            m_Visible = true;
            m_Fog = null;
        }

        public void SetSpriteColorHalo(float strength, float radiusPixels)
        {
            m_OutsideOnly = true;
            m_HaloRadiusPixels = radiusPixels;
            m_ColorMode = GlowColorMode.SpriteColor;
            m_Intensity = strength;
        }

        void LateUpdate() => RefreshPresentation();

        public void SetColoredHalo(Color color, float strength, float radiusPixels)
        {
            SetSpriteColorHalo(strength, radiusPixels);
            m_ColorMode = GlowColorMode.CustomColor;
            m_Color = color;
        }

        public void RefreshPresentation()
        {
            if (m_Source == null || !isActiveAndEnabled) return;
            var material = m_EmissionMaterial;
            if (material != null && material.HasProperty("_EmissionEnabled"))
            {
                m_Intensity = material.GetFloat("_EmissionEnabled") * material.GetFloat("_EmissionIntensity");
                m_Radius = m_Source.sprite == null ? 0 : material.GetFloat("_EmissionRadius") / m_Source.sprite.pixelsPerUnit;
                m_Color = material.GetColor("_EmissionColor");
                m_ColorMode = material.GetFloat("_EmissionUseSpriteColor") > .5f ? GlowColorMode.SpriteColor : GlowColorMode.CustomColor;
            }
            var sprite = m_Source.sprite;
            bool haloOnly = material != null && material.HasProperty("_GlowHaloOnly") && material.GetFloat("_GlowHaloOnly") > .5f;
            if (m_OutsideOnly && sprite != null)
                m_Radius = m_HaloRadiusPixels / sprite.pixelsPerUnit;
            if (!m_Source.enabled || m_Source.forceRenderingOff || m_Source.color.a <= 0 ||
                !m_Visible || sprite == null || m_Source.drawMode != SpriteDrawMode.Simple || m_Intensity <= 0 || m_Radius <= 0)
            {
                if (m_View != null) m_View.enabled = false;
                return;
            }

            if (m_View == null && !m_ShaderUnavailable) CreateView();
            if (m_View == null) return;
            if (m_Sprite != sprite || m_BuiltRadius != m_Radius ||
                m_FlipX != m_Source.flipX || m_FlipY != m_Source.flipY)
                Rebuild(sprite);

            m_View.enabled = m_ValidSprite;
            if (!m_View.enabled) return;
            m_View.gameObject.layer = gameObject.layer;
            m_View.sortingLayerID = m_Source.sortingLayerID;
            m_View.sortingOrder = m_Source.sortingOrder;
            m_Block.SetTexture("_MainTex", sprite.texture);
            m_Block.SetVector("_SpriteUV", m_UvRect);
            var radiusUv = new Vector2(m_Radius / m_SpriteSize.x, m_Radius / m_SpriteSize.y);
            m_Block.SetVector("_RadiusUV", new Vector4(radiusUv.x, radiusUv.y, 0, 0));
            m_Block.SetColor("_SpriteTint", m_Source.color);
            m_Block.SetColor("_GlowColor", m_Color);
            m_Block.SetFloat("_UseCustomColor", m_ColorMode == GlowColorMode.CustomColor ? 1 : 0);
            m_Block.SetFloat("_Intensity", m_Intensity * (m_Rhythm != null ? m_Rhythm.Strength : 1f));
            m_Block.SetFloat("_OutsideOnly", haloOnly ? 2 : m_OutsideOnly ? 1 : 0);
            m_Block.SetFloat("_EmissionThreshold", material != null ? material.GetFloat("_EmissionThreshold") : 0);
            m_Block.SetVector("_FogBounds", m_FogBounds);
            m_Block.SetTexture("_FogTex", m_Fog != null ? m_Fog : Texture2D.blackTexture);
            m_Block.SetFloat("_MaskFog", m_MaskFog ? 1 : 0);
            m_Block.SetFloat("_UseDepth", m_UseDepth ? 1 : 0);
            m_Block.SetFloat("_FootY", m_Foot.y);
            m_Source.GetPropertyBlock(m_SourceProperties);
            m_Block.SetFloat("_HitShake", m_SourceProperties.GetFloat("_HitShake"));
            m_View.SetPropertyBlock(m_Block);
        }

        void Rebuild(Sprite sprite)
        {
            m_Sprite = sprite;
            m_BuiltRadius = m_Radius;
            m_FlipX = m_Source.flipX;
            m_FlipY = m_Source.flipY;
            m_ValidSprite = !sprite.packed || (sprite.packingMode == SpritePackingMode.Rectangle &&
                sprite.packingRotation == SpritePackingRotation.None);
            if (!m_ValidSprite) return;

            var rect = sprite.textureRect;
            var texture = sprite.texture;
            m_UvRect = new Vector4(rect.x / texture.width, rect.y / texture.height,
                rect.width / texture.width, rect.height / texture.height);
            m_SpriteSize = rect.size / sprite.pixelsPerUnit;
            var min = (sprite.textureRectOffset - sprite.pivot) / sprite.pixelsPerUnit - Vector2.one * m_Radius;
            var max = min + m_SpriteSize + Vector2.one * (2 * m_Radius);
            float x = m_FlipX ? -1 : 1;
            float y = m_FlipY ? -1 : 1;
            m_Vertices[0] = new Vector3(min.x * x, min.y * y);
            m_Vertices[1] = new Vector3(max.x * x, min.y * y);
            m_Vertices[2] = new Vector3(min.x * x, max.y * y);
            m_Vertices[3] = new Vector3(max.x * x, max.y * y);
            m_Mesh.vertices = m_Vertices;
            m_Mesh.RecalculateBounds();
        }

        void OnDisable()
        {
            if (m_View != null)
            {
                m_View.enabled = false;
                Release(m_View.gameObject);
            }
            if (m_Mesh != null) Release(m_Mesh);
            m_View = null;
            m_Mesh = null;
            if (!m_HasMaterial) return;
            m_HasMaterial = false;
            if (--s_Users == 0)
            {
                Release(s_Material);
                s_Material = null;
            }
        }
    }
}
