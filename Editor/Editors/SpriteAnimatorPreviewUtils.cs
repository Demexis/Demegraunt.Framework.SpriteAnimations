using System.Collections.Generic;
using System.Linq;

namespace Demegraunt.Framework.Editor {
    internal static class SpriteAnimatorPreviewUtils {
        /// <summary>The animator's animations and its containers' ones, read lazily: edits in the inspector show up without rebuilding.</summary>
        public static IEnumerable<SpriteAnimation> GetAnimations(SpriteAnimator animator) {
            var own = animator.Animations ?? Enumerable.Empty<SpriteAnimation>();
            var fromContainers = (animator.AnimationContainers ?? Enumerable.Empty<SpriteAnimationContainer>())
                .Where(container => container != null && container.SpriteAnimation != null)
                .Select(container => container.SpriteAnimation);
            return own.Where(animation => animation != null).Concat(fromContainers);
        }
    }
}
