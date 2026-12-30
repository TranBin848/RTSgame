using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RTS.DOTS;
using RTS.UIGlow;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-50), DisallowMultipleComponent]
public sealed partial class ResearchTreePanel : MonoBehaviour
{
    [SerializeField] UIGlowPreset m_ButtonGlow, m_ButtonFocus;
    const float ButtonGlowInset = 15;
    static readonly Color Ink = new(.025f, .035f, .055f);
    static readonly Color White = new(.91f, .95f, .98f), Muted = new(.46f, .56f, .65f);
    static readonly Color Gold = new(1, .77f, .35f), Green = new(.36f, 1, .64f);
    static readonly Color Blue = new(.32f, .76f, 1), Purple = new(.76f, .54f, 1);
    static readonly Color Shortfall = new(1, .43f, .41f);
    IResearchService m_Research;
    GameManager m_Game;
    CameraController m_Camera;
    bool m_PreviousCameraLock;
    [SerializeField] RawImage m_LiquidImage;
    [SerializeField] ResearchTreeNodeButton m_CloseButton;
    [SerializeField] RectTransform m_NodeContainer, m_Connections;
    [SerializeField] GameObject m_Overlay;
    [SerializeField] ResearchTreeViewport m_Viewport;
    [SerializeField] ResearchTreeBloom m_NodeBloom;
    [SerializeField] UIGlowImage m_RootFallbackGlow;
    [SerializeField] Text m_Overview, m_DetailTitle, m_DetailEffect, m_DetailStatus, m_Duration, m_ActionLabel, m_ProgressLabel;
    [SerializeField] RectTransform m_Tooltip, m_TooltipCosts;
    [SerializeField] CanvasGroup m_TooltipFade;
    float m_TooltipOpened;
    [SerializeField] Text[] m_Wallet, m_Cost;
    [SerializeField] Image m_Progress, m_DetailIcon;
    [SerializeField] GameObject m_ProgressTrack;
    [SerializeField] Button m_ResearchButton, m_Launcher;
    Sprite m_ProgressSprite, m_SlicedButtonGlow;
    Node m_Selected, m_Hovered;
    float m_EffectUntil;
    Node m_Burst;
    static void MarkPath(Node n)
    {
        if (n == null || n.OnPath) return;
        n.OnPath = true;
        MarkPath(n.Parent);
        MarkPath(n.Other);
    }

    public Sprite ResearchIcon(string id) => m_Nodes.Find(n => n.Id == id)?.Icon.sprite;

