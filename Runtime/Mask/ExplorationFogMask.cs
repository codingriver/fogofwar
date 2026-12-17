using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodingRiver.FogOfWar
{
    /// <summary>Exploration in integer grid coordinates. Texture coordinates are relative to Bounds.min.</summary>
    public sealed class ExplorationFogMask : IDisposable
    {
        private readonly byte[] covered;
        private readonly byte[] previousPixels;
        private bool dirty = true;

        public RectInt Bounds { get; }
        public Texture2D Texture { get; private set; }
        public bool SoftenEdges { get; }

        public ExplorationFogMask(RectInt bounds, bool softenEdges = true)
        {
            if (bounds.width <= 0 || bounds.height <= 0 ||
                bounds.width > SystemInfo.maxTextureSize || bounds.height > SystemInfo.maxTextureSize)
                throw new ArgumentOutOfRangeException(nameof(bounds));

            Bounds = bounds;
            SoftenEdges = softenEdges;
            covered = new byte[checked(bounds.width * bounds.height)];
            previousPixels = new byte[covered.Length];
            Texture = new Texture2D(bounds.width, bounds.height, TextureFormat.Alpha8, false, true)
            {
                name = "Exploration fog",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            Reset();
            Apply();
            Array.Copy(covered, previousPixels, covered.Length);
        }

        public bool IsExplored(Vector2Int cell)
        {
            CheckAlive();
            return Bounds.Contains(cell) && covered[Index(cell.x, cell.y)] == 0;
        }

        public void RevealCells(IEnumerable<Vector2Int> cells)
        {
            CheckAlive();
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            foreach (var cell in cells)
                if (Bounds.Contains(cell)) Reveal(Index(cell.x, cell.y));
        }

        public void RevealRect(RectInt rect)
        {
            CheckAlive();
            for (int y = Mathf.Max(Bounds.yMin, rect.yMin); y < Mathf.Min(Bounds.yMax, rect.yMax); y++)
                for (int x = Mathf.Max(Bounds.xMin, rect.xMin); x < Mathf.Min(Bounds.xMax, rect.xMax); x++)
                    Reveal(Index(x, y));
        }

        public void Reset()
        {
            CheckAlive();
            for (int i = 0; i < covered.Length; i++) covered[i] = 255;
            dirty = true;
        }

        public Rect NormalizeRect(RectInt rect)
        {
            var min = rect.min - Bounds.min;
            return new Rect(
                (float)min.x / Bounds.width, (float)min.y / Bounds.height,
                (float)rect.width / Bounds.width, (float)rect.height / Bounds.height);
        }

        /// <summary>Upload one batch. Optional softening only affects the rendered mask.</summary>
        public void Apply()
        {
            CheckAlive();
            if (!dirty) return;
            // Reuse the staging buffer for the previous, already softened upload.
            // The texture is CPU-readable, so this needs no GPU readback.
            var pixels = Texture.GetRawTextureData<byte>();
            pixels.CopyTo(previousPixels);
            pixels.CopyFrom(covered);

            if (SoftenEdges)
            {
                int width = Bounds.width;
                for (int y = 0; y < Bounds.height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int i = x + y * width;
                        if (covered[i] == 0) continue;
                        if ((x > 0 && covered[i - 1] == 0) ||
                            (x + 1 < width && covered[i + 1] == 0) ||
                            (y > 0 && covered[i - width] == 0) ||
                            (y + 1 < Bounds.height && covered[i + width] == 0))
                            pixels[i] = 191;
                    }
                }
            }

            Texture.Apply(false);
            dirty = false;
        }

        internal void CopyPreviousTo(Texture2D destination)
        {
            CheckAlive();
            destination.SetPixelData(previousPixels, 0);
            destination.Apply(false);
        }

        public void Dispose()
        {
            if (Texture == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(Texture);
            else UnityEngine.Object.DestroyImmediate(Texture);
            Texture = null;
        }

        private void CheckAlive()
        {
            if (Texture == null) throw new ObjectDisposedException(nameof(ExplorationFogMask));
        }

        private int Index(int x, int y) => x - Bounds.xMin + (y - Bounds.yMin) * Bounds.width;

        private void Reveal(int index)
        {
            if (covered[index] == 0) return;
            covered[index] = 0;
            dirty = true;
        }
    }
}
