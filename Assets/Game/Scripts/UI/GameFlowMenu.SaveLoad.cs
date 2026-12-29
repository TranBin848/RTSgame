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
    const string NoSaveMessage = "No saved games yet.";
    static int s_Profile;
    static string s_RunDirectory;
    readonly Slots[] m_Profiles = new Slots[3];
    readonly string[] m_ProfilePaths = new string[3];
    string m_SaveRoot;
    SaveCodec m_Codec;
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
    static void ResetSaveMenu() { s_LoadNotice = null; s_QuitAfterSave = false; s_Profile = 0; s_RunDirectory = null; }

    struct Slots
    {
        public SaveReadResult Manual, Dawn;
        public string Error;
        public SaveReadResult Latest => Manual == null ? Dawn : Dawn == null ? Manual
            : DateTimeOffset.Parse(Manual.Snapshot.CapturedUtc) >= DateTimeOffset.Parse(Dawn.Snapshot.CapturedUtc) ? Manual : Dawn;
    }

    internal bool SaveOperationBlocksNavigation => KingdomLoading.Active || m_SaveOperation || m_SceneChangeRequested
        || MatchLoadBootstrap.IsLoading || RivalArrivalActive;

    internal void InitializeSaveMenu(MatchCaptureService capture, MatchReportService reports, SaveContentCatalog content, CameraController camera)
    {
        m_ReportCamera = camera;
        reports.NightClosed += ShowNight;
        m_Capture = capture;
        m_Reports = reports;
        m_SaveContent = content;
        reports.NightClosed += QueueDawnSave;
    }

    void Start()
    {
        bool main = gameObject.scene.name == "MainMenu" && m_MainPanel != null;
        if (m_SettingsFrame)
        {
            StartGraphics();
            if (PlayerPrefs.HasKey("Video.VSync")) QualitySettings.vSyncCount = PlayerPrefs.GetInt("Video.VSync");
        }
        if (!main && (m_Capture == null || m_PausePanel == null)) return;
        BindSaveButtons(main);
        try
        {
            if (main) m_SaveContent = Resources.Load<SaveContentCatalog>("ProceduralSaveCatalog");
            string directory = Path.Combine(Application.persistentDataPath, "Saves");
#if UNITY_EDITOR || SL89_VALIDATION
            directory = ValidationSaveDirectory ?? directory;
#endif
            m_SaveRoot = directory;
            m_Codec = new SaveCodec(m_SaveContent.BuildRuntimeCatalog());
            m_Slots = new SaveSlotStorage(main ? directory : s_RunDirectory ?? CurrentPath(ProfilePath(s_Profile)), m_Codec);
            Application.wantsToQuit += CanQuitWithSave;
            StartCoroutine(main ? ScanProfiles() : RefreshSlots());
        }
        catch (Exception error) { Debug.LogException(error); SetSaveStatus("Save storage unavailable."); }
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
                ? "Load failed. Previous match restored."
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
        if (night > m_Capture.LastAutosavedNight && (m_Match.OutpostCount > 0 || night < m_Match.SurvivalNights)) m_DawnPending = night;
    }

    bool CanQuitWithSave()
    {
        if (!SaveOperationBlocksNavigation) return true;
        s_QuitAfterSave = true;
        return false;
    }

    void OnDestroy()
    {
        m_Bestiary?.Dispose();
        if (m_Reports != null)
        {
            m_Reports.NightClosed -= ShowNight;
            m_Reports.NightClosed -= QueueDawnSave;
        }
        Application.wantsToQuit -= CanQuitWithSave;
    }

    // Slot one keeps the original save location. A replacement becomes visible
    // only once the new campaign has committed its first save.
    string ProfilePath(int index) => index == 0 ? m_SaveRoot : Path.Combine(m_SaveRoot, $"Slot{index + 1}");

    static string CurrentPath(string root)
    {
        string latest = root;
        if (!Directory.Exists(root)) return root;
        foreach (string run in Directory.EnumerateDirectories(root, "Run-*"))
        {
            if (latest != root && string.CompareOrdinal(run, latest) <= 0) continue;
            if (File.Exists(Path.Combine(run, "manual.json")) || File.Exists(Path.Combine(run, "dawn.json"))
                || File.Exists(Path.Combine(run, "manual.json.bak")) || File.Exists(Path.Combine(run, "dawn.json.bak")))
                latest = run;
        }
        return latest;
    }

    IEnumerator ScanProfiles()
    {
        m_SaveOperation = true;
        var scan = RunSaveOperation(() =>
        {
            for (int i = 0; i < m_Profiles.Length; i++)
            {
                m_ProfilePaths[i] = CurrentPath(ProfilePath(i));
                m_Profiles[i] = ReadSlots(new SaveSlotStorage(m_ProfilePaths[i], m_Codec));
            }
            return true;
        });
        while (!scan.IsCompleted) yield return null;
        if (scan.IsFaulted)
        {
            Debug.LogException(scan.Exception);
            SetSaveStatus("Save storage unavailable.");
            m_Slots = null;
        }
        else SetSaveStatus(Array.Exists(m_Profiles, p => p.Latest != null) ? "" : NoSaveMessage);
        m_SaveOperation = false;
        RefreshSaveButtons();
    }

    void EnterSlot(int index, bool newGame)
    {
        if (SaveOperationBlocksNavigation) return;
        DismissDialog();
        s_Profile = index;
        s_RunDirectory = m_ProfilePaths[index];
        m_Available = m_Profiles[index];
        if (newGame && (m_Available.Latest != null || m_Available.Error != null))
            s_RunDirectory = Path.Combine(ProfilePath(index), $"Run-{DateTime.UtcNow.Ticks:D19}");
        m_Slots = new SaveSlotStorage(s_RunDirectory, m_Codec);
        if (newGame) StartSelectedGame();
        else BeginLoad(null);
    }

    static SaveReadResult ReadSlot(SaveSlotStorage storage, SaveSlot slot)
        => storage.HasSlot(slot) ? storage.Read(slot) : null;

    static Slots ReadSlots(SaveSlotStorage storage)
    {
        var slots = new Slots();
        try { slots.Manual = ReadSlot(storage, SaveSlot.Manual); }
        catch (Exception error) { slots.Error = "Manual: " + error.Message; }
        try { slots.Dawn = ReadSlot(storage, SaveSlot.Dawn); }
        catch (Exception error) { slots.Error = (slots.Error == null ? "" : slots.Error + "\n") + "Autosave: " + error.Message; }
        return slots;
    }

    static Task<T> RunSaveOperation<T>(Func<T> operation)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try { return Task.FromResult(operation()); }
        catch (Exception error) { return Task.FromException<T>(error); }
