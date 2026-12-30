using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResourcesDataUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_GoldText;
    [SerializeField] private TextMeshProUGUI m_WoodText;
    [SerializeField] private TextMeshProUGUI m_FoodText;
    Row m_Gold, m_Wood, m_Food;

    void EnsureRows()
    {
        if (m_Gold != null) return;
        m_Gold = new Row(m_GoldText);
        m_Wood = new Row(m_WoodText);
        m_Food = new Row(m_FoodText);
    }

    public void UpdateResourcesData(int gold, int wood, int food, bool reset = false)
    {
        EnsureRows();
        m_Gold.Set(gold, reset);
        m_Wood.Set(wood, reset);
        m_Food.Set(food, reset);
    }

    internal Sprite Icon(ResourceType type)
    {
        EnsureRows();
        return (type == ResourceType.Gold ? m_Gold : type == ResourceType.Wood ? m_Wood : m_Food).Icon;
    }

    internal void UpdateGatherers(Sprite portrait, int gold, int wood, int meat)
    {
        EnsureRows();
        m_Gold.Faces(portrait, gold);
        m_Wood.Faces(portrait, wood);
        m_Food.Faces(portrait, meat);
    }

    void Update()
    {
        m_Gold?.Tick();
        m_Wood?.Tick();
        m_Food?.Tick();
    }

    sealed class Row
    {
        readonly TextMeshProUGUI m_Label;
        readonly Image[] m_Faces = new Image[4];
        TextMeshProUGUI m_Extra;
        int m_Count, m_Start, m_Target, m_Shown;
        bool m_Ready;
        float m_Time;
        public readonly Sprite Icon;

        public Row(TextMeshProUGUI label)
        {
            m_Label = label;
            if (label && label.transform.parent)
                Icon = label.transform.parent.Find("Icon")?.GetComponent<Image>()?.sprite;
        }

        public void Set(int value, bool reset)
        {
            if (!m_Label || m_Ready && !reset && value == m_Target) return;
            m_Start = m_Shown;
            m_Target = value;
            m_Time = 0;
            if (!m_Ready || reset || value <= m_Shown)
            {
                m_Shown = value;
                m_Label.text = value.ToString();
            }
            m_Ready = true;
        }

        public void Tick()
        {
            if (m_Shown == m_Target || !m_Label) return;
            m_Time = Mathf.Min(1, m_Time + Time.unscaledDeltaTime / .32f);
            int next = m_Time >= 1 ? m_Target : Mathf.RoundToInt(Mathf.Lerp(m_Start, m_Target, m_Time * (2 - m_Time)));
            if (next == m_Shown) return;
            m_Shown = next;
            m_Label.SetText("{0}", next);
        }

        public void Faces(Sprite portrait, int count)
        {
            if (count == m_Count || !m_Label || count > 0 && !portrait) return;
            m_Count = count;
            for (int i = 0; i < m_Faces.Length; i++)
            {
                if (!m_Faces[i] && i < count)
                {
                    var face = new GameObject("Gatherer", typeof(Image)).GetComponent<Image>();
                    Place(face.rectTransform, 16 + 21 * i, 30);
                    face.preserveAspect = true;
                    face.raycastTarget = false;
                    face.sprite = portrait;
                    m_Faces[i] = face;
                }
                if (m_Faces[i]) m_Faces[i].enabled = i < count;
            }
            int extra = count - m_Faces.Length;
            if (extra > 0 && !m_Extra)
            {
                m_Extra = Instantiate(m_Label, m_Label.transform.parent);
                Place(m_Extra.rectTransform, 121, 56);
                m_Extra.alignment = TextAlignmentOptions.Left;
                m_Extra.fontSize = 18;
                m_Extra.raycastTarget = false;
            }
            if (m_Extra) m_Extra.text = extra > 0 ? "+" + extra : "";
        }

        void Place(RectTransform rect, float x, float width)
        {
            rect.SetParent(m_Label.transform.parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
            rect.sizeDelta = new Vector2(width, 32);
            rect.anchoredPosition = new Vector2(x, 0);
        }
    }
}
