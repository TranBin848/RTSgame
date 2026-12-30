using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Read the updated clocks in LateUpdate, before the glow components sample the fill.
[DefaultExecutionOrder(-1)]
public class WaveProgressUI : MonoBehaviour
{
    [SerializeField] private EnemyWaveManager m_WaveManager;
    [SerializeField] private RectTransform m_RevealRoot;
    [SerializeField] private CanvasGroup m_CanvasGroup;
    [SerializeField] private Image m_FillImage;
    [SerializeField] private RectTransform m_IconRoot;
    [SerializeField] private WaveProgressIconUI m_WaveIconPrefab;
    [SerializeField] private Sprite m_WaveIconSprite;
    [SerializeField] private float m_RevealDuration = 0.35f;
    [SerializeField] private float m_HideDuration = 0.2f;
    [SerializeField] private float m_IconHorizontalPadding = 8f;

    [SerializeField] TMP_Text m_CountdownLabel;
    [SerializeField] TMP_Text m_CampaignDayLabel;
    [SerializeField] Image m_ThreatIcon;
    [SerializeField] Image m_PhaseTrack;
    Material m_PhaseMaterial;
    static readonly int ProgressProperty = Shader.PropertyToID("_Progress");

    // In MultiTypePixel-RegularSC the other digits advance 106 units at a 151-unit point size.
    const string TabularOne = "<mspace=0.702em>1</mspace>";
    readonly StringBuilder m_CountdownText = new(128);
    int m_LastCentiseconds = int.MinValue;
    bool CompactStyle => m_CountdownLabel != null && m_ThreatIcon != null;
    DayNightCycleManager m_Clock;
    public bool ShowsCycleClock => CompactStyle && m_Clock != null && m_Clock.Definition != null
        && m_Clock.Presentation != null && m_PhaseTrack != null;

    private readonly List<WaveProgressIconUI> m_WaveIcons = new();
    private int m_LastWaveCount = -1;
    private float m_RevealAmount;

    void Awake()
    {
        if (m_RevealRoot == null)
        {
            m_RevealRoot = transform as RectTransform;
        }

        ConfigureFillImage();
        SetRevealAmount(0f);
    }

    Vector2 m_TimerWithIcon;
    bool m_IsInitialized;
    public void Initialize(EnemyWaveManager waves) => Initialize(waves, m_Clock);

    public void Initialize(EnemyWaveManager waves, DayNightCycleManager clock)
    {
        if (waves == null) throw new System.ArgumentException("Presentation dependencies are required.");
        if (m_IsInitialized)
        {
            if (m_WaveManager != waves || m_Clock != clock) throw new System.InvalidOperationException("Presentation already initialized with different dependencies.");
            return;
        }
        m_WaveManager = waves;
        m_Clock = clock;
        if (m_CampaignDayLabel != null)
        {
            m_CampaignDayLabel.gameObject.SetActive(waves.Campaign && clock != null);
            if (m_CampaignDayLabel.gameObject.activeSelf)
            {
                clock.OnDayChanged += RefreshCampaignDay;
                RefreshCampaignDay(clock.CurrentDay);
            }
        }
        if (CompactStyle) m_TimerWithIcon = m_CountdownLabel.rectTransform.anchoredPosition;
        ConfigurePhaseTrack();
        m_WaveManager.OnWaveScheduleChanged += RebuildWaveIcons;
        m_WaveManager.OnWaveStarted += HandleWaveStarted;
        RebuildWaveIcons();
        m_IsInitialized = true;
    }

    void OnDestroy()
    {
        if (m_Clock != null && m_CampaignDayLabel != null)
            m_Clock.OnDayChanged -= RefreshCampaignDay;
        if (m_PhaseMaterial != null) Destroy(m_PhaseMaterial);
        if (m_WaveManager != null)
        {
            m_WaveManager.OnWaveScheduleChanged -= RebuildWaveIcons;
            m_WaveManager.OnWaveStarted -= HandleWaveStarted;
        }
    }

