using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class MainMenuButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    const float PunchDuration = 0.30f;
    const float WaveDuration = 0.90f;

    Button m_Button;
    TMP_Text m_Label;
    Vector3 m_BaseScale;
    float m_Punch = PunchDuration;
    float m_Wave = WaveDuration;
    float m_NextWave;
    bool m_Hover;
    Quaternion m_Rest;
    float m_Tilt;

    void Awake()
    {
        m_Button = GetComponent<Button>();
        m_Label = GetComponentInChildren<TMP_Text>(true);
        m_BaseScale = transform.localScale;
        m_Rest = transform.localRotation;
    }

    public bool Hovered => m_Hover;

    void Start()
    {
        if (!m_Button.image) return;
        var border = m_Button.image.transform.Find("Bloom rim");
        if (!border || !border.gameObject.activeSelf) return;
        var canvas = m_Button.image.canvas.rootCanvas;
        var overlay = canvas.transform.Find("MenuBloom");
        ResearchTreeBloom bloom;
        if (overlay)
        {
            bloom = overlay.GetComponent<ResearchTreeBloom>();
            if (!overlay.gameObject.activeSelf)
            {
                overlay.gameObject.SetActive(true);
                bloom.Initialize(bloom.GetComponent<RawImage>(), (RectTransform)overlay, true);
            }
        }
        else
        {
            bloom = Instantiate(Resources.Load<ResearchTreeBloom>("UI/MenuBloom"), canvas.transform);
            bloom.name = "MenuBloom";
            bloom.Initialize(bloom.GetComponent<RawImage>(), (RectTransform)bloom.transform, true);
        }
        bloom.AddFrame(border.GetComponent<Image>(), control: m_Button);
    }

    void OnEnable() => m_NextWave = Time.unscaledTime + Random.Range(3f, 7f);

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!m_Button.IsInteractable()) return;
        m_Hover = true;
        m_Punch = 0f;
        m_Wave = 0f;
    }

    public void OnPointerExit(PointerEventData eventData) => m_Hover = false;

    void LateUpdate()
    {
        float tilt = m_Hover && m_Button.IsInteractable() ? Mathf.Min(4, 700f / Mathf.Max(1, ((RectTransform)transform).rect.width)) : 0;
        if (m_Tilt != tilt)
        {
            m_Tilt = Mathf.MoveTowards(m_Tilt, tilt, Time.unscaledDeltaTime * 36);
            transform.localRotation = m_Rest * Quaternion.Euler(0, 0, m_Tilt);
        }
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
        m_Hover = false;
        m_Tilt = 0;
        transform.localRotation = m_Rest;
        ResetPunch();
        ResetWave();
    }
}
