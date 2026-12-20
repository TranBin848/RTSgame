using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GameFlowMenu
{
    [SerializeField] RectTransform m_NewGamePanel;
    [SerializeField] InputField m_SeedInput;
    [SerializeField] Text m_SeedMessage;
    [SerializeField] Button m_RandomSeedButton;
    [SerializeField] Button m_EnterGameButton;
    RectTransform m_SeedColumn;
    VerticalLayoutGroup m_SeedStack;
    CanvasGroup m_SeedGroup;
    bool m_SeedOpen;
    float m_SeedReveal, m_ClosedSpacing, m_SeedPanelHeight;
    string m_SeedHint;

    void InitializeSeedPanel()
    {
        if (m_NewGamePanel == null) return;
        m_SeedColumn = (RectTransform)m_NewGamePanel.parent;
        m_SeedStack = m_SeedColumn.GetComponent<VerticalLayoutGroup>();
        m_SeedGroup = m_NewGamePanel.GetComponent<CanvasGroup>();
        m_ClosedSpacing = m_SeedStack.spacing;
        m_SeedPanelHeight = m_NewGamePanel.rect.height;
        m_SeedHint = m_SeedMessage.text;
        m_NewGamePanel.gameObject.SetActive(false);
        m_SeedInput.onValueChanged.AddListener(_ => m_SeedMessage.text = m_SeedHint);
        m_SeedInput.onEndEdit.AddListener(_ =>
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) StartNewGame();
        });
        m_RandomSeedButton.onClick.AddListener(() => m_SeedInput.text = RandomMapSeed().ToString(CultureInfo.InvariantCulture));
        m_EnterGameButton.onClick.AddListener(StartNewGame);
    }

    public void ShowNewGame()
    {
        if (SaveOperationBlocksNavigation || m_NewGamePanel == null) return;
        if (m_SeedOpen) { CancelNewGame(); return; }
        m_SeedOpen = true;
        m_SeedMessage.text = m_SeedHint;
        m_NewGamePanel.gameObject.SetActive(true);
    }

    void CancelNewGame()
    {
        m_SeedOpen = false;
        m_SeedInput.DeactivateInputField();
    }

    void UpdateSeedPanel()
    {
        if (m_NewGamePanel == null || !m_NewGamePanel.gameObject.activeInHierarchy) return;
        float target = m_SeedOpen ? 1 : 0;
        if (m_SeedReveal == target) return;
        m_SeedReveal = Mathf.MoveTowards(m_SeedReveal, target, Time.unscaledDeltaTime / .23f);
        float reveal = Mathf.SmoothStep(0, 1, m_SeedReveal);
        m_NewGamePanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, m_SeedPanelHeight * reveal);
        m_SeedStack.spacing = Mathf.Lerp(m_ClosedSpacing, 17, reveal);
        m_SeedGroup.alpha = reveal;
        m_SeedGroup.interactable = m_SeedGroup.blocksRaycasts = m_SeedReveal == 1;
        if (m_SeedReveal == 1) m_SeedInput.ActivateInputField();
        if (!m_SeedOpen && m_SeedReveal == 0) m_NewGamePanel.gameObject.SetActive(false);
        LayoutRebuilder.MarkLayoutForRebuild(m_SeedColumn);
    }

    static int RandomMapSeed() => Guid.NewGuid().GetHashCode() & int.MaxValue;

    void StartNewGame()
    {
        if (SaveOperationBlocksNavigation || m_Dialog || !m_SeedOpen) return;
        string input = m_SeedInput.text.Trim();
        int seed;
        if (input.Length == 0) seed = RandomMapSeed();
        else if (!int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out seed))
        {
            m_SeedMessage.text = "Enter a valid 32-bit integer seed.";
            m_SeedInput.ActivateInputField();
            return;
        }

        m_SelectedSeed = seed;
        PickSlot(true);
    }

    int m_SelectedSeed;

    void StartSelectedGame()
    {
        ProceduralMapAuthoring.NextMatchSeed = m_SelectedSeed;
        Play();
        if (!m_SceneChangeRequested) ProceduralMapAuthoring.NextMatchSeed = null;
    }
}
