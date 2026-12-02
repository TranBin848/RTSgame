using UnityEngine;

namespace RTS.Glow
{
    [CreateAssetMenu(menuName = "RTS/Glow/Rhythm")]
    public sealed class GlowRhythm : ScriptableObject
    {
        [SerializeField, Range(0, 1)] float m_Minimum = .5f;
        [SerializeField, Min(.1f)] float m_Period = 2;
        int m_Frame = -1;
        float m_Value;

        public float Strength
        {
            get
            {
                if (!Application.isPlaying) return 1;
                if (m_Frame != Time.frameCount)
                {
                    m_Frame = Time.frameCount;
                    float period = Mathf.Max(.1f, m_Period);
                    float phase = (float)(Time.timeAsDouble % period / period);
                    m_Value = Mathf.Lerp(m_Minimum, 1, .5f + .5f * Mathf.Cos(2 * Mathf.PI * phase));
                }
                return m_Value;
            }
        }

        void OnEnable() => m_Frame = -1;
    }
}
