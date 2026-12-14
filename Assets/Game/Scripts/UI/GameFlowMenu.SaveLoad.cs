using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using RTS.SaveLoad;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GameFlowMenu
{
    static string s_LoadNotice;
    static bool s_QuitAfterSave;
    const string HoldMessage = "Saving game...";
    const string NoSaveMessage = "Chưa có bản lưu.";
    SaveSlotStorage m_Slots;
    SaveContentCatalog m_SaveContent;
    MatchCaptureService m_Capture;
    MatchReportService m_Reports;
    Button m_ContinueSave;
    [SerializeField] Button m_SaveManual, m_LoadManual, m_LoadDawn;
    [SerializeField] Text m_SaveStatus;
    [SerializeField] Button m_MainContinueButton;
    [SerializeField] TMPro.TMP_Text m_MainSaveStatus;
    bool m_SaveOperation, m_SceneChangeRequested;
    int m_DawnPending;
    Slots m_Available;

#if UNITY_EDITOR || SL89_VALIDATION
    internal static string ValidationSaveDirectory { get; set; }
    internal static bool ValidationSuppressAutosave { get; set; }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSaveMenu() { s_LoadNotice = null; s_QuitAfterSave = false; }

    struct Slots
    {
        public SaveReadResult Manual, Dawn;
        public string Error;
        public SaveReadResult Latest => Manual == null ? Dawn : Dawn == null ? Manual
            : DateTimeOffset.Parse(Manual.Snapshot.CapturedUtc) >= DateTimeOffset.Parse(Dawn.Snapshot.CapturedUtc) ? Manual : Dawn;
    }

    internal bool SaveOperationBlocksNavigation => KingdomLoading.Active || m_SaveOperation || m_SceneChangeRequested || MatchLoadBootstrap.IsLoading;

    internal void InitializeSaveMenu(MatchCaptureService capture, MatchReportService reports, SaveContentCatalog content)
    {
        m_Capture = capture;
        m_Reports = reports;
        m_SaveContent = content;
        reports.NightClosed += QueueDawnSave;
    }

    void Start()
    {
        bool main = gameObject.scene.name == "MainMenu" && m_MainPanel != null;
        if (!main && (m_Capture == null || m_PausePanel == null)) return;
        BindSaveButtons(main);
        try
        {
            if (main) m_SaveContent = Resources.Load<SaveContentCatalog>("ProceduralSaveCatalog");
            string directory = Path.Combine(Application.persistentDataPath, "Saves");
#if UNITY_EDITOR || SL89_VALIDATION
            directory = ValidationSaveDirectory ?? directory;
#endif
            m_Slots = new SaveSlotStorage(directory, new SaveCodec(m_SaveContent.BuildRuntimeCatalog()));
            Application.wantsToQuit += CanQuitWithSave;
            StartCoroutine(RefreshSlots());
        }
        catch (Exception error) { SetSaveStatus("Không thể mở kho lưu. " + error.Message); }
        RefreshSaveButtons();
    }

    void LateUpdate()
    {
        if (MatchLoadBootstrap.IsLoading) return;
        if (s_QuitAfterSave && !SaveOperationBlocksNavigation)
        {
            s_QuitAfterSave = false;
            Exit();
            return;
        }
        if ((m_SaveStatus == null && m_MainSaveStatus == null) || m_Slots == null) return;
        if (s_LoadNotice != null && (MatchLoadBootstrap.LastLoadSucceeded || MatchLoadBootstrap.LastRollbackSucceeded))
        {
            SetSaveStatus(MatchLoadBootstrap.LastRollbackSucceeded
                ? "Previous match restored. " + MatchLoadBootstrap.LastError
                : s_LoadNotice);
            s_LoadNotice = null;
        }
        if (!SaveOperationBlocksNavigation && m_DawnPending > 0)
        {
            int night = m_DawnPending;
            m_DawnPending = 0;
            if (m_Match?.IsMatchOver == false) StartCoroutine(WriteSlot(SaveSlot.Dawn, night));
        }
        RefreshSaveButtons();
    }

    void QueueDawnSave()
    {
#if UNITY_EDITOR || SL89_VALIDATION
        if (ValidationSuppressAutosave) return;
#endif
        int night = m_Reports.CompletedNight;
        if (night > m_Capture.LastAutosavedNight && night < m_Match.SurvivalNights) m_DawnPending = night;
    }

    bool CanQuitWithSave()
    {
        if (!SaveOperationBlocksNavigation) return true;
        s_QuitAfterSave = true;
        return false;
    }

    void OnDestroy()
    {
        if (m_Reports != null) m_Reports.NightClosed -= QueueDawnSave;
        Application.wantsToQuit -= CanQuitWithSave;
    }

    static SaveReadResult ReadSlot(SaveSlotStorage storage, SaveSlot slot)
        => storage.HasSlot(slot) ? storage.Read(slot) : null;

    static Slots ReadSlots(SaveSlotStorage storage)
    {
        var slots = new Slots();
        try { slots.Manual = ReadSlot(storage, SaveSlot.Manual); }
        catch (Exception error) { slots.Error = "Bản lưu thủ công: " + error.Message; }
        try { slots.Dawn = ReadSlot(storage, SaveSlot.Dawn); }
        catch (Exception error) { slots.Error = (slots.Error == null ? "" : slots.Error + "\n") + "Bản lưu bình minh: " + error.Message; }
        return slots;
    }

    IEnumerator RefreshSlots()
    {
        m_SaveOperation = true;
        var storage = m_Slots;
        var read = Task.Run(() => ReadSlots(storage));
        while (!read.IsCompleted) yield return null;
        if (read.IsFaulted) SetSaveStatus(read.Exception.GetBaseException().Message);
        else
        {
            m_Available = read.Result;
            if (m_Available.Error != null) SetSaveStatus(m_Available.Error);
            else if (m_SaveStatus && m_Available.Latest == null) SetSaveStatus("No saved games yet.");
            else if (m_SaveStatus && string.IsNullOrEmpty(m_SaveStatus.text))
            {
                string manual = m_Available.Manual == null ? "-" : "Day " + m_Available.Manual.Snapshot.Clock.Day;
                string dawn = m_Available.Dawn == null ? "-" : "Day " + m_Available.Dawn.Snapshot.Clock.Day;
                SetSaveStatus($"Manual  {manual}   |   Autosave  {dawn}");
            }
            else if (m_ContinueSave != null) SetSaveStatus(m_Available.Latest == null ? NoSaveMessage : "Có bản lưu ngày " + m_Available.Latest.Snapshot.Clock.Day + ".");
        }
        m_SaveOperation = false;
        RefreshSaveButtons();
    }

    IEnumerator WriteSlot(SaveSlot slot, int dawn)
    {
        m_SaveOperation = true;
        SetSaveStatus(dawn == 0 ? HoldMessage : "Saving at dawn...");
        var previous = slot == SaveSlot.Manual ? m_Available.Manual : m_Available.Dawn;
        long generation = (previous?.Snapshot.Generation ?? 0) + 1;
        if (!m_Capture.RequestCapture(generation))
        {
            m_SaveOperation = false;
            SetSaveStatus("Cannot save this match yet.");
            yield break;
        }
        while (m_Capture.IsPending || m_Capture.IsCapturing) yield return null;
        var snapshot = m_Capture.LastSnapshot;
        if (snapshot == null)
        {
            m_SaveOperation = false;
            SetSaveStatus("Could not capture the match. " + m_Capture.LastError);
            yield break;
        }
        if (dawn > 0) snapshot.Reports.LastAutosavedNight = dawn;
        var storage = m_Slots;
        var write = Task.Run(() => storage.Write(slot, snapshot));
        while (!write.IsCompleted) yield return null;
        if (write.IsFaulted) SetSaveStatus("Save failed. " + write.Exception.GetBaseException().Message);
        else
        {
            if (dawn > 0) m_Capture.LastAutosavedNight = dawn;
            SetSaveStatus(dawn == 0 ? "Game saved." : "Dawn save complete. Day " + snapshot.Clock.Day + ".");
        }
        yield return RefreshSlots();
    }

    IEnumerator LoadSlot(SaveSlot? slot)
    {
        m_SaveOperation = true;
        if (m_Capture == null) KingdomLoading.Show();
        SetSaveStatus(m_Capture == null ? "Đang đọc bản lưu…" : "Loading game...");
        var storage = m_Slots;
        var read = Task.Run(() => ReadSlots(storage));
        while (!read.IsCompleted) yield return null;
        try
        {
            m_Available = read.GetAwaiter().GetResult();
            var result = slot == SaveSlot.Manual ? m_Available.Manual : slot == SaveSlot.Dawn ? m_Available.Dawn : m_Available.Latest;
            if (result == null) throw new InvalidOperationException(m_Available.Error ?? NoSaveMessage);
            var snapshot = result.Snapshot;
            string when = DateTimeOffset.Parse(snapshot.CapturedUtc).ToLocalTime().ToString("dd/MM/yyyy HH:mm");
            if (m_Capture == null) MatchLoadBootstrap.LoadFromMenu(snapshot, m_SaveContent);
            else if (!m_Capture.RequestLoad(snapshot)) throw new InvalidOperationException(m_Capture.LastError ?? "Cannot load this match yet.");
            s_LoadNotice = result.UsedBackup ? "Backup loaded at " + when + "." : "Game loaded at " + when + ".";
        }
        catch (Exception error)
        {
            m_SaveOperation = false;
            if (m_Capture == null) KingdomLoading.Cancel();
            SetSaveStatus((m_Capture == null ? "Tải thất bại. " : "Load failed. ") + error.Message);
            yield break;
        }
        if (m_Capture == null) yield break;
        while (m_Capture.IsPending || m_Capture.IsCapturing || MatchLoadBootstrap.IsLoading) yield return null;
        m_SaveOperation = false;
        s_LoadNotice = null;
        SetSaveStatus("Load failed. " + m_Capture.LastError);
    }

    void SetSaveStatus(string value)
    {
        if (m_SaveStatus != null) m_SaveStatus.text = value;
        if (m_MainSaveStatus != null) m_MainSaveStatus.text = value;
    }

    void RefreshSaveButtons()
    {
        if (m_SaveStatus == null && m_MainSaveStatus == null) return;
        bool available = m_Slots != null && !SaveOperationBlocksNavigation
            && (m_Capture == null || !m_Capture.IsCapturing && !m_Capture.IsPending && m_Match?.IsMatchOver == false);
        if (m_ContinueSave != null) m_ContinueSave.interactable = available && m_Available.Latest != null;
        SetAvailable(m_SaveManual, available);
        SetAvailable(m_LoadManual, available && m_Available.Manual != null);
        SetAvailable(m_LoadDawn, available && m_Available.Dawn != null);
    }

    static void SetAvailable(Button button, bool available)
    {
        if (!button || button.interactable == available) return;
        button.interactable = available;
        if (button.TryGetComponent<CanvasGroup>(out var group)) group.alpha = available ? 1f : .48f;
    }

    void BindSaveButtons(bool main)
    {
        if (main)
        {
            m_ContinueSave = m_MainContinueButton;
            if (m_ContinueSave) m_ContinueSave.onClick.AddListener(() => BeginLoad(null));
            return;
        }
        m_SaveManual.onClick.AddListener(() =>
        {
            if (!SaveOperationBlocksNavigation && m_Slots != null) StartCoroutine(WriteSlot(SaveSlot.Manual, 0));
        });
        m_LoadManual.onClick.AddListener(() => BeginLoad(SaveSlot.Manual));
        m_LoadDawn.onClick.AddListener(() => BeginLoad(SaveSlot.Dawn));
    }

    void BeginLoad(SaveSlot? slot)
    {
        if (!SaveOperationBlocksNavigation && m_Slots != null) StartCoroutine(LoadSlot(slot));
    }
}
