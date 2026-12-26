using System;
using System.Collections.Generic;
using UnityEngine;

namespace PawfectPark.Art
{
    /// <summary>
    /// Rasterises simple anti-aliased white shapes into cached sprites at runtime.
    /// Every shape sprite is exactly 1 unit tall (plus a small transparent padding),
    /// so callers can scale it to any size and tint it with SpriteRenderer.color.
    /// </summary>
    public static class ProceduralShapes
    {
        const int Res = 128;
        const int Pad = 4;
        const int Supersample = 3;

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static void ClearCache() => Cache.Clear();

        /// <summary>
        /// Creates (or returns the cached) sprite for <paramref name="key"/>.
        /// <paramref name="inside"/> receives x in [-aspect, aspect] and y in [-1, 1].
        /// </summary>
        public static Sprite Make(string key, float aspect, Func<float, float, bool> inside, int res = Res)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            int h = res + 2 * Pad;
            int w = Mathf.Max(4, Mathf.RoundToInt(res * aspect)) + 2 * Pad;
            float half = res * 0.5f;
            var pixels = new Color32[w * h];
            const int ss = Supersample;
            const float inv = 1f / (ss * ss);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int count = 0;
                    for (int sy = 0; sy < ss; sy++)
                    {
                        float fy = (y + (sy + 0.5f) / ss - h * 0.5f) / half;
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float fx = (x + (sx + 0.5f) / ss - w * 0.5f) / half;
                            if (inside(fx, fy)) count++;
                        }
                    }
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(count * inv * 255f));
                }
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = key,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), res, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Size of the drawn shape in units, excluding padding.</summary>
        public static Vector2 ShapeSize(Sprite s) => (Vector2)s.bounds.size - Vector2.one * (2f * Pad / s.pixelsPerUnit);

        // ------------------------------------------------------------------ shapes

        public static Sprite Circle => Make("circle", 1f, (x, y) => x * x + y * y <= 1f);

        public static Sprite Ring(float inner = 0.55f) =>
            Make($"ring_{inner:0.00}", 1f, (x, y) => { float d = x * x + y * y; return d <= 1f && d >= inner * inner; });

        /// <summary>Rounded rectangle. <paramref name="radius"/> is relative to half the height (0..1).</summary>
        public static Sprite Box(float aspect, float radius = 0.5f)
        {
            aspect = Mathf.Clamp(Mathf.Round(aspect * 10f) / 10f, 0.1f, 8f);
            radius = Mathf.Clamp(Mathf.Round(radius * 10f) / 10f, 0f, 1f);
            float r = Mathf.Min(radius, aspect);
            return Make($"box_{aspect:0.0}_{radius:0.0}", aspect, (x, y) =>
            {
                float qx = Mathf.Abs(x) - (aspect - r);
                float qy = Mathf.Abs(y) - (1f - r);
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r <= 0f;
            });
        }

        /// <summary>Rounded rectangle sized to fit <paramref name="size"/> without distorting the corners much.</summary>
        public static Sprite BoxFor(Vector2 size, float radius = 0.9f) => Box(size.x / Mathf.Max(0.01f, size.y), radius);

        /// <summary>Rounded triangle pointing up (ears).</summary>
        public static Sprite Triangle => Make("triangle", 0.8f, (x, y) =>
        {
            const float round = 0.22f;
            var a = new Vector2(-0.8f, -1f) * (1f - round);
            var b = new Vector2(0.8f, -1f) * (1f - round);
            var c = new Vector2(0f, 1f) * (1f - round);
            return SdTriangle(new Vector2(x, y), a, b, c) <= round * 0.9f;
        });

        public static Sprite Heart => Make("heart", 1f, (x, y) =>
        {
            float X = x * 1.25f, Y = y * 1.25f + 0.2f;
            float a = X * X + Y * Y - 1f;
            return a * a * a - X * X * Y * Y * Y <= 0f;
        });

        public static Sprite Sparkle => Make("sparkle", 1f, (x, y) =>
            Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y)) <= 1f);

        public static Sprite Paw => Make("paw", 1f, (x, y) =>
        {
            bool In(float cx, float cy, float rx, float ry)
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                return dx * dx + dy * dy <= 1f;
            }
            return In(0f, -0.35f, 0.55f, 0.48f)
                   || In(-0.62f, 0.15f, 0.22f, 0.28f) || In(-0.24f, 0.52f, 0.22f, 0.28f)
                   || In(0.24f, 0.52f, 0.22f, 0.28f) || In(0.62f, 0.15f, 0.22f, 0.28f);
        });

        public static Sprite Cloud => Make("cloud", 2.2f, (x, y) =>
        {
            bool C(float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
            return C(-1.2f, -0.35f, 0.62f) || C(-0.35f, 0.05f, 0.92f) || C(0.65f, -0.1f, 0.78f)
                   || C(1.4f, -0.4f, 0.55f) || (y < -0.35f && y > -0.97f && Mathf.Abs(x) < 1.55f);
        });

        public static Sprite Hill(int seed) => Make($"hill_{seed}", 8f, (x, y) =>
        {
            float s = seed * 1.7f;
            float top = 0.15f + 0.38f * Mathf.Sin(x * 0.55f + s) + 0.2f * Mathf.Sin(x * 1.3f + s * 2.1f) + 0.07f * Mathf.Sin(x * 3.1f + s);
            return y < top;
        });

        public static Sprite GrassTuft => Make("tuft", 1.2f, (x, y) =>
        {
            bool Blade(float bx, float lean, float height)
            {
                float t = (y + 1f) / (height * 2f);
                if (t < 0f || t > 1f) return false;
                float cx = bx + lean * t * t;
                float halfW = 0.16f * (1f - t);
                return Mathf.Abs(x - cx) <= halfW;
            }
            return Blade(-0.5f, -0.45f, 0.75f) || Blade(0f, 0.1f, 1f) || Blade(0.45f, 0.5f, 0.7f);
        });

        /// <summary>Vertical gradient (top → bottom), stretched freely.</summary>
        public static Sprite Gradient(string key, Color top, Color bottom)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int h = 256;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false)
            {
                name = key, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
            };
            var px = new Color[2 * h];
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(bottom, top, y / (h - 1f));
                px[y * 2] = c;
                px[y * 2 + 1] = c;
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), h, 0, SpriteMeshType.FullRect);
            Cache[key] = s;
            return s;
        }

        static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }
    }
}
