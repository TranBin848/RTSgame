using UnityEngine;

// Moves only the rendered sprite from the doorway to its valid simulation position.
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ProductionSpawnExit : MonoBehaviour
{
    const float Duration = .6f;
    SpriteRenderer m_Renderer;
    MaterialPropertyBlock m_Properties;
    Vector3 m_Offset;
    float m_Elapsed = Duration;

    public void Play(Vector3 doorway)
    {
        m_Renderer = GetComponent<SpriteRenderer>();
        m_Properties ??= new MaterialPropertyBlock();
        m_Offset = doorway - transform.position;
        m_Elapsed = 0;
        SetOffset(m_Offset);
    }

    void LateUpdate()
    {
        if (m_Elapsed >= Duration) return;
        m_Elapsed = Mathf.Min(Duration, m_Elapsed + Mathf.Min(Time.deltaTime, .05f));
        SetOffset(m_Offset * (1 - m_Elapsed / Duration));
    }

    void SetOffset(Vector3 offset)
    {
        m_Renderer.GetPropertyBlock(m_Properties);
        m_Properties.SetVector("_SpawnExitOffset", offset);
        m_Renderer.SetPropertyBlock(m_Properties);
    }

    void OnDisable()
    {
        m_Elapsed = Duration;
        if (m_Renderer != null) SetOffset(Vector3.zero);
    }
}
