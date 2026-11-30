using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Demegraunt.Framework.Editor {
    /// <summary>
    /// Shows next animation settings only when they can take effect: for non-looping animations,
    /// and only the field that matches the selected <see cref="SpriteAnimationNextMode"/>.
    /// Also shows the playback FPS and the length of one pass in seconds, taking the animation speed into account.
    /// </summary>
    [CustomPropertyDrawer(typeof(SpriteAnimation))]
    internal sealed class SpriteAnimationDrawer : PropertyDrawer {
        private static readonly string FrameSpritesPath = GetBackingFieldPath(nameof(SpriteAnimation.FrameSprites));
        private static readonly string AnimationNamePath = GetBackingFieldPath(nameof(SpriteAnimation.AnimationName));
        private static readonly string LoopPath = GetBackingFieldPath(nameof(SpriteAnimation.Loop));
        private static readonly string SpeedPath = GetBackingFieldPath(nameof(SpriteAnimation.Speed));
        private static readonly string NextModePath = GetBackingFieldPath(nameof(SpriteAnimation.NextMode));
        private static readonly string NextAnimationNamePath = GetBackingFieldPath(nameof(SpriteAnimation.NextAnimationName));
        private static readonly string NextAnimationContainerPath = GetBackingFieldPath(nameof(SpriteAnimation.NextAnimationContainer));

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var foldout = CreateFoldout(property.Copy());

            var frameSprites = property.FindPropertyRelative(FrameSpritesPath);
            var loop = property.FindPropertyRelative(LoopPath);
            var speed = property.FindPropertyRelative(SpeedPath);
            var nextMode = property.FindPropertyRelative(NextModePath);

            var loopField = new PropertyField(loop);
            var nextModeField = new PropertyField(nextMode);
            var nextNameField = new PropertyField(property.FindPropertyRelative(NextAnimationNamePath));
            var nextContainerField = new PropertyField(property.FindPropertyRelative(NextAnimationContainerPath));

            var fpsLabel = new Label(GetFpsString(speed));
            var lengthLabel = new Label(GetLengthString(frameSprites, speed));

            foldout.Add(new PropertyField(frameSprites));
            foldout.Add(new PropertyField(property.FindPropertyRelative(AnimationNamePath)));
            foldout.Add(loopField);
            foldout.Add(new PropertyField(speed));
            foldout.Add(fpsLabel);
            foldout.Add(lengthLabel);
            foldout.Add(nextModeField);
            foldout.Add(nextNameField);
            foldout.Add(nextContainerField);

            loopField.RegisterValueChangeCallback(_ => RefreshVisibility());
            nextModeField.RegisterValueChangeCallback(_ => RefreshVisibility());
            RefreshVisibility();

            // Sprites added to the list change only its size, so the whole object is tracked.
            lengthLabel.TrackSerializedObjectValue(property.serializedObject, _ => {
                fpsLabel.text = GetFpsString(speed);
                lengthLabel.text = GetLengthString(frameSprites, speed);
            });

            return foldout;

            void RefreshVisibility() {
                var canHaveNext = !loop.boolValue || loop.hasMultipleDifferentValues;
                var isModeKnown = canHaveNext && !nextMode.hasMultipleDifferentValues;
                var mode = (SpriteAnimationNextMode)nextMode.intValue;

                SetVisible(nextModeField, canHaveNext);
                SetVisible(nextNameField, isModeKnown && mode == SpriteAnimationNextMode.ByName);
                SetVisible(nextContainerField, isModeKnown && mode == SpriteAnimationNextMode.ByContainer);
            }
        }

        private Foldout CreateFoldout(SerializedProperty property) {
            var foldout = new Foldout {
                text = string.IsNullOrEmpty(preferredLabel) ? property.displayName : preferredLabel,
                value = property.isExpanded
            };

            // ChangeEvent<bool> from nested toggles bubbles up here too.
            foldout.RegisterValueChangedCallback(evt => {
                if (evt.target == foldout) {
                    property.isExpanded = evt.newValue;
                }
            });

            return foldout;
        }

        private static string GetFpsString(SerializedProperty speed) {
            if (speed.hasMultipleDifferentValues) {
                return "FPS: —";
            }

            return $"FPS: {SpriteAnimation.GetFramesPerSecond(speed.floatValue):0.##}";
        }

        private static string GetLengthString(SerializedProperty frameSprites, SerializedProperty speed) {
            if (frameSprites.hasMultipleDifferentValues || speed.hasMultipleDifferentValues) {
                return "Length: —";
            }

            var frameCount = frameSprites.arraySize;
            if (frameCount > 0 && Mathf.Approximately(speed.floatValue, 0f)) {
                return "Length: ∞ (speed is 0)";
            }

            var length = SpriteAnimation.GetAnimationLength(frameCount, speed.floatValue);
            return $"Length: {length:F3} s ({frameCount} frames)";
        }

        private static void SetVisible(VisualElement element, bool isVisible) {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static string GetBackingFieldPath(string propertyName) {
            return $"<{propertyName}>k__BackingField";
        }
    }
}
