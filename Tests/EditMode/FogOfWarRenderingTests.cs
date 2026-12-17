using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CodingRiver.FogOfWar.Tests
{
    public class FogOfWarRenderingTests
    {
        [Test]
        public void NegativeOriginAndSofteningKeepLogicIndependent()
        {
            using var mask = new ExplorationFogMask(new RectInt(-5, -2, 9, 6));
            Assert.That(mask.Texture.format, Is.EqualTo(TextureFormat.Alpha8));
            mask.RevealRect(new RectInt(-6, -3, 4, 4));
            mask.Apply();

            Assert.That(mask.IsExplored(new Vector2Int(-5, -2)), Is.True);
            Assert.That(mask.IsExplored(new Vector2Int(-6, -2)), Is.False);
            Assert.That(mask.IsExplored(new Vector2Int(-2, -2)), Is.False);
            var bytes = mask.Texture.GetRawTextureData<byte>();
            Assert.That(bytes[0], Is.Zero);
            Assert.That(bytes[3], Is.InRange(1, 254));

            mask.Reset();
            mask.Apply();
            Assert.That(mask.IsExplored(new Vector2Int(-5, -2)), Is.False);
            Assert.That(mask.Texture.GetRawTextureData<byte>()[0], Is.EqualTo(255));
        }

        [Test]
        public void TemporaryRevealLeavesExplorationAndOtherInstancesUnchanged()
        {
            var a = new GameObject("Fog A");
            var b = new GameObject("Fog B");
            try
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(
                    "Packages/com.codingriver.fogofwar/Runtime/Materials/CityExplorationFog.mat");
                Assert.That(material, Is.Not.Null);
                var rendererA = a.AddComponent<ExplorationFogRenderer>();
                var rendererB = b.AddComponent<ExplorationFogRenderer>();
                a.GetComponent<MeshRenderer>().sharedMaterial = material;
                b.GetComponent<MeshRenderer>().sharedMaterial = material;
                var bounds = new RectInt(-2, -1, 9, 5);
                var maskA = rendererA.Initialize(bounds);
                var maskB = rendererB.Initialize(bounds);

                rendererA.ShowTemporaryReveal(new RectInt(-1, 0, 2, 2), 0.8f);
                var block = new MaterialPropertyBlock();
                a.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                Assert.That(block.GetFloat("_RevealStrength"), Is.EqualTo(0.8f));
                b.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                Assert.That(block.GetFloat("_RevealStrength"), Is.Zero);
                Assert.That(maskA.IsExplored(Vector2Int.zero), Is.False);
                Assert.That(maskB.Texture, Is.Not.SameAs(maskA.Texture));
                rendererA.ClearTemporaryReveal();
                a.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                Assert.That(block.GetFloat("_RevealStrength"), Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void VisionCapsValidSourcesAndClearsPreviousArray()
        {
            var go = new GameObject("Fog vision");
            try
            {
                var renderer = go.AddComponent<DynamicVisionRenderer>();
                var sources = new[]
                {
                    new CircularVisionSource(Vector3.one, -1),
                    new CircularVisionSource(new Vector3(1, 0, 2), 3),
                    new CircularVisionSource(Vector3.one, 1),
                    new CircularVisionSource(Vector3.one, 2),
                    new CircularVisionSource(Vector3.one, 3),
                    new CircularVisionSource(Vector3.one, 4),
                    new CircularVisionSource(Vector3.one, 99),
                };
                Assert.That(renderer.SetSources(sources), Is.EqualTo(5));
                var block = new MaterialPropertyBlock();
                go.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                var values = block.GetFloatArray("_PlayerPosArray");
                Assert.That(values.Length, Is.EqualTo(15));
                Assert.That(values[0], Is.EqualTo(1));
                Assert.That(values[1], Is.EqualTo(2));
                Assert.That(values[2], Is.EqualTo(3));
                Assert.That(values[14], Is.EqualTo(4));
                renderer.ClearSources();
                go.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                Assert.That(block.GetFloatArray("_PlayerPosArray"), Is.All.EqualTo(0f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void DissolveUsesPreviousSoftEdgeAndKeepsExploredNeighboursOpen()
        {
            using var mask = new ExplorationFogMask(new RectInt(-4, -2, 8, 4));
            var go = new GameObject("Local dissolve");
            try
            {
                var effect = go.AddComponent<FogRevealDissolve>();
                var renderer = go.GetComponent<MeshRenderer>();
                var props = new MaterialPropertyBlock();
                var left = new RectInt(-3, -1, 2, 2);
                var right = new RectInt(-1, -1, 2, 2);
                mask.RevealRect(left);
                mask.Apply();
                effect.Play(mask, left, 1f);
                renderer.GetPropertyBlock(props);
                var before = (Texture2D)props.GetTexture("_DissolveBefore");
                Assert.That(before.GetRawTextureData<byte>()[9], Is.EqualTo(255));
                Assert.That(props.GetTexture("_DissolveAfter"), Is.SameAs(mask.Texture));

                mask.RevealRect(right);
                mask.Apply();
                mask.Apply(); // A no-op upload must not replace the previous frame.
                effect.Play(mask, right, 1f);
                renderer.GetPropertyBlock(props);
                Assert.That(props.GetTexture("_DissolveBefore"), Is.SameAs(before));
                var oldPixels = before.GetRawTextureData<byte>();
                var newPixels = mask.Texture.GetRawTextureData<byte>();
                Assert.That(oldPixels[10], Is.Zero);
                Assert.That(newPixels[10], Is.Zero);
                Assert.That(oldPixels[11], Is.EqualTo(191));
                Assert.That(newPixels[11], Is.Zero);
                Assert.That(oldPixels[13], Is.EqualTo(255));
                Assert.That(newPixels[13], Is.EqualTo(191));
                effect.Stop();
                Assert.That(renderer.enabled, Is.False);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase("WorldExplorationFog")]
        [TestCase("CityExplorationFog")]
        [TestCase("DynamicVisionFog")]
        [TestCase("FogRevealDissolve")]
        public void CopiedMaterialsHaveSupportedShaders(string name)
        {
            string root = "Packages/com.codingriver.fogofwar/Runtime";
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{root}/Materials/{name}.mat");
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo("CodingRiver/FogOfWar/" + name));
            Assert.That(material.shader.isSupported, Is.True);
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
            Assert.That(material.mainTexture, Is.Not.Null);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{root}/Prefabs/{name}.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab), Is.Zero);
            Assert.That(prefab.GetComponent<MeshRenderer>().sharedMaterial, Is.EqualTo(material));
        }
    }
}
