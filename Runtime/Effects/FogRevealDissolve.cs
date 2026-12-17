using UnityEngine;

namespace CodingRiver.FogOfWar
{
    /// <summary>Animates the last explicitly selected rectangle on a second, UV-aligned surface.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class FogRevealDissolve : MonoBehaviour
    {
        private static readonly int Progress = Shader.PropertyToID("_revealProgress");
        private static readonly int RevealRect = Shader.PropertyToID("_DissolveRect");

        private static readonly int Before = Shader.PropertyToID("_DissolveBefore");
        private static readonly int After = Shader.PropertyToID("_DissolveAfter");
        private Texture2D previous;
        private MeshRenderer target;
        private MaterialPropertyBlock properties;
        private float started;
        private float duration;

        public bool IsPlaying => duration > 0f;

        public void Play(ExplorationFogMask mask, RectInt rect, float seconds)
        {
            if (mask == null) throw new System.ArgumentNullException(nameof(mask));
            if (!isActiveAndEnabled || !(seconds > 0) || float.IsInfinity(seconds) ||
                rect.width <= 0 || rect.height <= 0)
            {
                Stop();
                return;
            }

            ResolveRenderer();
            if (previous == null || previous.width != mask.Bounds.width || previous.height != mask.Bounds.height)
            {
                ReleasePrevious();
                previous = new Texture2D(mask.Bounds.width, mask.Bounds.height, TextureFormat.Alpha8, false, true)
                {
                    name = "Fog before unlock",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.DontSave
                };
            }
            mask.CopyPreviousTo(previous);
            var uv = mask.NormalizeRect(rect);
            target.GetPropertyBlock(properties);
            properties.SetTexture(Before, previous);
            properties.SetTexture(After, mask.Texture);
            properties.SetVector(RevealRect, new Vector4(uv.xMin, uv.yMin, uv.xMax, uv.yMax));
            properties.SetFloat(Progress, 0);
            target.SetPropertyBlock(properties);
            started = Time.unscaledTime;
            duration = seconds;
            target.enabled = true;
        }

        public void Stop()
        {
            duration = 0;
            ResolveRenderer();
            if (target != null) target.enabled = false;
        }

        private void ReleasePrevious()
        {
            if (previous == null) return;
            if (Application.isPlaying) Destroy(previous);
            else DestroyImmediate(previous);
            previous = null;
        }

        private void OnDestroy() => ReleasePrevious();
        private void Awake() => Stop();
        private void OnDisable() => Stop();

        private void Update()
        {
            if (!IsPlaying) return;
            float progress = (Time.unscaledTime - started) / duration;
            if (progress >= 1f)
            {
                Stop();
                return;
            }

            target.GetPropertyBlock(properties);
            properties.SetFloat(Progress, progress);
            target.SetPropertyBlock(properties);
        }

        private void ResolveRenderer()
        {
            if (target == null) target = GetComponent<MeshRenderer>();
            properties ??= new MaterialPropertyBlock();
        }
    }
}
