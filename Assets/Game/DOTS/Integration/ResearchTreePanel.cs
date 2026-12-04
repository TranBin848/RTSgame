using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RTS.DOTS;
using RTS.UIGlow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-50), DisallowMultipleComponent]
public sealed class ResearchTreePanel : MonoBehaviour
{
    [SerializeField] Sprite m_RootIcon, m_WorkerIcon, m_CargoIcon, m_ArcherIcon, m_TrainingIcon, m_TowerIcon, m_FortifyIcon;
    [SerializeField] Font m_Font;
    [SerializeField] Sprite m_ButtonSprite, m_ButtonEdgeSprite, m_NodeSprite;
    [SerializeField] UIGlowPreset m_ButtonGlow, m_ButtonFocus;
    const float ButtonGlowInset = 15;
    static readonly string[] ResourceNames = { "Wood", "Gold", "Meat" };
    static readonly Color Ink = new(.025f, .035f, .055f);
    static readonly Color ControlBorder = new(.52f, .42f, .24f);
    static readonly Color White = new(.91f, .95f, .98f), Muted = new(.46f, .56f, .65f);
    static readonly Color Gold = new(1, .77f, .35f), Green = new(.36f, 1, .64f);
    static readonly Color Blue = new(.32f, .76f, 1), Purple = new(.76f, .54f, 1);
    static readonly Color Shortfall = new(1, .43f, .41f);
    IResearchService m_Research;
    GameManager m_Game;
    CameraController m_Camera;
    bool m_PreviousCameraLock;
    GameObject m_Overlay;
    ResearchTreeViewport m_Viewport;
    ResearchTreeBloom m_NodeBloom;
    UIGlowImage m_RootFallbackGlow;
    Text m_Overview, m_DetailTitle, m_DetailEffect, m_DetailStatus, m_Duration, m_ActionLabel, m_ProgressLabel;
    RectTransform m_Tooltip, m_TooltipCosts;
    CanvasGroup m_TooltipFade;
    float m_TooltipOpened;
    Text[] m_Wallet, m_Cost;
    Image m_Progress, m_DetailIcon;
    GameObject m_ProgressTrack;
    Button m_ResearchButton, m_Launcher;
    Sprite m_ProgressSprite, m_SlicedButtonGlow;
    Node m_Selected, m_Hovered;
    string m_Feedback;
    float m_NextRefresh;
    int m_ClosedFrame = -1;
    readonly List<Node> m_Nodes = new();
    public bool IsOpen => m_Overlay != null && m_Overlay.activeSelf;
    public bool BlocksGameplayInput => IsOpen || Time.frameCount == m_ClosedFrame;
    public ResearchTreeViewport Viewport => m_Viewport;

    sealed class Node
    {
        public string Id, Title, Effect;
        public Color Tint;
        public ResearchDefinition Definition;
        public ResearchTreeGraphic Link, SecondLink;
        public Image Frame;
        public UIGlowImage Glow;
        public Image Icon;
        public Text Question;
        public Button Button;
    }

    public void Initialize(IResearchService research, GameManager game, CameraController camera, bool showLauncher = true)
    {
        if (research == null || game == null || camera == null) throw new ArgumentException("Research tree requires its scene research, game and camera.");
        if (m_Research != null)
        {
            if (m_Research != research || m_Game != game || m_Camera != camera) throw new InvalidOperationException("Research tree already initialized.");
            return;
        }
        m_Research = research; m_Game = game; m_Camera = camera;
        BuildView();
        m_Launcher.gameObject.SetActive(showLauncher);
        Select(m_Nodes[0]);
        m_Overlay.SetActive(false);
    }

    public void Toggle() { if (IsOpen) Close(); else Open(); }
    public void Open()
    {
        if (m_Research == null || IsOpen || m_Game.IsMatchOver || ProceduralMapRuntime.IsCompositionBlocked || Time.timeScale <= 0) return;
        m_Game.CancelBuildProcess();
        m_Game.ResetSelectionGesture();
        m_PreviousCameraLock = m_Camera.LockCamera;
        m_Camera.LockCamera = true;
        m_Overlay.SetActive(true);
        m_Feedback = null;
        Refresh();
        // The first open fits the tree after CanvasScaler has resolved the viewport.
        if (m_Viewport.Content.localScale == Vector3.zero) m_Viewport.ResetView();
    }
    public void Close()
    {
        if (!IsOpen) return;
        m_Hovered = null;
        m_Tooltip.gameObject.SetActive(false);
        m_Overlay.SetActive(false);
        if (m_Camera != null) m_Camera.LockCamera = m_PreviousCameraLock;
        m_ClosedFrame = Time.frameCount;
        if (m_Game != null) m_Game.ResetSelectionGesture();
    }
    void OnDisable() => Close();
    void Update()
    {
        if (m_Research == null) return;
        if (m_Game.IsMatchOver) { Close(); m_Launcher.interactable = false; return; }
        if (Input.GetKeyDown(KeyCode.T)) Toggle();
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        if (Time.unscaledTime < m_NextRefresh) return;
        m_NextRefresh = Time.unscaledTime + .1f;
        Refresh();
    }

