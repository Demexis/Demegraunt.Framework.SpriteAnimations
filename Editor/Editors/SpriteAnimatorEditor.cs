using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Demegraunt.Framework.Editor {
    [CustomEditor(typeof(SpriteAnimator))]
    internal sealed class SpriteAnimatorEditor : UnityEditor.Editor {
        private const long DEBUG_REFRESH_INTERVAL_MS = 100;

        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            var spriteAnimator = (SpriteAnimator)target;
            var debugField = new TextField("Debug") {
                isReadOnly = true,
                multiline = true,
                value = GetDebugString(spriteAnimator)
            };
            debugField.AddToClassList(TextField.alignedFieldUssClassName);
            root.Add(debugField);

            root.schedule.Execute(() => {
                if (spriteAnimator != null) {
                    debugField.SetValueWithoutNotify(GetDebugString(spriteAnimator));
                }
            }).Every(DEBUG_REFRESH_INTERVAL_MS);

            return root;
        }

        private string GetDebugString(SpriteAnimator spriteAnimator) {
            var str = string.Empty;
            if (spriteAnimator.SpriteAnimationPlayer == null) {
                str += "[NO PLAYER]";
            } else if (spriteAnimator.SpriteAnimationPlayer.Playback == null) {
                str += "[NO PLAYBACK]";
            } else {
                str += spriteAnimator.SpriteAnimationPlayer.Playback.animation.AnimationName;
                str += $"\nPlayback index: {spriteAnimator.SpriteAnimationPlayer.Playback.Index}";
                str += $"\nPlayback timer: {spriteAnimator.SpriteAnimationPlayer.Playback.Timer}";
                str += $"\nFrames count: {spriteAnimator.SpriteAnimationPlayer.Playback.animation.FrameSprites?.Count}";
            }

            return str;
        }
    }
}
