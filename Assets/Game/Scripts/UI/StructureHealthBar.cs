using UnityEngine;

// World-space brass frame. The bright fill is exact, the amber trail records recent damage.
public sealed class StructureHealthBar : MonoBehaviour
{
    Sprite m_Pixel;
    SpriteRenderer m_Fill, m_Glint, m_Trail;
    float m_Fraction = 1, m_Last = 1;
    int m_Order, m_Layer;
    StructureUnit m_Owner;

    public static StructureHealthBar Create(SpriteRenderer art, int order, StructureUnit owner = null)
    {
        var bar = new GameObject("Structure vitality").AddComponent<StructureHealthBar>();
        bar.transform.SetParent(art.transform, false);
        bar.m_Owner = owner;
        bar.m_Order = order;
        bar.m_Layer = art.sortingLayerID;
        bar.Build();
        return bar;
    }

    void Build()
    {
        m_Pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
        var ink = new Color32(30, 21, 31, 255);
        var brass = new Color32(181, 123, 59, 255);
        var gold = new Color32(255, 212, 124, 255);
        Part("Outline", ink, 2.24f, .26f, 0, -.015f, 0);
        Part("Brass", brass, 2.2f, .21f, 0, 0, 1);
        Part("Rim", gold, 2.14f, .022f, 0, .092f, 2);
        Part("Recess", ink, 2.08f, .155f, 0, 0, 2);
        m_Trail = Part("Lost health", gold, 2, .12f, 0, 0, 3);
        m_Fill = Part("Health", Color.white, 2, .12f, 0, 0, 4);
        m_Glint = Part("Glint", new Color(1, 1, .8f, .48f), 2, .03f, 0, .035f, 5);
        for (int i = -1; i <= 1; i++)
            Part("Quarter", new Color(0, 0, 0, .45f), .023f, .12f, i * .5f, 0, 6);
        foreach (int side in new[] { -1, 1 })
        {
            Part("Socket", ink, .23f, .23f, 1.1f * side, 0, 6).transform.localRotation = Quaternion.Euler(0, 0, 45);
            Part("Stud", gold, .155f, .155f, 1.1f * side, 0, 7).transform.localRotation = Quaternion.Euler(0, 0, 45);
            Part("Inlay", brass, .075f, .075f, 1.1f * side, 0, 8).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }
    }

    SpriteRenderer Part(string label, Color tint, float w, float h, float x, float y, int order)
    {
        var part = new GameObject(label).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.transform.localPosition = new Vector3(x, y);
        part.transform.localScale = new Vector3(w, h, 1);
        part.sprite = m_Pixel;
        part.color = tint;
        part.sortingLayerID = m_Layer;
        part.sortingOrder = m_Order + order;
        return part;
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

    void OnDestroy() { if (m_Pixel) Destroy(m_Pixel); }
}
