using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public sealed partial class GameFlowMenu
{
    const string StoriesKey = "Game.LoadingStories";
    const string DamageKey = "Game.DamageNumbers";
    const string GatherKey = "Game.GatherNumbers";
    const string ImpactKey = "Game.HitEffects";
    const string ShadowKey = "Graphics.Shadows";
    const string PostKey = "Graphics.Post";
    const string AlertKey = "Audio.Alerts";
    const string MuteKey = "Audio.MuteUnfocused";

    public static bool LoadingStories => PlayerPrefs.GetInt(StoriesKey, 1) != 0;
    public static bool DamageNumbers { get; private set; } = true;
    public static bool GatherNumbers { get; private set; } = true;
    public static bool HitEffects { get; private set; } = true;
    public static bool Shadows { get; private set; } = true;
    public static bool PostEffects { get; private set; } = true;
    public static float AlertVolume => PlayerPrefs.GetFloat(AlertKey, 1);

    RectTransform m_SettingsFrame;
    GameObject[] m_Pages;
    Button[] m_Tabs;
    readonly List<DisplayInfo> m_Displays = new();
    readonly List<Vector2Int> m_Sizes = new();
    int m_Display, m_Mode, m_Size;
    bool m_Vsync;
    Text m_DisplayText, m_ModeText, m_SizeText;
    Button m_SyncButton;
    static readonly string[] Modes = { "Fullscreen", "Borderless", "Windowed" };
    static readonly FullScreenMode[] WindowModes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };

    void InitializeSettings()
    {
        ReadPreferences();
        if (m_PausePanel)
            foreach (var button in m_PausePanel.GetComponentsInChildren<Button>(true))
                MenuPlate.Style(button, button.name == "ResumeButton");

        if (!m_OptionsPanel) return;
        m_OptionsPanel.SetActive(false);
        if (!m_OptionsPanel.TryGetComponent<SettingsView>(out var view))
            view = Instantiate(Resources.Load<SettingsView>("UI/SettingsPanel"), m_OptionsPanel.transform.parent);
        m_OptionsPanel = view.gameObject;
        m_OptionsPanel.SetActive(false);
        m_SettingsFrame = view.Frame;
        m_Tabs = view.Tabs;
        m_Pages = view.Pages;
        for (int i = 0; i < m_Tabs.Length; i++)
        {
            int index = i;
            m_Tabs[i].onClick.AddListener(() => SelectTab(index));
        }
        string[] keys = { StoriesKey, ImpactKey, GatherKey, DamageKey, ShadowKey, PostKey, MuteKey };
        for (int i = 0; i < keys.Length; i++) BindToggle(view.Switches[i], keys[i]);
        var page = view.Switches[0].transform.parent.parent;
        var caption = Instantiate((RectTransform)page.GetChild(0), page);
        caption.GetComponent<Text>().text = "Ask about tutorial";
        var frame = Instantiate((RectTransform)view.Switches[0].transform.parent, page);
        for (int i = 0; i < 10; i++)
        {
            var row = (RectTransform)page.GetChild(i);
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, 136 - 68 * (i / 2));
        }
        m_GuideToggle = frame.GetComponentInChildren<Button>(true);
        m_GuideToggle.onClick.AddListener(() =>
        {
            PlayerPrefs.SetInt(GuidePrompt, PlayerPrefs.GetInt(GuidePrompt, 1) == 1 ? 0 : 1);
            Mark(m_GuideToggle, PlayerPrefs.GetInt(GuidePrompt) == 1);
        });
#if UNITY_WEBGL && !UNITY_EDITOR
        BindWebVideo(view);
#else
        BindVideo(view);