    void LateUpdate()
    {
        if (!IsOpen || m_Hovered == null || m_Viewport.IsDragging)
        {
            if (m_Tooltip != null) m_Tooltip.gameObject.SetActive(false);
            return;
        }

        var overlay = (RectTransform)m_Overlay.transform;
        Vector2 node = overlay.InverseTransformPoint(m_Hovered.Button.transform.position);
        Vector2 half = m_Tooltip.sizeDelta * .5f;
        float gap = 62 * m_Viewport.Content.localScale.x + 14;
        float x = node.x + gap + half.x;
        if (x + half.x > overlay.rect.xMax - 16) x = node.x - gap - half.x;
        m_Tooltip.anchoredPosition = new Vector2(
            Mathf.Clamp(x, overlay.rect.xMin + half.x + 16, overlay.rect.xMax - half.x - 16),
            Mathf.Clamp(node.y, overlay.rect.yMin + half.y + 96, overlay.rect.yMax - half.y - 116));
        if (!m_Tooltip.gameObject.activeSelf)
        {
            m_TooltipOpened = Time.unscaledTime;
            m_Tooltip.gameObject.SetActive(true);
        }
        float open = Mathf.Clamp01((Time.unscaledTime - m_TooltipOpened) / .16f);
        float eased = 1 - (1 - open) * (1 - open);
        m_TooltipFade.alpha = eased;
        m_Tooltip.localScale = Vector3.one * Mathf.Lerp(.94f, 1, eased);
    }

    TownHall ResearchHall()
    {
        if (m_Game.ActiveUnit is TownHall selected && CanUse(selected)) return selected;
        foreach (var structure in m_Game.GetPlayerStructures()) if (structure is TownHall hall && CanUse(hall)) return hall;
        return null;
    }
    static bool CanUse(TownHall hall) => hall != null && hall.isActiveAndEnabled && hall.IsDotsControlled
        && hall.IsPlayer && hall.CurrentHealth > 0 && hall.CurrentState != UnitState.Dead && !hall.isUnderConstruction;
    bool Affordable(ResearchDefinition d) => m_Game.Wood >= d.Wood && m_Game.Gold >= d.Gold && m_Game.Meat >= d.Meat;
    bool CombinedLocked(Node node) => node.Definition.Combined && !m_Research.IsUnlocked(node.Id)
        && (m_Research.IsUnlocked("combo_ammo") || m_Research.IsUnlocked("combo_focus") || m_Research.IsUnlocked("combo_rations"));
    bool Prerequisite(Node node) => (string.IsNullOrEmpty(node.Definition.Prerequisite) || m_Research.IsUnlocked(node.Definition.Prerequisite))
        && (!node.Definition.Combined || m_Research.IsUnlocked(node.Definition.SecondPrerequisite)) && !CombinedLocked(node);

    public void SelectTechnology(string id)
    {
        var node = m_Nodes.Find(n => n.Id == id);
        if (node == null) throw new ArgumentException("Unknown research node.", nameof(id));
        Select(node);
    }
    void Select(Node node)
    {
        m_Selected = node; m_Feedback = null;
        Refresh();
    }

