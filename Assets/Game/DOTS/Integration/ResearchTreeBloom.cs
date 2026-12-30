using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

[DefaultExecutionOrder(50)]
public sealed class ResearchTreeBloom : MonoBehaviour
{
    static readonly int EmissionIntensity = Shader.PropertyToID("_EmissionIntensity");
    static readonly Vector3 CameraOrigin = new(20000, 20000, 0);
    readonly List<Emitter> m_Emitters = new();
    MaterialPropertyBlock m_Emission;
    RawImage m_Output;
    RectTransform m_Viewport;
    Camera m_Camera;
    GameObject m_Stage;
    VolumeProfile m_Profile;
    Bloom m_Bloom;
    Material m_EmitterMaterial, m_CompositeMaterial;
    RenderTexture m_Target;
    Image m_Hovered;
    bool m_Menu;
    [SerializeField] TMPro.TextMeshProUGUI m_MenuTitle;
    [SerializeField, ColorUsage(false, true)] Color m_TitleEmission = new(2f, 1.65f, 1.1f);
    MeshRenderer m_TitleRenderer;
    Material m_TitleMaterial;

    public bool IsAvailable => m_Camera != null && (m_Menu || m_Output.enabled);

    sealed class Emitter
    {
        public Image Frame;
        public Image HoverFace;
        public Image Reveal;
        public Selectable Control;
        public RTS.UIGlow.UIGlowImage Fallback;
        public SpriteRenderer Renderer;
        public MainMenuButtonMotion Motion;
        public bool Focused;
    }