    public void Celebrate(string id)
    {
        var n = m_Nodes.Find(item => item.Id == id);
        if (!IsOpen || n == null) return;
        m_Feedback = null;
        Refresh();
        n.Link.enabled = true;
        n.Link.Sweep(0,n.Tint);
        if (n.SecondLink)
        {
            n.SecondLink.enabled = true;
            n.SecondLink.Sweep(0,n.Tint);
        }
        m_Burst = n;
        n.PopAt = n.Marks.BurstAt = Time.unscaledTime + ResearchTreeGraphic.SweepTime;
        n.Marks.SetVerticesDirty();
        int order = 0;
        foreach (var child in m_Nodes)
            if ((child.Parent == n || child.Other == n) && !child.Done && Prerequisite(child))
                child.PopAt = n.PopAt + .13f + .055f * order++;
        m_EffectUntil = n.PopAt + .6f + .055f * order;
    }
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
        public Color Tint, BaseFrame;
        public ResearchDefinition Definition;
        public ResearchTreeGraphic Link, SecondLink;
        public Image Frame;
        public UIGlowImage Glow;
        public Image Icon;
        public Button Button;
        public float Scale, Delay;
        public Text Caption;
        public bool Done, OnPath;
        public Node Parent, Other;
        public ResearchTreeMarks Marks;
        public float PopAt = float.NegativeInfinity;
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
        BindView();
        m_Launcher.gameObject.SetActive(showLauncher);
        Select(m_Nodes[0]);
        m_Overlay.SetActive(false);
    }

    public void Toggle() { if (IsOpen) Close(); else Open(); }
    internal Action TutorialUnlock { get; set; }

    public void Open() => OpenTree(false);

    void OpenTree(bool keyboard)
    {
        if (TutorialUnlock != null && !keyboard) return;
        if (m_Game != null && (m_Game.TutorialReading || m_Game.SnapshotFenced || KingdomLoading.Active)) return;
        if (m_Research == null || IsOpen || m_Game.IsMatchOver || ProceduralMapRuntime.IsCompositionBlocked || Time.timeScale <= 0) return;
        bool guided = TutorialUnlock != null;
        TutorialUnlock?.Invoke();
        m_Game.CancelBuildProcess();
        m_Game.ResetSelectionGesture();
        m_PreviousCameraLock = m_Camera.LockCamera;
        m_Camera.LockCamera = true;
        m_Overlay.SetActive(true);
        CrownAudio.OpenTree(m_Overlay.transform);
        m_OpenedAt = Time.unscaledTime;
        m_Feedback = null;
        m_Viewport.ResetView();
        m_PulseTime = -10;
        Refresh();
        RevealTree(guided);
    }
    public void Close()
    {
        if (!IsOpen) return;
        if (isActiveAndEnabled && !m_Game.IsMatchOver) CrownAudio.TreeButton("Cancel", .16f);
        CrownAudio.CloseTree(m_Overlay.transform);
        m_Burst = null;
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
        if (!m_Game.TutorialReading && Input.GetKeyDown(KeyCode.T))
        {
            if (IsOpen) Close();
            else OpenTree(true);
        }
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        if (Time.unscaledTime < m_NextRefresh) return;
        m_NextRefresh = Time.unscaledTime + .1f;
        Refresh();
    }

    void LateUpdate()
    {
        if (IsOpen) { AnimateLiquid(); AnimateOpening(); }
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
        && m_ChosenSynergy;
    bool Prerequisite(Node node) => (string.IsNullOrEmpty(node.Definition.Prerequisite) || m_Research.IsUnlocked(node.Definition.Prerequisite))
        && (!node.Definition.Combined || m_Research.IsUnlocked(node.Definition.SecondPrerequisite)) && !CombinedLocked(node);

    public void SelectTechnology(string id)
    {
        var node = m_Nodes.Find(n => n.Id == id);
        if (node == null) throw new ArgumentException("Unknown research node.", nameof(id));
        Select(node);
    }
    void Select(Node node, bool pulse = true)
    {
        if (IsOpen) m_Viewport.Reveal(((RectTransform)node.Button.transform).anchoredPosition);
        if (pulse) CrownAudio.TreeButton("Splash", .13f);
        if (pulse && IsOpen) Pulse(node);
        if (IsOpen) { node.PopAt = Time.unscaledTime; m_EffectUntil = Mathf.Max(m_EffectUntil,node.PopAt+.32f); }
        m_Selected = node; m_Feedback = null;
        Refresh();
    }

    void RefreshTooltip()
    {
        var node = m_Hovered;
        if (node == null) return;
        bool revealed = m_Research.IsUnlocked(node.Id) || Prerequisite(node);
        m_DetailTitle.text = node.Title;
        m_DetailTitle.color = revealed ? node.Tint : Muted;
        m_DetailIcon.sprite = revealed ? node.Icon.sprite : null;
        m_DetailIcon.color = Color.white;
        m_DetailIcon.gameObject.SetActive(revealed);
        m_DetailEffect.text = revealed ? node.Effect + (node.Definition.Combined ? "\nChoose one synergy per match." : "")
            : CombinedLocked(node) ? "You already chose a different synergy." : "Requires " + Title(node.Definition.Prerequisite) + (node.Definition.Combined ? " and " + Title(node.Definition.SecondPrerequisite) : "") + ".";
        m_TooltipCosts.gameObject.SetActive(revealed);
        m_Duration.text = revealed ? $"{node.Definition.Duration / m_Research.Speed:0.#} sec" : "";
        if (!revealed) return;
        var quote = m_Research.GetDefinition(node.Id);
        UpdateResources(m_Cost, quote.Wood, quote.Gold, quote.Meat);
        m_Cost[0].color = m_Game.Wood >= quote.Wood ? Blue : Shortfall;
        m_Cost[1].color = m_Game.Gold >= quote.Gold ? Blue : Shortfall;
        m_Cost[2].color = m_Game.Meat >= quote.Meat ? Blue : Shortfall;
    }
    public ResearchResult ResearchSelected()
    {
        if (!IsOpen || m_Selected == null) return ResearchResult.Unavailable;
        var result = m_Research.Start(m_Selected.Id, ResearchHall());
        CrownAudio.TreeButton(result == ResearchResult.Started ? "ResearchCharge" : "Deny");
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
        m_RootFallbackGlow.enabled = false;
        bool busy = state.Active != 0;
        string active = busy ? m_Research.ActiveTechnology : null;
        int count = 0;
        var focus = m_Hovered ?? m_Selected;
        bool highlight = m_Hovered != null || focus.Definition.Combined;
        foreach (var entry in m_Nodes) entry.OnPath = false;
        MarkPath(focus);
        m_ChosenSynergy = false;
        foreach (var entry in m_Nodes)
            if (entry.Definition.Combined && m_Research.IsUnlocked(entry.Id)) m_ChosenSynergy = true;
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
            node.Glow.enabled = false;
            node.Link.color = done ? node.Tint : unlockedPath ? new Color(node.Tint.r, node.Tint.g, node.Tint.b, .45f) : new Color(.22f, .27f, .34f, .65f);
            if (node.SecondLink != null)
            {
                node.Link.color = m_Research.IsUnlocked(node.Definition.Prerequisite) ? node.Tint : lockedTint * .65f;
                node.SecondLink.color = m_Research.IsUnlocked(node.Definition.SecondPrerequisite) ? node.Tint : lockedTint * .65f;
                bool show = node == (m_Hovered ?? m_Selected) || researching || node.Link.Sweeping;
                node.Link.enabled = node.SecondLink.enabled = show;
                if (!revealed) node.Frame.color = new Color(.52f, .42f, .64f);
            }
            if (done && !node.Done && IsOpen)
            {
                node.Link.Sweep(0, node.Tint);
                node.SecondLink?.Sweep(0, node.Tint);
            }
            node.Done = done;
            bool related = node.OnPath;
            node.Marks.State(!revealed,done,node == m_Selected,researching,
                researching ? Mathf.Clamp01(state.Elapsed / m_Research.Duration) : 0);
            if (highlight && related)
            {
                node.Link.color = node.Tint;
                if (node != focus && !done)
                    node.Frame.color = Color.Lerp(node.Tint,White,.27f+.24f*Mathf.Sin(Time.unscaledTime*4));
            }
            if (highlight && !related)
            {
                node.Frame.color = Color.Lerp(node.Frame.color, Color.black, .45f);
                node.Link.color *= .5f;
            }
            if (focus.Definition.Combined && related)
            {
                if (node == focus) node.Link.color = node.SecondLink.color = new Color(.82f,.59f,1);
                else if (done) node.Frame.color = Gold;
            }
            node.BaseFrame = node.Frame.color;
            if (node.Caption) node.Caption.color = related ? Gold : highlight ? Muted : revealed ? White : new Color(.62f, .70f, .78f);
            node.Link.Flowing = researching;
            if (node.SecondLink != null) node.SecondLink.Flowing = researching;
            if (researching) node.Link.color = Color.Lerp(node.Tint, Gold, .5f + .5f * Mathf.Sin(Time.unscaledTime * 5));
            node.Icon.color = revealed ? Color.white : new Color(.67f, .73f, .81f, .65f);
            if (highlight && !related) node.Icon.color *= .6f;
        }
        UpdateLiquidProgress();
        RefreshTooltip();
        UpdateResources(m_Wallet, m_Game.Wood, m_Game.Gold, m_Game.Meat);
        var conquest = m_Research.ConquestProgress;
        var shieldStatus = conquest.Campaign && conquest.StrongholdProtected
            ? $"Siege II {Mathf.Min(count, ConquestResearchProgress.CampaignStrongholdTechnologies)}/{ConquestResearchProgress.CampaignStrongholdTechnologies}"
                + (conquest.StrongholdSupplyProtected ? " + Relic Shrine" : "")
            : conquest.StrongholdProtected
                ? $"Shield: {ConquestResearchProgress.StrongholdTechnologies} incl. 1 synergy"
                : "Stronghold exposed";
        m_Overview.text = conquest.Enabled
            ? $"{count}/{m_Nodes.Count}  |  Siege +{conquest.Rank * ConquestResearchProgress.DamagePercentPerRank}%  |  {shieldStatus}"
            : $"{count} / {m_Nodes.Count} technologies researched";
        bool selectedDone = m_Research.IsUnlocked(m_Selected.Id), path = Prerequisite(m_Selected), enough = Affordable(m_Research.GetDefinition(m_Selected.Id));
        bool selectedActive = active == m_Selected.Id;
        if (conquest.Enabled && (selectedDone || path))
            m_Duration.text = $"{m_Selected.Definition.Duration / m_Research.Speed:0.#} sec";
        m_ProgressTrack.SetActive(selectedActive);
        float progress = selectedActive ? Mathf.Clamp01(state.Elapsed / m_Research.Duration) : selectedDone ? 1 : 0;
        m_Progress.fillAmount = progress;
        string progressText = selectedActive
            ? $"{state.Elapsed / m_Research.Speed:0.0} / {m_Research.Duration / m_Research.Speed:0.#} sec"
            : selectedDone ? "Research complete" : "";
        if (m_ProgressLabel.text != progressText) m_ProgressLabel.text = progressText;
        string required = CombinedLocked(m_Selected) ? "You already chose a different synergy." : m_Selected.Definition.Combined
            ? $"Requires {Title(m_Selected.Definition.Prerequisite)} + {Title(m_Selected.Definition.SecondPrerequisite)}."
            : "Complete the prerequisites first.";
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
        "military_training" => "Fast Training", "expansion_tower" => "Outposts", "expansion_fortify" => "Fortified Archers",
        "economy_road" => "Haul Roads",
        "economy_dusk" => "Late Shift",
        "military_hold" => "Hold the Line",
        "military_volley" => "Opening Volley",
        "expansion_beacon" => "Signal Tower",
        "expansion_supply" => "Supply Depot",
        "combo_ammo" => "Frontline Ammunition",
        "combo_focus" => "Focused Fire",
        "combo_rations" => "Marching Rations", _ => EvolutionTitle(id) };

    void BindView()
    {
        if (!m_Overlay || !m_NodeContainer || !m_Connections)
            throw new InvalidOperationException("Assign the ResearchTree prefab to the HUD.");
        m_Overlay.SetActive(false);
        m_Tooltip.gameObject.SetActive(false);
        m_Viewport.Content.localScale = Vector3.zero;
        var glow = m_ButtonGlow != null ? m_ButtonGlow.GlowSprite : null;
        if (glow != null)
        {
            // Keep the menu texture's soft edge at a fixed width when its flat center changes aspect ratio.
            m_SlicedButtonGlow = Sprite.Create(glow.texture, glow.rect, Vector2.one * .5f, glow.pixelsPerUnit,
                0, SpriteMeshType.FullRect, new Vector4(56, 48, 56, 48));
        }

        var launcherGlow = m_Launcher.targetGraphic.GetComponent<UIGlowImage>();
        launcherGlow.Configure(m_ButtonGlow, m_ButtonFocus, paddingMultiplier: .7f,
            slicedGlowSprite: m_SlicedButtonGlow, slicedGlowInset: ButtonGlowInset);
        m_Launcher.onClick.AddListener(Toggle);
        CreateLiquid();
        m_NodeBloom.Initialize(m_NodeBloom.GetComponent<RawImage>(), (RectTransform)m_Overlay.transform);
        m_RootFallbackGlow.Configure(m_ButtonGlow, null, followImageColor: true,
            paddingMultiplier: .48f, useSourceShape: true);
        var hallFrame = m_RootFallbackGlow.GetComponent<Image>();
        hallFrame.color = new Color(1f, .46f, .53f);
        m_NodeBloom.AddFrame(hallFrame);
        var views = m_NodeContainer.GetComponentsInChildren<SkillNodeView>(true);
        var nodes = new Dictionary<string, RectTransform>();
        foreach (var view in views)
            nodes.Add(view.TechnologyId, (RectTransform)view.transform);
        foreach (var view in views)
        {
            if (!m_Research.HasTechnology(view.TechnologyId))
            {
                view.gameObject.SetActive(false);
                view.Connection.gameObject.SetActive(false);
                if (view.SecondaryConnection) view.SecondaryConnection.gameObject.SetActive(false);
                continue;
            }
            var definition = m_Research.GetDefinition(view.TechnologyId);
            view.Connection.Source = string.IsNullOrEmpty(definition.Prerequisite)
                ? (RectTransform)m_RootFallbackGlow.transform.parent : nodes[definition.Prerequisite];
            if (definition.Combined) view.SecondaryConnection.Source = nodes[definition.SecondPrerequisite];
            BindNode(view, definition);
        }
        foreach (var node in m_Nodes)
        {
            node.Parent = m_Nodes.Find(n => n.Id == node.Definition.Prerequisite);
            node.Other = m_Nodes.Find(n => n.Id == node.Definition.SecondPrerequisite);
        }
        LayoutBranches();
        BindControl(m_CloseButton);
        m_CloseButton.onClick.AddListener(Close);
        BindControl((ResearchTreeNodeButton)m_ResearchButton);
        if (!m_Progress.sprite)
        {
            m_ProgressSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f);
            m_Progress.sprite = m_ProgressSprite;
        }
        m_ResearchButton.onClick.AddListener(() =>
        {
            if (m_Selected.Id == "combo_ammo" && m_Research.IsUnlocked(m_Selected.Id))
            {
                m_Feedback = m_Research.IssueArrows(m_Game.ActiveUnit) ? "Supplied 3 double-arrow shots." : "Requires an unsupplied Tower within 6 units.";
                Refresh();
            }
            else ResearchSelected();
        });
    }

    void BindControl(ResearchTreeNodeButton button)
    {
        var edge = (Image)button.targetGraphic;
        var face = edge.transform.parent.GetComponent<Image>();
        var glow = edge.GetComponent<UIGlowImage>();
        glow.Configure(m_ButtonGlow, m_ButtonFocus, followImageColor: true,
            paddingMultiplier: .36f, useSourceShape: true);
        glow.enabled = !m_NodeBloom.IsAvailable;
        m_NodeBloom.AddFrame(edge, control: button, fallback: glow, hoverFace: face);
        button.HoverChanged = inside =>
        {
            if (m_NodeBloom.IsAvailable) m_NodeBloom.SetHover(edge, inside);
            else if (inside) glow.OnPointerEnter(null);
            else glow.OnPointerExit(null);
        };
        button.ConfigureControl(face.rectTransform, face, button.GetComponentInChildren<Text>(true), Ink);
    }

    void BindNode(SkillNodeView view, ResearchDefinition definition)
    {
        string id = view.TechnologyId;
        var node = new Node
        {
            Id = id, Title = Title(id), Tint = view.BranchColor, Definition = definition,
            Link = view.Connection, SecondLink = view.SecondaryConnection,
            Button = view.Button, Frame = view.Frame, Icon = view.Icon, Glow = view.Glow,
            Effect = Regex.Replace(view.Description, @"(?<damage>(?i:damage))|[×+]?[0-9]+(?:\.[0-9]+)?%?", match =>
                $"<color={(match.Groups["damage"].Success ? "#ff807b" : "#75e6f5")}>{match.Value}</color>")
        };

        var button = view.Button;
        button.Visual = view.Visual;
        button.HoverChanged = inside =>
        {
            if (inside)
            {
                if (node.Glow.enabled) node.Glow.OnPointerEnter(null);
                m_NodeBloom.SetHover(node.Frame, true);
                m_Hovered = node;
                m_NextRefresh = 0;
                m_TooltipOpened = Time.unscaledTime;
                RefreshTooltip();
            }
            else
            {
                node.Glow.OnPointerExit(null);
                if (m_Hovered == node)
                {
                    m_Hovered = null;
                    m_NextRefresh = 0;
                    m_NodeBloom.SetHover(node.Frame, false);
                }
            }
        };
        node.Glow.Configure(m_ButtonGlow, m_ButtonFocus, followImageColor: true,
            paddingMultiplier: .48f, useSourceShape: true);
        m_NodeBloom.AddFrame(node.Frame, node.Icon);
        button.Pressed = () => { Pulse(node); CrownAudio.TreeButton("Splash", .14f); };
        node.Button.onClick.AddListener(() => Select(node, false));
        m_Nodes.Add(node);
    }

    static void UpdateResources(Text[] amounts, int wood, int gold, int meat)
    {
        amounts[0].text = wood.ToString();
        amounts[1].text = gold.ToString();
        amounts[2].text = meat.ToString();
    }

    void OnDestroy()
    {
        Close();
        if (m_Liquid) Destroy(m_Liquid);
        if (m_ProgressSprite != null) Destroy(m_ProgressSprite);
        if (m_SlicedButtonGlow != null) Destroy(m_SlicedButtonGlow);
    }
}