    void RefreshTooltip()
    {
        var node = m_Hovered;
        if (node == null) return;
        bool revealed = m_Research.IsUnlocked(node.Id) || Prerequisite(node);
        m_DetailTitle.text = revealed ? node.Title : "Locked technology";
        m_DetailTitle.color = revealed ? node.Tint : Muted;
        m_DetailIcon.sprite = revealed ? node.Icon.sprite : null;
        m_DetailIcon.color = Color.white;
        m_DetailIcon.gameObject.SetActive(revealed);
        m_DetailEffect.text = revealed ? node.Effect + (node.Definition.Combined ? "\nChoose one synergy per match." : "")
            : CombinedLocked(node) ? "You already chose a different synergy." : "Complete the connected prerequisites to reveal this technology.";
        m_TooltipCosts.gameObject.SetActive(revealed);
        m_Duration.text = revealed ? $"{node.Definition.Duration:0} sec" : "";
        if (!revealed) return;
        UpdateResources(m_Cost, node.Definition.Wood, node.Definition.Gold, node.Definition.Meat);
        m_Cost[0].color = m_Game.Wood >= node.Definition.Wood ? Blue : Shortfall;
        m_Cost[1].color = m_Game.Gold >= node.Definition.Gold ? Blue : Shortfall;
        m_Cost[2].color = m_Game.Meat >= node.Definition.Meat ? Blue : Shortfall;
    }
    public ResearchResult ResearchSelected()
    {
        if (!IsOpen || m_Selected == null) return ResearchResult.Unavailable;
        var result = m_Research.Start(m_Selected.Id, ResearchHall());
        m_Feedback = result switch
        {
            ResearchResult.Started => "Research started.",
            ResearchResult.InsufficientResources => "Not enough resources.",
            ResearchResult.MissingPrerequisite => "Complete the prerequisites first.",
            ResearchResult.Busy => "Another technology is being researched.",
            ResearchResult.AlreadyUnlocked => "This technology is already researched.",
            ResearchResult.InvalidTownHall => "Requires a completed Town Hall.",
            _ => "Research is unavailable."
        };
        Refresh();
        return result;
    }
    void Refresh()
    {
        if (m_Selected == null) return;
        var state = m_Research.State;
        m_RootFallbackGlow.enabled = !m_NodeBloom.IsAvailable;
        bool busy = state.Active != 0;
        string active = busy ? m_Research.ActiveTechnology : null;
        int count = 0;
        foreach (var node in m_Nodes)
        {
            bool done = m_Research.IsUnlocked(node.Id), unlockedPath = Prerequisite(node), researching = active == node.Id;
            if (done) count++;
            Color lockedTint = new(.34f, .39f, .44f);
            Color tint = done ? node.Tint : researching ? Gold : unlockedPath ? node.Tint * .8f : lockedTint;
            tint.a = 1;
            bool parentSelected = node.Id == m_Selected.Definition.Prerequisite || node.Id == m_Selected.Definition.SecondPrerequisite;
            if (parentSelected && (done || unlockedPath)) tint = Color.Lerp(node.Tint, Gold, .55f);
            if (node == m_Selected) tint = Color.Lerp(tint, Color.white, .3f);
            bool revealed = done || unlockedPath;
            node.Frame.color = tint;
            node.Glow.enabled = revealed && !m_NodeBloom.IsAvailable;
            node.Link.color = done ? node.Tint : unlockedPath ? new Color(node.Tint.r, node.Tint.g, node.Tint.b, .45f) : new Color(.22f, .27f, .34f, .65f);
            if (node.SecondLink != null)
            {
                node.Link.color = m_Research.IsUnlocked(node.Definition.Prerequisite) ? node.Tint : lockedTint * .65f;
                node.SecondLink.color = m_Research.IsUnlocked(node.Definition.SecondPrerequisite) ? node.Tint : lockedTint * .65f;
            }
            node.Icon.gameObject.SetActive(revealed);
            node.Question.gameObject.SetActive(!revealed);
        }
        RefreshTooltip();
        UpdateResources(m_Wallet, m_Game.Wood, m_Game.Gold, m_Game.Meat);
        m_Overview.text = $"{count} / {m_Nodes.Count} technologies researched";
        bool selectedDone = m_Research.IsUnlocked(m_Selected.Id), path = Prerequisite(m_Selected), enough = Affordable(m_Selected.Definition);
        bool selectedActive = active == m_Selected.Id;
        m_ProgressTrack.SetActive(selectedActive);
        float progress = selectedActive ? Mathf.Clamp01(state.Elapsed / m_Research.Duration) : selectedDone ? 1 : 0;
        m_Progress.fillAmount = progress;
        string progressText = selectedActive ? $"{state.Elapsed:0.0} / {m_Research.Duration:0} sec" : selectedDone ? "Research complete" : "";
        if (m_ProgressLabel.text != progressText) m_ProgressLabel.text = progressText;
        string required = CombinedLocked(m_Selected) ? "You already chose a different synergy." : "Complete the prerequisites first.";
        string statusText = m_Feedback ?? (selectedDone ? "This upgrade is active." : selectedActive ? "The Town Hall is researching this upgrade."
            : !path ? required : (busy ? $"Researching {Title(active)}." : !enough ? "Not enough resources." : ""));
        bool supply = selectedDone && (m_Selected.Id == "combo_ammo" || m_Selected.Id == "expansion_supply");
        bool selectedDepot = m_Research.TryReadDepot(m_Game.ActiveUnit, out var depot);
        if (supply) statusText = (m_Feedback == null ? "" : m_Feedback + "\n") + (selectedDepot ? $"Selected depot: {depot.Crates}/3 crates, {depot.Stored}/40 resources."
            : "Select a depot on the map to check crates or supply arrows.");
        if (m_DetailStatus.text != statusText) m_DetailStatus.text = statusText;
        bool ready = !ProceduralMapRuntime.IsCompositionBlocked && !m_Game.IsMatchOver && Time.timeScale > 0;
        m_ResearchButton.interactable = ready && !selectedDone && path && enough && !busy && ResearchHall() != null;
        if (selectedDone && m_Selected.Id == "combo_ammo")
        {
            m_ResearchButton.interactable = ready && selectedDepot && depot.Crates > 0;
            m_ActionLabel.text = "Supply tower arrows";
            return;
        }
        m_ActionLabel.text = selectedDone ? "Researched" : selectedActive ? "Researching..." : !path ? "Locked" : busy ? "Town Hall busy" : !enough ? "Not enough resources" : "Research";
    }
    internal static string Title(string id) => id switch { "economy_tools" => "Gathering Tools", "economy_cargo" => "Larger Loads", "military_archery" => "Archery",
        "military_training" => "Fast Training", "expansion_tower" => "Outposts", "expansion_fortify" => "Tower Damage",
        "economy_road" => "Haul Roads",
        "economy_dusk" => "Late Shift",
        "military_hold" => "Hold the Line",
        "military_volley" => "Opening Volley",
        "expansion_beacon" => "Signal Tower",
        "expansion_supply" => "Supply Depot",
        "combo_ammo" => "Frontline Ammunition",
        "combo_focus" => "Focused Fire",
        "combo_rations" => "Marching Rations", _ => "" };

