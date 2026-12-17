using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodingRiver.FogOfWar
{
    public readonly struct CircularVisionSource
    {
        public Vector3 Position { get; }
        public float Radius { get; }

        public CircularVisionSource(Vector3 position, float radius)
        {
            Position = position;
            Radius = radius;
        }
    }

    /// <summary>Updates current visibility from circles on the world XZ plane.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class DynamicVisionRenderer : MonoBehaviour
    {
        public const int Capacity = 5;
        private static readonly int SourceArray = Shader.PropertyToID("_PlayerPosArray");
        private static readonly int Softness = Shader.PropertyToID("_Amount");
        private readonly float[] sources = new float[Capacity * 3];
        private MaterialPropertyBlock properties;
        private MeshRenderer target;

        /// <summary>Uses the first five valid sources in caller order. Returns the number submitted.</summary>
        public int SetSources(IReadOnlyList<CircularVisionSource> values)
        {
            int count = 0;
            if (values != null)
            {
                for (int i = 0; i < values.Count && count < Capacity; i++)
                {
                    var source = values[i];
                    if (source.Radius <= 0 || !IsFinite(source.Radius) ||
                        !IsFinite(source.Position.x) || !IsFinite(source.Position.z)) continue;

                    int offset = count * 3;
                    sources[offset] = source.Position.x;
                    sources[offset + 1] = source.Position.z;
                    sources[offset + 2] = source.Radius;
                    count++;
                }
            }

            Array.Clear(sources, count * 3, sources.Length - count * 3);
            ReadProperties();
            properties.SetFloatArray(SourceArray, sources);
            target.SetPropertyBlock(properties);
            return count;
        }

        public void SetSoftness(float fraction)
        {
            ReadProperties();
            properties.SetFloat(Softness, 1f - Mathf.Clamp(fraction, 0.001f, 1f));
            target.SetPropertyBlock(properties);
        }

        public void ClearSources() => SetSources(null);

        private void OnDisable()
        {
            if (target != null) ClearSources();
        }

        private void ReadProperties()
        {
            if (target == null) target = GetComponent<MeshRenderer>();
            properties ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(properties);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
