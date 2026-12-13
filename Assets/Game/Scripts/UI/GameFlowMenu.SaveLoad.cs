using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using RTS.SaveLoad;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed partial class GameFlowMenu
{
    static string s_LoadNotice;
    static bool s_QuitAfterSave;
    const string HoldMessage = "Đang xử lý bản lưu…";
    const string NoSaveMessage = "Chưa có bản lưu.";
    SaveSlotStorage m_Slots;
    SaveContentCatalog m_SaveContent;
    MatchCaptureService m_Capture;
    MatchReportService m_Reports;
    Button m_ContinueSave, m_SaveManual, m_LoadManual, m_LoadDawn;
    Text m_SaveStatus;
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
        var container = main ? m_MainPanel : m_PausePanel;
        BuildSaveButtons(container.transform, main);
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
                ? "Tải thất bại. Trận trước đã được khôi phục. " + MatchLoadBootstrap.LastError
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
            else if (m_ContinueSave != null) SetSaveStatus(m_Available.Latest == null ? NoSaveMessage : "Có bản lưu ngày " + m_Available.Latest.Snapshot.Clock.Day + ".");
        }
        m_SaveOperation = false;
        RefreshSaveButtons();
    }

    IEnumerator WriteSlot(SaveSlot slot, int dawn)
    {
        m_SaveOperation = true;
        SetSaveStatus(dawn == 0 ? HoldMessage : "Đang lưu bình minh…");
        var previous = slot == SaveSlot.Manual ? m_Available.Manual : m_Available.Dawn;
        long generation = (previous?.Snapshot.Generation ?? 0) + 1;
        if (!m_Capture.RequestCapture(generation))
        {
            m_SaveOperation = false;
            SetSaveStatus("Trận hiện chưa thể lưu.");
            yield break;
        }
        while (m_Capture.IsPending || m_Capture.IsCapturing) yield return null;
        var snapshot = m_Capture.LastSnapshot;
        if (snapshot == null)
        {
            m_SaveOperation = false;
            SetSaveStatus("Không thể chụp trận. " + m_Capture.LastError);
            yield break;
        }
        if (dawn > 0) snapshot.Reports.LastAutosavedNight = dawn;
        var storage = m_Slots;
        var write = Task.Run(() => storage.Write(slot, snapshot));
        while (!write.IsCompleted) yield return null;
        if (write.IsFaulted) SetSaveStatus("Lưu thất bại. " + write.Exception.GetBaseException().Message);
        else
        {
            if (dawn > 0) m_Capture.LastAutosavedNight = dawn;
            SetSaveStatus(dawn == 0 ? "Đã lưu trận." : "Đã lưu bình minh ngày " + snapshot.Clock.Day + ".");
        }
        yield return RefreshSlots();
    }

    IEnumerator LoadSlot(SaveSlot? slot)
    {
        m_SaveOperation = true;
        if (m_Capture == null) KingdomLoading.Show();
        SetSaveStatus("Đang đọc bản lưu…");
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
            else if (!m_Capture.RequestLoad(snapshot)) throw new InvalidOperationException(m_Capture.LastError ?? "Trận hiện chưa thể tải.");
            s_LoadNotice = result.UsedBackup ? "Đã tải bản dự phòng lúc " + when + "." : "Đã tải bản lưu lúc " + when + ".";
        }
        catch (Exception error)
        {
            m_SaveOperation = false;
            if (m_Capture == null) KingdomLoading.Cancel();
            SetSaveStatus("Tải thất bại. " + error.Message);
            yield break;
        }
        if (m_Capture == null) yield break;
        while (m_Capture.IsPending || m_Capture.IsCapturing || MatchLoadBootstrap.IsLoading) yield return null;
        m_SaveOperation = false;
        s_LoadNotice = null;
        SetSaveStatus("Tải thất bại. " + m_Capture.LastError);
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
        if (m_SaveManual != null) m_SaveManual.interactable = available;
        if (m_LoadManual != null) m_LoadManual.interactable = available && m_Available.Manual != null;
        if (m_LoadDawn != null) m_LoadDawn.interactable = available && m_Available.Dawn != null;
    }

    void BuildSaveButtons(Transform parent, bool main)
    {
        if (main && m_MainContinueButton != null)
        {
            m_ContinueSave = m_MainContinueButton;
            m_ContinueSave.onClick.AddListener(() => BeginLoad(null));
            return;
        }

        var panel = SaveRect(parent, "Save options", new Vector2(330, main ? 170 : 276), new Vector2(-60, 0));
        panel.anchorMin = panel.anchorMax = new Vector2(1, .5f);
        panel.pivot = new Vector2(1, .5f);
        panel.anchoredPosition = new Vector2(-60, 0);
        panel.gameObject.AddComponent<Image>().color = new Color(.025f, .065f, .075f, .97f);
        if (main)
            m_ContinueSave = SaveButton(panel, "SaveContinue", "Tiếp tục bản lưu", 48, () => BeginLoad(null));
        else
        {
            m_SaveManual = SaveButton(panel, "SaveManual", "Lưu trận", 101, () =>
            { if (!SaveOperationBlocksNavigation && m_Slots != null) StartCoroutine(WriteSlot(SaveSlot.Manual, 0)); });
            m_LoadManual = SaveButton(panel, "LoadManual", "Tải bản thủ công", 47, () => BeginLoad(SaveSlot.Manual));
            m_LoadDawn = SaveButton(panel, "LoadDawn", "Tải bản bình minh", -7, () => BeginLoad(SaveSlot.Dawn));
        }
        m_SaveStatus = SaveLabel(SaveRect(panel, "SaveStatus", new Vector2(294, 91), new Vector2(0, main ? -24 : -78)), 20);
    }

    void BeginLoad(SaveSlot? slot)
    {
        if (!SaveOperationBlocksNavigation && m_Slots != null) StartCoroutine(LoadSlot(slot));
    }

    static Button SaveButton(Transform parent, string name, string text, float y, UnityAction action)
    {
        var rect = SaveRect(parent, name, new Vector2(294, 45), new Vector2(0, y));
        var image = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(.08f, .25f, .26f);
        colors.highlightedColor = new Color(.12f, .38f, .37f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(.08f, .19f, .20f);
        colors.disabledColor = new Color(.14f, .17f, .18f);
        button.colors = colors;
        button.onClick.AddListener(action);
        SaveLabel(SaveRect(rect, "Label", rect.sizeDelta, Vector2.zero), 24).text = text;
        return button;
    }

    static RectTransform SaveRect(Transform parent, string name, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    static Text SaveLabel(RectTransform rect, int fontSize)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.supportRichText = false;
        label.color = new Color(.92f, .96f, .92f);
        label.raycastTarget = false;
        return label;
    }
}