    void LateUpdate()
    {
        if (m_WaveManager == null)
        {
            SetRevealAmount(Mathf.MoveTowards(m_RevealAmount, 0f, Time.deltaTime / Mathf.Max(0.0001f, m_HideDuration)));
            return;
        }

        bool showsClock = ShowsCycleClock;
        bool shouldShow = CompactStyle ? showsClock || m_WaveManager.CurrentWaveCount > 0 : m_WaveManager.IsNightWaveActive;
        float duration = shouldShow ? m_RevealDuration : m_HideDuration;
        float targetReveal = shouldShow ? 1f : 0f;
        SetRevealAmount(Mathf.MoveTowards(m_RevealAmount, targetReveal, Time.deltaTime / Mathf.Max(0.0001f, duration)));

        if (shouldShow && m_LastWaveCount != m_WaveManager.CurrentWaveCount)
        {
            RebuildWaveIcons();
        }

        if (CompactStyle)
        {
            bool campaignClock = m_WaveManager.Campaign && showsClock;
            bool hasUpcomingWave = !campaignClock && m_WaveManager.HasUpcomingWave;
            float seconds = hasUpcomingWave ? m_WaveManager.SecondsUntilNextWave : 0f;
            // After the last wave starts, the next milestone is dawn.
            if (campaignClock)
                seconds = m_Clock.GetCurrentPhaseDuration() - m_Clock.SavePhaseElapsed;
            else if (!hasUpcomingWave && m_Clock != null && m_Clock.Definition != null && m_Clock.CurrentPhase == DayNightPhase.Night)
                seconds = m_Clock.Definition.NightDuration - m_Clock.SavePhaseElapsed;
            m_ThreatIcon.enabled = hasUpcomingWave;
            m_CountdownLabel.rectTransform.anchoredPosition = hasUpcomingWave ? m_TimerWithIcon
                : new Vector2(-71f, m_TimerWithIcon.y);
            if (showsClock)
            {
                m_PhaseMaterial.SetFloat(ProgressProperty, m_Clock.CycleNormalizedProgress);
            }
            else
            {
                SetFillProgress(hasUpcomingWave
                    ? 1f - Mathf.Clamp01(seconds / Mathf.Max(0.01f, m_WaveManager.NextWaveCountdownWindow))
                    : 1f);
            }

            int centiseconds = Mathf.Clamp(Mathf.CeilToInt(seconds * 100f), 0, 99999);
            RefreshCountdown(centiseconds);
            return;
        }

        if (m_FillImage != null) m_FillImage.fillAmount = shouldShow ? m_WaveManager.NightProgress : 0f;
        RefreshIconPopStates();
    }

    void RefreshCampaignDay(int day) => m_CampaignDayLabel.text = $"Day {day}";

    void ConfigurePhaseTrack()
    {
        if (m_PhaseTrack == null) return;
        m_PhaseTrack.enabled = ShowsCycleClock;
        if (!ShowsCycleClock) return;

        var timing = m_Clock.Definition;
        var palette = m_Clock.Presentation;
        m_PhaseMaterial = new Material(m_PhaseTrack.material);
        m_PhaseMaterial.SetColor("_Day", palette.ClockDay);
        m_PhaseMaterial.SetColor("_Dusk", palette.ClockDusk);
        m_PhaseMaterial.SetColor("_Night", palette.ClockNight);
        m_PhaseMaterial.SetFloat("_DuskStart", timing.DayDuration / timing.TotalDuration);
        m_PhaseMaterial.SetFloat("_NightStart", (timing.DayDuration + timing.DuskDuration) / timing.TotalDuration);
        m_PhaseMaterial.SetFloat(ProgressProperty, m_Clock.CycleNormalizedProgress);
        m_PhaseTrack.material = m_PhaseMaterial;
        m_FillImage.enabled = false;
    }
    void RefreshCountdown(int centiseconds)
    {
        if (centiseconds == m_LastCentiseconds) return;
        m_LastCentiseconds = centiseconds;
        m_CountdownText.Clear();
        if (centiseconds >= 10000) AppendCountdownDigit(centiseconds / 10000);
        AppendCountdownDigit(centiseconds / 1000 % 10);
        AppendCountdownDigit(centiseconds / 100 % 10);
        m_CountdownText.Append('.');
        AppendCountdownDigit(centiseconds / 10 % 10);
        AppendCountdownDigit(centiseconds % 10);
        m_CountdownLabel.SetText(m_CountdownText);
    }

    void AppendCountdownDigit(int digit)
    {
        if (digit == 1)
            m_CountdownText.Append(TabularOne);
        else
            m_CountdownText.Append((char)('0' + digit));
    }

