using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class SceneryFlipbook : MonoBehaviour
{
    public Sprite[] Frames;
    public float FramesPerSecond;
    public bool Loop;
    SpriteRenderer m_View;
    float m_Time;
    int m_Frame;

    void OnEnable()
    {
        m_View = GetComponent<SpriteRenderer>();
        m_Time = Loop ? Mathf.Repeat(transform.position.x * .37f + transform.position.y * .61f, 1f) : 0;
        m_Frame = -1;
        Draw();
    }

    void Update()
    {
        m_Time += Time.deltaTime;
        Draw();
    }

    void Draw()
    {
        if (Frames == null || Frames.Length == 0) return;
        int frame = Mathf.FloorToInt(m_Time * FramesPerSecond);
        if (!Loop && frame >= Frames.Length) { gameObject.SetActive(false); return; }
        frame %= Frames.Length;
        if (frame == m_Frame) return;
        m_View.sprite = Frames[frame];
        m_Frame = frame;
    }
}
