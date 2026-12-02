using TMPro;
using UnityEngine;

public class TextPopup : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_Text;
    [SerializeField] private float m_Duration = 1f;
    [SerializeField] private AnimationCurve m_FontSizeCurve;
    [SerializeField] private AnimationCurve m_XOffsetCurve;
    [SerializeField] private AnimationCurve m_YOffsetCurve;
    [SerializeField] private AnimationCurve m_AlphaCurve;
    private float elapsedTime = 0f;
    private int m_RandomXDirection = 1;
    private TextPopupController m_Owner;
    private float m_InitialFontSize;
    internal TextPopupController.Priority DisplayPriority { get; private set; }

    void Awake()
    {
        m_InitialFontSize = m_Text.fontSize;
    }

    internal void Show(TextPopupController owner, TextPopupController.Priority priority,
        string text, Color color, Vector3 position)
    {
        m_Owner = owner;
        DisplayPriority = priority;
        elapsedTime = 0f;
        m_RandomXDirection = Random.Range(-1, 2);
        transform.position = position;
        m_Text.fontSize = m_InitialFontSize;
        m_Text.text = text;
        m_Text.color = color;
        gameObject.SetActive(true);
    }
    private void Update()
    {
        elapsedTime += Time.deltaTime;
        var normalizedTime = elapsedTime / m_Duration;
        if (normalizedTime >= 1f)
        {
            m_Owner.Release(this);
            return;
        }
        var alpha = m_AlphaCurve.Evaluate(normalizedTime);
        m_Text.fontSize += m_FontSizeCurve.Evaluate(normalizedTime) / 6;
        m_Text.color = new Color(m_Text.color.r, m_Text.color.g, m_Text.color.b, alpha);
        float xOffset = m_XOffsetCurve.Evaluate(normalizedTime) * m_RandomXDirection;
        float yOffset = m_YOffsetCurve.Evaluate(normalizedTime);

        transform.position += new Vector3(xOffset, yOffset, 0f) * Time.deltaTime;
    }
}
