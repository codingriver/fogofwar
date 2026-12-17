using UnityEngine;

namespace CodingRiver.FogOfWar.Samples
{
    public sealed class WorldFogExplorationDemo : MonoBehaviour
    {
        private const string Title = "世界地图迷雾";
        private const string Hint = "解锁省份，按进度重建探索遮罩。";
        [SerializeField] private Font interfaceFont;
        private GUIStyle labelStyle;
        private GUIStyle hintStyle;
        private GUIStyle buttonStyle;
        [SerializeField] private Material fogMaterial;

        private ExplorationFogMask mask;
        private int unlocked;
        private static readonly RectInt[][] Provinces =
        {
            new[] { new RectInt(1, 1, 7, 6), new RectInt(2, 7, 5, 3) },
            new[] { new RectInt(8, 2, 6, 6), new RectInt(7, 8, 7, 3) },
            new[] { new RectInt(14, 2, 9, 7), new RectInt(12, 9, 11, 6) }
        };

        private void Start()
        {
            CreateMap();
            mask = Surface("Exploration mask", fogMaterial, 0.12f).gameObject
                .AddComponent<ExplorationFogRenderer>().Initialize(new RectInt(0, 0, Width, Height));
            Replay();
        }

        private void Replay()
        {
            mask.Reset();
            for (int i = 0; i < unlocked; i++)
                foreach (var rect in Provinces[i]) mask.RevealRect(rect);
            mask.Apply();
        }

        private void Controls()
        {
            GUILayout.Label($"已解锁省份 {unlocked} / {Provinces.Length}", labelStyle);
            if (GUILayout.Button("解锁下一个省份", buttonStyle) && unlocked < Provinces.Length)
            {
                foreach (var rect in Provinces[unlocked++]) mask.RevealRect(rect);
                mask.Apply();
            }
            if (GUILayout.Button("按进度重新开雾", buttonStyle)) Replay();
            if (GUILayout.Button("重置探索", buttonStyle)) { unlocked = 0; Replay(); }
        }
        private void Release() { }

        private Mesh surface;
        [SerializeField] private Shader terrainShader;
        private Material terrainMaterial;
        private Texture2D terrainTexture;
        private const int Width = 24;
        private const int Height = 16;

        private MeshRenderer Surface(string label, Material material, float level,
            float width = Width, float height = Height, float x = 0, float z = 0)
        {
            if (surface == null)
            {
                surface = new Mesh { name = "Sample ground quad" };
                surface.vertices = new[] { Vector3.zero, Vector3.right, Vector3.forward, Vector3.right + Vector3.forward };
                surface.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
                surface.uv4 = surface.uv;
                surface.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                surface.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                surface.RecalculateNormals();
            }

            var obj = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3(x, level, z);
            obj.transform.localScale = new Vector3(width, 1f, height);
            obj.GetComponent<MeshFilter>().sharedMesh = surface;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private void CreateMap()
        {
            terrainTexture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var dark = new Color(0.10f, 0.25f, 0.26f);
            var light = new Color(0.22f, 0.40f, 0.33f);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float variation = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.8f + ((x + y) % 2) * 0.16f;
                    terrainTexture.SetPixel(x, y, Color.Lerp(dark, light, variation));
                }
            terrainTexture.Apply(false);
            terrainMaterial = new Material(terrainShader) { mainTexture = terrainTexture };
            Surface("Map", terrainMaterial, 0);
            var camera = new GameObject("Sample camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.transform.localPosition = new Vector3(Width * 0.5f, 28f, Height * 0.5f - 0.8f);
            camera.transform.localRotation = Quaternion.Euler(90, 0, 0);
            camera.orthographic = true;
            camera.orthographicSize = 11.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.038f, 0.068f, 0.092f);
        }

        private void OnDestroy()
        {
            Release();
            if (surface != null) Destroy(surface);
            if (terrainMaterial != null) Destroy(terrainMaterial);
            if (terrainTexture != null) Destroy(terrainTexture);
        }

        private void OnGUI()
        {
            if (Event.current == null) return;
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label) { font = interfaceFont, fontSize = 16 };
                hintStyle = new GUIStyle(labelStyle) { wordWrap = true };
                buttonStyle = new GUIStyle(GUI.skin.button)
                {
                    font = interfaceFont,
                    fontSize = 16,
                    fixedHeight = 28
                };
            }
            GUILayout.BeginArea(new Rect(16, 16, Mathf.Min(365f, (Screen.width - 32f) * 0.62f), 230), GUI.skin.box);
            GUILayout.Label(Title, labelStyle);
            GUILayout.Label(Hint, hintStyle);
            Controls();
            GUILayout.EndArea();
        }

    }
}
