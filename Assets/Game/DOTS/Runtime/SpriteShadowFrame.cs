using UnityEngine;

namespace RTS.DOTS
{
    // Presentation snapshot only: no gameplay MonoBehaviour dependencies in RTS.DOTS.
    public struct SpriteShadowFrame
    {
        public Texture Texture;
        public Vector4 UV;
        public Vector2 Min, Size, Foot, Flip;
        public Matrix4x4 LocalToWorld;
        public float HeightOffset, Shake, Opacity;
        public bool CinematicReveal;
    }
}