#endif
        SoftenSettingsButtons(view);
        BindVolume(view.Volumes[0], view.VolumeLabels[0], VolumeKey, SetVolume);
        BindVolume(view.Volumes[1], view.VolumeLabels[1], AlertKey, value => PlayerPrefs.SetFloat(AlertKey, value));
        view.Back.onClick.AddListener(Back);
        SelectTab(0);
    }

    void BindWebVideo(SettingsView view)
    {
        int index = Array.FindIndex(m_Pages, page => view.Apply.transform.IsChildOf(page.transform));
        if (index < 0) return;
        foreach (Transform child in m_Pages[index].transform)
            child.gameObject.SetActive(child == view.Apply.transform || view.Apply.transform.IsChildOf(child) ||
                child == view.VideoStatus.transform || view.VideoStatus.transform.IsChildOf(child));
        var button = (RectTransform)view.Apply.transform;
        button.anchoredPosition = new Vector2(button.anchoredPosition.x, 30);
        view.Apply.GetComponentInChildren<Text>(true).text = "Toggle fullscreen";
        view.VideoStatus.text = "The browser adjusts the game to the window.";
        view.Apply.onClick.AddListener(() => Screen.fullScreen = !Screen.fullScreen);
    }

    static void SoftenSettingsButtons(SettingsView view)
    {
        foreach (var button in view.GetComponentsInChildren<Button>(true))
        {
            foreach (var graphic in button.GetComponentsInChildren<Image>(true))
            {
                if (graphic.name.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    graphic.name.IndexOf("bloom", StringComparison.OrdinalIgnoreCase) >= 0)
                    graphic.enabled = false;
            }
            var colors = button.colors;
            colors.colorMultiplier = .82f;
            button.colors = colors;
        }
    }

    void ReadPreferences()
    {
        DamageNumbers = PlayerPrefs.GetInt(DamageKey, 1) != 0;
        GatherNumbers = PlayerPrefs.GetInt(GatherKey, 1) != 0;
        HitEffects = PlayerPrefs.GetInt(ImpactKey, 1) != 0;
        int graphicsDefault = Application.platform == RuntimePlatform.WebGLPlayer && Application.isMobilePlatform ? 0 : 1;
        Shadows = PlayerPrefs.GetInt(ShadowKey, graphicsDefault) != 0;
        PostEffects = PlayerPrefs.GetInt(PostKey, graphicsDefault) != 0;
    }

    void StartGraphics()
    {
        // The gameplay composition root checks the camera configuration during Awake.
        var camera = Camera.main;
        if (camera && camera.TryGetComponent<UniversalAdditionalCameraData>(out var data))
            data.renderPostProcessing = PostEffects;
    }

    void RefreshVolume()
    {
        AudioListener.volume = !Application.isFocused && PlayerPrefs.GetInt(MuteKey) != 0
            ? 0 : PlayerPrefs.GetFloat(VolumeKey, 1);
    }

    void OnApplicationFocus(bool focused) => RefreshVolume();

    void SelectTab(int index)
    {
        for (int i = 0; i < m_Pages.Length; i++)
        {
            bool active = i == index;
            m_Pages[i].SetActive(active);
            var colors = m_Tabs[i].colors;
            colors.normalColor = colors.selectedColor = active ? Gold : MenuPlate.Slate;
            colors.highlightedColor = active ? Ivory : new Color32(69, 108, 126, 255);
            m_Tabs[i].colors = colors;
            m_Tabs[i].GetComponentInChildren<Text>().color = active ? Ink : Ivory;
        }
    }

    void FitSettings()
    {
        var bounds = ((RectTransform)m_OptionsPanel.transform).rect;
        m_SettingsFrame.localScale = Vector3.one * Mathf.Min(1, bounds.width / 954, bounds.height / 658);
    }

    Button m_GuideToggle;
    void OpenSettings()
    {
        Mark(m_GuideToggle, PlayerPrefs.GetInt(GuidePrompt, 1) == 1);
        SelectTab(0);
        FitSettings();
#if !UNITY_WEBGL || UNITY_EDITOR
        ReadVideo();
#endif
    }

    static void Mark(Button button, bool value)
    {
        var colors = button.colors;
        colors.normalColor = colors.selectedColor = value ? Gold : Ink;
        colors.highlightedColor = value ? new Color32(245, 175, 70, 255) : MenuPlate.Slate;
        button.colors = colors;
    }

    void BindToggle(Button button, string key)
    {
        bool on = PlayerPrefs.GetInt(key, key == MuteKey ? 0 : 1) != 0;
        Mark(button, on);
        button.onClick.AddListener(() =>
        {
            on = !on;
            PlayerPrefs.SetInt(key, on ? 1 : 0);
            Mark(button, on);
            ReadPreferences();
            if (key == PostKey) StartGraphics();
            if (key == MuteKey) RefreshVolume();
        });
    }

    void BindVolume(Slider slider, Text label, string key, UnityEngine.Events.UnityAction<float> changed)
    {
        string title = label.text;
        void Describe(float value) => label.text = $"{title}   {Mathf.RoundToInt(value * 100)}%";
        slider.value = PlayerPrefs.GetFloat(key, 1);
        Describe(slider.value);
        slider.onValueChanged.AddListener(changed);
        slider.onValueChanged.AddListener(Describe);
        if (key == VolumeKey) m_VolumeSlider = slider;
    }
}