    public void Initialize(RawImage output, RectTransform viewport, bool menu = false)
    {
        m_Menu = menu;
        int layer = LayerMask.NameToLayer("UI");
        var emission = Resources.Load<Shader>("SpriteEmission");
        var composite = Resources.Load<Shader>("ResearchTreeBloomComposite");
        m_Output = output;
        m_Output.enabled = false;
        if (layer < 0 || emission == null || composite == null ||
            GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset { supportsHDR: true } ||
            !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return;

        m_Viewport = viewport;
        m_Emission = new MaterialPropertyBlock();
        m_EmitterMaterial = new Material(emission) { name = "Tech tree frame emission" };
        m_EmitterMaterial.SetFloat("_EmissionThreshold", .24f);
        m_EmitterMaterial.SetFloat("_EmissionUseSpriteColor", 1);
        m_CompositeMaterial = new Material(composite) { name = "Tech tree bloom composite" };
        m_Output.material = m_CompositeMaterial;

        // A separate camera and local volume keep the mount away from gameplay geometry and volume stacks.
        m_Stage = new GameObject(menu ? "Menu bloom stage" : "Tech tree bloom stage") { layer = layer, hideFlags = HideFlags.DontSave };
        m_Stage.transform.position = CameraOrigin;
        var bounds = m_Stage.AddComponent<BoxCollider>();
        bounds.isTrigger = true;
        bounds.size = Vector3.one * 30;
        var volume = m_Stage.AddComponent<Volume>();
        volume.isGlobal = false;
        volume.priority = 100;
        m_Profile = ScriptableObject.CreateInstance<VolumeProfile>();
        m_Bloom = m_Profile.Add<Bloom>(true);
        m_Bloom.threshold.value = .9f;
        m_Bloom.intensity.value = menu ? 3.15f : 1.35f;
        m_Bloom.scatter.value = menu ? .58f : .36f;
        m_Bloom.maxIterations.value = 5;
        volume.sharedProfile = m_Profile;

        m_Camera = m_Stage.AddComponent<Camera>();
        m_Camera.enabled = false;
        m_Camera.transform.position = CameraOrigin + (menu ? Vector3.right * 5000 : Vector3.zero) - Vector3.forward * 10;
        bounds.center = Vector3.forward * 10;
        m_Camera.orthographic = true;
        m_Camera.nearClipPlane = .1f;
        m_Camera.farClipPlane = 30;
        m_Camera.clearFlags = CameraClearFlags.SolidColor;
        m_Camera.backgroundColor = Color.black;
        m_Camera.cullingMask = 1 << layer;
        m_Camera.allowHDR = true;
        m_Camera.allowMSAA = false;
        m_Camera.depth = -10;
        var data = m_Camera.GetUniversalAdditionalCameraData();
        data.volumeLayerMask = 1 << layer;
        data.renderPostProcessing = true;
        data.renderShadows = false;
        if (menu && m_MenuTitle) InitializeTitle();
        m_Output.enabled = true;
    }

    void InitializeTitle()
    {
        var shader = Resources.Load<Shader>("MenuTitleEmission");
        if (!shader || !shader.isSupported) return;
        // Share TMP's live glyph mesh. Only its SDF fill enters the HDR camera.
        m_MenuTitle.ForceMeshUpdate();
        var proxy = new GameObject("Title emission") { layer = m_Stage.layer };
        proxy.transform.SetParent(m_Stage.transform, false);
        proxy.AddComponent<MeshFilter>().sharedMesh = m_MenuTitle.mesh;
        m_TitleMaterial = new Material(shader) { mainTexture = m_MenuTitle.font.atlasTexture };
        m_TitleMaterial.SetColor("_Emission", m_TitleEmission);
        m_TitleRenderer = proxy.AddComponent<MeshRenderer>();
        m_TitleRenderer.sharedMaterial = m_TitleMaterial;
        m_TitleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        m_TitleRenderer.enabled = false;
    }

    public void SetHover(Image frame, bool hovered)
    {
        if (hovered) m_Hovered = frame;
        else if (m_Hovered == frame) m_Hovered = null;
    }

    public void AddFrame(Image frame, Image reveal = null, Selectable control = null,
        RTS.UIGlow.UIGlowImage fallback = null, Image hoverFace = null)
    {
        if (!IsAvailable) return;
        var proxy = new GameObject(control != null ? control.name + " emission" : "Frame emission") { layer = m_Stage.layer };
        proxy.transform.SetParent(m_Stage.transform, false);
        var renderer = proxy.AddComponent<SpriteRenderer>();
        renderer.sprite = frame.sprite;
        if (control != null) renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.sharedMaterial = m_EmitterMaterial;
        renderer.enabled = false;
        var emitter = new Emitter
        {
            Frame = frame, HoverFace = hoverFace, Reveal = reveal, Control = control, Fallback = fallback, Renderer = renderer
        };
        if (m_Menu) emitter.Motion = control.GetComponent<MainMenuButtonMotion>();
        SetIntensity(emitter);
        m_Emitters.Add(emitter);
    }

    void LateUpdate()
    {
        if (!IsAvailable) return;
        int topOrder = int.MinValue;
        if (m_Menu)
        {
            bool showTitle = m_TitleRenderer && m_MenuTitle && m_MenuTitle.isActiveAndEnabled;
            if (showTitle) topOrder = m_MenuTitle.canvas.sortingOrder;
            for (int i = m_Emitters.Count - 1; i >= 0; i--)
            {
                var item = m_Emitters[i];
                if (!item.Frame)
                {
                    Destroy(item.Renderer.gameObject);
                    m_Emitters.RemoveAt(i);
                }
                else if (item.Frame.isActiveAndEnabled && item.Control.IsInteractable())
                    topOrder = Mathf.Max(topOrder, item.Frame.canvas.sortingOrder);
            }
            bool visible = GameFlowMenu.PostEffects && topOrder != int.MinValue;
            if (m_TitleRenderer)
            {
                m_TitleRenderer.enabled = visible && showTitle && topOrder == m_MenuTitle.canvas.sortingOrder;
                if (m_TitleRenderer.enabled)
                {
                    var source = m_MenuTitle.rectTransform;
                    var proxy = m_TitleRenderer.transform;
                    var local = m_Viewport.InverseTransformPoint(source.position);
                    proxy.localPosition = new Vector3(local.x, local.y, 10);
                    proxy.localRotation = Quaternion.Inverse(m_Viewport.rotation) * source.rotation;
                    proxy.localScale = m_Viewport.InverseTransformVector(source.TransformVector(Vector3.one));
                }
            }
            if (m_Output.enabled != visible) m_Output.enabled = visible;
            if (!visible)
            {
                m_Camera.enabled = false;
                return;
            }
        }
        var rect = m_Viewport.rect;
        if (rect.width < 1 || rect.height < 1) return;
        var pixels = m_Viewport.TransformVector(new Vector3(rect.width, rect.height));
        float scale = Mathf.Min(.5f, 1024f / Mathf.Abs(pixels.x), 576f / Mathf.Abs(pixels.y));
        int width = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(pixels.x) * scale));
        int height = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(pixels.y) * scale));
        if (m_Target == null || m_Target.width != width || m_Target.height != height)
        {
            ReleaseTarget();
            m_Target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGBHalf)
            {
                name = "Tech tree HDR bloom",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            if (!m_Target.Create())
            {
                m_Menu = false;
                m_Output.enabled = false;
                foreach (var emitter in m_Emitters)
                    if (emitter.Fallback != null) emitter.Fallback.enabled = true;
                return;
            }
            m_Camera.targetTexture = m_Target;
            m_Output.texture = m_Target;
        }
        m_Camera.aspect = rect.width / rect.height;
        m_Camera.orthographicSize = rect.height * .5f;

        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        foreach (var emitter in m_Emitters)
        {
            bool hovered = m_Menu ? emitter.Motion && emitter.Motion.Hovered : m_Hovered == emitter.Frame;
            var source = hovered && emitter.HoverFace != null ? emitter.HoverFace : emitter.Frame;
            var frame = source.rectTransform;
            var local = m_Viewport.InverseTransformPoint(frame.TransformPoint(frame.rect.center));
            bool control = emitter.Control != null;
            bool revealed = emitter.Frame.isActiveAndEnabled && (emitter.Reveal == null || emitter.Reveal.isActiveAndEnabled && emitter.Reveal.color.a >= .99f)
                && (!control || emitter.Control.IsInteractable());
            emitter.Renderer.enabled = revealed && (!m_Menu || emitter.Frame.canvas.sortingOrder == topOrder);
            if (!emitter.Renderer.enabled) continue;
            if (emitter.Renderer.sprite != source.sprite) emitter.Renderer.sprite = source.sprite;
            Vector3 horizontal = m_Viewport.InverseTransformVector(frame.TransformVector(Vector3.right));
            Vector3 vertical = m_Viewport.InverseTransformVector(frame.TransformVector(Vector3.up));
            var transform = emitter.Renderer.transform;
            transform.localPosition = new Vector3(local.x, local.y, 10);
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(horizontal.y, horizontal.x) * Mathf.Rad2Deg);
            if (control)
            {
                float referencePixels = emitter.Frame.canvas.referencePixelsPerUnit;
                emitter.Renderer.size = frame.rect.size / referencePixels;
                transform.localScale = new Vector3(horizontal.magnitude * referencePixels, vertical.magnitude * referencePixels, 1);
            }
            else
            {
                var spriteSize = emitter.Renderer.sprite.bounds.size;
                transform.localScale = new Vector3(horizontal.magnitude * frame.rect.width / spriteSize.x,
                    vertical.magnitude * frame.rect.height / spriteSize.y, 1);
            }
            Color tint = source.color;
            float peak = Mathf.Max(.01f, tint.maxColorComponent);
            var chroma = new Color(tint.r / peak, tint.g / peak, tint.b / peak, 1);
            if (emitter.Renderer.color != chroma) emitter.Renderer.color = chroma;
            bool focused = hovered || (control && selected == emitter.Control.gameObject);
            if (emitter.Focused == focused) continue;
            emitter.Focused = focused;
            SetIntensity(emitter);
        }
        m_Camera.enabled = true;
    }

    void SetIntensity(Emitter emitter)
    {
        emitter.Renderer.GetPropertyBlock(m_Emission);
        float intensity = emitter.Control != null ? (emitter.Focused ? .48f : .2f) : (emitter.Focused ? 2.65f : 1.95f);
        if (m_Menu) intensity = emitter.Focused ? 1.65f : 1.45f;
        m_Emission.SetFloat(EmissionIntensity, intensity);
        emitter.Renderer.SetPropertyBlock(m_Emission);
    }

    void OnDisable()
    {
        m_Hovered = null;
        if (m_Camera != null) m_Camera.enabled = false;
    }

    void ReleaseTarget()
    {
        if (m_Target == null) return;
        m_Camera.enabled = false;
        m_Camera.targetTexture = null;
        m_Target.Release();
        Destroy(m_Target);
        m_Target = null;
    }

    void OnDestroy()
    {
        ReleaseTarget();
        if (m_Stage != null) Destroy(m_Stage);
        if (m_Bloom != null) Destroy(m_Bloom);
        if (m_Profile != null) Destroy(m_Profile);
        if (m_EmitterMaterial != null) Destroy(m_EmitterMaterial);
        if (m_CompositeMaterial != null) Destroy(m_CompositeMaterial);
        if (m_TitleMaterial != null) Destroy(m_TitleMaterial);
    }
}
