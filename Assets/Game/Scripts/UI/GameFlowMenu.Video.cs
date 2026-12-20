using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GameFlowMenu
{
    Button m_PrevDisplay, m_NextDisplay, m_Apply;
    Text m_VideoStatus;

    void BindVideo(SettingsView view)
    {
        Text Selector(int index, Action<int> change)
        {
            view.Previous[index].onClick.AddListener(() => change(-1));
            view.Next[index].onClick.AddListener(() => change(1));
            return view.Values[index];
        }
        m_PrevDisplay = view.Previous[0];
        m_NextDisplay = view.Next[0];
        m_DisplayText = Selector(0, step =>
        {
            m_Display = (m_Display + step + m_Displays.Count) % m_Displays.Count;
            m_Size = 0;
            RefreshVideo();
        });
        m_ModeText = Selector(1, step =>
        {
            m_Mode = (m_Mode + step + Modes.Length) % Modes.Length;
            RefreshVideo();
        });
        m_SizeText = Selector(2, step =>
        {
            m_Size = (m_Size + step + m_Sizes.Count) % m_Sizes.Count;
            RefreshVideo();
        });
        m_SyncButton = view.VSync;
        m_SyncButton.onClick.AddListener(() => { m_Vsync = !m_Vsync; RefreshVideo(); });
        m_Apply = view.Apply;
        m_Apply.onClick.AddListener(() => StartCoroutine(ApplyVideo()));
        m_VideoStatus = view.VideoStatus;
    }

    void ReadVideo()
    {
        m_Displays.Clear();
        Screen.GetDisplayLayout(m_Displays);
        if (m_Displays.Count == 0) m_Displays.Add(Screen.mainWindowDisplayInfo);
        m_Display = Mathf.Max(0, m_Displays.IndexOf(Screen.mainWindowDisplayInfo));
        m_PrevDisplay.interactable = m_NextDisplay.interactable = m_Displays.Count > 1;
        m_Mode = Mathf.Max(0, Array.IndexOf(WindowModes, Screen.fullScreenMode));
        m_Sizes.Clear();
        m_Sizes.Add(Vector2Int.zero);
        foreach (var resolution in Screen.resolutions)
        {
            var size = new Vector2Int(resolution.width, resolution.height);
            if (size.x >= 800 && size.y >= 600 && !m_Sizes.Contains(size)) m_Sizes.Add(size);
        }
        var current = new Vector2Int(Screen.width, Screen.height);
        if (!m_Sizes.Contains(current)) m_Sizes.Add(current);
        m_Size = PlayerPrefs.GetInt("Video.Auto", 1) != 0 ? 0 : m_Sizes.IndexOf(current);
        m_Vsync = QualitySettings.vSyncCount > 0;
        RefreshVideo();
    }

    void RefreshVideo()
    {
        m_DisplayText.text = (m_Display + 1).ToString();
        m_ModeText.text = Modes[m_Mode];
        var size = m_Sizes[m_Size];
        m_SizeText.text = m_Size == 0 ? "Automatic" : $"{size.x} x {size.y}";
        Mark(m_SyncButton, m_Vsync);
        m_VideoStatus.text = "";
    }

    IEnumerator ApplyVideo()
    {
        var display = m_Displays[m_Display];
        var mode = WindowModes[m_Mode];
        var size = m_Sizes[m_Size];
        bool auto = m_Size == 0;
        QualitySettings.vSyncCount = m_Vsync ? 1 : 0;
        PlayerPrefs.SetInt("Video.VSync", QualitySettings.vSyncCount);
        PlayerPrefs.SetInt("Video.Auto", auto ? 1 : 0);
        PlayerPrefs.Save();
        if (Application.isEditor)
        {
            m_VideoStatus.text = "VSync applied. Display changes require a standalone build.";
            yield break;
        }
        m_Apply.interactable = false;
        if (!display.Equals(Screen.mainWindowDisplayInfo))
            yield return Screen.MoveMainWindowTo(display, Vector2Int.zero);
        if (auto) size = mode == FullScreenMode.Windowed
            ? new Vector2Int(Mathf.RoundToInt(display.width * .8f), Mathf.RoundToInt(display.height * .8f))
            : new Vector2Int(display.width, display.height);
        Screen.SetResolution(size.x, size.y, mode);
        yield return new WaitForEndOfFrame();
        m_Apply.interactable = true;
        m_VideoStatus.text = "Applied";
    }
}
