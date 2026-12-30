using UnityEngine;
using UnityEngine.UI;
using RTS.SaveLoad;

public sealed partial class GameFlowMenu
{
    [SerializeField] MatchDialogView m_SlotPicker, m_ReplaceSlot;
    GameObject m_Dialog;
    CameraController m_ReportCamera;
    MatchPauseState m_BeforeReport;
    bool m_ShowingNight;
    static readonly Color Gold = new Color32(255, 211, 128, 255);
    static readonly Color Ivory = new Color32(255, 240, 209, 255);
    static readonly Color Ink = new Color32(11, 23, 33, 255);

    MatchDialogView Dialog(MatchDialogView view, string heading, string hint)
    {
        DismissDialog();
        m_Dialog = view.gameObject;
        m_Dialog.SetActive(true);
        view.Heading.text = heading;
        view.Hint.text = hint;
        FitDialog();
        return view;
    }

    void FitDialog()
    {
        var area = ((RectTransform)m_Dialog.transform).rect;
        m_Dialog.transform.GetChild(0).localScale = Vector3.one * Mathf.Min(1, area.width / 680, area.height / 552);
    }

    void DismissDialog()
    {
        if (!m_Dialog) return;
        m_Dialog.SetActive(false);
        var view = m_Dialog.GetComponent<MatchDialogView>();
        if (view == m_SlotPicker || view == m_ReplaceSlot)
        {
            foreach (var row in view.Choices)
            {
                row.onClick.RemoveAllListeners();
                row.gameObject.SetActive(true);
            }
            view.Footer.onClick.RemoveAllListeners();
        }
        else Destroy(m_Dialog);
        m_Dialog = null;
    }

    void PickSlot(bool newGame)
    {
        if (SaveOperationBlocksNavigation || m_Dialog || m_Slots == null) return;
        var panel = Dialog(m_SlotPicker, newGame ? "New Game" : "Continue", newGame ? "Choose a save slot" : "Choose a kingdom to resume");
        for (int i = 0; i < m_Profiles.Length; i++)
        {
            int index = i;
            var profile = m_Profiles[i];
            var latest = profile.Latest;
            string info = latest == null ? (profile.Error == null ? "Empty" : "Unavailable")
                : $"Day {latest.Snapshot.Clock.Day}    Seed {latest.Snapshot.Map.Seed}    {(latest == profile.Manual ? "Manual" : "Autosave")}";
            var row = panel.Choices[i];
            row.GetComponentInChildren<Text>().text = $"Slot {i + 1}     {info}";
            row.onClick.AddListener(() => SelectProfile(index, newGame));
            row.interactable = newGame || latest != null;
            if (!row.interactable) row.GetComponentInChildren<Text>().color = Ink;
        }
        panel.Footer.onClick.AddListener(DismissDialog);
    }

    void SelectProfile(int index, bool newGame)
    {
        if (SaveOperationBlocksNavigation) return;
        var profile = m_Profiles[index];
        var latest = profile.Latest;
        if (!newGame)
        {
            if (latest != null) EnterSlot(index, false);
            return;
        }
        if (latest == null)
        {
            if (profile.Error != null) ConfirmReplacement(index, false);
            else AskTutorial(index);
            return;
        }

        var save = latest.Snapshot;
        var panel = Dialog(m_SlotPicker, $"Slot {index + 1}",
            $"Day {save.Clock.Day}    Seed {save.Map.Seed}    {(latest == profile.Manual ? "Manual" : "Autosave")}");
        var resume = panel.Choices[0];
        var replace = panel.Choices[1];
        resume.interactable = replace.interactable = true;
        resume.GetComponentInChildren<Text>().text = "Continue this kingdom";
        replace.GetComponentInChildren<Text>().text = "Start a new kingdom";
        panel.Choices[2].gameObject.SetActive(false);
        resume.onClick.AddListener(() => EnterSlot(index, false));
        replace.onClick.AddListener(() => ConfirmReplacement(index, true));
        panel.Footer.onClick.AddListener(() => { DismissDialog(); PickSlot(true); });
    }

    void ConfirmReplacement(int index, bool readable)
    {
        var panel = Dialog(m_ReplaceSlot, $"Replace slot {index + 1}?", readable
            ? "The first save will replace this kingdom in the slot."
            : "Cannot read this save. Go back to keep your kingdom.");
        panel.Choices[0].onClick.AddListener(() => AskTutorial(index));
        panel.Footer.onClick.AddListener(() =>
        {
            DismissDialog();
            if (readable) SelectProfile(index, true);
            else PickSlot(true);
        });
    }

    const string GuidePrompt = "Game.AskTutorial";
    internal static bool GuideRequested;

    void AskTutorial(int index)
    {
        void StartRun(bool guide)
        {
            GuideRequested = guide;
            EnterSlot(index, true);
            if (!m_SceneChangeRequested) GuideRequested = false;
        }
        if (PlayerPrefs.GetInt(GuidePrompt, 1) == 0) { StartRun(false); return; }
        var panel = Dialog(m_SlotPicker, "Your first day", "Learn to gather, build and defend your town.");
        string[] labels = { "Start tutorial", "Skip tutorial", "Skip and don't ask again" };
        for (int i = 0; i < labels.Length; i++)
        {
            var row = panel.Choices[i];
            row.interactable = true;
            row.GetComponentInChildren<Text>().text = labels[i];
        }
        panel.Choices[0].onClick.AddListener(() => StartRun(true));
        panel.Choices[1].onClick.AddListener(() => StartRun(false));
        panel.Choices[2].onClick.AddListener(() =>
        {
            PlayerPrefs.SetInt(GuidePrompt, 0);
            PlayerPrefs.Save();
            StartRun(false);
        });
        panel.Footer.onClick.AddListener(() => { DismissDialog(); PickSlot(true); });
    }

    void ShowNight()
    {
        if (m_ShowingNight || m_Match.IsMatchOver || (m_Match.OutpostCount == 0 && m_Reports.CompletedNight >= m_Match.SurvivalNights)) return;
        if (m_ResearchTree != null) m_ResearchTree.Close();
        m_BeforeReport = CapturePauseState(m_ReportCamera);
        m_ShowingNight = true;
        m_ReportCamera.LockCamera = true;
        Time.timeScale = 0;
        m_Match.World.GetExistingSystemManaged<RTS.DOTS.SwarmSimulationSystem>().Paused = true;
        var report = Instantiate(Resources.Load<MatchDialogView>("UI/NightReport"), transform);
        var panel = Dialog(report, $"Night {m_Reports.CompletedNight} survived", "Since the previous dawn");
        var stats = m_Reports.LatestNight.Statistics;
        panel.Totals[0].text = stats.EnemiesKilled.ToString();
        panel.Totals[1].text = (stats.UnitsLost - stats.WorkersLost).ToString();
        panel.Totals[2].text = stats.WorkersLost.ToString();
        panel.Totals[3].text = stats.TownHallDamage.ToString("0.##");
        panel.Totals[4].text = stats.ResearchCompleted.ToString();
        panel.Footer.onClick.AddListener(() =>
        {
            if (!m_ShowingNight || m_Match.IsMatchOver) return;
            m_ShowingNight = false;
            DismissDialog();
            RestorePauseState(m_ReportCamera, m_BeforeReport);
        });
    }
}
