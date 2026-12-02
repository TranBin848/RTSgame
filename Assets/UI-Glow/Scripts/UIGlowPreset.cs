using UnityEngine;

namespace RTS.UIGlow
{
    [CreateAssetMenu(menuName = "UI/Glow Preset")]
    public sealed class UIGlowPreset : ScriptableObject
    {
        public Color Color = Color.white;
        [Range(0, 1)] public float Intensity = .5f;
        [Tooltip("Extra canvas units on each side of the target Image.")]
        [Min(0)] public float ImagePadding = 36;
        [Tooltip("Draw the glow from the target Image mesh and sprite alpha.")]
        public bool UseSourceShape;
        public Sprite GlowSprite;
        public RTS.Glow.GlowRhythm Rhythm;
        public float CurrentIntensity => Intensity * (Rhythm != null ? Rhythm.Strength : 1f);
        [Range(0, 1)] public float TextSpread = .72f;
        [Range(0, 1)] public float TextSoftness = .76f;
    }
}
