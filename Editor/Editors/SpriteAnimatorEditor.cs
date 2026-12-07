using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Demegraunt.Framework.Editor {
    [CustomEditor(typeof(SpriteAnimator))]
    internal sealed class SpriteAnimatorEditor : UnityEditor.Editor {
        private const long DEBUG_REFRESH_INTERVAL_MS = 100;
        private const long PREVIEW_TICK_MS = 16;
        private const float PREVIEW_IMAGE_HEIGHT = 128f;

        private SpriteAnimatorPreview preview;

        // Survive inspector rebuilds while the object stays selected.
        private int selectedAnimationIndex = -1;
        private float previewSpeed = -1f;
        private bool showInScene;

        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            var spriteAnimator = (SpriteAnimator)target;
            if (targets.Length == 1) {
                root.Add(CreatePreviewGUI(spriteAnimator));
            }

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

        private void OnDisable() {
            DisposePreview();
        }

        private VisualElement CreatePreviewGUI(SpriteAnimator spriteAnimator) {
            DisposePreview();
            if (previewSpeed < 0f) {
                previewSpeed = spriteAnimator.Speed;
            }

            preview = new SpriteAnimatorPreview(spriteAnimator);
            var ownPreview = preview;
            var animations = new List<SpriteAnimation>();

            var foldout = new Foldout { text = "Preview", value = true };
            foldout.style.marginTop = 6;

            var playModeHelp = new HelpBox("Preview works in Edit Mode. In Play Mode the component plays by itself.", HelpBoxMessageType.Info);
            foldout.Add(playModeHelp);

            var animationField = new DropdownField("Animation");
            animationField.AddToClassList(BaseField<string>.alignedFieldUssClassName);
            animationField.RegisterValueChangedCallback(_ => {
                selectedAnimationIndex = animationField.index;
                if (preview is { IsPlaying: true }) {
                    PlaySelected();
                }
            });
            foldout.Add(animationField);

            var speedField = new FloatField("Speed") { value = previewSpeed, tooltip = "Preview only, the component's Speed is not changed." };
            speedField.AddToClassList(BaseField<float>.alignedFieldUssClassName);
            speedField.RegisterValueChangedCallback(evt => {
                previewSpeed = Mathf.Max(0f, evt.newValue);
                preview?.SetSpeed(previewSpeed);
            });
            foldout.Add(speedField);

            var showInSceneToggle = new Toggle("Show in Scene") {
                value = showInScene,
                tooltip = "Draw the frames over the SpriteRenderer in the Scene view. Uses a temporary object that is never saved; " +
                          "the SpriteRenderer itself is not modified."
            };
            showInSceneToggle.AddToClassList(BaseField<bool>.alignedFieldUssClassName);
            showInSceneToggle.RegisterValueChangedCallback(evt => {
                showInScene = evt.newValue;
                if (preview is { HasOutput: true }) {
                    preview.SetShowInScene(showInScene);
                }
            });
            foldout.Add(showInSceneToggle);

            var buttons = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 2 } };
            var playButton = new Button(PlaySelected) { text = "Play", style = { flexGrow = 1 } };
            var stopButton = new Button(() => preview?.Stop()) { text = "Stop", style = { flexGrow = 1 } };
            buttons.Add(playButton);
            buttons.Add(stopButton);
            foldout.Add(buttons);

            var image = new Image {
                scaleMode = ScaleMode.ScaleToFit,
                style = {
                    height = PREVIEW_IMAGE_HEIGHT,
                    marginTop = 4,
                    backgroundColor = new Color(0.16f, 0.16f, 0.16f)
                }
            };
            foldout.Add(image);

            var infoLabel = new Label { style = { unityTextAlign = TextAnchor.MiddleCenter, marginTop = 2 } };
            foldout.Add(infoLabel);


            void Refresh() {
                // A rebuilt inspector has its own preview; this one is stale.
                if (spriteAnimator == null || preview == null || preview != ownPreview) {
                    return;
                }

                var isPlayMode = EditorApplication.isPlayingOrWillChangePlaymode;
                playModeHelp.style.display = isPlayMode ? DisplayStyle.Flex : DisplayStyle.None;
                foreach (var element in new VisualElement[] { animationField, speedField, showInSceneToggle, buttons }) {
                    element.SetEnabled(!isPlayMode);
                }

                showInSceneToggle.SetEnabled(!isPlayMode && preview.CanShowInScene);

                RefreshChoices(spriteAnimator, animations, animationField);
                preview.Tick();

                image.sprite = preview.CurrentSprite;
                playButton.text = preview.IsPlaying ? "Restart" : "Play";
                stopButton.SetEnabled(!isPlayMode && preview.HasOutput);
                infoLabel.text = GetPreviewInfo(preview);
            }

            void PlaySelected() {
                if (preview == null || preview != ownPreview) {
                    return;
                }

                RefreshChoices(spriteAnimator, animations, animationField);
                if (animationField.index < 0 || animationField.index >= animations.Count) {
                    return;
                }

                preview.Play(animations[animationField.index], previewSpeed);
                preview.SetShowInScene(showInScene);
            }

            foldout.schedule.Execute(Refresh).Every(PREVIEW_TICK_MS);
            Refresh();
            return foldout;
        }

        private void RefreshChoices(SpriteAnimator spriteAnimator, List<SpriteAnimation> animations, DropdownField field) {
            animations.Clear();
            animations.AddRange(SpriteAnimatorPreviewUtils.GetAnimations(spriteAnimator));

            var choices = animations.Select((animation, i) => string.IsNullOrEmpty(animation.AnimationName) ? $"<unnamed {i}>" : animation.AnimationName).ToList();
            if (!field.choices.SequenceEqual(choices)) {
                field.choices = choices;
            }

            if (selectedAnimationIndex < 0 || selectedAnimationIndex >= choices.Count) {
                selectedAnimationIndex = Mathf.Max(0, animations.FindIndex(animation => animation.AnimationName == spriteAnimator.DefaultAnimationName));
            }

            if (choices.Count == 0) {
                field.SetValueWithoutNotify("<no animations>");
                return;
            }

            if (field.index != selectedAnimationIndex) {
                field.SetValueWithoutNotify(choices[selectedAnimationIndex]);
            }
        }

        private static string GetPreviewInfo(SpriteAnimatorPreview preview) {
            var playback = preview.Playback;
            if (playback?.animation == null) {
                return "Stopped";
            }

            var frames = playback.animation.FrameSprites?.Count ?? 0;
            var fps = SpriteAnimation.GetFramesPerSecond(playback.animation.Speed);
            return $"{playback.animation.AnimationName}   frame {playback.Index + 1}/{frames}   {fps:0.#} fps{(playback.animation.Loop ? "   loop" : string.Empty)}";
        }

        private void DisposePreview() {
            preview?.Dispose();
            preview = null;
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