#else
        return Task.Run(operation);
#endif
    }

    IEnumerator RefreshSlots()
    {
        m_SaveOperation = true;
        var storage = m_Slots;
        var read = RunSaveOperation(() => ReadSlots(storage));
        while (!read.IsCompleted) yield return null;
        if (read.IsFaulted) SetSaveStatus("Could not read saves.");
        else
        {
            m_Available = read.Result;
            if (m_Available.Error != null)
            {
                Debug.LogWarning(m_Available.Error);
                SetSaveStatus("Some saves are unavailable.");
            }
            else if (m_SaveStatus && m_Available.Latest == null) SetSaveStatus("No saved games yet.");
            else if (m_SaveStatus && string.IsNullOrEmpty(m_SaveStatus.text))
            {
                string manual = m_Available.Manual == null ? "-" : "Day " + m_Available.Manual.Snapshot.Clock.Day;
                string dawn = m_Available.Dawn == null ? "-" : "Day " + m_Available.Dawn.Snapshot.Clock.Day;
                SetSaveStatus($"Manual  {manual}   |   Autosave  {dawn}");
            }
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
            if (dawn == 0) CrownAudio.Play("Deny");
            yield break;
        }
        while (m_Capture.IsPending || m_Capture.IsCapturing) yield return null;
        var snapshot = m_Capture.LastSnapshot;
        if (snapshot == null)
        {
            m_SaveOperation = false;
            SetSaveStatus("Could not capture the match.");
            if (dawn == 0) CrownAudio.Play("Deny");
            yield break;
        }
        if (dawn > 0) snapshot.Reports.LastAutosavedNight = dawn;
        var storage = m_Slots;
        yield return null;
        var write = RunSaveOperation(() =>
        {
            storage.Write(slot, snapshot);
            return true;
        });
        while (!write.IsCompleted) yield return null;
        if (write.IsFaulted)
        {
            if (dawn == 0) CrownAudio.Play("Deny");
            Debug.LogException(write.Exception);
            SetSaveStatus("Save failed.");
        }
        else
        {
            if (dawn > 0) m_Capture.LastAutosavedNight = dawn;
            SetSaveStatus(dawn == 0 ? "Game saved." : "Dawn save complete. Day " + snapshot.Clock.Day + ".");
            if (dawn == 0) CrownAudio.Play("Paper");
        }
        yield return RefreshSlots();
    }

    IEnumerator LoadSlot(SaveSlot? slot)
    {
        m_SaveOperation = true;
        if (m_Capture == null) KingdomLoading.Show();
        SetSaveStatus("Loading game...");
        var storage = m_Slots;
        var read = RunSaveOperation(() => ReadSlots(storage));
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
            Debug.LogWarning(error.Message);
            SetSaveStatus("Could not load this save.");
            yield break;
        }
        if (m_Capture == null) yield break;
        while (m_Capture.IsPending || m_Capture.IsCapturing || MatchLoadBootstrap.IsLoading) yield return null;
        m_SaveOperation = false;
        s_LoadNotice = null;
        SetSaveStatus("Could not load this save.");
    }

    void SetSaveStatus(string value)
    {
        if (m_SaveStatus != null) m_SaveStatus.text = $"Slot {s_Profile + 1}   |   {value}";
        if (m_MainSaveStatus != null) m_MainSaveStatus.text = value;
    }

    void RefreshSaveButtons()
    {
        if (m_SaveStatus == null && m_MainSaveStatus == null) return;
        bool available = m_Slots != null && !SaveOperationBlocksNavigation
            && (m_Capture == null || !m_Capture.IsCapturing && !m_Capture.IsPending && m_Match?.IsMatchOver == false);
        if (m_ContinueSave != null) m_ContinueSave.interactable = available && Array.Exists(m_Profiles, profile => profile.Latest != null);
        SetAvailable(m_SaveManual, available);
        SetAvailable(m_LoadManual, available && m_Available.Manual != null);
        SetAvailable(m_LoadDawn, available && m_Available.Dawn != null);
    }

    static void SetAvailable(Button button, bool available)
    {
        if (!button) return;
        if (button.interactable != available) button.interactable = available;
        // MenuPlate already supplies a disabled tint. Keep the lettering legible.
        if (button.TryGetComponent<CanvasGroup>(out var group))
        {
            float alpha = available || button.targetGraphic is Image ? 1f : .48f;
            if (group.alpha != alpha) group.alpha = alpha;
        }
    }

    void BindSaveButtons(bool main)
    {
        if (main)
        {
            m_ContinueSave = m_MainContinueButton;
            if (m_ContinueSave) m_ContinueSave.onClick.AddListener(() => PickSlot(false));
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
