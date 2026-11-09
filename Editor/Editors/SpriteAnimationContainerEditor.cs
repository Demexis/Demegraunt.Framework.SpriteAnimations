using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Demegraunt.Framework.Editor {
    [CustomEditor(typeof(SpriteAnimationContainer))]
    internal sealed class SpriteAnimationContainerEditor : UnityEditor.Editor {
        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            var spriteAnimation = (SpriteAnimationContainer)target;
            var lengthField = new TextField("Animation Length") {
                isReadOnly = true,
                value = GetLengthString(spriteAnimation)
            };
            lengthField.AddToClassList(TextField.alignedFieldUssClassName);
            root.Add(lengthField);

            lengthField.TrackSerializedObjectValue(serializedObject, _ => {
                lengthField.SetValueWithoutNotify(GetLengthString(spriteAnimation));
            });

            return root;
        }

        private static string GetLengthString(SpriteAnimationContainer spriteAnimation) {
            return spriteAnimation.SpriteAnimation.GetAnimationLength().ToString("F3");
        }
    }
}