    void BuildView()
    {
        var glow = m_ButtonGlow != null ? m_ButtonGlow.GlowSprite : null;
        if (glow != null)
        {
            // Keep the menu texture's soft edge at a fixed width when its flat center changes aspect ratio.
            m_SlicedButtonGlow = Sprite.Create(glow.texture, glow.rect, Vector2.one * .5f, glow.pixelsPerUnit,
                0, SpriteMeshType.FullRect, new Vector4(56, 48, 56, 48));
        }
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.overrideSorting = true; canvas.sortingOrder = 3000;
        var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        gameObject.AddComponent<GraphicRaycaster>();
        m_Launcher = MakeButton(transform, "Open research tree", "Technology   [T]", Vector2.zero, new Vector2(260, 58), Gold, Toggle);
        var launchRect = (RectTransform)m_Launcher.transform;
        launchRect.anchorMin = launchRect.anchorMax = new Vector2(0, 1); launchRect.pivot = new Vector2(0, 1);
        launchRect.anchoredPosition = new Vector2(26, -26);

        m_Overlay = Rect("Technology overlay", transform, Vector2.zero, Vector2.zero).gameObject;
        Stretch((RectTransform)m_Overlay.transform, Vector2.zero, Vector2.zero);
        var background = m_Overlay.AddComponent<Image>(); background.color = Ink;
        var atmosphere = Rect("Atmosphere", m_Overlay.transform, Vector2.zero, Vector2.zero);
        Stretch(atmosphere, Vector2.zero, Vector2.zero);
        var backdrop = atmosphere.gameObject.AddComponent<ResearchTreeGraphic>();
        backdrop.Form = ResearchTreeGraphic.Shape.Backdrop; backdrop.raycastTarget = false;

        var bloomLayer = Rect("Tech tree bloom", m_Overlay.transform, Vector2.zero, Vector2.zero);
        Stretch(bloomLayer, Vector2.zero, Vector2.zero);
        var bloomImage = bloomLayer.gameObject.AddComponent<RawImage>();
        bloomImage.raycastTarget = false;
        m_NodeBloom = bloomLayer.gameObject.AddComponent<ResearchTreeBloom>();
        m_NodeBloom.Initialize(bloomImage, (RectTransform)m_Overlay.transform);

        var viewport = Rect("Viewport", m_Overlay.transform, Vector2.zero, Vector2.zero);
        Stretch(viewport, Vector2.zero, Vector2.zero);
        viewport.gameObject.AddComponent<RectMask2D>();
        m_Viewport = viewport.gameObject.AddComponent<ResearchTreeViewport>();
        m_Viewport.FitPadding = new Vector2(48, 226);
        var navigation = Rect("Tree navigation area", viewport, Vector2.zero, Vector2.zero);
        navigation.anchorMin = new Vector2(.235f, .105f);
        navigation.anchorMax = new Vector2(.765f, .895f);
        navigation.gameObject.AddComponent<Image>().color = Color.clear;
        m_Viewport.NavigationArea = navigation;
        var content = Rect("Tree content", viewport, Vector2.zero, new Vector2(1580, 1540));
        content.localScale = Vector3.zero;
        m_Viewport.Content = content;
        BuildGraph(content);
        BuildHeader();
        BuildResearchControls();

        BuildControlsGuide();
        BuildTooltip();
    }

    void BuildControlsGuide()
    {
        var guide = Rect("Controls guide", m_Overlay.transform, Vector2.zero, new Vector2(190, 148));
        guide.anchorMin = guide.anchorMax = Vector2.zero;
        guide.pivot = Vector2.zero;
        guide.anchoredPosition = new Vector2(36, 30);
        ButtonFace(guide, ControlBorder).raycastTarget = false;
        var inside = Rect("Guide surface", guide, Vector2.zero, Vector2.zero);
        Stretch(inside, Vector2.one * 2, Vector2.one * -2);
        ButtonFace(inside, new Color(.045f, .065f, .08f, .96f)).raycastTarget = false;
        MakeText(guide, "Controls", new Vector2(0, 52), new Vector2(162, 31), 24, White);
        var divider = Rect("Guide divider", guide, new Vector2(0, 32), new Vector2(162, 1)).gameObject.AddComponent<Image>();
        divider.color = Muted * .55f;
        divider.raycastTarget = false;

        AddControlHint(guide, -44, "Drag", ResearchTreeGraphic.Shape.MouseDrag);
        AddControlHint(guide, 44, "Zoom", ResearchTreeGraphic.Shape.MouseScroll);
    }

