using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class PhaseWarningTextMotion : MonoBehaviour
{
    TextMeshProUGUI m_Text;
    float m_Punch = 1;

    public void Play() => m_Punch = 0;

    void Awake() => m_Text = GetComponent<TextMeshProUGUI>();

    void LateUpdate()
    {
        m_Punch = Mathf.Min(1, m_Punch + Time.unscaledDeltaTime / .32f);
        m_Text.rectTransform.localScale = Vector3.one * (1 + .08f * Mathf.Sin(m_Punch * Mathf.PI) * (1 - m_Punch));
        m_Text.ForceMeshUpdate();
        var info = m_Text.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            var character = info.characterInfo[i];
            if (!character.isVisible) continue;
            var vertices = info.meshInfo[character.materialReferenceIndex].vertices;
            float lift = 2.3f * Mathf.Sin(Time.unscaledTime * 3.5f - i * .55f);
            for (int j = 0; j < 4; j++) vertices[character.vertexIndex + j].y += lift;
        }
        m_Text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }
}
