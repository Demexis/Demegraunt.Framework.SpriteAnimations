using JetBrains.Annotations;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Demegraunt.Framework.Editor {
    /// <summary>
    /// Edit-mode preview of a <see cref="SpriteAnimator"/>'s animation that never touches serialized data.
    /// Playback runs on its own <see cref="SpriteAnimationPlayer"/>, not on the component's one.
    /// In the scene the frames are drawn by a temporary proxy object (HideAndDontSave, never saved with the scene or prefab)
    /// over the original SpriteRenderer, which is hidden with <see cref="Renderer.forceRenderingOff"/>: a runtime flag
    /// that is not serialized either. So nothing can end up in a prefab override or a diff.
    /// </summary>
    internal sealed class SpriteAnimatorPreview : IDisposable {
        private const string PROXY_NAME = "SpriteAnimatorPreview (proxy)";

        private static readonly HashSet<SpriteAnimatorPreview> Active = new();

        public bool IsPlaying => player.Playback != null;
        /// <summary>Playing, or holding the last frame of a finished animation until <see cref="Stop"/>.</summary>
        public bool HasOutput => IsPlaying || CurrentSprite != null;
        [CanBeNull] public Sprite CurrentSprite { get; private set; }
        [CanBeNull] public SpritePlayback Playback => player.Playback;

        private readonly SpriteAnimator animator;
        private readonly SpriteAnimationPlayer player;
        private readonly EditorTimer timer = new();

        private bool showInScene;
        [CanBeNull] private SpriteRenderer originalRenderer;
        [CanBeNull] private SpriteRenderer proxyRenderer;
        private bool originalForceRenderingOff;

        [InitializeOnLoadMethod]
        private static void InitializeOnLoad() {
            DestroyLeakedProxies();
            AssemblyReloadEvents.beforeAssemblyReload += DisposeAll;
            EditorApplication.playModeStateChanged += _ => DisposeAll();
            EditorApplication.quitting += DisposeAll;
            EditorSceneManager.sceneClosing += (_, _) => DisposeAll();
        }

        public SpriteAnimatorPreview(SpriteAnimator animator) {
            this.animator = animator;
            player = new SpriteAnimationPlayer(SpriteAnimatorPreviewUtils.GetAnimations(animator));
            player.SpriteChanged += OnSpriteChanged;
            Active.Add(this);
        }

        /// <summary>The scene preview is unavailable for prefab assets selected in the Project window: there is no scene object to draw over.</summary>
        public bool CanShowInScene => animator != null && !EditorUtility.IsPersistent(animator) && animator.GetComponent<SpriteRenderer>() != null;

        public void Play(ISpriteAnimation animation, float speed) {
            timer.SetEditorDeltaTime();
            player.Play(animation, speed);
        }

        public void Stop() {
            player.Stop();
            CurrentSprite = null;
            SetShowInScene(false);
        }

        public void SetSpeed(float speed) {
            player.Speed = speed;
        }

        public void SetShowInScene(bool show) {
            show &= CanShowInScene;
            if (show == showInScene) {
                return;
            }

            showInScene = show;
            if (show) {
                CreateProxy();
                UpdateProxy();
            } else {
                DestroyProxy();
            }
        }

        public void Tick() {
            timer.SetEditorDeltaTime();
            if (animator == null) {
                Dispose();
                return;
            }

            player.Update((float)timer.DeltaTime);
            if (showInScene) {
                UpdateProxy();
            }
        }

        public void Dispose() {
            player.Stop();
            player.SpriteChanged -= OnSpriteChanged;
            DestroyProxy();
            Active.Remove(this);
        }

        private void OnSpriteChanged(Sprite sprite) {
            CurrentSprite = sprite;
        }

        private void CreateProxy() {
            originalRenderer = animator.GetComponent<SpriteRenderer>();
            var proxy = new GameObject(PROXY_NAME, typeof(SpriteRenderer)) {
                hideFlags = HideFlags.HideAndDontSave
            };
            // Prefab Mode has its own scene; the proxy must be in it to be drawn there. As a root object it's not part of the prefab.
            SceneManager.MoveGameObjectToScene(proxy, animator.gameObject.scene);
            proxyRenderer = proxy.GetComponent<SpriteRenderer>();

            originalForceRenderingOff = originalRenderer!.forceRenderingOff;
            originalRenderer.forceRenderingOff = true;
            SceneView.RepaintAll();
        }

        private void UpdateProxy() {
            if (proxyRenderer == null || originalRenderer == null) {
                return;
            }

            var source = originalRenderer.transform;
            var proxyTransform = proxyRenderer.transform;
            proxyTransform.SetPositionAndRotation(source.position, source.rotation);
            proxyTransform.localScale = source.lossyScale;
            proxyRenderer.gameObject.layer = originalRenderer.gameObject.layer;

            proxyRenderer.sprite = CurrentSprite != null ? CurrentSprite : originalRenderer.sprite;
            proxyRenderer.sharedMaterial = originalRenderer.sharedMaterial;
            proxyRenderer.color = originalRenderer.color;
            proxyRenderer.flipX = originalRenderer.flipX;
            proxyRenderer.flipY = originalRenderer.flipY;
            proxyRenderer.drawMode = originalRenderer.drawMode;
            proxyRenderer.size = originalRenderer.size;
            proxyRenderer.maskInteraction = originalRenderer.maskInteraction;
            proxyRenderer.spriteSortPoint = originalRenderer.spriteSortPoint;
            proxyRenderer.sortingLayerID = originalRenderer.sortingLayerID;
            proxyRenderer.sortingOrder = originalRenderer.sortingOrder;
            proxyRenderer.renderingLayerMask = originalRenderer.renderingLayerMask;
            SceneView.RepaintAll();
        }

        private void DestroyProxy() {
            showInScene = false;
            if (originalRenderer != null) {
                originalRenderer.forceRenderingOff = originalForceRenderingOff;
            }

            if (proxyRenderer != null) {
                Object.DestroyImmediate(proxyRenderer.gameObject);
            }

            originalRenderer = null;
            proxyRenderer = null;
            SceneView.RepaintAll();
        }

        private static void DisposeAll() {
            foreach (var preview in new List<SpriteAnimatorPreview>(Active)) {
                preview.Dispose();
            }
        }

        /// <summary>Proxies left by an editor crash or an interrupted domain reload: HideAndDontSave objects outlive both.</summary>
        private static void DestroyLeakedProxies() {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>()) {
                if (go != null && go.name == PROXY_NAME && go.hideFlags == HideFlags.HideAndDontSave) {
                    Object.DestroyImmediate(go);
                }
            }
        }
    }
}
