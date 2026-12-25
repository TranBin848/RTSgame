using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[CreateAssetMenu(menuName = "Game/Presentation/Environment Palette")]
public sealed class EnvironmentPresentationDefinition : ScriptableObject
{
    public Sprite[] BuildingBlast1, BuildingBlast2;
    [Serializable]
    public struct Palette
    {
        public Color Filter;
        [Range(.55f, 1.2f)] public float Intensity;
        [Range(0, .4f)] public float Vignette;
        [Range(0, 1)] public float SpriteBrightnessBoost;
        [Range(0, 3)] public float BloomIntensity;

        public static Palette Lerp(Palette a, Palette b, float t) => new()
        {
            Filter = Color.Lerp(a.Filter, b.Filter, t),
            Intensity = Mathf.Lerp(a.Intensity, b.Intensity, t),
            Vignette = Mathf.Lerp(a.Vignette, b.Vignette, t),
            SpriteBrightnessBoost = Mathf.Lerp(a.SpriteBrightnessBoost, b.SpriteBrightnessBoost, t),
            BloomIntensity = Mathf.Lerp(a.BloomIntensity, b.BloomIntensity, t)
        };
    }

    public Palette Day = new() { Filter = new Color(1, .98f, .91f), Intensity = 1, Vignette = .06f };
    public Palette Dusk = new() { Filter = new Color(1, .76f, .64f), Intensity = .9f, Vignette = .16f };
    public Palette Night = new()
    {
        Filter = new Color(.68f, .76f, 1), Intensity = .72f, Vignette = .22f,
        SpriteBrightnessBoost = .85f, BloomIntensity = 1.4f
    };
    [Tooltip("Blend to the next palette during the final fraction of each phase; uses the gameplay clock.")]
    [Range(.05f, 1)] public float TransitionFraction = .2f;
    [Header("HUD clock fill")]
    public Color ClockDay = new(1f, .94f, .66f);
    public Color ClockDusk = new(1f, .64f, .47f);
    public Color ClockNight = new(.59f, .50f, .95f);
    [Header("Night lighting and VFX budgets")]
    public Material NightGlowMaterial;
    [Header("E5 depth and contact presentation")]
    public Material FootDepthMaterial;
    public Material ContactShadowMaterial;
    public GameplayShadowSettings SilhouetteShadows;
    public Color WarmEmissive = new(1, .64f, .28f);
    [Range(0, 8)] public int LocalLightBudget = 8;
    [Range(0, 128)] public int TransientVfxBudget = 32;

    public Palette Evaluate(DayNightPhase phase, float progress)
    {
        float t = PhaseBlend(progress);
        return phase switch
        {
            DayNightPhase.Day => Palette.Lerp(Day, Dusk, t),
            DayNightPhase.Dusk => Palette.Lerp(Dusk, Night, t),
            _ => Palette.Lerp(Night, Day, t)
        };
    }

    internal static (DayNightPhase Phase, float Progress) PhaseAtHour(float hour)
    {
        if (hour >= 6 && hour < 16) return (DayNightPhase.Day, (hour - 6) / 10);
        if (hour >= 16 && hour < 19) return (DayNightPhase.Dusk, (hour - 16) / 3);
        return (DayNightPhase.Night, Mathf.Repeat(hour - 19, 24) / 11);
    }

    public Color EvaluateClockFill(DayNightPhase phase, float progress)
    {
        return phase switch
        {
            DayNightPhase.Day => Color.Lerp(ClockDay, ClockDusk, PhaseBlend(progress)),
            DayNightPhase.Dusk => Color.Lerp(ClockDusk, ClockNight, PhaseBlend(progress)),
            _ => ClockNight
        };
    }

    public static Bloom ConfigureBloom(VolumeProfile profile)
    {
        if (!profile.TryGet(out Bloom bloom))
            bloom = profile.Add<Bloom>(false);
        bloom.active = true;
        bloom.threshold.Override(.78f);
        bloom.scatter.Override(.42f);
        bloom.maxIterations.Override(4);
        return bloom;
    }

    float PhaseBlend(float progress)
    {
        progress = float.IsFinite(progress) ? Mathf.Clamp01(progress) : 0f;
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f - TransitionFraction, 1f, progress));
    }

    public void Validate()
    {
        foreach (var palette in new[] { Day, Dusk, Night })
            if (!float.IsFinite(palette.Intensity) || palette.Intensity < .55f || palette.Intensity > 1.2f
                || !float.IsFinite(palette.Vignette) || palette.Vignette < 0 || palette.Vignette > .4f
                || !ValidStrength(palette.SpriteBrightnessBoost)
                || !float.IsFinite(palette.BloomIntensity) || palette.BloomIntensity < 0 || palette.BloomIntensity > 3
                || !ValidColor(palette.Filter))
                throw new InvalidOperationException("Environment palette has invalid color, intensity or vignette.");
        if (!float.IsFinite(TransitionFraction) || TransitionFraction < .05f || TransitionFraction > 1
            || !ValidColor(WarmEmissive) || LocalLightBudget < 0 || LocalLightBudget > 8
            || TransientVfxBudget < 0 || TransientVfxBudget > 128)
            throw new InvalidOperationException("Environment transition or presentation budget is invalid.");
    }

    static bool ValidStrength(float value) => float.IsFinite(value) && value >= 0 && value <= 1;

    static bool ValidColor(Color c) => float.IsFinite(c.r) && float.IsFinite(c.g) && float.IsFinite(c.b)
        && c.r >= 0 && c.g >= 0 && c.b >= 0 && c.r <= 1 && c.g <= 1 && c.b <= 1 && c.a == 1;
}
