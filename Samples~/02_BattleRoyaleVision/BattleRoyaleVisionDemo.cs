using UnityEngine;

namespace CodingRiver.FogOfWar.Samples
{
    public sealed class BattleRoyaleVisionDemo : MonoBehaviour
    {
        private const string Title = "大逃杀实时视野";
        private const string Hint = "调节视野源数量和半径，观察软边。";
        [SerializeField] private Font interfaceFont;
        private GUIStyle labelStyle;
        private GUIStyle hintStyle;
        private GUIStyle buttonStyle;
        [SerializeField] private Material fogMaterial;

        private DynamicVisionRenderer vision;
        private readonly CircularVisionSource[] sources = new CircularVisionSource[DynamicVisionRenderer.Capacity];
        private int count = DynamicVisionRenderer.Capacity;
        private bool paused;
        private float time;
        private float radius = 3.1f;

        private void Start()
        {
            CreateMap();
            vision = Surface("Vision overlay", fogMaterial, 0.12f).gameObject.AddComponent<DynamicVisionRenderer>();
            vision.SetSoftness(0.42f);
        }

        private void Update()
        {
            if (vision == null) return;
            if (!paused) time += Time.deltaTime * 0.55f;
            for (int i = 0; i < sources.Length; i++)
            {
                float angle = time + i * (Mathf.PI * 2f / sources.Length);
                var position = new Vector3(12f + Mathf.Cos(angle) * 7f, 0, 8f + Mathf.Sin(angle) * 4.5f);
                sources[i] = new CircularVisionSource(position, i < count ? radius : 0);
            }
            vision.SetSources(sources);
        }

        private void Controls()
        {
            GUILayout.Label($"视野半径 {radius:F1}", labelStyle);
            radius = GUILayout.HorizontalSlider(radius, 0.6f, 5.8f);
            GUILayout.Label($"视野源数量 {count}", labelStyle);
            count = Mathf.RoundToInt(GUILayout.HorizontalSlider(count, 0, sources.Length));
            if (GUILayout.Button(paused ? "继续移动" : "暂停移动", buttonStyle)) paused = !paused;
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