    void ConfigureFillImage()
    {
        if (m_FillImage == null)
        {
            return;
        }

        if (CompactStyle && m_FillImage.type == Image.Type.Sliced)
        {
            SetFillProgress(0f);
            return;
        }

        m_FillImage.type = Image.Type.Filled;
        m_FillImage.fillMethod = Image.FillMethod.Horizontal;
        m_FillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        m_FillImage.fillAmount = 0f;
    }

    void SetFillProgress(float progress)
    {
        if (m_FillImage == null) return;
        if (m_FillImage.type != Image.Type.Sliced)
        {
            m_FillImage.fillAmount = progress;
            return;
        }

        // Size the sliced sprite within its full-width parent so the moving end keeps its rounded cap.
        RectTransform fill = m_FillImage.rectTransform;
        Vector2 anchor = fill.anchorMax;
        anchor.x = progress;
        fill.anchorMax = anchor;
        m_FillImage.enabled = progress > 0.001f;
    }

    void RebuildWaveIcons()
    {
        ClearWaveIcons();
        if (CompactStyle)
        {
            m_LastWaveCount = m_WaveManager != null ? m_WaveManager.CurrentWaveCount : 0;
            if (MatchLoadBootstrap.IsLoading) SetRevealAmount(1);
            return;
        }

        if (MatchLoadBootstrap.IsLoading && m_WaveManager != null)
        {
            SetRevealAmount(m_WaveManager.IsNightWaveActive ? 1f : 0f);
            if (m_FillImage != null) m_FillImage.fillAmount = m_WaveManager.NightProgress;
        }

        if (MatchLoadBootstrap.IsLoading && m_WaveManager != null)
        {
            SetRevealAmount(m_WaveManager.IsNightWaveActive ? 1f : 0f);
            if (m_FillImage != null) m_FillImage.fillAmount = m_WaveManager.NightProgress;
        }

        if (m_WaveManager == null || m_WaveIconPrefab == null || m_IconRoot == null)
        {
            m_LastWaveCount = 0;
            return;
        }

        int waveCount = m_WaveManager.CurrentWaveCount;
        m_LastWaveCount = waveCount;
        float width = Mathf.Max(0f, m_IconRoot.rect.width - (m_IconHorizontalPadding * 2f));

        for (int i = 0; i < waveCount; i++)
        {
            WaveProgressIconUI icon = Instantiate(m_WaveIconPrefab, m_IconRoot);
            icon.Initialize(m_WaveIconSprite);

            RectTransform iconRect = icon.transform as RectTransform;
            if (iconRect != null)
            {
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);

                float normalizedPosition = m_WaveManager.GetWaveStartNormalized(i);
                float xPosition = m_IconHorizontalPadding + normalizedPosition * width;
                iconRect.anchoredPosition = new Vector2(xPosition, iconRect.anchoredPosition.y);
            }

            icon.SetPopped(i < m_WaveManager.StartedWaveCount, true);
            m_WaveIcons.Add(icon);
        }
    }

    void ClearWaveIcons()
    {
        foreach (var icon in m_WaveIcons)
        {
            if (icon != null)
            {
                Destroy(icon.gameObject);
            }
        }

        m_WaveIcons.Clear();
    }

    void HandleWaveStarted(int waveIndex)
    {
        if (waveIndex < 0 || waveIndex >= m_WaveIcons.Count)
        {
            return;
        }

        m_WaveIcons[waveIndex].SetPopped(true);
    }

    void RefreshIconPopStates()
    {
        if (m_WaveManager == null)
        {
            return;
        }

        for (int i = 0; i < m_WaveIcons.Count; i++)
        {
            if (m_WaveIcons[i] != null)
            {
                m_WaveIcons[i].SetPopped(i < m_WaveManager.StartedWaveCount);
            }
        }
    }

    void SetRevealAmount(float revealAmount)
    {
        m_RevealAmount = Mathf.Clamp01(revealAmount);

        if (m_RevealRoot != null)
        {
            Vector3 scale = m_RevealRoot.localScale;
            scale.x = CompactStyle ? 1 : m_RevealAmount;
            scale.y = 1f;
            scale.z = 1f;
            m_RevealRoot.localScale = scale;
        }

        if (m_CanvasGroup != null)
        {
            m_CanvasGroup.alpha = m_RevealAmount;
            m_CanvasGroup.blocksRaycasts = !CompactStyle && m_RevealAmount > 0.99f;
            m_CanvasGroup.interactable = !CompactStyle && m_RevealAmount > 0.99f;
        }
    }
}
