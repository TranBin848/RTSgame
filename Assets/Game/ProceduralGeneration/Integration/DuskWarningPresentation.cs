using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presentation only: the clock, wave schedule and explored gateway cells remain authoritative.
[DisallowMultipleComponent]
public sealed class DuskWarningPresentation : MonoBehaviour
{
    DayNightCycleManager m_Clock;
    EnemyWaveManager m_Waves;
    ProceduralMapAuthoring m_Map;
    FogOfWarManager m_Fog;
    Camera m_Camera;
    RectTransform m_Canvas;
    SharedActionBar m_ActionBar;
    GameObject m_Banner;
    TextMeshProUGUI m_Title, m_Detail, m_Objective;
    int m_PreviousRemaining = -1;
    RectTransform[] m_Markers;
    RectTransform[] m_Arrows;
    AudioSource m_Audio;
    AudioClip m_Bell;
    DayNightPhase m_LastPhase;
    int m_LastSeconds = -1, m_LastWaves = -1, m_LastKnown = -1;
    DayNightPhase m_DisplayedPhase = (DayNightPhase)(-1);
    PhaseWarningTextMotion m_TitleMotion;

    public bool IsInitialized => m_Clock != null;
    public int DuskSignalCount { get; private set; }
    public int KnownApproachCount { get; private set; }
    public int SecondsUntilNight => m_Clock != null && m_Clock.CurrentPhase == DayNightPhase.Dusk
        ? Mathf.CeilToInt(Mathf.Max(0, m_Clock.Definition.DuskDuration - m_Clock.SavePhaseElapsed)) : 0;
    public string WarningText => m_Title != null ? m_Title.text + "\n" + m_Detail.text : "";

    public void Initialize(DayNightCycleManager clock, EnemyWaveManager waves, ProceduralMapAuthoring map,
        FogOfWarManager fog, Camera viewCamera, Canvas canvas, SharedActionBar actionBar = null)
    {
        if (clock == null || clock.Definition == null || waves == null || map == null || fog == null
            || viewCamera == null || canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            throw new ArgumentException("Dusk warning requires clock, waves, map, fog, camera and an overlay HUD.");
        if (IsInitialized)
        {
            if (m_Clock != clock || m_Waves != waves || m_Map != map || m_Fog != fog
                || m_Camera != viewCamera || m_Canvas != canvas.transform)
                throw new InvalidOperationException("Dusk warning already belongs to another scene context.");
            return;
        }
        m_Clock = clock; m_Waves = waves; m_Map = map; m_Fog = fog;
        m_Camera = viewCamera; m_Canvas = (RectTransform)canvas.transform;
        m_ActionBar = actionBar;
        BuildHud();
        m_Bell = CreateBell();
        m_Audio = gameObject.AddComponent<AudioSource>();
        m_Audio.playOnAwake = false; m_Audio.loop = false; m_Audio.spatialBlend = 0;
        m_Audio.volume = 0.28f; m_Audio.clip = m_Bell;
        m_LastPhase = clock.CurrentPhase;
        clock.OnPhaseChanged += OnPhaseChanged;
        RefreshPresentation();
    }

    void OnPhaseChanged(DayNightPhase phase)
    {
        if (phase == m_LastPhase) return;
        m_LastPhase = phase;
        if (phase == DayNightPhase.Dusk)
        {
            DuskSignalCount++;
            if (isActiveAndEnabled) m_Audio.PlayOneShot(m_Bell, GameFlowMenu.AlertVolume);
        }
        RefreshPresentation();
    }

    void LateUpdate() => RefreshPresentation();

    public void RefreshPresentation()
    {
        if (!IsInitialized) return;
        var phase = m_Clock.CurrentPhase;
        int duskSeconds = Mathf.CeilToInt(Mathf.Max(0, m_Clock.Definition.DayDuration - m_Clock.SavePhaseElapsed));
        bool show = phase != DayNightPhase.Day || duskSeconds <= 10;
        m_Banner.SetActive(show);
        if (m_ActionBar != null)
            ((RectTransform)m_Banner.transform).anchoredPosition = new Vector2(0, m_ActionBar.WarningHeight);
        if (m_Objective != null && m_PreviousRemaining != m_Waves.RemainingCamps)
        {
            m_PreviousRemaining = m_Waves.RemainingCamps;
            m_Objective.text = $"OUTPOSTS   {m_Waves.CampCount - m_PreviousRemaining} / {m_Waves.CampCount}";
        }
        KnownApproachCount = 0;
        for (int i = 0; i < m_Markers.Length; i++)
        {
            Vector3Int cell;
            if (m_Waves.Conquest)
            {
                if (!m_Waves.TryCamp(i, out var home)) { m_Markers[i].gameObject.SetActive(false); continue; }
                cell = m_Fog.FogTilemap.WorldToCell(home);
            }
            else
            {
                var gate = m_Map.GeneratedMap.Layout.Gateways[i];
                cell = m_Map.OriginCell + new Vector3Int(gate.X, gate.Y, 0);
            }
            // Check the gateway itself, not a visible point on the route leading to it.
            bool known = m_Fog.IsInitialized && m_Fog.TryGetCellState(cell, out var state, out _)
                && state != FogCellState.Unexplored;
            if (known) KnownApproachCount++;
            bool showApproach = phase != DayNightPhase.Day && known;
            m_Markers[i].gameObject.SetActive(showApproach);
            if (!showApproach) continue;
            var world = m_Fog.FogTilemap.GetCellCenterWorld(cell);
            var screen = m_Camera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Canvas, screen, null, out var point);
            var rect = m_Canvas.rect;
            m_Markers[i].anchoredPosition = new Vector2(
                Mathf.Clamp(point.x, rect.xMin + 95, rect.xMax - 95),
                Mathf.Clamp(point.y, rect.yMin + 250, rect.yMax - 150));
            var direction = m_Camera.WorldToScreenPoint(world) - m_Camera.WorldToScreenPoint(m_Camera.transform.position + m_Camera.transform.forward * 10);
            m_Arrows[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90);
        }
        int seconds = phase == DayNightPhase.Day ? duskSeconds : SecondsUntilNight, waves = m_Waves.CurrentWaveCount;
        if (seconds == m_LastSeconds && waves == m_LastWaves && KnownApproachCount == m_LastKnown && phase == m_DisplayedPhase) return;
        m_LastSeconds = seconds; m_LastWaves = waves; m_LastKnown = KnownApproachCount; m_DisplayedPhase = phase;
        string title = phase switch
        {
            DayNightPhase.Day => $"DUSK IN {seconds}s",
            DayNightPhase.Dusk => $"NIGHT IN {seconds}s",
            _ => "NIGHT HAS FALLEN"
        };
        if (m_Title.text != title)
        {
            m_Title.text = title;
            m_TitleMotion.Play();
        }
        m_Detail.text = "";
    }

