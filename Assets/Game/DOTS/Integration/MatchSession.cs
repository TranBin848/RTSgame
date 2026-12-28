using System;
using RTS.DOTS;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MatchSession : MonoBehaviour
{
    [SerializeField, Min(1)] int m_SurvivalNights = 5;
    [SerializeField] GameFlowMenu m_Menu;
    [SerializeField] GameObject m_ResultPanel;
    [SerializeField] Text m_ResultLabel;
    [SerializeField] Text m_ObjectiveLabel;
    [SerializeField] Button m_ReplayButton;
    [SerializeField] Button m_MenuButton;
    GameplaySimulationSystem m_Gameplay;
    DayNightCycleManager m_Day;
    GameManager m_Game;
    EnemyWaveManager m_Waves;
    bool m_ResultShown;
    RectTransform m_DefeatTitle;
    Vector2 m_TitleOrigin;
    float m_DefeatTime;
    internal GameFlowMenu Menu => m_Menu;
    public void ShowLoadedPause(CameraController camera) { m_Menu.PauseLoaded(camera); }
    internal void InitializeBestiary(EnemyWaveManager waves)
    {
        m_Waves = waves;
        m_Menu.InitializeBestiary(waves);
    }
    internal void InitializeSaveMenu(MatchCaptureService capture, MatchReportService reports, SaveContentCatalog content, CameraController camera)
        => m_Menu.InitializeSaveMenu(capture, reports, content, camera);
    internal MatchPauseState CapturePauseState(CameraController camera) => m_Menu.CapturePauseState(camera);
    internal void RestorePauseState(CameraController camera, MatchPauseState pause) => m_Menu.RestorePauseState(camera, pause);
    MatchReportService m_Reports;
    Text m_ResultStatistics;
    public string ResultStatisticsText => m_ResultStatistics != null ? m_ResultStatistics.text : "";

    public void InitializeReports(MatchReportService reports)
    {
        if (reports == null) throw new ArgumentNullException(nameof(reports));
        if (m_Reports != null) { if (m_Reports != reports) throw new InvalidOperationException("Result reports belong to another match."); return; }
        m_Reports = reports;
        m_ResultPanel.GetComponentInParent<Canvas>().sortingOrder = 4000;
        m_ResultPanel.GetComponent<Image>().color = new Color(.02f, .04f, .07f, 1);
        var go = new GameObject("Result statistics", typeof(RectTransform)); go.transform.SetParent(m_ResultPanel.transform, false);
        m_ResultStatistics = go.AddComponent<Text>(); m_ResultStatistics.font = m_ResultLabel.font; m_ResultStatistics.fontSize = 25;
        m_ResultStatistics.color = Color.white; m_ResultStatistics.raycastTarget = false; m_ResultStatistics.alignment = TextAnchor.MiddleCenter;
        var rect = m_ResultStatistics.rectTransform; rect.sizeDelta = new Vector2(1050, 330); rect.anchoredPosition = new Vector2(0, 25);
        m_ResultLabel.rectTransform.anchoredPosition = new Vector2(0, 280);
        m_ReplayButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -220);
        m_MenuButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -310);
    }

    public void Initialize(GameplaySimulationSystem gameplay, DayNightCycleManager day, GameManager game, bool showObjective = true)
    {
        if (gameplay == null || day == null || game == null || m_Menu == null || m_ResultPanel == null
            || m_ResultLabel == null || (showObjective && m_ObjectiveLabel == null) || m_ReplayButton == null || m_MenuButton == null)
            throw new InvalidOperationException("Match session requires its gameplay, clock, menu and result UI references.");
        if (m_Gameplay != null)
        {
            if (m_Gameplay != gameplay || m_Day != day || m_Game != game)
                throw new InvalidOperationException("Match session is already initialized with different dependencies.");
            return;
        }
        gameplay.ConfigureMatch(m_SurvivalNights);
        m_Gameplay = gameplay; m_Day = day; m_Game = game;
        m_Menu.InitializeMatch(gameplay);
        day.InitializeMatch(gameplay);
        m_ResultPanel.SetActive(false);
        m_ReplayButton.onClick.AddListener(m_Menu.Play);
        MenuPlate.Style(m_ReplayButton, true);
        MenuPlate.Style(m_MenuButton);
        m_MenuButton.onClick.AddListener(m_Menu.ReturnToMenu);
        if (m_ObjectiveLabel != null)
        {
            m_ObjectiveLabel.text = gameplay.ConquestResearch.Enabled
                ? "OBJECTIVE: Destroy all enemy outposts"
                : $"OBJECTIVE: Protect your Town Hall for {m_SurvivalNights} nights";
            m_ObjectiveLabel.gameObject.SetActive(showObjective);
        }
    }

    void LateUpdate()
    {
        if (m_DefeatTitle != null)
        {
            float phase = (Time.unscaledTime - m_DefeatTime) * 2.8f;
            m_DefeatTitle.localRotation = Quaternion.Euler(0, 0, 2.5f * Mathf.Sin(phase));
            m_DefeatTitle.anchoredPosition = m_TitleOrigin + Vector2.up * (3f * Mathf.Sin(phase * 2));
            return;
        }
        if (m_Gameplay == null || !ProceduralMapRuntime.IsReady || ProceduralMapRuntime.IsCompositionBlocked || m_ResultShown) return;
        var outcome = m_Gameplay.EvaluateMatch(m_Day.CurrentDay);
        if (outcome == MatchOutcome.Running) return;
        CrownAudio.EndMatch(outcome == MatchOutcome.Victory, m_Gameplay.OutpostCount > 0);
        m_ResultShown = true;
        m_Game.CancelBuildProcess();
        m_Menu.ClosePausePanels();
        m_Reports?.Freeze();
        if (outcome == MatchOutcome.Defeat)
            ShowDefeat(m_Reports?.CompletedNight ?? Mathf.Max(0, m_Day.CurrentDay - 1));
        else
        {
            string phase = m_Day.CurrentPhase switch
            {
                DayNightPhase.Night => "Night",
                DayNightPhase.Dusk => "Dusk on day",
                _ => "Day"
            };
            string goal = m_Gameplay.OutpostCount > 0
                ? $"{phase} {m_Day.CurrentDay}   ·   All {m_Gameplay.OutpostCount} outposts destroyed"
                : $"Survived {m_SurvivalNights} nights!";
            m_ResultLabel.text = $"<color=#FFD27A><size=64>VICTORY</size></color>\n<size=30>{goal}</size>";
            if (m_Reports != null)
            {
                var progress = m_Gameplay.ConquestResearch;
                string skills = progress.Enabled ? $"   ·   Skills {progress.Completed}/{m_Gameplay.TechnologyCount}" : "";
                m_ResultStatistics.text = $"<color=#FFD27A><size=30>MATCH TOTAL{skills}</size></color>\n"
                    + MatchReportText.Format(m_Reports.Total, includeResearch: !progress.Enabled);
                if (m_Waves && m_Waves.Campaign) m_ResultStatistics.text += "\n<size=19>" + m_Waves.CampaignResult() + "</size>";
            }
        }
        m_ResultPanel.SetActive(true);
        Time.timeScale = 0;
    }

    void ShowDefeat(int nights)
    {
        m_ReplayButton.gameObject.SetActive(false);
        m_MenuButton.gameObject.SetActive(false);
        m_ResultLabel.gameObject.SetActive(false);
        if (m_ResultStatistics != null) m_ResultStatistics.gameObject.SetActive(false);
        m_ResultPanel.GetComponent<Image>().color = new Color(.02f, .04f, .07f, .74f);
        var dialog = Instantiate(Resources.Load<MatchDialogView>("UI/DefeatPanel"), m_ResultPanel.transform);
        dialog.Hint.text = $"You survived {nights} {(nights == 1 ? "night" : "nights")}.";
        if (m_Waves && m_Waves.Campaign) dialog.Hint.text += "\n" + m_Waves.CampaignResult();
        dialog.Footer.onClick.AddListener(m_Menu.ReturnToMenu);
        m_DefeatTitle = dialog.Heading.rectTransform;
        m_TitleOrigin = m_DefeatTitle.anchoredPosition;
        m_DefeatTime = Time.unscaledTime;
    }
}
