using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class MainMenuButtonMotion : MonoBehaviour, IPointerEnterHandler
{
    const float PunchDuration = 0.30f;
    const float WaveDuration = 0.90f;

    Button m_Button;
    TMP_Text m_Label;
    Vector3 m_BaseScale;
    float m_Punch = PunchDuration;
    float m_Wave = WaveDuration;
    float m_NextWave;

    void Awake()
    {
        m_Button = GetComponent<Button>();
        m_Label = GetComponentInChildren<TMP_Text>(true);
        m_BaseScale = transform.localScale;
    }

    void OnEnable() => m_NextWave = Time.unscaledTime + Random.Range(3f, 7f);

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!m_Button.IsInteractable()) return;
        m_Punch = 0f;
        m_Wave = 0f;
    }

    void LateUpdate()
    {
        if (!m_Button.IsInteractable())
        {
            if (m_Punch < PunchDuration) ResetPunch();
            if (m_Wave < WaveDuration) ResetWave();
            return;
        }

        if (m_Punch < PunchDuration)
        {
            m_Punch = Mathf.Min(PunchDuration, m_Punch + Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            float t = m_Punch / PunchDuration;
            float offset = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * 0.085f;
            transform.localScale = t < 1f ? m_BaseScale * (1f + offset) : m_BaseScale;
        }

        if (m_Label == null) return;
        if (m_Wave >= WaveDuration)
        {
            if (Time.unscaledTime < m_NextWave) return;
            m_Wave = 0f;
        }
        m_Wave = Mathf.Min(WaveDuration, m_Wave + Time.unscaledDeltaTime);
        if (m_Wave >= WaveDuration)
        {
            ResetWave();
            return;
        }

        // Rebuild the flat mesh before applying this frame's offsets.
        m_Label.ForceMeshUpdate();
        var info = m_Label.textInfo;
        float progress = m_Wave / WaveDuration;
        for (int i = 0; i < info.characterCount; i++)
        {
            var character = info.characterInfo[i];
            if (!character.isVisible) continue;
            var vertices = info.meshInfo[character.materialReferenceIndex].vertices;
            float lift = 3.5f * Mathf.Sin(progress * Mathf.PI) * Mathf.Sin(progress * 12f - i * 0.75f);
            for (int j = 0; j < 4; j++) vertices[character.vertexIndex + j].y += lift;
        }
        m_Label.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    void ResetPunch()
    {
        m_Punch = PunchDuration;
        transform.localScale = m_BaseScale;
    }

    void ResetWave()
    {
        m_Wave = WaveDuration;
        m_NextWave = Time.unscaledTime + Random.Range(6f, 11f);
        if (m_Label != null) m_Label.SetVerticesDirty();
    }

    void OnDisable()
    {
        ResetPunch();
        ResetWave();
    }
}