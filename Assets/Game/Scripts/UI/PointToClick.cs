using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class PointToClick : MonoBehaviour
{
    [SerializeField] float m_Lifetime = .5f;
    SpriteRenderer m_View;
    Texture2D m_Texture;
    Sprite m_Marker;
    float m_Time;

    // Four notched arcs and a pearl centre, with a one-pixel outline on grass or sand.
    static bool Ink(int x, int y)
    {
        int a = Mathf.Abs(x), b = Mathf.Abs(y);
        int radius = a * a + b * b;
        return a + b <= 3 || (radius >= 121 && radius <= 169 && Mathf.Min(a, b) >= 4)
            || (Mathf.Min(a, b) <= 2 && Mathf.Abs(Mathf.Max(a, b) - 9 - Mathf.Min(a, b)) <= 1);
    }

    void Awake()
    {
        m_View = GetComponent<SpriteRenderer>();
        m_Texture = new Texture2D(31, 31, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = -15; y <= 15; y++)
        for (int x = -15; x <= 15; x++)
        {
            Color32 pixel = Color.clear;
            if (Ink(x, y))
                pixel = Mathf.Abs(x) + Mathf.Abs(y) <= 3 ? new Color32(255, 235, 148, 255)
                    : y >= 0 ? new Color32(203, 255, 220, 255) : new Color32(94, 229, 177, 255);
            else if (Ink(x - 1, y) || Ink(x + 1, y) || Ink(x, y - 1) || Ink(x, y + 1))
                pixel = new Color32(12, 37, 44, 240);
            m_Texture.SetPixel(x + 15, y + 15, pixel);
        }
        m_Texture.Apply(false, true);
        m_View.sprite = m_Marker = Sprite.Create(m_Texture, new Rect(0, 0, 31, 31), Vector2.one * .5f, 30, 0, SpriteMeshType.FullRect);
        m_View.sortingOrder = 1000;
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
        float settle = Mathf.Clamp01(t / .52f);
        transform.localScale = Vector3.one * (.8f + .45f * (1 - settle) * (1 - settle) + .09f * Mathf.Sin(t * 3 * Mathf.PI));
        m_View.color = new Color(1, 1, 1, Mathf.Clamp01((1 - t) / .4f));
    }

    void OnDestroy()
    {
        Destroy(m_Marker);
        Destroy(m_Texture);
    }
}