    void BuildHud()
    {
        var panel = NewRect("Dusk warning", m_ActionBar != null ? m_ActionBar.transform : m_Canvas, new Vector2(390, 52));
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        panel.anchoredPosition = new Vector2(0, m_ActionBar != null ? m_ActionBar.WarningHeight : 180);
        m_Banner = panel.gameObject;
        m_Title = Label("Phase and countdown", panel, new Vector2(390, 52), Vector2.zero, 28);
        if (m_ActionBar != null) m_Title.font = m_ActionBar.LabelFont;
        m_Title.verticalAlignment = VerticalAlignmentOptions.Geometry;
        m_TitleMotion = m_Title.gameObject.AddComponent<PhaseWarningTextMotion>();
        m_Title.color = new Color(1, 0.8f, 0.38f);
        m_Detail = Label("Warning details", panel, new Vector2(550, 43), new Vector2(0, -16), 16);
        m_Detail.gameObject.SetActive(false);
        if (m_Waves.Conquest)
        {
            m_Objective = Label("Outpost progress", m_Canvas, new Vector2(240, 34), new Vector2(0, -86), 19);
            m_Objective.rectTransform.anchorMin = m_Objective.rectTransform.anchorMax = new Vector2(.5f, 1);
            m_Objective.color = new Color(1, .83f, .47f);
        }
        m_Markers = new RectTransform[m_Waves.Conquest ? m_Waves.CampCount : m_Map.GatewayCount]; m_Arrows = new RectTransform[m_Markers.Length];
        var library = Resources.Load<RTS.DOTS.SwarmVisualLibrary>("DOTS/SwarmVisualLibrary");
        var skull = library == null ? null : Array.Find(library.Visuals, visual => visual?.Name == "Skull")
            ?.Frame(RTS.DOTS.SwarmState.Idle, 0, 0);
        for (int i = 0; i < m_Markers.Length; i++)
        {
            var marker = NewRect("Known possible approach", m_Canvas, new Vector2(90, 90));
            var arrow = NewRect("Bearing", marker, marker.sizeDelta);
            arrow.gameObject.AddComponent<ApproachBadge>().raycastTarget = false;
            m_Arrows[i] = arrow;
            // Crop only the skull from the first 192 px idle frame.
            m_Markers[i] = marker;
            if (skull == null) continue;
            var face = NewRect("Skull", marker, new Vector2(36, 32)).gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            face.texture = skull.texture;
            var frame = skull.rect;
            face.uvRect = new Rect((frame.x + 83) / face.texture.width, (frame.y + 101) / face.texture.height,
                38f / face.texture.width, 32f / face.texture.height);
        }
    }

    static RectTransform NewRect(string name, Transform parent, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.sizeDelta = size;
        return rect;
    }

    static TextMeshProUGUI Label(string name, Transform parent, Vector2 size, Vector2 position, float fontSize)
    {
        var rect = NewRect(name, parent, size); rect.anchoredPosition = position;
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset; text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        text.color = new Color(1, 0.94f, 0.8f); text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    static AudioClip CreateBell()
    {
        const int rate = 22050;
        var samples = new float[rate * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float attack = Mathf.Min(1, t / 0.008f);
            samples[i] = attack * (0.55f * Mathf.Sin(2 * Mathf.PI * 440 * t) * Mathf.Exp(-3 * t)
                + 0.24f * Mathf.Sin(2 * Mathf.PI * 880 * t) * Mathf.Exp(-4.5f * t)
                + 0.12f * Mathf.Sin(2 * Mathf.PI * 1193 * t) * Mathf.Exp(-6 * t));
        }
        var clip = AudioClip.Create("Dusk bell (deterministic)", samples.Length, 1, rate, false);
        clip.SetData(samples, 0); return clip;
    }

    void OnDestroy()
    {
        if (m_Clock != null) m_Clock.OnPhaseChanged -= OnPhaseChanged;
        if (m_Banner != null) Destroy(m_Banner);
        if (m_Markers != null) foreach (var marker in m_Markers) if (marker != null) Destroy(marker.gameObject);
        if (m_Audio != null) Destroy(m_Audio);
        if (m_Bell != null) Destroy(m_Bell);
    }
}
