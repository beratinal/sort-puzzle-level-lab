using System;
using System.Collections.Generic;
using UnityEngine;

namespace SortPuzzle.Runtime
{
    /// <summary>
    /// Every sprite in the game is generated here at runtime: a 9-sliced rounded rectangle
    /// (cars, lanes, buttons), a star and eight car symbols. No image assets are used.
    /// </summary>
    public sealed class ProceduralSprites : IDisposable
    {
        private const int RectSize = 128;
        private const int RectRadius = 40;
        private const float RectPixelsPerUnit = 280f;
        private const int IconSize = 96;

        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Sprite[] symbols;

        public Material SpriteMaterial { get; }
        public Sprite RoundedRect { get; }
        public Sprite Star { get; }

        public ProceduralSprites()
        {
            // Sprites/Default is always included in builds and drawn by the URP 2D renderer
            // (SRPDefaultUnlit pass), so the board looks identical in the editor and in players.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) Debug.LogError("Sprites/Default shader not found; using the default sprite material.");
            else SpriteMaterial = Own(new Material(shader) { name = "Procedural Sprites" });

            RoundedRect = CreateRoundedRect();
            Star = CreateIcon("Star", (x, y) => InsidePolygon(x, y, StarPoints()));
            symbols = new[]
            {
                CreateIcon("Circle", (x, y) => x * x + y * y <= 0.62f),
                CreateIcon("Square", (x, y) => Mathf.Abs(x) <= 0.66f && Mathf.Abs(y) <= 0.66f),
                CreateIcon("Triangle", (x, y) => InsidePolygon(x, y, RegularPolygon(3, 0.92f, 90f, -0.12f))),
                CreateIcon("Diamond", (x, y) => Mathf.Abs(x) + Mathf.Abs(y) <= 0.9f),
                CreateIcon("Plus", (x, y) => Plus(x, y)),
                CreateIcon("Cross", (x, y) => Plus((x - y) * 0.7071f, (x + y) * 0.7071f)),
                CreateIcon("Ring", (x, y) => { float r = x * x + y * y; return r <= 0.72f && r >= 0.26f; }),
                CreateIcon("Hexagon", (x, y) => InsidePolygon(x, y, RegularPolygon(6, 0.85f, 0f, 0f))),
            };
        }

        public Sprite Symbol(int color) => symbols[color % symbols.Length];

        public void Dispose()
        {
            // Runtime-created assets are not garbage collected; destroy them explicitly.
            foreach (UnityEngine.Object o in owned)
                if (o != null) UnityEngine.Object.Destroy(o);
            owned.Clear();
        }

        private T Own<T>(T obj) where T : UnityEngine.Object
        {
            owned.Add(obj);
            return obj;
        }

        private Texture2D NewTexture(int size, string name)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            return Own(tex);
        }

        private Sprite CreateRoundedRect()
        {
            Texture2D tex = NewTexture(RectSize, "RoundedRect");
            var pixels = new Color32[RectSize * RectSize];
            float half = RectSize / 2f;
            for (int y = 0; y < RectSize; y++)
            for (int x = 0; x < RectSize; x++)
            {
                // signed distance to a rounded box, 1px anti-aliased edge
                float px = Mathf.Abs(x + 0.5f - half) - (half - RectRadius);
                float py = Mathf.Abs(y + 0.5f - half) - (half - RectRadius);
                float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
                float d = outside + Mathf.Min(Mathf.Max(px, py), 0f) - RectRadius;
                byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                pixels[y * RectSize + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var border = new Vector4(RectRadius, RectRadius, RectRadius, RectRadius);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, RectSize, RectSize), new Vector2(0.5f, 0.5f),
                                          RectPixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            sprite.name = "RoundedRect";
            return Own(sprite);
        }

        private Sprite CreateIcon(string name, Func<float, float, bool> inside)
        {
            Texture2D tex = NewTexture(IconSize, name);
            var pixels = new Color32[IconSize * IconSize];
            const int ss = 4; // 4x4 supersampling for smooth edges
            for (int y = 0; y < IconSize; y++)
            for (int x = 0; x < IconSize; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float u = (x + (sx + 0.5f) / ss) / IconSize * 2f - 1f;
                    float v = (y + (sy + 0.5f) / ss) / IconSize * 2f - 1f;
                    if (inside(u, v)) hits++;
                }
                pixels[y * IconSize + x] = new Color32(255, 255, 255, (byte)(255 * hits / (ss * ss)));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, IconSize, IconSize), new Vector2(0.5f, 0.5f), IconSize);
            sprite.name = name;
            return Own(sprite);
        }

        private static bool Plus(float x, float y) =>
            (Mathf.Abs(x) <= 0.24f && Mathf.Abs(y) <= 0.82f) || (Mathf.Abs(y) <= 0.24f && Mathf.Abs(x) <= 0.82f);

        private static Vector2[] RegularPolygon(int sides, float radius, float startDeg, float yOffset)
        {
            var pts = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (startDeg + 360f * i / sides) * Mathf.Deg2Rad;
                pts[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius + yOffset);
            }
            return pts;
        }

        private static Vector2[] StarPoints()
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float r = i % 2 == 0 ? 0.95f : 0.42f;
                float a = (90f + 36f * i) * Mathf.Deg2Rad;
                pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.04f);
            }
            return pts;
        }

        // Even-odd point-in-polygon test (works for the concave star too).
        private static bool InsidePolygon(float x, float y, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > y) != (poly[j].y > y) &&
                    x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }
    }
}
