using System.Collections.Generic;
using UnityEngine;

public class SelectedUnitsInfoPanelUI : MonoBehaviour
{
    [SerializeField] private GameObject m_ContentRoot;
    [SerializeField] private SelectedUnitInfoItemUI m_ItemPrefab;

    private readonly List<SelectedUnitInfoItemUI> m_SpawnedItems = new();
    private int m_VisibleItems;
    private GameManager m_GameManager;

    void Awake()
    {
        if (m_ContentRoot == null)
        {
            m_ContentRoot = gameObject;
        }

        // SetVisible(false);
    }

    bool m_IsInitialized;
    public void Initialize(GameManager game)
    {
        if (game == null) throw new System.ArgumentException("Presentation dependencies are required.");
        if (m_IsInitialized)
        {
            if (m_GameManager != game) throw new System.InvalidOperationException("Presentation already initialized with different dependencies.");
            return;
        }
        m_GameManager = game;
        m_GameManager.OnSelectionChanged += HandleSelectionChanged;
        HandleSelectionChanged(m_GameManager.SelectedUnits);
        m_IsInitialized = true;
    }

    void OnDestroy()
    {
        if (m_GameManager != null)
        {
            m_GameManager.OnSelectionChanged -= HandleSelectionChanged;
        }
    }

    void Update()
    {
        for (int i = 0; i < m_VisibleItems; i++) m_SpawnedItems[i].Refresh();
    }

    void HandleSelectionChanged(IReadOnlyList<Unit> selectedUnits)
    {
        int count = 0;
        if (selectedUnits != null && m_ItemPrefab != null && m_ContentRoot != null)
        {
            foreach (var unit in selectedUnits)
            {
                if (unit == null || unit.CurrentState == UnitState.Dead) continue;
                if (count == m_SpawnedItems.Count)
                    m_SpawnedItems.Add(Instantiate(m_ItemPrefab, m_ContentRoot.transform));
                var item = m_SpawnedItems[count++];
                item.gameObject.SetActive(true);
                item.Bind(unit);
            }
        }
        for (int i = count; i < m_VisibleItems; i++)
        {
            m_SpawnedItems[i].Bind(null);
            m_SpawnedItems[i].gameObject.SetActive(false);
        }
        m_VisibleItems = count;
        SetVisible(count > 0);
    }

    void SetVisible(bool isVisible)
    {
        if (m_ContentRoot != null)
        {
            m_ContentRoot.SetActive(isVisible);
        }
        else
        {
            gameObject.SetActive(isVisible);
        }
    }
}
