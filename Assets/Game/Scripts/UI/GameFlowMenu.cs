using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed partial class GameFlowMenu : MonoBehaviour
{
    const string VolumeKey = "MasterVolume";

    [SerializeField] GameObject m_MainPanel;
    [SerializeField] GameObject m_PausePanel;
    [SerializeField] GameObject m_PauseButton;
    [SerializeField] GameObject m_OptionsPanel;
    [SerializeField] Slider m_VolumeSlider;

    RTS.DOTS.GameplaySimulationSystem m_Match;
    ResearchTreePanel m_ResearchTree;
    CameraController m_LoadedCamera;
    internal bool RivalArrivalActive { get; set; }
    public void PauseLoaded(CameraController camera)
    {
        m_LoadedCamera = camera;
        camera.LockCamera = true;
        Pause();
        CrownAudio.Play("Paper");
    }

    internal MatchPauseState CapturePauseState(CameraController camera) => new()
    {
        TimeScale = Time.timeScale,
        SimulationPaused = m_Match.World.GetExistingSystemManaged<RTS.DOTS.SwarmSimulationSystem>().Paused,
        CameraLocked = camera.LockCamera,
        PausePanel = m_PausePanel != null && m_PausePanel.activeSelf,
        OptionsPanel = m_OptionsPanel != null && m_OptionsPanel.activeSelf
    };

    internal void RestorePauseState(CameraController camera, MatchPauseState pause)
    {
        Time.timeScale = pause.TimeScale;
        m_Match.World.GetExistingSystemManaged<RTS.DOTS.SwarmSimulationSystem>().Paused = pause.SimulationPaused;
        camera.LockCamera = pause.CameraLocked;
        m_LoadedCamera = pause.CameraLocked ? camera : null;
        if (m_PausePanel != null) m_PausePanel.SetActive(pause.PausePanel);
        if (m_OptionsPanel != null) m_OptionsPanel.SetActive(pause.OptionsPanel);
    }
    public void InitializeResearchTree(ResearchTreePanel tree) => m_ResearchTree = tree;
    public void InitializeMatch(RTS.DOTS.GameplaySimulationSystem match)
    {
        if (match == null) throw new System.ArgumentNullException(nameof(match));
        if (m_Match != null && m_Match != match) throw new System.InvalidOperationException("Menu already belongs to another match.");
        m_Match = match;
    }

    void Awake()
    {
        if (gameObject.scene.name == "MainMenu") CrownAudio.Attach(gameObject);
        InitializeSeedPanel();
        if (gameObject.scene.name == "MainMenu" || gameObject.scene.name == "ProceduralGame")
            InitializeSettings();
        if (gameObject.scene.name == "MainMenu") StartCoroutine(KingdomLoading.Warmup());
        if (m_PausePanel && gameObject.scene.name == "ProceduralGame") InstallFieldGuide();
        Time.timeScale = KingdomLoading.Active || MatchLoadBootstrap.IsLoading || ProceduralMapRuntime.HasFailed ? 0f : 1f;
        RefreshVolume();
        if (m_VolumeSlider != null) m_VolumeSlider.SetValueWithoutNotify(AudioListener.volume);
        if (m_OptionsPanel != null) m_OptionsPanel.SetActive(false);
        if (m_PausePanel != null) m_PausePanel.SetActive(false);
    }

    void RefreshPauseButton()
    {
        if (!m_PauseButton) return;
        bool visible = !KingdomLoading.Active && !RivalArrivalActive && !m_Dialog && !m_PausePanel.activeSelf && m_Bestiary?.Visible != true
            && !m_OptionsPanel.activeSelf && m_Match?.IsMatchOver != true
            && (m_ResearchTree == null || !m_ResearchTree.BlocksGameplayInput);
        if (m_PauseButton.activeSelf != visible) m_PauseButton.SetActive(visible);
    }

    void Update()
    {
        RefreshPauseButton();
        if (KingdomLoading.Active || RivalArrivalActive) return;
        if (UpdateBestiary()) return;
        if (m_SettingsFrame && m_OptionsPanel.activeSelf) FitSettings();
        if (m_ReviewPage >= 0)
        {
            if (!m_PausePanel.activeInHierarchy || Input.GetKeyDown(KeyCode.Escape)) CloseReview();
            else m_Review.Draw(null, 0);
            return;
        }
        if (gameObject.scene.name == "ProceduralGame" && ProceduralMapRuntime.HasFailed && !MatchLoadBootstrap.IsLoading)
        {
            ReturnToMenu();
            return;
        }
        if (m_Dialog)
        {
            FitDialog();
            if (!m_ShowingNight && Input.GetKeyDown(KeyCode.Escape)) DismissDialog();
            return;
        }
        UpdateSeedPanel();
        if (m_Match?.IsMatchOver == true || SaveOperationBlocksNavigation) return;
        if (m_ResearchTree != null && m_ResearchTree.BlocksGameplayInput) return;
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (m_SeedOpen && m_NewGamePanel.gameObject.activeInHierarchy) { CancelNewGame(); return; }
        if (m_OptionsPanel != null && m_OptionsPanel.activeSelf) Back();
        else if (m_PausePanel != null) { if (m_PausePanel.activeSelf) Resume(); else Pause(); }
    }

    public void Play()
    {
        if (SaveOperationBlocksNavigation) return;
        s_LoadNotice = null;
        ChangeScene("ProceduralGame");
    }

    public void ClosePausePanels()
    {
        m_Bestiary?.Hide();
        if (m_PausePanel != null) m_PausePanel.SetActive(false);
        if (m_OptionsPanel != null) m_OptionsPanel.SetActive(false);
    }

    public void Pause()
    {
        if (RivalArrivalActive || m_Match?.IsMatchOver == true || (KingdomLoading.Active && !MatchLoadBootstrap.IsLoading)) return;
        if (m_ShowingNight || m_PausePanel == null) return;
        Time.timeScale = 0f;
        m_PausePanel.SetActive(true);
    }

    public void Resume()
    {
        if (m_Match?.IsMatchOver == true) return;
        if (ProceduralMapRuntime.IsCompositionBlocked || SaveOperationBlocksNavigation) return;
        if (m_Match != null) m_Match.World.GetExistingSystemManaged<RTS.DOTS.SwarmSimulationSystem>().Paused = false;
        if (m_LoadedCamera != null) { m_LoadedCamera.LockCamera = false; m_LoadedCamera = null; }
        Time.timeScale = 1f;
        if (m_PausePanel != null) m_PausePanel.SetActive(false);
        if (m_OptionsPanel != null) m_OptionsPanel.SetActive(false);
    }

    public void ShowOptions()
    {
        if (m_Match?.IsMatchOver == true || SaveOperationBlocksNavigation) return;
        if (m_SettingsFrame) OpenSettings();
        if (m_MainPanel != null) m_MainPanel.SetActive(false);
        if (m_PausePanel != null) m_PausePanel.SetActive(false);
        if (m_OptionsPanel != null) m_OptionsPanel.SetActive(true);
    }

    public void Back()
    {
        if (m_Match?.IsMatchOver == true) return;
        PlayerPrefs.Save();
        if (m_OptionsPanel != null) m_OptionsPanel.SetActive(false);
        if (m_PausePanel != null) m_PausePanel.SetActive(true);
        else if (m_MainPanel != null) m_MainPanel.SetActive(true);
    }

    public void ReturnToMenu()
    {
        if (SaveOperationBlocksNavigation) return;
        s_LoadNotice = null;
        MatchLoadBootstrap.LeaveFailedMatch();
        ChangeScene("MainMenu");
    }

    internal void LoadingFailed(string message)
    {
        m_SaveOperation = m_SceneChangeRequested = false;
        s_LoadNotice = null;
        Debug.LogWarning(message);
        SetSaveStatus("Could not start the match.");
    }

    void ChangeScene(string scene)
    {
        m_SceneChangeRequested = true;
        Time.timeScale = 1f;
        try
        {
            if (scene == "ProceduralGame" && gameObject.scene.name == "MainMenu")
                KingdomLoading.Begin(false);
            else SceneManager.LoadScene(scene);
        }
        catch (System.Exception error)
        {
            m_SceneChangeRequested = false;
            Debug.LogException(error);
            SetSaveStatus("Could not open the scene.");
        }
    }

    public void SetVolume(float value)
    {
        PlayerPrefs.SetFloat(VolumeKey, value);
        RefreshVolume();
    }

    public void Exit()
    {
        if (SaveOperationBlocksNavigation) { s_QuitAfterSave = true; return; }
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