    void AddControlHint(Transform guide, float x, string label, ResearchTreeGraphic.Shape icon)
    {
        var glyph = Rect(label + " icon", guide, new Vector2(x, -3), new Vector2(45, 48)).gameObject.AddComponent<ResearchTreeGraphic>();
        glyph.Form = icon;
        glyph.raycastTarget = false;
        MakeText(guide, label, new Vector2(x, -49), new Vector2(76, 25), 21, White);
    }

    void BuildGraph(RectTransform content)
    {
        Vector2 root = Vector2.zero;
        var leftBranch = Quaternion.Euler(0, 0, 120);
        var rightBranch = Quaternion.Euler(0, 0, -120);
        Vector2 tools = new(0, 350), archery = leftBranch * tools, tower = rightBranch * tools;
        Vector2 road = new(-295, 570), dusk = new(0, 650), cargo = new(295, 570);
        Vector2 hold = leftBranch * cargo, training = leftBranch * dusk, volley = leftBranch * road;
        Vector2 supply = rightBranch * road, fortify = rightBranch * dusk, beacon = rightBranch * cargo;
        Vector2 focus = new(0, -555), rations = rightBranch * focus, ammo = leftBranch * focus;

        Core(content, root, "Town Hall", Gold, m_RootIcon);

        AddNode(content, "economy_tools", "Workers gather ×1.25 wood per harvest cycle.", tools, root, Green, m_WorkerIcon);
        AddNode(content, "economy_cargo", "Workers carry ×1.5 as much. Applies to current and future workers.", cargo, tools, Green, m_CargoIcon);
        AddNode(content, "military_archery", "Unlocks Archery Ranges and Archer training.", archery, root, Blue, m_ArcherIcon);
        AddNode(content, "military_training", "New training orders take ×0.8 as long. Existing orders keep their original duration.", training, archery, Blue, m_TrainingIcon);
        AddNode(content, "expansion_tower", "Unlocks Towers to defend your base and expansion routes.", tower, root, Purple, m_TowerIcon);
        AddNode(content, "expansion_fortify", "Tower shots deal ×1.25 damage after research completes.", fortify, tower, Purple, m_FortifyIcon);
        AddNode(content, "economy_road", "Workers move 20% faster while returning resources to a depot.", road, tools, Green, m_CargoIcon);
        AddNode(content, "economy_dusk", "Each worker's first deposit at dusk delivers 25% more resources.", dusk, tools, Green, m_CargoIcon);
        AddNode(content, "military_hold", "Melee units take 20% less damage after holding their ground in combat for 2 seconds.", hold, archery, Blue, m_ArcherIcon);
        AddNode(content, "military_volley", "After 5 seconds without firing, an Archer fires an extra arrow.", volley, archery, Blue, m_ArcherIcon);
        AddNode(content, "expansion_beacon", "Towers mark targets for 4 seconds, with an 8-second cooldown.", beacon, tower, Purple, m_TowerIcon);
        AddNode(content, "expansion_supply", "Each 40 resources delivered creates 1 crate, up to 3. At dawn, each crate repairs 10% of the nearest damaged building's max HP.", supply, tower, Purple, m_TowerIcon);
        AddNode(content, "combo_ammo", "Supply 1 crate to a Tower within 6 units for 3 double-arrow shots. Use the Supply tower arrows button.", ammo, cargo, Gold, m_RootIcon, supply);
        AddNode(content, "combo_focus", "Archers prioritize marked enemies in range. Opening volleys deal 25% more damage to marked targets.", focus, volley, Gold, m_RootIcon, beacon);
        AddNode(content, "combo_rations", "Each meat delivery creates 1 ration, up to 3 per depot per day. At dusk, nearby melee units use rations to recover 20% of their max HP.", rations, road, Gold, m_RootIcon, hold);
    }
    void Core(RectTransform parent, Vector2 position, string title, Color tint, Sprite icon)
    {
        const float size = 138;
        var rect = Rect(title, parent, position, new Vector2(size, size));
        var frame = Icon(rect, m_NodeSprite, Vector2.zero, Vector2.one * 166);
        frame.color = tint;
        m_RootFallbackGlow = frame.gameObject.AddComponent<UIGlowImage>();
        m_RootFallbackGlow.Configure(m_ButtonGlow, null, followImageColor: true,
            paddingMultiplier: .48f, useSourceShape: true);
        m_RootFallbackGlow.enabled = !m_NodeBloom.IsAvailable;
        m_NodeBloom.AddFrame(frame);
        Icon(rect, icon, Vector2.zero, Vector2.one * (size * .57f));
    }
    void AddNode(RectTransform parent, string id, string effect, Vector2 position, Vector2 from, Color tint, Sprite icon, Vector2? secondFrom = null)
    {
        if (!m_Research.HasTechnology(id)) return;
        var node = new Node
        {
            Id = id, Title = Title(id), Tint = tint, Definition = m_Research.GetDefinition(id),
            Effect = Regex.Replace(effect, @"(?<damage>(?i:damage))|[×+]?[0-9]+(?:\.[0-9]+)?%?", match =>
                $"<color={(match.Groups["damage"].Success ? "#ff807b" : "#75e6f5")}>{match.Value}</color>")
        };
        if (secondFrom.HasValue)
        {
            node.SecondLink = Link(parent, secondFrom.Value, position, tint);
            node.SecondLink.transform.SetAsFirstSibling();
        }
        node.Link = Link(parent, from, position, tint);
        // Connections stay behind icons even when a later node adds another edge.
        node.Link.transform.SetAsFirstSibling();
        var rect = Rect(id, parent, position, new Vector2(116, 116));
        var hit = rect.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var visual = Rect("Node visual", rect, Vector2.zero, rect.sizeDelta);
        node.Frame = Icon(visual, m_NodeSprite, Vector2.zero, Vector2.one * 140);
        node.Frame.color = tint;
        var button = rect.gameObject.AddComponent<ResearchTreeNodeButton>();
        node.Button = button; node.Button.targetGraphic = node.Frame;
        button.Visual = visual;
        button.HoverChanged = inside =>
        {
            if (inside)
            {
                if (node.Glow.enabled) node.Glow.OnPointerEnter(null);
                m_NodeBloom.SetHover(node.Frame, true);
                m_Hovered = node;
                m_TooltipOpened = Time.unscaledTime;
                RefreshTooltip();
            }
            else
            {
                node.Glow.OnPointerExit(null);
                if (m_Hovered == node)
                {
                    m_Hovered = null;
                    m_NodeBloom.SetHover(node.Frame, false);
                }
            }
        };
        node.Glow = node.Frame.gameObject.AddComponent<UIGlowImage>();
        node.Glow.Configure(m_ButtonGlow, m_ButtonFocus, followImageColor: true,
            paddingMultiplier: .48f, useSourceShape: true);
        node.Icon = Icon(visual, icon, Vector2.zero, new Vector2(57, 57));
        m_NodeBloom.AddFrame(node.Frame, node.Icon.gameObject);
        node.Question = MakeText(visual, "?", Vector2.zero, new Vector2(82, 88), 59, new Color(.86f, .81f, .73f));
        node.Question.rectTransform.anchoredPosition = m_Nodes.Count == 0 ? CenterQuestionGlyph(node.Question)
            : m_Nodes[0].Question.rectTransform.anchoredPosition;
        node.Button.onClick.AddListener(() => Select(node));
        m_Nodes.Add(node);
    }
    static Vector2 CenterQuestionGlyph(Text label)
    {
        var settings = label.GetGenerationSettings(label.rectTransform.rect.size);
        settings.scaleFactor = 1;
        var generator = new TextGenerator(1);
        if (!generator.Populate(label.text, settings) || generator.vertexCount < 4) return Vector2.zero;
        // Ticketing's visible ink is offset from its line box and advance width.
        return -((Vector2)generator.verts[0].position + (Vector2)generator.verts[2].position) * .5f;
    }
    ResearchTreeGraphic Link(RectTransform parent, Vector2 from, Vector2 to, Color tint)
    {
        var rect = Rect("Connection", parent, Vector2.zero, parent.sizeDelta);
        var line = rect.gameObject.AddComponent<ResearchTreeGraphic>();
        line.Form = ResearchTreeGraphic.Shape.Link; line.From = from; line.To = to; line.color = tint; line.raycastTarget = false;
        return line;
    }
    void BuildHeader()
    {
        var bar = Rect("Header", m_Overlay.transform, Vector2.zero, Vector2.zero);
        bar.anchorMin = new Vector2(0, 1); bar.anchorMax = Vector2.one; bar.pivot = new Vector2(.5f, 1);
        bar.sizeDelta = new Vector2(0, 118);
        var title = MakeText(bar, "Technology tree", Vector2.zero, new Vector2(500, 50), 36, White, TextAnchor.MiddleLeft);
        var r = (RectTransform)title.transform; r.anchorMin = r.anchorMax = new Vector2(0, .5f); r.anchoredPosition = new Vector2(290, 13);
        m_Overview = MakeText(bar, "", Vector2.zero, new Vector2(490, 28), 18, Gold, TextAnchor.MiddleLeft);
        r = (RectTransform)m_Overview.transform; r.anchorMin = r.anchorMax = new Vector2(0, .5f); r.anchoredPosition = new Vector2(285, -25);
        var wallet = Rect("Wallet", bar, Vector2.zero, new Vector2(405, 42));
        wallet.anchorMin = wallet.anchorMax = new Vector2(1, .5f);
        wallet.anchoredPosition = new Vector2(-450, 0);
        m_Wallet = ResourceRow(wallet, Vector2.zero, 135, 36, 24);
        var close = MakeButton(bar, "Close tree", "Close   [Esc]", Vector2.zero, new Vector2(185, 50), Muted, Close);
        r = (RectTransform)close.transform; r.anchorMin = r.anchorMax = new Vector2(1, .5f); r.anchoredPosition = new Vector2(-130, 0);
    }
    void BuildTooltip()
    {
        m_Tooltip = Rect("Technology tooltip", m_Overlay.transform, Vector2.zero, new Vector2(432, 302));
        m_TooltipFade = m_Tooltip.gameObject.AddComponent<CanvasGroup>();
        m_TooltipFade.blocksRaycasts = false;
        ButtonFace(m_Tooltip, new Color(.31f, .39f, .46f)).raycastTarget = false;
        var card = Rect("Tooltip surface", m_Tooltip, Vector2.zero, Vector2.zero);
        Stretch(card, Vector2.one * 2, Vector2.one * -2);
        ButtonFace(card, new Color(.065f, .078f, .10f)).raycastTarget = false;
        m_DetailIcon = Icon(m_Tooltip, null, new Vector2(-167, 112), new Vector2(44, 44));
        m_DetailTitle = MakeText(m_Tooltip, "", new Vector2(20, 112), new Vector2(322, 53), 29, White, minFontSize: 22);
        m_DetailTitle.gameObject.AddComponent<ResearchTitleWave>();
        m_DetailEffect = MakeText(m_Tooltip, "", new Vector2(0, 19), new Vector2(386, 110), 24, White, minFontSize: 18);
        TooltipDivider(m_Tooltip, "Description divider", 79);
        m_TooltipCosts = Rect("Research cost", m_Tooltip, new Vector2(0, -72), new Vector2(388, 0));
        TooltipDivider(m_TooltipCosts, "Cost divider", 26);
        var costs = Rect("Resource row", m_TooltipCosts, Vector2.zero, new Vector2(388, 40));
        m_Cost = ResourceRow(costs, Vector2.zero, 118, 30, 24, centerPairs: true);
        TooltipDivider(m_TooltipCosts, "Duration divider", -27);
        m_Duration = MakeText(m_TooltipCosts, "", new Vector2(0, -52), new Vector2(380, 25), 19, Muted);
        m_Tooltip.gameObject.SetActive(false);
    }

    static void TooltipDivider(Transform parent, string name, float y)
    {
        var line = Rect(name, parent, new Vector2(0, y), new Vector2(388, 1)).gameObject.AddComponent<Image>();
        line.color = Muted * .55f;
        line.raycastTarget = false;
    }

    void BuildResearchControls()
    {
        var footer = Rect("Research controls", m_Overlay.transform, Vector2.zero, Vector2.zero);
        footer.anchorMin = new Vector2(.25f, 0); footer.anchorMax = new Vector2(1, 0);
        footer.pivot = new Vector2(1, 0);
        footer.sizeDelta = new Vector2(-34, 92); footer.anchoredPosition = new Vector2(-34, 14);
        var action = Rect("Research action", footer, new Vector2(-134, 0), new Vector2(268, 58));
        action.anchorMin = action.anchorMax = new Vector2(1, .5f);
        m_DetailStatus = MakeText(footer, "", Vector2.zero, new Vector2(0, 56), 21, White, TextAnchor.MiddleRight, minFontSize: 15);
        Stretch(m_DetailStatus.rectTransform, new Vector2(0, 25), new Vector2(-290, -12));
        var track = Rect("Research progress track", action, new Vector2(0, -39), new Vector2(268, 4));
        m_ProgressTrack = track.gameObject;
        track.gameObject.AddComponent<Image>().color = new Color(.15f, .2f, .25f);
        var fill = Rect("Research progress", track, Vector2.zero, Vector2.zero); Stretch(fill, Vector2.zero, Vector2.zero);
        m_Progress = fill.gameObject.AddComponent<Image>(); m_Progress.color = Green;
        m_ProgressSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f);
        m_Progress.sprite = m_ProgressSprite;
        m_Progress.type = Image.Type.Filled; m_Progress.fillMethod = Image.FillMethod.Horizontal;
        m_ProgressLabel = MakeText(footer, "", Vector2.zero, new Vector2(0, 22), 18, Blue, TextAnchor.MiddleRight);
        Stretch(m_ProgressLabel.rectTransform, new Vector2(0, 8), new Vector2(-290, -59));
        m_ResearchButton = MakeButton(action, "Research selected technology", "Research", Vector2.zero, new Vector2(268, 58), Green, () =>
        {
            if (m_Selected.Id == "combo_ammo" && m_Research.IsUnlocked(m_Selected.Id))
            {
                m_Feedback = m_Research.IssueArrows(m_Game.ActiveUnit) ? "Supplied 3 double-arrow shots." : "Requires an unsupplied Tower within 6 units.";
                Refresh();
            }
            else ResearchSelected();
        });
        m_ActionLabel = m_ResearchButton.GetComponentInChildren<Text>();
    }

