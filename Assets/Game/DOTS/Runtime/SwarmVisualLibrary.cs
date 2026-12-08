using System;
using UnityEngine;

namespace RTS.DOTS
{
    [CreateAssetMenu(menuName = "RTS/DOTS/Swarm Visual Library")]
    public sealed class SwarmVisualLibrary : ScriptableObject
    {
        [Serializable]
        public class Visual
        {
            public string Name;
            public Sprite[] Idle, Move, Attack, Dead;
            public float FramesPerSecond = 10;
            public float Scale = 1;
            [Tooltip("Render-only foot offset before visual scale; current Tiny Swords 192px frames have feet 32px below the pivot at64PPU.")]
            public float FootOffset = -.5f;
            public bool RotateWithVelocity;

            public Sprite Frame(SwarmState state, float age, int offset)
            {
                Sprite[] frames = state switch
                {
                    SwarmState.Dead => Dead,
                    SwarmState.Attacking => Attack,
                    SwarmState.Idle => Idle,
                    _ => Move
                };
                if (frames == null || frames.Length == 0) frames = Idle;
                if (frames == null || frames.Length == 0) return null;
                int frame = Mathf.Max(0, (int)(age * FramesPerSecond));
                // A strike plays once per StateTimer reset; looping during cooldown shows phantom hits.
                return frames[state is SwarmState.Dead or SwarmState.Attacking ? Mathf.Min(frame, frames.Length - 1) : (frame + offset) % frames.Length];
            }
        }
        public Visual[] Visuals = Array.Empty<Visual>();
    }
}
