using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public sealed class LoadingActor : MonoBehaviour
{
    public LoadingArt.Item Clip;
    [Min(.01f)] public float Cycle = 1.2f;
    public Vector2 Travel;
    [Min(.01f)] public float FlightPeriod = 1.45f;
    [Range(0, 1)] public float LaunchPhase = .45f;
    [Range(.01f, 1)] public float FlightFraction = .48f;

    RawImage image;
    Vector2 origin;
    LoadingArt.Sequence sequence;
    int previous = -1;

    public void Bind(LoadingArt art)
    {
        image = GetComponent<RawImage>();
        origin = image.rectTransform.anchoredPosition;
        sequence = art.Clips[(int)Clip];
    }

    public void Sample(float time)
    {
        if (Travel != Vector2.zero)
        {
            float phase = Mathf.Repeat(time / FlightPeriod - LaunchPhase, 1);
            image.enabled = phase < FlightFraction;
            image.rectTransform.anchoredPosition = origin + Travel * (phase / FlightFraction);
        }
        int frame = (int)(Mathf.Repeat(time / Cycle, 1) * sequence.Frames.Length) % sequence.Frames.Length;
        if (frame == previous) return;
        previous = frame;
        image.texture = sequence.Textures[frame];
        image.uvRect = sequence.Frames[frame];
    }
}