    Text[] ResourceRow(Transform parent, Vector2 position, float cellWidth, float iconSize, int fontSize, bool centerPairs = false)
    {
        if (centerPairs) CenteredRow(parent, 48);
        var amounts = new Text[ResourceNames.Length];
        for (int i = 0; i < amounts.Length; i++)
        {
            string name = ResourceNames[i];
            var cell = Rect(name, parent, position + Vector2.right * ((i - 1) * cellWidth), new Vector2(cellWidth, 42));
            var sprite = Resources.Load<Sprite>("Icons/" + name + "Icon");
            var icon = Icon(cell, sprite, new Vector2(-cellWidth / 2 + iconSize / 2, 0), Vector2.one * iconSize);
            float amountWidth = cellWidth - iconSize - 12;
            amounts[i] = MakeText(cell, "", new Vector2(iconSize / 2 - 2, 0), new Vector2(amountWidth, 40),
                fontSize, Gold, TextAnchor.MiddleLeft, minFontSize: 10);
            if (centerPairs)
            {
                CenteredRow(cell, 7);
                var iconLayout = icon.gameObject.AddComponent<LayoutElement>();
                iconLayout.minWidth = iconLayout.preferredWidth = iconSize;
            }
        }
        return amounts;
    }

    static void CenteredRow(Transform parent, float spacing)
    {
        var layout = parent.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandHeight = false;
    }

