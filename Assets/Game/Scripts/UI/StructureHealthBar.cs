using UnityEngine;

// World-space brass frame. The bright fill is exact, the amber trail records recent damage.
public sealed class StructureHealthBar : MonoBehaviour
{
    [SerializeField] SpriteRenderer m_Fill, m_Glint, m_Trail;
    float m_Fraction = 1, m_Last = 1;
    StructureUnit m_Owner;

    public static StructureHealthBar Create(SpriteRenderer art, int order, StructureUnit owner = null)
    {
        var prefab = Resources.Load<StructureHealthBar>("WorldViews/StructureHealthBar");
        var bar = Instantiate(prefab, art.transform, false);
        bar.m_Owner = owner;
        foreach (var part in bar.GetComponentsInChildren<SpriteRenderer>(true))
        {
            part.sortingLayerID = art.sortingLayerID;
            part.sortingOrder += order;
        }
        return bar;
    }

    static void Width(SpriteRenderer part, float fraction)
    {
        var t = part.transform;
        t.localPosition = new Vector3(fraction - 1, t.localPosition.y);
        t.localScale = new Vector3(2 * fraction, t.localScale.y, 1);
    }

    public void SetHealth(float fraction, Color color)
    {
        m_Fraction = Mathf.Clamp01(fraction);
        m_Fill.color = color;
        Width(m_Fill, m_Fraction);
        Width(m_Glint, m_Fraction);
    }

    void LateUpdate()
    {
        if (m_Owner)
        {
            var art = m_Owner.SpriteRenderer;
            transform.position = new Vector3(art.bounds.center.x, art.bounds.max.y + .19f, art.transform.position.z);
            float f = Mathf.Clamp01((float)m_Owner.CurrentHealth / Mathf.Max(1, m_Owner.MaxHealth));
            Color amber = new Color32(251, 177, 54, 255);
            SetHealth(f, f < .5f ? Color.Lerp(new Color32(218, 49, 53, 255), amber, f * 2)
                : Color.Lerp(amber, new Color32(106, 204, 97, 255), f * 2 - 1));
        }
        m_Last = Mathf.MoveTowards(Mathf.Max(m_Last, m_Fraction), m_Fraction, Time.deltaTime * .55f);
        Width(m_Trail, m_Last);
    }
}
