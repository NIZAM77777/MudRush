using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Generates every texture the game uses: tileable surface textures, UI sprites and icons,
    /// the studio emblem and the world artwork cards. Everything is procedural so the project
    /// has no external art dependencies.
    /// </summary>
    public static class TextureGenerator
    {
        public const string TextureFolder = "Assets/Art/Textures";
        public const string UIFolder = "Assets/Art/UI";
        public const string IconFolder = "Assets/Art/Icons";

        // ------------------------------------------------------------------ noise

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>Tileable value noise over a grid of 'period' cells.</summary>
        private static float ValueNoise(float u, float v, int period, int seed)
        {
            float x = u * period;
            float y = v * period;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = Smooth(x - x0);
            float fy = Smooth(y - y0);
            int x1 = (x0 + 1) % period;
            int y1 = (y0 + 1) % period;
            x0 %= period; y0 %= period;
            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Fbm(float u, float v, int basePeriod, int octaves, int seed, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            int period = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(u, v, period, seed + i * 31) * amp;
                norm += amp;
                amp *= gain;
                period *= 2;
            }
            return sum / norm;
        }

        private static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));

        // ------------------------------------------------------------------ surfaces

        public struct SurfaceStyle
        {
            public string name;
            public Color baseColor;
            public Color darkColor;
            public Color lightColor;
            public float roughness;   // noise amplitude
            public int period;        // base cell count
            public float speckle;     // chance of light speckles
            public float cracks;      // 0..1 crack/line strength
            public float stripes;     // horizontal layering (sandstone)
        }

        public static readonly SurfaceStyle[] SurfaceStyles =
        {
            new SurfaceStyle { name = "Dirt", baseColor = new Color(0.47f, 0.33f, 0.19f), darkColor = new Color(0.30f, 0.20f, 0.11f), lightColor = new Color(0.62f, 0.48f, 0.30f), roughness = 0.9f, period = 6, speckle = 0.08f },
            new SurfaceStyle { name = "Mud", baseColor = new Color(0.31f, 0.21f, 0.12f), darkColor = new Color(0.18f, 0.11f, 0.06f), lightColor = new Color(0.42f, 0.31f, 0.20f), roughness = 0.7f, period = 4, speckle = 0.02f },
            new SurfaceStyle { name = "Sand", baseColor = new Color(0.85f, 0.70f, 0.45f), darkColor = new Color(0.70f, 0.55f, 0.32f), lightColor = new Color(0.95f, 0.85f, 0.62f), roughness = 0.45f, period = 8, speckle = 0.12f },
            new SurfaceStyle { name = "Rock", baseColor = new Color(0.45f, 0.43f, 0.40f), darkColor = new Color(0.26f, 0.25f, 0.24f), lightColor = new Color(0.62f, 0.60f, 0.56f), roughness = 1f, period = 5, speckle = 0.05f, cracks = 0.8f },
            new SurfaceStyle { name = "Ice", baseColor = new Color(0.72f, 0.86f, 0.95f), darkColor = new Color(0.55f, 0.72f, 0.88f), lightColor = new Color(0.92f, 0.97f, 1.0f), roughness = 0.35f, period = 4, speckle = 0.03f, cracks = 0.5f },
            new SurfaceStyle { name = "Water", baseColor = new Color(0.16f, 0.42f, 0.55f), darkColor = new Color(0.10f, 0.30f, 0.42f), lightColor = new Color(0.45f, 0.70f, 0.80f), roughness = 0.5f, period = 6, speckle = 0.0f },
            new SurfaceStyle { name = "Wood", baseColor = new Color(0.55f, 0.37f, 0.20f), darkColor = new Color(0.36f, 0.22f, 0.10f), lightColor = new Color(0.70f, 0.52f, 0.32f), roughness = 0.6f, period = 3, speckle = 0.0f, stripes = 1f },
            new SurfaceStyle { name = "Snow", baseColor = new Color(0.93f, 0.95f, 0.98f), darkColor = new Color(0.78f, 0.84f, 0.92f), lightColor = new Color(1f, 1f, 1f), roughness = 0.3f, period = 6, speckle = 0.15f },
            new SurfaceStyle { name = "Grass", baseColor = new Color(0.30f, 0.52f, 0.20f), darkColor = new Color(0.17f, 0.34f, 0.12f), lightColor = new Color(0.48f, 0.68f, 0.28f), roughness = 0.8f, period = 7, speckle = 0.1f },
            new SurfaceStyle { name = "DesertRock", baseColor = new Color(0.72f, 0.48f, 0.30f), darkColor = new Color(0.50f, 0.30f, 0.18f), lightColor = new Color(0.88f, 0.66f, 0.45f), roughness = 0.9f, period = 5, speckle = 0.04f, cracks = 0.5f, stripes = 0.6f },
            new SurfaceStyle { name = "Jungle", baseColor = new Color(0.22f, 0.40f, 0.16f), darkColor = new Color(0.12f, 0.25f, 0.09f), lightColor = new Color(0.40f, 0.58f, 0.24f), roughness = 0.9f, period = 6, speckle = 0.12f },
            new SurfaceStyle { name = "FrozenDirt", baseColor = new Color(0.52f, 0.50f, 0.50f), darkColor = new Color(0.33f, 0.32f, 0.34f), lightColor = new Color(0.80f, 0.84f, 0.90f), roughness = 0.8f, period = 6, speckle = 0.2f },
        };

        public static void GenerateSurfaceTextures(int size = 512)
        {
            foreach (var style in SurfaceStyles)
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                int seed = style.name.GetHashCode() & 0xFFFF;
                for (int y = 0; y < size; y++)
                {
                    float v = y / (float)size;
                    for (int x = 0; x < size; x++)
                    {
                        float u = x / (float)size;
                        float n = Fbm(u, v, style.period, 5, seed);
                        float detail = Fbm(u, v, style.period * 6, 3, seed + 99);
                        float t = Mathf.Lerp(0.5f, n, style.roughness) * 0.75f + detail * 0.25f;
                        Color c = t < 0.5f ? Mix(style.darkColor, style.baseColor, t * 2f) : Mix(style.baseColor, style.lightColor, (t - 0.5f) * 2f);
                        if (style.stripes > 0f)
                        {
                            float band = Mathf.Sin((v + Fbm(u, v, 3, 2, seed + 7) * 0.08f) * Mathf.PI * 2f * 9f);
                            c = Mix(c, style.darkColor, Mathf.Max(0f, band) * 0.35f * style.stripes);
                        }
                        if (style.cracks > 0f)
                        {
                            float ridge = 1f - Mathf.Abs(Fbm(u, v, style.period * 2, 3, seed + 5) * 2f - 1f);
                            ridge = Mathf.Pow(ridge, 12f);
                            c = Mix(c, style.darkColor * 0.8f, ridge * style.cracks);
                        }
                        if (style.speckle > 0f && Hash(x, y, seed + 3) < style.speckle * 0.3f)
                        {
                            c = Mix(c, style.lightColor, 0.6f);
                        }
                        c.a = 1f;
                        pixels[y * size + x] = c;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                EditorHelpers.SaveTexture(tex, $"{TextureFolder}/Surface_{style.name}.png", false);
                UnityEngine.Object.DestroyImmediate(tex);
            }

            // Foam / ripple mask for water (alpha varies, used as a scrolling overlay tint).
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float n = Fbm(u, v, 8, 4, 1234);
                    float ripple = Mathf.Pow(1f - Mathf.Abs(n * 2f - 1f), 6f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, 0.55f + ripple * 0.45f);
                }
                tex.SetPixels(pixels); tex.Apply();
                EditorHelpers.SaveTexture(tex, $"{TextureFolder}/Water_Ripples.png", false);
                UnityEngine.Object.DestroyImmediate(tex);
            }

            // Soft round particle.
            {
                int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s - 0.5f, dy = (y + 0.5f) / s - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                tex.Apply();
                EditorHelpers.SaveTexture(tex, $"{TextureFolder}/Particle_Soft.png", false, true, null, false);
                UnityEngine.Object.DestroyImmediate(tex);
            }
            // Hard-edged splat for mud chunks.
            {
                int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s - 0.5f, dy = (y + 0.5f) / s - 0.5f;
                    float ang = Mathf.Atan2(dy, dx);
                    float wobble = 0.38f + 0.08f * Mathf.Sin(ang * 5f) + 0.05f * Mathf.Sin(ang * 9f + 1f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((wobble - d) * 18f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                tex.Apply();
                EditorHelpers.SaveTexture(tex, $"{TextureFolder}/Particle_Splat.png", false, true, null, false);
                UnityEngine.Object.DestroyImmediate(tex);
            }
            // Spark streak.
            {
                int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s - 0.5f, dy = ((y + 0.5f) / s - 0.5f) * 4f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.Clamp01(1f - d);
                    a = Mathf.Pow(a, 1.6f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                tex.Apply();
                EditorHelpers.SaveTexture(tex, $"{TextureFolder}/Particle_Streak.png", false, true, null, false);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        // ------------------------------------------------------------------ SDF drawing

        private sealed class Canvas
        {
            public readonly int W, H;
            public readonly Color[] Px;
            public Canvas(int w, int h) { W = w; H = h; Px = new Color[w * h]; }

            public void FlipVertical()
            {
                for (int y = 0; y < H / 2; y++)
                for (int x = 0; x < W; x++)
                {
                    int a = y * W + x, b = (H - 1 - y) * W + x;
                    (Px[a], Px[b]) = (Px[b], Px[a]);
                }
            }

            public void Fill(Func<float, float, float> sdf, Color color, float aa = 1.5f)
            {
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    float a = Mathf.Clamp01(0.5f - d / aa);
                    if (a <= 0f) continue;
                    var c = color; c.a *= a;
                    Px[y * W + x] = Over(Px[y * W + x], c);
                }
            }

            public void FillGradient(Func<float, float, float> sdf, Color top, Color bottom, float aa = 1.5f)
            {
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    float a = Mathf.Clamp01(0.5f - d / aa);
                    if (a <= 0f) continue;
                    var c = Color.Lerp(bottom, top, y / (float)H); c.a *= a;
                    Px[y * W + x] = Over(Px[y * W + x], c);
                }
            }

            private static Color Over(Color dst, Color src)
            {
                float a = src.a + dst.a * (1f - src.a);
                if (a <= 0f) return Color.clear;
                var rgb = (new Color(src.r, src.g, src.b) * src.a + new Color(dst.r, dst.g, dst.b) * dst.a * (1f - src.a)) / a;
                return new Color(rgb.r, rgb.g, rgb.b, a);
            }

            public Texture2D ToTexture()
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.SetPixels(Px);
                tex.Apply();
                return tex;
            }
        }

        private static Func<float, float, float> Circle(float cx, float cy, float r) => (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        private static Func<float, float, float> Ring(float cx, float cy, float r, float thickness) => (x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - thickness * 0.5f;

        private static Func<float, float, float> RoundBox(float cx, float cy, float hw, float hh, float r) => (x, y) =>
        {
            float qx = Mathf.Abs(x - cx) - hw + r;
            float qy = Mathf.Abs(y - cy) - hh + r;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - r;
        };

        private static Func<float, float, float> Rotated(Func<float, float, float> sdf, float cx, float cy, float degrees)
        {
            float rad = -degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                return sdf(cx + dx * c - dy * s, cy + dx * s + dy * c);
            };
        }

        private static Func<float, float, float> Segment(float ax, float ay, float bx, float by, float thickness) => (x, y) =>
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - thickness * 0.5f;
        };

        private static Func<float, float, float> Triangle(Vector2 a, Vector2 b, Vector2 c) => (x, y) =>
        {
            var p = new Vector2(x, y);
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            float d = Mathf.Min(Mathf.Min(
                    Mathf.Min(Vector2.Dot(pq0, pq0), Vector2.Dot(pq1, pq1)), Vector2.Dot(pq2, pq2)),
                float.MaxValue);
            float sx = Mathf.Min(Mathf.Min(s * (v0.x * e0.y - v0.y * e0.x), s * (v1.x * e1.y - v1.y * e1.x)), s * (v2.x * e2.y - v2.y * e2.x));
            return -Mathf.Sqrt(d) * Mathf.Sign(sx);
        };

        private static Func<float, float, float> Union(params Func<float, float, float>[] sdfs) => (x, y) =>
        {
            float d = float.MaxValue;
            foreach (var s in sdfs) d = Mathf.Min(d, s(x, y));
            return d;
        };

        private static Func<float, float, float> Subtract(Func<float, float, float> a, Func<float, float, float> b) => (x, y) => Mathf.Max(a(x, y), -b(x, y));

        private static Func<float, float, float> Star(float cx, float cy, float rOuter, float rInner, int points = 5) => (x, y) =>
        {
            // Polygon star via angular modulation; approximate but crisp enough for icons.
            float dx = x - cx, dy = y - cy;
            float ang = Mathf.Atan2(dy, dx) + Mathf.PI / 2f;
            float sector = Mathf.PI * 2f / points;
            float a = Mathf.Repeat(ang, sector) / sector; // 0..1 within sector
            float t = Mathf.Abs(a - 0.5f) * 2f;            // 0 at spike centre, 1 at valley
            float radius = Mathf.Lerp(rOuter, rInner, Mathf.Pow(t, 0.85f));
            return Mathf.Sqrt(dx * dx + dy * dy) - radius;
        };

        // ------------------------------------------------------------------ UI sprites

        private static readonly Color White = Color.white;

        public static void GenerateUISprites()
        {
            // Rounded rectangle (9-sliced), 64px with 24px corner radius.
            {
                var c = new Canvas(64, 64);
                c.Fill(RoundBox(32, 32, 31, 31, 20), White);
                Save(c, $"{UIFolder}/RoundedRect.png", new Vector4(24, 24, 24, 24));
            }
            {
                var c = new Canvas(48, 48);
                c.Fill(RoundBox(24, 24, 23, 23, 10), White);
                Save(c, $"{UIFolder}/RoundedRectSmall.png", new Vector4(14, 14, 14, 14));
            }
            {
                var c = new Canvas(128, 128);
                c.Fill(Circle(64, 64, 62), White);
                Save(c, $"{UIFolder}/Circle.png");
            }
            {
                // Soft shadow / glow blob for panels.
                var c = new Canvas(128, 128);
                for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float d = RoundBox(64, 64, 44, 44, 20)(x + 0.5f, y + 0.5f);
                    float a = Mathf.Clamp01(1f - d / 20f);
                    c.Px[y * 128 + x] = new Color(1, 1, 1, a * a);
                }
                Save(c, $"{UIFolder}/SoftGlow.png", new Vector4(60, 60, 60, 60));
            }
            {
                // Progress bar track with inner shading.
                var c = new Canvas(64, 32);
                c.Fill(RoundBox(32, 16, 31, 15, 15), White);
                Save(c, $"{UIFolder}/Pill.png", new Vector4(16, 0, 16, 0));
            }
            {
                // Diagonal stripe pattern used for banners and the 'coming soon' ribbons.
                var c = new Canvas(64, 64);
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    bool on = ((x + y) / 8) % 2 == 0;
                    c.Px[y * 64 + x] = on ? new Color(1, 1, 1, 1) : new Color(1, 1, 1, 0.65f);
                }
                Save(c, $"{UIFolder}/Stripes.png");
            }
            {
                // Checker flag tile.
                var c = new Canvas(64, 64);
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    bool on = ((x / 16) + (y / 16)) % 2 == 0;
                    c.Px[y * 64 + x] = on ? Color.white : new Color(0.1f, 0.1f, 0.1f, 1f);
                }
                Save(c, $"{UIFolder}/Checker.png");
            }
        }

        private static void Save(Canvas c, string path, Vector4? border = null)
        {
            var tex = c.ToTexture();
            EditorHelpers.SaveTexture(tex, path, true, true, border, false, false);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        // ------------------------------------------------------------------ icons

        public static readonly string[] IconNames =
        {
            "coin", "star", "lock", "play", "pause", "restart", "home", "settings", "garage", "gift", "arrowLeft", "arrowRight",
            "throttle", "brake", "leanBack", "leanForward", "clock", "flag", "music", "sound", "bike", "check", "close", "video", "trophy",
            "engine", "speed", "suspension", "grip", "brakes"
        };

        /// <summary>Icons authored with y pointing down (texture rows go bottom-up, so these are flipped after drawing).</summary>
        private static readonly HashSet<string> YDownIcons = new HashSet<string>
        {
            "gift", "music", "trophy", "flag", "check", "throttle", "speed", "bike", "engine", "clock"
        };

        public static void GenerateIcons(int size = 128)
        {
            foreach (var name in IconNames)
            {
                var c = new Canvas(size, size);
                DrawIcon(c, name, size);
                if (YDownIcons.Contains(name)) c.FlipVertical();
                Save(c, $"{IconFolder}/Icon_{Char.ToUpper(name[0])}{name.Substring(1)}.png");
            }
        }

        private static void DrawIcon(Canvas c, string name, int s)
        {
            float m = s / 2f;
            float u = s / 128f; // unit scale
            Color w = White;
            switch (name)
            {
                case "coin":
                    c.Fill(Circle(m, m, 56 * u), w);
                    c.Fill(Ring(m, m, 44 * u, 6 * u), new Color(0, 0, 0, 0.35f));
                    c.Fill(RoundBox(m, m, 7 * u, 28 * u, 3 * u), new Color(0, 0, 0, 0.35f));
                    break;
                case "star":
                    c.Fill(Star(m, m + 4 * u, 58 * u, 26 * u), w);
                    break;
                case "lock":
                    c.Fill(RoundBox(m, m - 16 * u, 40 * u, 30 * u, 8 * u), w);
                    c.Fill(Subtract(Ring(m, m + 22 * u, 26 * u, 12 * u), RoundBox(m, m - 4 * u, 60 * u, 20 * u, 0)), w);
                    c.Fill(Circle(m, m - 12 * u, 7 * u), new Color(0, 0, 0, 0.45f));
                    c.Fill(RoundBox(m, m - 24 * u, 4 * u, 12 * u, 2 * u), new Color(0, 0, 0, 0.45f));
                    break;
                case "play":
                    c.Fill(Triangle(new Vector2(m - 28 * u, m - 40 * u), new Vector2(m - 28 * u, m + 40 * u), new Vector2(m + 44 * u, m)), w);
                    break;
                case "pause":
                    c.Fill(RoundBox(m - 20 * u, m, 12 * u, 40 * u, 5 * u), w);
                    c.Fill(RoundBox(m + 20 * u, m, 12 * u, 40 * u, 5 * u), w);
                    break;
                case "restart":
                    c.Fill(Subtract(Ring(m, m, 40 * u, 14 * u), Triangle(new Vector2(m, m), new Vector2(m + 70 * u, m - 10 * u), new Vector2(m + 30 * u, m - 70 * u))), w);
                    c.Fill(Triangle(new Vector2(m + 14 * u, m - 58 * u), new Vector2(m + 58 * u, m - 46 * u), new Vector2(m + 28 * u, m - 16 * u)), w);
                    break;
                case "home":
                    c.Fill(Triangle(new Vector2(m - 56 * u, m + 6 * u), new Vector2(m + 56 * u, m + 6 * u), new Vector2(m, m + 56 * u)), w);
                    c.Fill(RoundBox(m, m - 22 * u, 38 * u, 28 * u, 4 * u), w);
                    c.Fill(RoundBox(m, m - 32 * u, 10 * u, 18 * u, 2 * u), new Color(0, 0, 0, 0.45f));
                    break;
                case "settings":
                {
                    // Teeth are boxes through the centre, so the hub hole must be cut out of the whole union.
                    // Six narrow teeth: eight wide ones merge into a disc at the rim.
                    var gear = Ring(m, m, 30 * u, 20 * u);
                    for (int i = 0; i < 6; i++)
                    {
                        gear = Union(gear, Rotated(RoundBox(m, m, 7 * u, 52 * u, 2 * u), m, m, i * 30f));
                    }
                    c.Fill(Subtract(gear, Circle(m, m, 20 * u)), w);
                    break;
                }
                case "garage":
                {
                    // Wrench
                    var handle = Rotated(RoundBox(m + 12 * u, m - 12 * u, 13 * u, 50 * u, 6 * u), m + 12 * u, m - 12 * u, 45f);
                    var head = Subtract(Circle(m - 24 * u, m + 24 * u, 28 * u), Rotated(RoundBox(m - 36 * u, m + 36 * u, 11 * u, 26 * u, 2 * u), m - 36 * u, m + 36 * u, 45f));
                    c.Fill(Union(handle, head), w);
                    break;
                }
                case "gift":
                    c.Fill(RoundBox(m, m + 14 * u, 44 * u, 34 * u, 6 * u), w);
                    c.Fill(RoundBox(m, m - 30 * u, 50 * u, 12 * u, 5 * u), w);
                    c.Fill(RoundBox(m, m, 7 * u, 56 * u, 0), new Color(0, 0, 0, 0.4f));
                    c.Fill(Circle(m - 16 * u, m - 46 * u, 10 * u), w);
                    c.Fill(Circle(m + 16 * u, m - 46 * u, 10 * u), w);
                    break;
                case "arrowLeft":
                    c.Fill(Union(Segment(m + 24 * u, m - 40 * u, m - 20 * u, m, 18 * u), Segment(m - 20 * u, m, m + 24 * u, m + 40 * u, 18 * u)), w);
                    break;
                case "arrowRight":
                    c.Fill(Union(Segment(m - 24 * u, m - 40 * u, m + 20 * u, m, 18 * u), Segment(m + 20 * u, m, m - 24 * u, m + 40 * u, 18 * u)), w);
                    break;
                case "throttle":
                    // Speedometer with needle.
                    c.Fill(Subtract(Ring(m, m + 10 * u, 46 * u, 14 * u), RoundBox(m, m + 50 * u, 80 * u, 24 * u, 0)), w);
                    c.Fill(Segment(m, m + 10 * u, m + 30 * u, m - 26 * u, 10 * u), w);
                    c.Fill(Circle(m, m + 10 * u, 10 * u), w);
                    break;
                case "brake":
                    // Disc brake: ring with pad.
                    c.Fill(Subtract(Ring(m, m, 44 * u, 16 * u), RoundBox(m, m, 14 * u, 70 * u, 0)), w);
                    c.Fill(Subtract(Ring(m, m, 44 * u, 16 * u), RoundBox(m, m, 70 * u, 14 * u, 0)), w);
                    c.Fill(Circle(m, m, 14 * u), w);
                    c.Fill(RoundBox(m + 52 * u, m, 10 * u, 26 * u, 4 * u), w);
                    c.Fill(RoundBox(m - 52 * u, m, 10 * u, 26 * u, 4 * u), w);
                    break;
                case "leanBack":
                    // Three-quarter arc with an arrowhead at the top pointing left (counter-clockwise = pull the front up).
                    c.Fill(Subtract(Ring(m, m - 4 * u, 38 * u, 16 * u), RoundBox(m - 40 * u, m + 36 * u, 40 * u, 40 * u, 0)), w);
                    c.Fill(Triangle(new Vector2(m - 36 * u, m + 34 * u), new Vector2(m + 4 * u, m + 58 * u), new Vector2(m + 4 * u, m + 10 * u)), w);
                    break;
                case "leanForward":
                    // Mirror of leanBack: arrowhead at the top pointing right (clockwise = push the nose down).
                    c.Fill(Subtract(Ring(m, m - 4 * u, 38 * u, 16 * u), RoundBox(m + 40 * u, m + 36 * u, 40 * u, 40 * u, 0)), w);
                    c.Fill(Triangle(new Vector2(m + 36 * u, m + 34 * u), new Vector2(m - 4 * u, m + 58 * u), new Vector2(m - 4 * u, m + 10 * u)), w);
                    break;
                case "clock":
                    c.Fill(Ring(m, m, 50 * u, 12 * u), w);
                    c.Fill(Segment(m, m, m, m - 30 * u, 10 * u), w);
                    c.Fill(Segment(m, m, m + 22 * u, m + 10 * u, 10 * u), w);
                    break;
                case "flag":
                    c.Fill(RoundBox(m - 40 * u, m, 6 * u, 56 * u, 3 * u), w);
                    c.Fill(RoundBox(m + 2 * u, m - 26 * u, 40 * u, 26 * u, 3 * u), w);
                    for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 3; j++)
                        if ((i + j) % 2 == 0)
                            c.Fill(RoundBox(m - 32 * u + i * 20 * u + 10 * u, m - 44 * u + j * 17 * u + 9 * u, 10 * u, 8.7f * u, 0), new Color(0, 0, 0, 0.5f));
                    break;
                case "music":
                    c.Fill(RoundBox(m + 8 * u, m - 6 * u, 5 * u, 46 * u, 2 * u), w);
                    c.Fill(RoundBox(m + 26 * u, m - 46 * u, 24 * u, 7 * u, 3 * u), w);
                    c.Fill(Circle(m - 6 * u, m + 36 * u, 18 * u), w);
                    c.Fill(RoundBox(m + 46 * u, m - 16 * u, 5 * u, 32 * u, 2 * u), w);
                    c.Fill(Circle(m + 32 * u, m + 14 * u, 15 * u), w);
                    break;
                case "sound":
                    c.Fill(RoundBox(m - 36 * u, m, 14 * u, 18 * u, 3 * u), w);
                    c.Fill(Triangle(new Vector2(m - 30 * u, m), new Vector2(m + 8 * u, m - 40 * u), new Vector2(m + 8 * u, m + 40 * u)), w);
                    c.Fill(Subtract(Ring(m + 6 * u, m, 30 * u, 10 * u), RoundBox(m - 20 * u, m, 40 * u, 60 * u, 0)), w);
                    c.Fill(Subtract(Ring(m + 6 * u, m, 50 * u, 10 * u), RoundBox(m - 20 * u, m, 50 * u, 80 * u, 0)), w);
                    break;
                case "bike":
                    c.Fill(Ring(m - 36 * u, m + 20 * u, 24 * u, 10 * u), w);
                    c.Fill(Ring(m + 36 * u, m + 20 * u, 24 * u, 10 * u), w);
                    c.Fill(Segment(m - 36 * u, m + 20 * u, m - 6 * u, m - 16 * u, 10 * u), w);
                    c.Fill(Segment(m - 6 * u, m - 16 * u, m + 20 * u, m - 16 * u, 10 * u), w);
                    c.Fill(Segment(m + 20 * u, m - 16 * u, m + 36 * u, m + 20 * u, 10 * u), w);
                    c.Fill(Segment(m - 6 * u, m - 16 * u, m + 6 * u, m + 16 * u, 10 * u), w);
                    c.Fill(Segment(m + 6 * u, m + 16 * u, m + 36 * u, m + 20 * u, 10 * u), w);
                    c.Fill(Segment(m + 14 * u, m - 16 * u, m + 30 * u, m - 44 * u, 9 * u), w);
                    break;
                case "check":
                    c.Fill(Union(Segment(m - 44 * u, m, m - 12 * u, m + 32 * u, 20 * u), Segment(m - 12 * u, m + 32 * u, m + 48 * u, m - 34 * u, 20 * u)), w);
                    break;
                case "close":
                    c.Fill(Union(Segment(m - 36 * u, m - 36 * u, m + 36 * u, m + 36 * u, 18 * u), Segment(m - 36 * u, m + 36 * u, m + 36 * u, m - 36 * u, 18 * u)), w);
                    break;
                case "video":
                    c.Fill(RoundBox(m - 10 * u, m, 42 * u, 30 * u, 8 * u), w);
                    c.Fill(Triangle(new Vector2(m + 30 * u, m), new Vector2(m + 58 * u, m - 26 * u), new Vector2(m + 58 * u, m + 26 * u)), w);
                    c.Fill(Triangle(new Vector2(m - 20 * u, m - 16 * u), new Vector2(m - 20 * u, m + 16 * u), new Vector2(m + 8 * u, m)), new Color(0, 0, 0, 0.45f));
                    break;
                case "trophy":
                    c.Fill(Subtract(Circle(m, m - 16 * u, 36 * u), RoundBox(m, m - 56 * u, 60 * u, 24 * u, 0)), w);
                    c.Fill(RoundBox(m, m - 30 * u, 36 * u, 10 * u, 2 * u), w);
                    c.Fill(RoundBox(m, m + 24 * u, 8 * u, 16 * u, 2 * u), w);
                    c.Fill(RoundBox(m, m + 44 * u, 30 * u, 8 * u, 3 * u), w);
                    c.Fill(Subtract(Ring(m - 40 * u, m - 22 * u, 16 * u, 8 * u), RoundBox(m - 24 * u, m - 22 * u, 16 * u, 40 * u, 0)), w);
                    c.Fill(Subtract(Ring(m + 40 * u, m - 22 * u, 16 * u, 8 * u), RoundBox(m + 24 * u, m - 22 * u, 16 * u, 40 * u, 0)), w);
                    break;
                case "engine":
                    c.Fill(RoundBox(m, m + 6 * u, 40 * u, 28 * u, 6 * u), w);
                    c.Fill(RoundBox(m - 10 * u, m - 30 * u, 18 * u, 12 * u, 3 * u), w);
                    c.Fill(RoundBox(m + 50 * u, m + 6 * u, 10 * u, 14 * u, 3 * u), w);
                    c.Fill(RoundBox(m - 50 * u, m + 10 * u, 10 * u, 10 * u, 3 * u), w);
                    c.Fill(Segment(m - 16 * u, m - 2 * u, m - 2 * u, m + 16 * u, 8 * u), new Color(0, 0, 0, 0.45f));
                    c.Fill(Segment(m - 2 * u, m + 16 * u, m + 16 * u, m - 6 * u, 8 * u), new Color(0, 0, 0, 0.45f));
                    break;
                case "speed":
                    c.Fill(Subtract(Ring(m, m + 14 * u, 48 * u, 14 * u), RoundBox(m, m + 60 * u, 80 * u, 30 * u, 0)), w);
                    c.Fill(Segment(m, m + 14 * u, m + 34 * u, m - 20 * u, 10 * u), w);
                    c.Fill(Circle(m, m + 14 * u, 10 * u), w);
                    break;
                case "suspension":
                {
                    var zig = Segment(m - 40 * u, m - 44 * u, m - 40 * u, m - 30 * u, 10 * u);
                    float y0 = m - 30 * u; int segs = 6; float step = 60 * u / segs;
                    for (int i = 0; i < segs; i++)
                    {
                        float x0 = (i % 2 == 0) ? m - 40 * u : m + 40 * u;
                        float x1 = (i % 2 == 0) ? m + 40 * u : m - 40 * u;
                        zig = Union(zig, Segment(x0, y0 + i * step, x1, y0 + (i + 1) * step, 10 * u));
                    }
                    zig = Union(zig, Segment(m - 40 * u, m + 30 * u, m - 40 * u, m + 44 * u, 10 * u));
                    zig = Union(zig, RoundBox(m, m - 50 * u, 46 * u, 6 * u, 3 * u), RoundBox(m, m + 50 * u, 46 * u, 6 * u, 3 * u));
                    c.Fill(zig, w);
                    break;
                }
                case "grip":
                {
                    var tyre = Ring(m, m, 46 * u, 18 * u);
                    for (int i = 0; i < 12; i++)
                        tyre = Union(tyre, Rotated(RoundBox(m, m - 56 * u, 6 * u, 7 * u, 2 * u), m, m, i * 30f));
                    c.Fill(Subtract(tyre, Circle(m, m, 26 * u)), w);
                    c.Fill(Circle(m, m, 10 * u), w);
                    break;
                }
                case "brakes":
                    c.Fill(Subtract(Ring(m, m, 44 * u, 16 * u), Union(RoundBox(m, m, 12 * u, 70 * u, 0), RoundBox(m, m, 70 * u, 12 * u, 0))), w);
                    c.Fill(Circle(m, m, 16 * u), w);
                    c.Fill(RoundBox(m + 54 * u, m, 8 * u, 28 * u, 3 * u), w);
                    break;
            }
        }

        // ------------------------------------------------------------------ logo & world art

        public static void GenerateLogo()
        {
            int s = 512;
            var c = new Canvas(s, s);
            float m = s / 2f;
            // Mud splash backdrop.
            Func<float, float, float> splash = (x, y) =>
            {
                float dx = x - m, dy = y - m;
                float ang = Mathf.Atan2(dy, dx);
                float r = 190f + 26f * Mathf.Sin(ang * 7f + 0.4f) + 14f * Mathf.Sin(ang * 13f + 2f);
                return Mathf.Sqrt(dx * dx + dy * dy) - r;
            };
            c.FillGradient(splash, new Color(0.55f, 0.36f, 0.18f), new Color(0.30f, 0.19f, 0.09f));
            // Tyre.
            c.Fill(Ring(m, m, 150f, 50f), new Color(0.10f, 0.10f, 0.10f));
            var knobs = Ring(m, m, 176f, 14f);
            for (int i = 0; i < 18; i++)
                knobs = Union(knobs, Rotated(RoundBox(m, m - 176f, 12f, 16f, 3f), m, m, i * 20f));
            c.Fill(knobs, new Color(0.14f, 0.14f, 0.14f));
            c.Fill(Ring(m, m, 102f, 18f), new Color(0.85f, 0.86f, 0.88f));
            for (int i = 0; i < 8; i++)
                c.Fill(Rotated(RoundBox(m, m - 55f, 5f, 50f, 2f), m, m, i * 45f), new Color(0.85f, 0.86f, 0.88f));
            c.Fill(Circle(m, m, 28f), new Color(0.96f, 0.55f, 0.11f));
            c.Fill(Circle(m, m, 14f), new Color(0.2f, 0.2f, 0.2f));
            // Speed streaks.
            for (int i = 0; i < 3; i++)
            {
                float yy = m - 60f + i * 60f;
                c.Fill(RoundBox(m - 300f + i * 20f, yy, 60f - i * 12f, 10f, 5f), new Color(0.96f, 0.55f, 0.11f, 0.9f));
            }
            Save(c, $"{UIFolder}/Logo_Emblem.png");
        }

        public struct WorldArtStyle
        {
            public string name;
            public Color skyTop, skyBottom, far, mid, near, accent;
            public int kind; // 0 forest, 1 desert, 2 snow, 3 jungle
        }

        public static readonly WorldArtStyle[] WorldArt =
        {
            new WorldArtStyle { name = "MuddyForest", skyTop = new Color(0.30f, 0.50f, 0.70f), skyBottom = new Color(0.78f, 0.85f, 0.80f), far = new Color(0.40f, 0.55f, 0.45f), mid = new Color(0.22f, 0.40f, 0.22f), near = new Color(0.12f, 0.26f, 0.12f), accent = new Color(0.45f, 0.30f, 0.16f), kind = 0 },
            new WorldArtStyle { name = "DesertHills", skyTop = new Color(0.35f, 0.55f, 0.85f), skyBottom = new Color(0.98f, 0.80f, 0.55f), far = new Color(0.85f, 0.62f, 0.45f), mid = new Color(0.78f, 0.50f, 0.30f), near = new Color(0.60f, 0.36f, 0.20f), accent = new Color(0.90f, 0.72f, 0.45f), kind = 1 },
            new WorldArtStyle { name = "SnowMountain", skyTop = new Color(0.45f, 0.60f, 0.85f), skyBottom = new Color(0.88f, 0.92f, 0.98f), far = new Color(0.72f, 0.80f, 0.92f), mid = new Color(0.55f, 0.65f, 0.80f), near = new Color(0.90f, 0.94f, 1.0f), accent = new Color(0.35f, 0.42f, 0.55f), kind = 2 },
            new WorldArtStyle { name = "JungleChallenge", skyTop = new Color(0.25f, 0.55f, 0.60f), skyBottom = new Color(0.80f, 0.90f, 0.70f), far = new Color(0.35f, 0.60f, 0.45f), mid = new Color(0.18f, 0.45f, 0.25f), near = new Color(0.08f, 0.28f, 0.12f), accent = new Color(0.95f, 0.60f, 0.20f), kind = 3 },
        };

        public static void GenerateWorldArtwork()
        {
            int w = 512, h = 288;
            foreach (var style in WorldArt)
            {
                var c = new Canvas(w, h);
                int seed = style.name.GetHashCode() & 0xFFFF;
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (float)h;
                    var sky = Color.Lerp(style.skyBottom, style.skyTop, Mathf.Pow(v, 0.9f));
                    sky.a = 1f;
                    c.Px[y * w + x] = sky;
                }
                // Sun / moon.
                c.Fill(Circle(w * 0.78f, h * 0.72f, style.kind == 2 ? 26f : 34f), style.kind == 2 ? new Color(1f, 1f, 1f, 0.9f) : new Color(1f, 0.92f, 0.70f, 0.95f));
                // Ridges.
                DrawRidge(c, style.far, 0.46f, 0.12f, 3f, seed, style.kind);
                DrawRidge(c, style.mid, 0.34f, 0.10f, 5f, seed + 11, style.kind);
                DrawRidge(c, style.near, 0.22f, 0.06f, 8f, seed + 23, style.kind);
                // Ground strip and themed props.
                for (int y = 0; y < h * 0.16f; y++)
                for (int x = 0; x < w; x++)
                    c.Px[y * w + x] = Color.Lerp(style.near, style.accent, 0.35f + 0.1f * Fbm(x / (float)w, y / (float)h, 8, 2, seed));
                DrawThemeProps(c, style, seed);
                Save(c, $"{UIFolder}/World_{style.name}.png");
            }
        }

        private static void DrawRidge(Canvas c, Color color, float baseY, float amp, float freq, int seed, int kind)
        {
            int w = c.W, h = c.H;
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float n = Fbm(u, 0.5f, Mathf.RoundToInt(freq), 3, seed);
                float peak = kind == 2 ? Mathf.Abs(Mathf.Sin(u * freq * 3.1f + seed)) : n; // sharper peaks for snow mountains
                float top = (baseY + (kind == 2 ? peak * amp * 1.6f : (n - 0.5f) * amp * 2f)) * h;
                for (int y = 0; y < h; y++)
                {
                    if (y > top) break;
                    c.Px[y * w + x] = color;
                }
            }
        }

        private static void DrawThemeProps(Canvas c, WorldArtStyle style, int seed)
        {
            int w = c.W, h = c.H;
            var dark = Color.Lerp(style.near, Color.black, 0.35f);
            for (int i = 0; i < 9; i++)
            {
                float x = (i + 0.5f) / 9f * w + (Hash(i, 0, seed) - 0.5f) * 30f;
                float baseY = h * 0.14f + Hash(i, 1, seed) * 14f;
                float scale = 0.7f + Hash(i, 2, seed) * 0.6f;
                switch (style.kind)
                {
                    case 0: // pines
                        c.Fill(Triangle(new Vector2(x - 18f * scale, baseY), new Vector2(x + 18f * scale, baseY), new Vector2(x, baseY + 70f * scale)), dark);
                        c.Fill(Triangle(new Vector2(x - 14f * scale, baseY + 30f * scale), new Vector2(x + 14f * scale, baseY + 30f * scale), new Vector2(x, baseY + 85f * scale)), dark);
                        break;
                    case 1: // cacti and mesas
                        if (i % 3 == 0)
                            c.Fill(RoundBox(x, baseY + 20f * scale, 40f * scale, 20f * scale, 6f), dark);
                        else
                        {
                            c.Fill(RoundBox(x, baseY + 28f * scale, 6f * scale, 30f * scale, 5f), dark);
                            c.Fill(RoundBox(x - 14f * scale, baseY + 30f * scale, 5f * scale, 14f * scale, 4f), dark);
                            c.Fill(RoundBox(x - 10f * scale, baseY + 18f * scale, 9f * scale, 4f * scale, 3f), dark);
                        }
                        break;
                    case 2: // snowy pines
                        c.Fill(Triangle(new Vector2(x - 16f * scale, baseY), new Vector2(x + 16f * scale, baseY), new Vector2(x, baseY + 64f * scale)), new Color(0.2f, 0.28f, 0.38f));
                        c.Fill(Triangle(new Vector2(x - 10f * scale, baseY + 24f * scale), new Vector2(x + 10f * scale, baseY + 24f * scale), new Vector2(x, baseY + 66f * scale)), new Color(0.95f, 0.97f, 1f));
                        break;
                    default: // palms
                        c.Fill(Segment(x, baseY, x + 6f * scale, baseY + 70f * scale, 7f * scale), dark);
                        for (int f = 0; f < 5; f++)
                        {
                            float a = -20f + f * 50f;
                            float rad = a * Mathf.Deg2Rad;
                            c.Fill(Segment(x + 6f * scale, baseY + 70f * scale, x + 6f * scale + Mathf.Cos(rad) * 34f * scale, baseY + 70f * scale + Mathf.Sin(rad) * 20f * scale - 10f, 6f * scale), dark);
                        }
                        break;
                }
            }
        }

        [MenuItem("MudRider/Generate/Textures & Sprites")]
        public static void GenerateAll()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                GenerateSurfaceTextures();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            GenerateUISprites();
            GenerateIcons();
            GenerateLogo();
            GenerateWorldArtwork();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorHelpers.Log("Textures generated.");
        }
    }
}
