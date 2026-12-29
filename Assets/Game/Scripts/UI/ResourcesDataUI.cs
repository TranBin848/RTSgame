using TMPro;
using UnityEngine;

public class ResourcesDataUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_GoldText;
    [SerializeField] private TextMeshProUGUI m_WoodText;
    [SerializeField] private TextMeshProUGUI m_FoodText;

    private int? m_Gold, m_Wood, m_Food;

    public void UpdateResourcesData(int gold, int wood, int food, bool reset = false)
    {
        UpdateLabel(m_GoldText, gold, ref m_Gold, reset);
        UpdateLabel(m_WoodText, wood, ref m_Wood, reset);
        UpdateLabel(m_FoodText, food, ref m_Food, reset);
    }

    private static void UpdateLabel(TextMeshProUGUI label, int total, ref int? shown, bool reset)
    {
        if (!reset && shown == total) return;
        shown = total;
        if (label != null) label.text = total.ToString();
    }
}
