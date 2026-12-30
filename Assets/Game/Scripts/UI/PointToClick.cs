using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class PointToClick : MonoBehaviour
{
    [SerializeField] float m_Lifetime = .5f;
    readonly SpriteRenderer[] m_Arrows = new SpriteRenderer[4];
    SpriteRenderer m_Centre;
    Sprite m_Arrow, m_Pin;
    Texture2D m_Atlas;
    float m_Time;

    // The chevron points down. Rotate copies around a stationary gold pin.
    static bool Inside(int x, int y, bool pin)
    {
        if (pin) return Mathf.Abs(x) + Mathf.Abs(y) <= 4;
        int d = y + 4 - Mathf.Abs(x);
        return Mathf.Abs(x) <= 6 && d >= 0 && d <= 3;
    }

    Sprite Stamp(int offset, bool pin)
    {
        for (int y = -8; y <= 8; y++)
        for (int x = -8; x <= 8; x++)
        {
            Color32 pixel = Color.clear;
            if (Inside(x, y, pin))
                pixel = pin ? new Color32(255, 229, 121, 255)
                    : y + 4 - Mathf.Abs(x) < 2 ? new Color32(216, 255, 221, 255) : new Color32(70, 221, 161, 255);
            else if (Inside(x - 1, y, pin) || Inside(x + 1, y, pin) ||
                     Inside(x, y - 1, pin) || Inside(x, y + 1, pin))
                pixel = new Color32(12, 37, 44, 245);
            m_Atlas.SetPixel(offset + x + 8, y + 8, pixel);
        }
        return Sprite.Create(m_Atlas, new Rect(offset, 0, 17, 17), Vector2.one * .5f, 34, 0, SpriteMeshType.FullRect);
    }

    void Awake()
    {
        transform.localScale = Vector3.one;
        m_Atlas = new Texture2D(34, 17, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        m_Arrow = Stamp(0, false);
        m_Pin = Stamp(17, true);
        m_Atlas.Apply(false, true);
        m_Centre = GetComponent<SpriteRenderer>();
        m_Centre.sprite = m_Pin;
        m_Centre.sortingOrder = 1001;
        for (int i = 0; i < m_Arrows.Length; i++)
        {
            var arrow = new GameObject("Move chevron").AddComponent<SpriteRenderer>();
            arrow.transform.SetParent(transform, false);
            arrow.transform.localRotation = Quaternion.Euler(0, 0, 90 * i);
            arrow.sprite = m_Arrow;
            arrow.sortingOrder = 1000;
            m_Arrows[i] = arrow;
        }
    }

    internal void Play(Vector2 point)
    {
        transform.position = point;
        m_Time = 0;
        gameObject.SetActive(true);
        Draw(0);
    }

    void Update()
    {
        m_Time += Time.deltaTime;
        if (m_Time >= m_Lifetime) gameObject.SetActive(false);
        else Draw(m_Time / m_Lifetime);
    }

    void Draw(float t)
    {
        float approach = Mathf.Clamp01(t / .4f);
        float impact = Mathf.Clamp01((t - .4f) / .26f);
        float bounce = Mathf.Sin(impact * Mathf.PI);
        float radius = Mathf.Lerp(.74f, .21f, approach * approach) + bounce * .075f;
        var tint = new Color(1, 1, 1, Mathf.Clamp01((.84f - t) / .32f));
        foreach (var arrow in m_Arrows)
        {
            arrow.transform.localPosition = arrow.transform.localRotation * (Vector3.up * radius);
            arrow.color = tint;
        }
        m_Centre.color = new Color(1, 1, 1, Mathf.Clamp01((1 - t) / .3f));
    }

    void OnDestroy()
    {
        Destroy(m_Arrow);
        Destroy(m_Pin);
        Destroy(m_Atlas);
    }
}
