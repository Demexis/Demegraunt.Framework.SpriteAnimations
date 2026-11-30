using System;
using System.Collections.Generic;
using UnityEngine;
using Demegraunt.Framework.Internal;

namespace Demegraunt.Framework {
    [Serializable]
    public sealed class SpriteAnimation : ISpriteAnimation {
        [field: SerializeField] public List<Sprite> FrameSprites { get; set; } = new();
        [field: SerializeField] public string AnimationName { get; set; }
        [field: SerializeField] public bool Loop { get; set; }
        [field: SerializeField] public float Speed { get; set; } = 1;
        [field: SerializeField] public SpriteAnimationNextMode NextMode { get; set; }
        [field: SerializeField] public string NextAnimationName { get; set; }
        [field: SerializeField] public SpriteAnimationContainer NextAnimationContainer { get; set; }
        
        public float GetAnimationLength() {
            return GetAnimationLength(FrameSprites?.Count ?? 0, Speed);
        }

        /// <summary>
        /// Seconds one pass over <paramref name="frameCount"/> frames takes at <paramref name="speed"/>.
        /// </summary>
        public static float GetAnimationLength(int frameCount, float speed) {
            if (frameCount == 0) {
                return 0;
            }

            if (speed.IsApproximately(0)) {
                return float.MaxValue;
            }

            return SpritePlayback.ONE_FRAME_TIME * frameCount / speed;
        }

        public float GetFramesPerSecond() {
            return GetFramesPerSecond(Speed);
        }

        /// <summary>
        /// How many frames per second the animation plays at <paramref name="speed"/>.
        /// </summary>
        public static float GetFramesPerSecond(float speed) {
            return speed / SpritePlayback.ONE_FRAME_TIME;
        }
    }
}