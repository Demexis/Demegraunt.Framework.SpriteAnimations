using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Demegraunt.Framework.Editor {
    /// <summary>
    /// Shows next animation settings only when they can take effect: for non-looping animations,
    /// and only the field that matches the selected <see cref="SpriteAnimationNextMode"/>.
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

            var loop = property.FindPropertyRelative(LoopPath);
            var nextMode = property.FindPropertyRelative(NextModePath);

            var loopField = new PropertyField(loop);
            var nextModeField = new PropertyField(nextMode);
            var nextNameField = new PropertyField(property.FindPropertyRelative(NextAnimationNamePath));
            var nextContainerField = new PropertyField(property.FindPropertyRelative(NextAnimationContainerPath));

            foldout.Add(new PropertyField(property.FindPropertyRelative(FrameSpritesPath)));
            foldout.Add(new PropertyField(property.FindPropertyRelative(AnimationNamePath)));
            foldout.Add(loopField);
            foldout.Add(new PropertyField(property.FindPropertyRelative(SpeedPath)));
            foldout.Add(nextModeField);
            foldout.Add(nextNameField);
            foldout.Add(nextContainerField);

            loopField.RegisterValueChangeCallback(_ => RefreshVisibility());
            nextModeField.RegisterValueChangeCallback(_ => RefreshVisibility());
            RefreshVisibility();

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

        private static void SetVisible(VisualElement element, bool isVisible) {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static string GetBackingFieldPath(string propertyName) {
            return $"<{propertyName}>k__BackingField";
        }
    }
}
