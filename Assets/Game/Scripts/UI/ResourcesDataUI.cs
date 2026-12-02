using UnityEngine;
using TMPro;

public class ResourcesDataUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_GoldText;
    [SerializeField] private TextMeshProUGUI m_WoodText;
    [SerializeField] private TextMeshProUGUI m_FoodText;

    public void UpdateResourcesData(int gold, int wood, int food)
    {
        if (m_GoldText != null) m_GoldText.text = gold.ToString();
        if (m_WoodText != null) m_WoodText.text = wood.ToString();
        if (m_FoodText != null) m_FoodText.text = food.ToString();
    }
}
