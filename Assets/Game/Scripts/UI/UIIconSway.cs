using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class UIIconSway : MonoBehaviour
{
    [SerializeField, Range(0, 15)] float m_Angle = 4.5f;
    [SerializeField, Min(0)] float m_BobPixels = 1.5f;
    [SerializeField, Min(0)] float m_Speed = 2.4f;
    RectTransform m_Rect;
    Vector2 m_Home;
    Quaternion m_Rotation;
    void Awake() { m_Rect = (RectTransform)transform; m_Home = m_Rect.anchoredPosition; m_Rotation = m_Rect.localRotation; }
    void Update()
    {
        float t = Time.time * m_Speed;
        m_Rect.anchoredPosition = m_Home + Vector2.up * (Mathf.Sin(t * .73f) * m_BobPixels);
        m_Rect.localRotation = m_Rotation * Quaternion.Euler(0, 0, Mathf.Sin(t) * m_Angle);
    }
    void OnDisable() { if (m_Rect != null) { m_Rect.anchoredPosition = m_Home; m_Rect.localRotation = m_Rotation; } }
}
