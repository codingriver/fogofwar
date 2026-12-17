using UnityEngine;

namespace CodingRiver.FogOfWar
{
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class ExplorationFogRenderer : MonoBehaviour
    {
        private static readonly int MaskTex = Shader.PropertyToID("_MaskTex");
        private static readonly int WorldMaskTex = Shader.PropertyToID("_MaskTex3");
        private static readonly int BlurOffset = Shader.PropertyToID("_BlurOffset");
        private static readonly int RevealRect = Shader.PropertyToID("_RevealRect");
        private static readonly int RevealStrength = Shader.PropertyToID("_RevealStrength");

        [SerializeField] private bool softenEdges = true;

        private MeshRenderer target;
        private MaterialPropertyBlock properties;

        public ExplorationFogMask Mask { get; private set; }

        public ExplorationFogMask Initialize(RectInt bounds)
        {
            var next = new ExplorationFogMask(bounds, softenEdges);
            Mask?.Dispose();
            Mask = next;
            GetProperties();
            properties.SetTexture(MaskTex, Mask.Texture);
            properties.SetTexture(WorldMaskTex, Mask.Texture);
            properties.SetFloat(BlurOffset, 0.5f / Mathf.Max(bounds.width, bounds.height));
            properties.SetFloat(RevealStrength, 0);
            target.SetPropertyBlock(properties);
            return Mask;
        }

        public void ShowTemporaryReveal(RectInt rect, float strength = 1f)
        {
            if (Mask == null) throw new System.InvalidOperationException("Initialize the fog mask first.");
            var uv = Mask.NormalizeRect(rect);
            GetProperties();
            properties.SetVector(RevealRect, new Vector4(uv.xMin, uv.yMin, uv.xMax, uv.yMax));
            properties.SetFloat(RevealStrength, Mathf.Clamp01(strength));
            target.SetPropertyBlock(properties);
        }

        public void ClearTemporaryReveal()
        {
            GetProperties();
            properties.SetFloat(RevealStrength, 0);
            target.SetPropertyBlock(properties);
        }

        private void GetProperties()
        {
            if (target == null) target = GetComponent<MeshRenderer>();
            properties ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(properties);
        }

        private void OnDestroy() => Mask?.Dispose();
    }
}
