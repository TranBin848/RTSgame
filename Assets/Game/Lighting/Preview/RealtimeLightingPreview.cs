using UnityEngine;
using UnityEngine.Rendering.Universal;

// LightingLab source controls; shadows project each sprite silhouette onto virtual ground.
[ExecuteAlways]
public sealed class RealtimeLightingPreview : MonoBehaviour
{
    public enum PreviewMode { Sun, Torch, Both }
    public PreviewMode Mode = PreviewMode.Sun;
    public Light2D Ambient;
    public Light2D Sun;
    public Light2D Torch;
    [Range(0, 360)] public float SunAngle = 135;
    public Vector2 TorchPosition = new(-3, -2);
    public bool AnimateTorch = true;

    public ProjectedSpriteShadow[] Shadows;
    [Range(0, 2)] public float SunShadowLength = .65f;
    [Min(.1f)] public float TorchHeight = 7;

    void Update() => Refresh();
    public void Refresh()
    {
        if (Ambient == null || Sun == null || Torch == null) return;
        bool day = Mode != PreviewMode.Torch;
        Ambient.intensity = day ? .25f : .12f;
        Ambient.color = day ? new Color(.88f, .94f, 1) : new Color(.4f, .52f, .8f);
        Sun.enabled = day;
        Sun.shadowsEnabled = Torch.shadowsEnabled = false;
        float angle = SunAngle * Mathf.Deg2Rad;
        Sun.transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * 60;
        Torch.enabled = Mode != PreviewMode.Sun;
        float t = Application.isPlaying && AnimateTorch ? Time.time : 0;
        Torch.transform.localPosition = new Vector3(TorchPosition.x + Mathf.Sin(t * .7f) * 2, TorchPosition.y, 0);
        Torch.intensity = 1.2f + Mathf.Sin(t * 11.7f) * .025f + Mathf.Sin(t * 17.3f) * .02f;
        if (Shadows != null)
            foreach (var caster in Shadows)
                if (caster != null)
                    caster.SetLighting(-new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), SunShadowLength, day,
                        Torch.transform.position, TorchHeight, Torch.pointLightOuterRadius, Torch.enabled);
    }
}
