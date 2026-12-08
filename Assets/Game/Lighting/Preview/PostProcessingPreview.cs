#if UNITY_EDITOR
using System;
using System.Linq;
using RTS.WorldGlow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public sealed class PostProcessingPreview : MonoBehaviour
{
    [SerializeField] Camera m_Camera;
    [SerializeField] Volume m_Volume;
    [SerializeField] EnvironmentPresentationDefinition m_Palette;
    [SerializeField] Transform m_Gallery;
    [SerializeField] SpriteRenderer m_Shrub, m_Rock, m_Watchpost;
    [SerializeField] Texture2D m_ShrubTexture, m_RockTexture, m_WatchpostTexture;

    sealed class Track
    {
        public Animator Animator;
        public AnimationClip[] Clips;
        public int ClipIndex;
        public float Frame;
        public AnimationClip Clip => Clips[ClipIndex];
        public void Sample() => Clip.SampleAnimation(Animator.gameObject, Frame * Clip.length);
    }

    sealed class Exhibit
    {
        public Transform Root;
        public Bounds Bounds;
        public Track[] Tracks;
    }

    Exhibit[] m_Exhibits;
    string[] m_Groups;
    SpriteGlow[] m_Glows;
    SpriteGlow[] m_ActorGlows;
    Bounds m_Overview;
    VolumeProfile m_Profile;
    ColorAdjustments m_Color;
    Vignette m_Vignette;
    Bloom m_Bloom;
    UniversalAdditionalCameraData m_CameraData;
    SpriteRenderer[] m_Units, m_Buildings;
    MaterialPropertyBlock m_UnitProperties;
    bool m_Post = true, m_Glow = true, m_Playing = true, m_Focus;
    float m_Hour = 12, m_Speed = 1, m_Zoom = 1, m_PanelWidth;
    float? m_BloomOverride;
    int m_Selected, m_Track, m_Group;
    RectTransform m_Panel, m_ObjectList, m_ClipList, m_AnimationControls;
    RectTransform[] m_Tags;
    Text m_TimeLabel, m_PostLabel, m_GlowLabel, m_BloomLabel, m_GroupLabel, m_ObjectLabel;
    Text m_PlayLabel, m_FrameLabel, m_SpeedLabel, m_ZoomLabel;
    Button m_AnimatorButton;
    Slider m_TimeSlider, m_BloomSlider, m_FrameSlider, m_ZoomSlider;
    Font m_Font;
    static readonly Color Accent = new(.48f, .87f, .83f);
    static readonly Color ButtonColor = new(.16f, .22f, .28f);

    void Awake()
    {
        m_CameraData = m_Camera.GetUniversalAdditionalCameraData();
        m_Profile = ScriptableObject.CreateInstance<VolumeProfile>();
        foreach (var component in m_Volume.sharedProfile.components)
            m_Profile.components.Add(Instantiate(component));
        m_Volume.profile = m_Profile;
        m_Profile.TryGet(out m_Color);
        m_Profile.TryGet(out m_Vignette);
        m_Bloom = EnvironmentPresentationDefinition.ConfigureBloom(m_Profile);
        m_UnitProperties = new MaterialPropertyBlock();
        m_Units = m_Gallery.Find("Quân và sinh vật").GetComponentsInChildren<SpriteRenderer>(true);
        m_Buildings = m_Gallery.Find("Công trình").GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var renderer in m_Units.Concat(m_Buildings))
            renderer.sharedMaterial = m_Palette.FootDepthMaterial;
        m_ActorGlows = m_Units.Concat(m_Buildings).Select(renderer =>
        {
            var glow = renderer.gameObject.AddComponent<SpriteGlow>();
            glow.SetSpriteColorHalo(0, WorldDepthPresentation.ActorHaloRadiusPixels);
            return glow;
        }).ToArray();
        m_Shrub.sprite = DecorSprite(m_ShrubTexture, m_ShrubTexture.height, .5f);
        m_Rock.sprite = DecorSprite(m_RockTexture, m_RockTexture.width, .5f);
        m_Watchpost.sprite = DecorSprite(m_WatchpostTexture, m_WatchpostTexture.width, .15f);

        var groups = m_Gallery.Cast<Transform>().ToArray();
        m_Groups = new[] { "Tất cả" }.Concat(groups.Select(group => group.name)).ToArray();
        m_Exhibits = groups.SelectMany(group => group.Cast<Transform>()).Select(CreateExhibit).ToArray();
        m_Overview = m_Exhibits[0].Bounds;
        foreach (var exhibit in m_Exhibits)
            m_Overview.Encapsulate(exhibit.Bounds);
        m_Glows = m_Gallery.GetComponentsInChildren<SpriteGlow>(true).Where(glow => glow.enabled).ToArray();
        ApplyLook();
        BuildControls();
    }

    static Sprite DecorSprite(Texture2D texture, int width, float worldWidth) =>
        Sprite.Create(texture, new Rect(0, 0, width, texture.height), new Vector2(.5f, .5f), width / worldWidth);

    static Exhibit CreateExhibit(Transform root)
    {
        var tracks = root.GetComponentsInChildren<Animator>(true)
            .Where(animator => animator.runtimeAnimatorController != null)
            .Select(CreateTrack).Where(track => track.Clips.Length > 0).ToArray();
        foreach (var track in tracks) track.Sample();
        return new Exhibit { Root = root, Bounds = BoundsOf(root), Tracks = tracks };
    }

    static Track CreateTrack(Animator animator)
    {
        animator.enabled = false;
        var clips = animator.runtimeAnimatorController.animationClips.Where(clip => clip != null)
            .Distinct().OrderBy(clip => clip.name).ToArray();
        int idle = Array.FindIndex(clips, clip => clip.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0);
        return new Track { Animator = animator, Clips = clips, ClipIndex = Mathf.Max(0, idle) };
    }

    static Bounds BoundsOf(Transform root)
    {
        var bounds = new Bounds(root.position, Vector3.zero);
        foreach (var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sprite.sprite != null && sprite.enabled && IsVisibleUnder(sprite.transform, root))
                bounds.Encapsulate(sprite.bounds);
        }
        return bounds;
    }

    static bool IsVisibleUnder(Transform child, Transform root)
    {
        for (var current = child; current != root; current = current.parent)
            if (!current.gameObject.activeSelf) return false;
        return true;
    }

    void ApplyLook()
    {
        var palette = EvaluateHour(m_Hour);
        m_Color.colorFilter.Override(palette.Filter);
        m_Color.postExposure.Override(Mathf.Log(palette.Intensity, 2));
        m_Vignette.intensity.Override(palette.Vignette);
        m_CameraData.renderPostProcessing = m_Post;
        m_Bloom.intensity.Override(m_BloomOverride ?? palette.BloomIntensity);
        SetBrightness(m_Units, palette.SpriteBrightnessBoost);
        SetBrightness(m_Buildings, palette.SpriteBrightnessBoost * WorldDepthPresentation.BuildingBrightnessScale);
        foreach (var glow in m_ActorGlows)
        {
            if (UsesCostumeAccent(glow.GetComponent<SpriteRenderer>()))
            {
                var color = glow.name switch {
                    "Monk" => WorldDepthPresentation.VioletHalo,
                    "Lancer" => WorldDepthPresentation.GoldHalo,
                    _ => WorldDepthPresentation.RedHalo
                };
                glow.SetColoredHalo(color, WorldDepthPresentation.MilitaryHaloStrength(palette.SpriteBrightnessBoost),
                    WorldDepthPresentation.ActorHaloRadiusPixels);
            }
            else glow.SetSpriteColorHalo(palette.SpriteBrightnessBoost * WorldDepthPresentation.ActorHaloStrength,
                WorldDepthPresentation.ActorHaloRadiusPixels);
        }
        foreach (var glow in m_Glows)
            glow.enabled = m_Glow;
    }

    static bool UsesCostumeAccent(SpriteRenderer renderer) =>
        renderer.name is "Warrior" or "Archer" or "Lancer" or "Monk";

    void SetBrightness(SpriteRenderer[] renderers, float boost)
    {
        foreach (var renderer in renderers)
        {
            renderer.GetPropertyBlock(m_UnitProperties);
            bool military = UsesCostumeAccent(renderer);
            m_UnitProperties.SetFloat(WorldDepthPresentation.NightSpriteBrightnessBoostId, military ? 0 : boost);
            m_UnitProperties.SetFloat(WorldDepthPresentation.CostumeAccentId,
                military && m_Glow ? WorldDepthPresentation.CostumeAccent(boost) : 0);
            renderer.SetPropertyBlock(m_UnitProperties);
        }
    }

    EnvironmentPresentationDefinition.Palette EvaluateHour(float hour)
    {
        var (phase, progress) = EnvironmentPresentationDefinition.PhaseAtHour(hour);
        return m_Palette.Evaluate(phase, progress);
    }

    void Update()
    {
        if (m_Playing)
        {
            foreach (var exhibit in m_Exhibits)
            foreach (var track in exhibit.Tracks)
            {
                track.Frame = Mathf.Repeat(track.Frame + Time.unscaledDeltaTime * m_Speed /
                    Mathf.Max(track.Clip.length, .001f), 1);
                track.Sample();
            }
            UpdateTimeline();
        }
    }

    void LateUpdate()
    {
        m_PanelWidth = Mathf.Min(Screen.width * .55f, Mathf.Clamp(Screen.width * .29f, 255, 365));
        m_Panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, m_PanelWidth);
        m_Camera.rect = new Rect(m_PanelWidth / Screen.width, 0, 1 - m_PanelWidth / Screen.width, 1);
        var bounds = m_Focus ? m_Exhibits[m_Selected].Bounds : m_Overview;
        Vector3 center = bounds.center;
        m_Camera.transform.position = new Vector3(center.x, center.y, -10);
        float aspect = Mathf.Max(.1f, m_Camera.pixelWidth / (float)m_Camera.pixelHeight);
        float padding = m_Focus ? .85f : 1.45f;
        m_Camera.orthographicSize = Mathf.Max(1, Mathf.Max(bounds.extents.y + padding,
            (bounds.extents.x + padding) / aspect)) / (m_Focus ? m_Zoom : 1);
        for (int i = 0; i < m_Tags.Length; i++)
        {
            var exhibitBounds = m_Exhibits[i].Bounds;
            m_Tags[i].anchoredPosition = m_Camera.WorldToScreenPoint(new Vector3(exhibitBounds.center.x,
                exhibitBounds.min.y - .2f, 0));
        }
    }

    void BuildControls()
    {
        m_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvas = Node("Preview UI", transform).gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        new GameObject("Preview Input", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform);

        m_Panel = Node("Controls", canvas.transform);
        m_Panel.anchorMin = Vector2.zero;
        m_Panel.anchorMax = Vector2.up;
        m_Panel.pivot = Vector2.zero;
        m_Panel.anchoredPosition = Vector2.zero;
        m_Panel.sizeDelta = Vector2.zero;
        m_Panel.gameObject.AddComponent<Image>().color = new Color(.075f, .105f, .145f);
        var controls = Scroll(m_Panel, "Panel scroll");
        Stretch((RectTransform)controls.parent, 12);
        Label(controls, "Thử ánh sáng", 24, 33);
        m_TimeLabel = Heading(controls, "");
        var presets = Row(controls);
        ButtonFor(presets, "Sáng", () => m_TimeSlider.value = 7);
        ButtonFor(presets, "Trưa", () => m_TimeSlider.value = 12);
        ButtonFor(presets, "Chiều", () => m_TimeSlider.value = 17);
        ButtonFor(presets, "Đêm", () => m_TimeSlider.value = 22);
        m_TimeSlider = SliderFor(controls, "Giờ", 0, 23.999f, m_Hour, value =>
        {
            m_Hour = value;
            m_BloomOverride = null;
            RefreshLook();
        });

        var post = ButtonFor(controls, "", () => { m_Post = !m_Post; RefreshLook(); });
        post.name = "Post-processing toggle";
        m_PostLabel = post.GetComponentInChildren<Text>();
        var glow = ButtonFor(controls, "", () => { m_Glow = !m_Glow; RefreshLook(); });
        glow.name = "SpriteGlow toggle";
        m_GlowLabel = glow.GetComponentInChildren<Text>();
        m_BloomLabel = Label(controls, "");
        m_BloomSlider = SliderFor(controls, "Bloom", 0, 3, 0, value =>
        {
            m_BloomOverride = value;
            RefreshLook();
        });

        var objects = Row(controls);
        Heading(objects, $"VẬT THỂ  {m_Exhibits.Length}");
        ButtonFor(objects, "Toàn cảnh", () => SetFocus(false), 95);
        var groups = Row(controls);
        ButtonFor(groups, "‹", () => CycleGroup(-1), 34);
        m_GroupLabel = Label(groups, "", alignment: TextAnchor.MiddleCenter);
        ButtonFor(groups, "›", () => CycleGroup(1), 34);
        m_ObjectList = Scroll(controls, "Danh sách vật thể", 94);
        m_ZoomLabel = Label(controls, "");
        m_ZoomSlider = SliderFor(controls, "Thu phóng", .5f, 2, 1, value =>
        {
            m_Zoom = value;
            m_ZoomLabel.text = $"Thu phóng   {value:0.0}×";
        });

        Heading(controls, "ANIMATION");
        m_ObjectLabel = Label(controls, "");
        m_AnimationControls = Node("Animation controls", controls);
        Stack(m_AnimationControls);
        m_AnimatorButton = ButtonFor(m_AnimationControls, "", () =>
        {
            m_Track = (m_Track + 1) % m_Exhibits[m_Selected].Tracks.Length;
            RefreshClips();
        });
        m_ClipList = Scroll(m_AnimationControls, "Danh sách clip", 94);
        var playback = Row(m_AnimationControls);
        m_PlayLabel = ButtonFor(playback, "", () =>
        {
            m_Playing = !m_Playing;
            UpdateTimeline();
        }).GetComponentInChildren<Text>();
        ButtonFor(playback, "Về đầu", () =>
        {
            CurrentTrack.Frame = 0;
            CurrentTrack.Sample();
            UpdateTimeline();
        });
        m_FrameLabel = Label(m_AnimationControls, "");
        m_FrameSlider = SliderFor(m_AnimationControls, "Tua clip", 0, 1, 0, value =>
        {
            m_Playing = false;
            CurrentTrack.Frame = value;
            CurrentTrack.Sample();
            UpdateTimeline();
        });
        m_SpeedLabel = Label(m_AnimationControls, "Tốc độ   1.00×");
        SliderFor(m_AnimationControls, "Tốc độ", .1f, 2, 1, value =>
        {
            m_Speed = value;
            m_SpeedLabel.text = $"Tốc độ   {value:0.00}×";
        });

        m_Tags = new RectTransform[m_Exhibits.Length];
        for (int i = 0; i < m_Tags.Length; i++)
        {
            int index = i;
            var button = ButtonFor(canvas.transform, m_Exhibits[i].Root.name, () => Select(index));
            var text = button.GetComponentInChildren<Text>();
            text.fontSize = 11;
            var tag = (RectTransform)button.transform;
            tag.anchorMin = tag.anchorMax = Vector2.zero;
            tag.pivot = new Vector2(.5f, 1);
            tag.sizeDelta = new Vector2(text.preferredWidth + 13, 20);
            m_Tags[i] = tag;
        }
        m_Panel.SetAsLastSibling();
        SetFocus(false);
        RefreshObjects();
        RefreshClips();
        RefreshLook();
    }

    Track CurrentTrack => m_Exhibits[m_Selected].Tracks[m_Track];

    void RefreshLook()
    {
        int minute = Mathf.FloorToInt(m_Hour * 60);
        m_TimeLabel.text = $"THỜI GIAN   {minute / 60:00}:{minute % 60:00}";
        SetToggle(m_PostLabel, "Post-processing (URP)", m_Post);
        SetToggle(m_GlowLabel, "Quầng sáng sprite", m_Glow);
        m_BloomSlider.interactable = m_Post;
        ApplyLook();
        m_BloomSlider.SetValueWithoutNotify(m_Bloom.intensity.value);
        m_BloomLabel.text = $"Bloom URP   {m_Bloom.intensity.value:0.00}";
    }

    static void SetToggle(Text label, string caption, bool enabled)
    {
        label.text = $"{caption}   {(enabled ? "BẬT" : "TẮT")}";
        label.color = enabled ? Accent : Color.white;
    }

    void RefreshObjects()
    {
        m_GroupLabel.text = m_Groups[m_Group];
        ClearList(m_ObjectList);
        for (int i = 0; i < m_Exhibits.Length; i++)
        {
            var root = m_Exhibits[i].Root;
            if (m_Group != 0 && root.parent.name != m_Groups[m_Group]) continue;
            int index = i;
            var button = ButtonFor(m_ObjectList, root.name, () => Select(index));
            button.GetComponentInChildren<Text>().color = index == m_Selected ? Accent : Color.white;
        }
        m_ObjectList.anchoredPosition = Vector2.zero;
    }

    void RefreshClips()
    {
        var exhibit = m_Exhibits[m_Selected];
        bool animated = exhibit.Tracks.Length > 0;
        m_ObjectLabel.text = animated ? exhibit.Root.name : $"{exhibit.Root.name} · Sprite tĩnh";
        m_AnimationControls.gameObject.SetActive(animated);
        if (!animated) return;
        m_AnimatorButton.gameObject.SetActive(exhibit.Tracks.Length > 1);
        m_AnimatorButton.GetComponentInChildren<Text>().text = $"Animator {m_Track + 1}/{exhibit.Tracks.Length}";
        ClearList(m_ClipList);
        var track = CurrentTrack;
        for (int i = 0; i < track.Clips.Length; i++)
        {
            int index = i;
            var button = ButtonFor(m_ClipList, track.Clips[i].name, () =>
            {
                track.ClipIndex = index;
                track.Frame = 0;
                track.Sample();
                HighlightClip();
                UpdateTimeline();
            });
            button.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
        }
        m_ClipList.anchoredPosition = Vector2.zero;
        HighlightClip();
        UpdateTimeline();
    }

    void HighlightClip()
    {
        int index = 0;
        foreach (RectTransform child in m_ClipList)
        {
            if (!child.gameObject.activeSelf) continue;
            child.GetComponentInChildren<Text>().color = index++ == CurrentTrack.ClipIndex ? Accent : Color.white;
        }
    }

    void UpdateTimeline()
    {
        if (m_Exhibits[m_Selected].Tracks.Length == 0) return;
        var track = CurrentTrack;
        m_PlayLabel.text = m_Playing ? "Tạm dừng" : "Phát";
        m_FrameSlider.SetValueWithoutNotify(track.Frame);
        m_FrameLabel.text = $"Tua clip   {track.Frame * track.Clip.length:0.00} / {track.Clip.length:0.00} s";
    }

    void CycleGroup(int direction)
    {
        m_Group = (m_Group + direction + m_Groups.Length) % m_Groups.Length;
        RefreshObjects();
    }

    void Select(int index)
    {
        m_Selected = index;
        m_Track = 0;
        m_Zoom = 1;
        m_ZoomSlider.SetValueWithoutNotify(1);
        SetFocus(true);
        RefreshObjects();
        RefreshClips();
    }

    void SetFocus(bool focus)
    {
        m_Focus = focus;
        foreach (var tag in m_Tags) tag.gameObject.SetActive(!focus);
        m_ZoomLabel.text = $"Thu phóng   {m_Zoom:0.0}×";
        m_ZoomLabel.gameObject.SetActive(focus);
        m_ZoomSlider.gameObject.SetActive(focus);
    }

    static void ClearList(RectTransform content)
    {
        foreach (RectTransform item in content)
        {
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
        }
    }

    static RectTransform Node(string name, Transform parent)
    {
        var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        node.SetParent(parent, false);
        return node;
    }

    static void Stretch(RectTransform node, float padding = 0)
    {
        node.anchorMin = Vector2.zero;
        node.anchorMax = Vector2.one;
        node.offsetMin = Vector2.one * padding;
        node.offsetMax = -Vector2.one * padding;
    }

    static void Stack(RectTransform node)
    {
        var layout = node.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 4;
        layout.childForceExpandHeight = false;
    }

    static RectTransform Row(Transform parent)
    {
        var node = Node("Row", parent);
        var layout = node.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 4;
        layout.childForceExpandWidth = true;
        return node;
    }

    static RectTransform Scroll(Transform parent, string name, float height = 0)
    {
        var frame = Node(name, parent);
        if (height > 0) frame.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        frame.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .15f);
        frame.gameObject.AddComponent<RectMask2D>();
        var content = Node("Content", frame);
        content.anchorMin = Vector2.up;
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(.5f, 1);
        content.sizeDelta = Vector2.zero;
        content.anchoredPosition = Vector2.zero;
        Stack(content);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = frame.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = frame;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 25;
        return content;
    }

    Text Heading(Transform parent, string value)
    {
        var label = Label(parent, value, 12, 25);
        label.color = Accent;
        label.fontStyle = FontStyle.Bold;
        return label;
    }

    Text Label(Transform parent, string value, int fontSize = 13, float height = 20,
        TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var label = Node("Label", parent).gameObject.AddComponent<Text>();
        label.text = value;
        label.color = Color.white;
        label.font = m_Font;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        return label;
    }

    Button ButtonFor(Transform parent, string value, Action onClick, float width = -1)
    {
        var node = Node(value, parent);
        var background = node.gameObject.AddComponent<Image>();
        background.color = ButtonColor;
        var layout = node.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 25;
        layout.preferredWidth = width;
        layout.flexibleWidth = width < 0 ? 1 : 0;
        var button = node.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1.45f, 1.55f, 1.6f);
        colors.colorMultiplier = 1.4f;
        colors.normalColor = Color.white / 1.4f;
        colors.normalColor = new Color(colors.normalColor.r, colors.normalColor.g, colors.normalColor.b, 1);
        button.colors = colors;
        button.targetGraphic = background;
        button.onClick.AddListener(() => onClick());
        Stretch(Label(node, value, alignment: TextAnchor.MiddleCenter).rectTransform, 4);
        return button;
    }

    static Slider SliderFor(Transform parent, string name, float min, float max, float value, Action<float> changed)
    {
        var node = Node(name, parent);
        node.gameObject.AddComponent<LayoutElement>().preferredHeight = 19;
        node.gameObject.AddComponent<Image>().color = ButtonColor;
        var handle = Node("Handle", node);
        var image = handle.gameObject.AddComponent<Image>();
        image.color = Accent;
        image.raycastTarget = false;
        handle.sizeDelta = new Vector2(10, 14);
        var slider = node.gameObject.AddComponent<Slider>();
        slider.handleRect = handle;
        slider.targetGraphic = image;
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        slider.onValueChanged.AddListener(v => changed(v));
        return slider;
    }

    void OnDestroy()
    {
        if (m_Profile == null) return;
        foreach (var component in m_Profile.components) Destroy(component);
        Destroy(m_Profile);
        if (m_Shrub != null) Destroy(m_Shrub.sprite);
        if (m_Rock != null) Destroy(m_Rock.sprite);
        if (m_Watchpost != null) Destroy(m_Watchpost.sprite);
    }
}
#endif
