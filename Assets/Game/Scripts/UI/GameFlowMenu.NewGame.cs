using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GameFlowMenu
{
    GameObject m_NewGamePanel;
    InputField m_SeedInput;
    Text m_SeedError;

    public void ShowNewGame()
    {
        if (SaveOperationBlocksNavigation || m_MainPanel == null) return;
        if (m_NewGamePanel == null) BuildNewGamePanel();
        m_MainPanel.SetActive(false);
        m_NewGamePanel.SetActive(true);
        m_SeedError.text = "";
        m_SeedInput.ActivateInputField();
    }

    void CancelNewGame()
    {
        if (SaveOperationBlocksNavigation) return;
        m_NewGamePanel.SetActive(false);
        m_MainPanel.SetActive(true);
    }

    static int RandomMapSeed() => Guid.NewGuid().GetHashCode() & int.MaxValue;

    void StartNewGame()
    {
        if (SaveOperationBlocksNavigation) return;
        string input = m_SeedInput.text.Trim();
        int seed;
        if (input.Length == 0) seed = RandomMapSeed();
        else if (!int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out seed))
        {
            m_SeedError.text = "Seed phải là số nguyên từ -2147483648 đến 2147483647.";
            m_SeedInput.ActivateInputField();
            return;
        }

        ProceduralMapAuthoring.NextMatchSeed = seed;
        Play();
        if (!m_SceneChangeRequested) ProceduralMapAuthoring.NextMatchSeed = null;
    }

    void BuildNewGamePanel()
    {
        var backdrop = SaveRect(m_MainPanel.transform.parent, "NewGame", Vector2.zero, Vector2.zero);
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        backdrop.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .75f);
        m_NewGamePanel = backdrop.gameObject;

        var panel = SaveRect(backdrop, "SeedPanel", new Vector2(560, 440), Vector2.zero);
        panel.gameObject.AddComponent<Image>().color = new Color(.025f, .065f, .075f, .98f);
        SaveLabel(SaveRect(panel, "Title", new Vector2(500, 48), new Vector2(0, 175)), 32).text = "Bắt đầu trận mới";
        SaveLabel(SaveRect(panel, "Hint", new Vector2(500, 58), new Vector2(0, 116)), 22).text =
            "Nhập seed để chơi lại cùng bản đồ.\nĐể trống để tự động chọn seed ngẫu nhiên.";

        var field = SaveRect(panel, "SeedInput", new Vector2(470, 50), new Vector2(0, 48));
        var image = field.gameObject.AddComponent<Image>();
        image.color = new Color(.12f, .2f, .22f);
        m_SeedInput = field.gameObject.AddComponent<InputField>();
        m_SeedInput.targetGraphic = image;
        m_SeedInput.textComponent = SaveLabel(SaveRect(field, "Text", new Vector2(446, 46), Vector2.zero), 26);
        var placeholder = SaveLabel(SaveRect(field, "Placeholder", new Vector2(446, 46), Vector2.zero), 24);
        placeholder.text = "Seed tự động";
        placeholder.color = new Color(.65f, .72f, .72f);
        m_SeedInput.placeholder = placeholder;
        m_SeedInput.lineType = InputField.LineType.SingleLine;
        m_SeedInput.characterLimit = 32;
        m_SeedInput.onValueChanged.AddListener(_ => m_SeedError.text = "");

        m_SeedError = SaveLabel(SaveRect(panel, "SeedError", new Vector2(510, 48), new Vector2(0, -8)), 20);
        m_SeedError.color = new Color(1, .65f, .55f);
        SaveButton(panel, "RandomSeed", "Ngẫu nhiên", -64,
            () => m_SeedInput.text = RandomMapSeed().ToString(CultureInfo.InvariantCulture));
        SaveButton(panel, "StartNewGame", "Bắt đầu", -118, StartNewGame);
        SaveButton(panel, "CancelNewGame", "Quay lại", -172, CancelNewGame);
    }
}
