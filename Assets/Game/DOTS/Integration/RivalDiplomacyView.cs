using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RivalDiplomacyView : MonoBehaviour
{
    [SerializeField] GameObject m_Card, m_Choices;
    [SerializeField] Image m_Portrait;
    [SerializeField] Text m_Notice, m_PayLabel;
    [SerializeField] Button m_Pay, m_Refuse;
    EnemyWaveManager m_Waves;
    GameManager m_Game;
    GameFlowMenu m_Menu;
    MatchCaptureService m_Capture;
    CameraController m_Camera;
    FogOfWarManager m_Fog;
    RTS.DOTS.SwarmSimulationSystem m_Swarm;
    TutorialSequence m_Guide;
    TutorialPanel m_ArrivalPanel;
    AudioSource m_LeaderVoice;
    const float PanSeconds = 1.25f, ReplySeconds = 2.4f, ReturnSeconds = .65f;
    static readonly int CinematicCampSprite = Shader.PropertyToID("_CinematicCampSprite");
    MaterialPropertyBlock m_CampProperties;
    readonly (SpriteRenderer Renderer, Vector3 Scale, bool Enabled, bool Active)[] m_Props =
        new (SpriteRenderer, Vector3, bool, bool)[4];
    int m_Arriving;
    bool m_WaitingForAnswer, m_Answered, m_OldCameraLock;
    float m_ArrivalTime, m_HomeZoom, m_PreviousTimeScale;
    Vector3 m_Home, m_CampCenter;
    FourRivalsPreview.Rival m_Rival;
    internal bool ArrivalActive => m_Arriving != 0;
    Text m_RefuseLabel;
    int m_Reward;
    CanvasGroup m_Fade;
    float m_Appear;
    string m_LastMessage;

    void StyleCard()
    {
        var root = (RectTransform)transform;
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
        root.anchoredPosition = new Vector2(24, -304);
        var panel = m_Card.GetComponent<Image>();
        panel.color = new Color32(29, 24, 34, 244);
        panel.raycastTarget = false;
        var shadow = panel.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, .48f);
        shadow.effectDistance = new Vector2(3, -5);
        m_Fade = m_Card.AddComponent<CanvasGroup>();
        m_Portrait.preserveAspect = true;
        m_Portrait.raycastTarget = m_Notice.raycastTarget = false;
        m_Notice.supportRichText = true;
        m_Notice.color = new Color32(247, 234, 205, 255);
        m_Notice.resizeTextForBestFit = true;
        m_Notice.resizeTextMinSize = 14;
        m_Notice.resizeTextMaxSize = 21;
        m_Notice.alignment = TextAnchor.MiddleLeft;
    }

    void Present(string message, bool choices)
    {
        if (message != m_LastMessage)
        {
            m_LastMessage = message;
            int split = message.IndexOf('\n');
            m_Notice.text = split < 0 ? message :
                "<color=#F4C571><b>" + message.Substring(0, split) + "</b></color>" + message.Substring(split);
            m_Appear = Time.unscaledTime;
        }
        float t = Mathf.SmoothStep(0, 1, (Time.unscaledTime - m_Appear) / .34f);
        m_Fade.alpha = t;
        m_Fade.blocksRaycasts = choices && t > .75f;
        var card = (RectTransform)m_Card.transform;
        card.anchoredPosition = new Vector2(-20 * (1 - t), 0);
        card.sizeDelta = new Vector2(436, choices ? 142 : 96);
        float height = ((RectTransform)transform.parent).rect.height;
        transform.localScale = Vector3.one * Mathf.Clamp(height / 880, .68f, 1);
    }
    static readonly string[,] RegionalLabels =
    {
        { "Wood +15%", "Building cost −10%" },
        { "Training time −15%", "Tower power +20%" },
        { "Cargo +15%", "Build speed +15%" },
        { "Research cost −10%", "Research speed +20%" }
    };

    internal void Bind(EnemyWaveManager waves, GameManager game, GameFlowMenu menu, MatchCaptureService capture,
        CameraController camera, FogOfWarManager fog, SwarmGameBridge bridge, TutorialSequence guide)
    {
        if (guide && guide.Font) m_Notice.font = guide.Font;
        StyleCard();
        m_Waves = waves;
        m_Game = game;
        m_Menu = menu;
        m_Capture = capture;
        m_Camera = camera;
        m_Fog = fog;
        m_Swarm = bridge.Simulation;
        m_Guide = guide;
        m_RefuseLabel = m_Refuse.GetComponentInChildren<Text>(true);
        m_Pay.onClick.AddListener(() => Choose(false));
        m_Refuse.onClick.AddListener(() => Choose(true));
    }

    void Choose(bool second)
    {
        if (m_Reward > 0) m_Waves.ChooseRegionalReward(m_Reward, second);
        else m_Waves.ResolveTribute(!second);
    }

    void LateUpdate()
    {
        if (!m_Waves) return;
        if (ArrivalActive)
        {
            DrawArrival();
            return;
        }
        int arrival = m_Waves.PendingRivalArrival;
        if (arrival > 0 && m_Guide && m_Waves.RivalMatchActive && !m_Waves.TutorialHold
            && !m_Game.TutorialReading && m_Game.ResearchTree?.BlocksGameplayInput != true
            && !m_Menu.SaveOperationBlocksNavigation && !m_Capture.IsPending && !m_Capture.IsCapturing)
        {
            BeginArrival(arrival);
            return;
        }
        bool pending = m_Waves.TributePending;
        m_Reward = pending || m_Waves.HasRivalNotice ? 0 : m_Waves.PendingRegionalReward;
        bool show = m_Waves.RivalMatchActive && (pending || m_Waves.HasRivalNotice || m_Reward > 0);
        m_Card.SetActive(show);
        if (!show) { m_LastMessage = null; return; }
        m_Choices.SetActive(pending || m_Reward > 0);
        m_Pay.interactable = !pending || m_Game.Gold >= m_Waves.TributeGold;
        m_PayLabel.text = m_Reward > 0 ? RegionalLabels[m_Reward - 1, 0] : $"Pay {m_Waves.TributeGold} gold";
        m_RefuseLabel.text = m_Reward > 0 ? RegionalLabels[m_Reward - 1, 1] : "Refuse";
        Present(m_Reward > 0 ? "Region conquered\nChoose a permanent regional technology."
            : pending ? m_Waves.TributeNotice : m_Waves.RivalNotice, pending || m_Reward > 0);
        m_Portrait.sprite = m_Reward > 0 ? m_Waves.RegionalPortrait(m_Reward) : pending ? m_Waves.TributePortrait : m_Waves.RivalPortrait;
        m_Portrait.enabled = m_Portrait.sprite != null;
        m_Notice.rectTransform.anchoredPosition = new Vector2(m_Portrait.enabled ? 96 : 18, -12);
        m_Notice.rectTransform.sizeDelta = new Vector2(m_Portrait.enabled ? 322 : 400, 72);
    }

    void BeginArrival(int id)
    {
        var (center, rival, gate, stations) = m_Waves.RivalArrival(id);
        m_CampProperties ??= new MaterialPropertyBlock();
        m_ArrivalPanel ??= new TutorialPanel(transform, m_Guide, () => AnswerArrival(true),
            () => AnswerArrival(false), cinematic: true);
        m_Arriving = id;
        m_Rival = rival;
        m_CampCenter = center;
        m_Home = m_Camera.ViewCamera.transform.position;
        m_HomeZoom = m_Camera.ViewCamera.orthographicSize;
        m_OldCameraLock = m_Camera.LockCamera;
        m_PreviousTimeScale = Time.timeScale;
        m_ArrivalTime = 0;
        m_Answered = m_WaitingForAnswer = false;

        m_Menu.RivalArrivalActive = m_Camera.LockCamera = m_Game.TutorialReading = m_Swarm.Paused = true;
        Time.timeScale = 0;
        m_Game.ResetSelectionGesture();
        m_Card.SetActive(false);
        m_Fog.ShowCinematicArea(center, 8.5f);
        for (int i = 0; i < m_Props.Length; i++)
        {
            var part = i == 0 ? gate : stations[i - 1];
            m_Props[i] = (part, part.transform.localScale, part.enabled, part.gameObject.activeSelf);
            part.transform.localScale = Vector3.zero;
            part.gameObject.SetActive(true);
            part.enabled = true;
            SetCinematicSprite(part, true);
        }
        m_ArrivalPanel.SetPortrait(rival.Leader ? rival.Leader.UnitIcon : null);
        m_ArrivalPanel.Show(rival.Name, rival.ArrivalGreeting, $"DAY {m_Waves.RivalArrivalDay(id)}", true, null,
            Speak(rival.GreetingVoice));
        m_ArrivalPanel.SetChoices(null, null);
        CrownAudio.Play("Paper");
        DrawArrival();
    }

    void DrawArrival()
    {
        if (!m_Answered && m_Waves.PendingRivalArrival != m_Arriving)
        {
            EndArrival();
            return;
        }
        m_ArrivalTime += Time.unscaledDeltaTime;
        float travel = Mathf.Clamp01(m_ArrivalTime / PanSeconds);
        if (m_Answered) travel = 1 - Mathf.Clamp01((m_ArrivalTime - ReplySeconds) / ReturnSeconds);
        var camera = m_Camera.ViewCamera;
        float eased = Mathf.SmoothStep(0, 1, travel);
        m_Camera.FocusWorldPosition(Vector3.Lerp(m_Home, m_CampCenter + Vector3.down * .6f, eased));
        camera.orthographicSize = Mathf.Lerp(m_HomeZoom, m_Camera.ClampGuideZoom(6.4f), eased);
        if (!m_Answered && !m_WaitingForAnswer)
        {
            for (int i = 0; i < m_Props.Length; i++)
            {
                var part = m_Props[i];
                float reveal = Mathf.SmoothStep(0, 1, (m_ArrivalTime - .35f - i * .13f) / .5f);
                part.Renderer.transform.localScale = part.Scale * reveal;
            }
            if (travel >= 1)
            {
                m_WaitingForAnswer = true;
                m_ArrivalPanel.SetChoices("Offer peace", "Stand firm");
            }
        }
        else if (m_Answered && travel <= 0)
        {
            EndArrival();
            return;
        }
        m_ArrivalPanel.Draw(null, 0);
    }

    void SetCinematicSprite(SpriteRenderer renderer, bool visible)
    {
        renderer.GetPropertyBlock(m_CampProperties);
        m_CampProperties.SetFloat(CinematicCampSprite, visible ? 1 : 0);
        renderer.SetPropertyBlock(m_CampProperties);
    }

    float Speak(AudioClip clip)
    {
        if (m_LeaderVoice) m_LeaderVoice.Stop();
        if (!clip) return 0;
        if (!m_LeaderVoice)
        {
            m_LeaderVoice = gameObject.AddComponent<AudioSource>();
            m_LeaderVoice.playOnAwake = false;
            m_LeaderVoice.spatialBlend = 0;
        }
        m_LeaderVoice.clip = clip;
        m_LeaderVoice.volume = .42f * GameFlowMenu.AlertVolume;
        m_LeaderVoice.pitch = Mathf.Clamp(m_Rival.ChatterPitch, .8f, 1.6f);
        m_LeaderVoice.Play();
        return clip.length / m_LeaderVoice.pitch;
    }

    void AnswerArrival(bool offerPeace)
    {
        if (!m_WaitingForAnswer || !m_Waves.ResolveRivalArrival(m_Arriving, offerPeace)) return;
        m_Answered = true;
        m_WaitingForAnswer = false;
        m_ArrivalTime = 0;
        string opening = offerPeace
            ? $"Their scouts wait {EnemyWaveManager.ParleyScoutDelay:0} seconds while your envoy returns."
            : "Their scouts can leave camp immediately.";
        if (m_Rival.OpeningRaid > 0) opening = "Their vanguard marches on your Town Hall. " + opening;
        m_ArrivalPanel.Show(m_Rival.Name, $"{m_Rival.Declaration}\n{opening}", "AT WAR", true, null,
            Speak(m_Rival.WarVoice));
        m_ArrivalPanel.SetChoices(null, null);
        CrownAudio.Play("Muster", .2f * GameFlowMenu.AlertVolume);
    }

    void EndArrival()
    {
        if (!ArrivalActive) return;
        m_Arriving = 0;
        if (m_LeaderVoice) m_LeaderVoice.Stop();
        m_ArrivalPanel.Visible(false);
        if (m_Fog) m_Fog.ShowCinematicArea(Vector2.zero, 0);
        foreach (var part in m_Props)
        {
            if (!part.Renderer) continue;
            SetCinematicSprite(part.Renderer, false);
            part.Renderer.transform.localScale = part.Scale;
            part.Renderer.enabled = part.Enabled;
            part.Renderer.gameObject.SetActive(part.Active);
        }
        if (m_Camera && m_Camera.ViewCamera)
        {
            m_Camera.FocusWorldPosition(m_Home);
            m_Camera.ViewCamera.orthographicSize = m_HomeZoom;
            m_Camera.LockCamera = m_OldCameraLock;
        }
        if (m_Menu) m_Menu.RivalArrivalActive = false;
        if (m_Game) m_Game.TutorialReading = false;
        if (m_Swarm.World?.IsCreated == true) m_Swarm.Paused = false;
        if (Time.timeScale == 0) Time.timeScale = m_PreviousTimeScale;
    }

    void OnDisable() => EndArrival();
}