    static void UpdateResources(Text[] amounts, int wood, int gold, int meat)
    {
        amounts[0].text = wood.ToString();
        amounts[1].text = gold.ToString();
        amounts[2].text = meat.ToString();
    }

    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
    }
    static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = min; rect.offsetMax = max; }
    Text MakeText(Transform parent, string value, Vector2 position, Vector2 size, int fontSize, Color tint,
        TextAnchor alignment = TextAnchor.MiddleCenter, int minFontSize = 0)
    {
        var label = Rect("Label", parent, position, size).gameObject.AddComponent<Text>();
        label.font = m_Font; label.fontSize = fontSize; label.color = tint; label.alignment = alignment;
        label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
        if (minFontSize > 0)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minFontSize;
            label.resizeTextMaxSize = fontSize;
        }
        label.raycastTarget = false; label.text = value; return label;
    }
    static Image Icon(Transform parent, Sprite sprite, Vector2 position, Vector2 size)
    {
        var icon = Rect("Icon", parent, position, size).gameObject.AddComponent<Image>();
        icon.sprite = sprite; icon.preserveAspect = true; icon.raycastTarget = false;
        icon.color = sprite != null ? Color.white : Color.clear; return icon;
    }
    Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color tint, UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(name, parent, position, size);
        bool outlined = m_NodeBloom != null && m_ButtonEdgeSprite != null;
        var visual = rect;
        if (outlined)
        {
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            visual = Rect("Button visual", rect, Vector2.zero, Vector2.zero);
            Stretch(visual, Vector2.zero, Vector2.zero);
        }
        var background = ButtonFace(visual, outlined ? new Color(.045f, .072f, .09f) : Color.Lerp(White, tint, .22f));
        background.raycastTarget = !outlined;
        var litGraphic = background;
        if (outlined)
        {
            var edge = Rect("Lit edge", visual, Vector2.zero, Vector2.zero);
            Stretch(edge, Vector2.zero, Vector2.zero);
            litGraphic = ButtonFace(edge, ControlBorder);
            litGraphic.sprite = m_ButtonEdgeSprite;
            litGraphic.raycastTarget = false;
        }

        var button = rect.gameObject.AddComponent<ResearchTreeNodeButton>();
        button.targetGraphic = litGraphic;
        button.onClick.AddListener(action);
        var fallbackGlow = litGraphic.gameObject.AddComponent<UIGlowImage>();
        fallbackGlow.Configure(m_ButtonGlow, m_ButtonFocus, followImageColor: outlined, paddingMultiplier: outlined ? .36f : .7f,
            slicedGlowSprite: outlined ? null : m_SlicedButtonGlow, slicedGlowInset: outlined ? 0 : ButtonGlowInset, useSourceShape: outlined);
        if (m_NodeBloom != null && m_NodeBloom.IsAvailable)
        {
            fallbackGlow.enabled = false;
            m_NodeBloom.AddFrame(litGraphic, control: button, fallback: fallbackGlow, hoverFace: outlined ? background : null);
        }
        if (outlined || m_NodeBloom != null)
        {
            button.HoverChanged = inside =>
            {
                if (m_NodeBloom.IsAvailable) m_NodeBloom.SetHover(litGraphic, inside);
                else if (outlined)
                {
                    if (inside) fallbackGlow.OnPointerEnter(null);
                    else fallbackGlow.OnPointerExit(null);
                }
            };
        }
        var text = MakeText(visual, label, Vector2.zero, size - new Vector2(12, 4), 23, outlined ? White : Ink, minFontSize: 16);
        if (outlined) button.ConfigureControl(visual, background, text, Ink);
        return button;
    }
    Image ButtonFace(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = m_ButtonSprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }
    void OnDestroy()
    {
        Close();
        if (m_ProgressSprite != null) Destroy(m_ProgressSprite);
        if (m_SlicedButtonGlow != null) Destroy(m_SlicedButtonGlow);
    }
}
