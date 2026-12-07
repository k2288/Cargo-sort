using System.Collections.Generic;
using CargoSort.Core;
using UnityEngine;

namespace CargoSort.Game
{
    /// <summary>
    /// Draws World Tour pictures (a city skyline, one landmark, a city stamp) into small textures, from the
    /// shared shape data in <see cref="WorldTour"/>. Same look as the SVG drawings in the web preview.
    /// Pictures are cached, so each one is drawn once.
    /// </summary>
    public static class TourArt
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        private static readonly Color Silhouette = new Color(1, 1, 1, 0.17f);
        private static readonly Color GroundStrip = new Color(20 / 255f, 30 / 255f, 50 / 255f, 0.55f);
        private static readonly Color Sun = new Color(1, 1, 1, 0.55f);
        private static readonly Color Warm = new Color32(0xFF, 0xD7, 0x5E, 0xFF);

        /// <summary>A city's skyline (100 x 60): all 4 landmarks, built ones in color.</summary>
        public static Sprite Skyline(int city, int mask)
        {
            return Get($"sky{city}_{mask}", 0, 0, 100, 60, 500, 300, city, c =>
            {
                c.Circle(78, 16, 7, Sun);
                c.Rect(-10, 54, 120, 10, GroundStrip);
                for (int i = 0; i < WorldTour.MarksPerCity; i++) c.Landmark(WorldTour.Cities[city].Marks[i], WorldTour.Slots[i], 54, 0.5f, WorldTour.IsBuilt(mask, i));
            });
        }

        /// <summary>One landmark on its city's sky (square), for the landmark list.</summary>
        public static Sprite Mark(int city, int mark, bool built)
        {
            return Get($"mark{city}_{mark}_{built}", 0, 0, 60, 60, 180, 180, city, c =>
            {
                c.Rect(-10, 56, 80, 10, GroundStrip);
                c.Landmark(WorldTour.Cities[city].Marks[mark], 30, 56, 0.52f, built);
            });
        }

        /// <summary>A square stamp of a city (the middle of its skyline) for the cities grid.</summary>
        public static Sprite Stamp(int city, int mask)
        {
            return Get($"stamp{city}_{mask}", 20, 4, 60, 56, 180, 168, city, c =>
            {
                c.Rect(-10, 54, 120, 10, GroundStrip);
                for (int i = 0; i < WorldTour.MarksPerCity; i++) c.Landmark(WorldTour.Cities[city].Marks[i], WorldTour.Slots[i], 54, 0.5f, WorldTour.IsBuilt(mask, i));
            });
        }

        // ---- Scenic splash and home (Dec 2026): same look as sceneSVG / truckSVG / treeSVG in the web preview ----

        private static readonly Color Ink = new Color32(0x2B, 0x11, 0x70, 0xFF);
        public const float LandHorizon = 170f, LandHeight = 200f, LandLeft = -60f, LandWidth = 480f;

        public static Color Mix(Color a, Color b, float k) => Color.Lerp(a, b, k);
        public static Color SkyTop(int city) => Mix(Hex(0x4B5FE0), Hex(WorldTour.Cities[city].SkyHigh), 0.38f);

        /// <summary>A three-stop vertical gradient (top, middle at 55%, bottom) for the scenic sky.</summary>
        public static Sprite Sky3(int city)
        {
            string key = "sky3_" + city;
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var c = WorldTour.Cities[city];
            Color top = SkyTop(city), mid = Hex(c.SkyHigh), low = Hex(c.SkyLow);
            const int h = 128;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float t = 1f - y / (h - 1f); // 0 = top
                tex.SetPixel(0, y, t < 0.55f ? Color.Lerp(top, mid, t / 0.55f) : Color.Lerp(mid, low, (t - 0.55f) / 0.45f));
            }
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// The land on the horizon: a far hill in the city's colours, the four landmarks (built ones in colour), a
        /// nearer hill and the green hill in front. 480 x 200 units (x from -60 to 420, the horizon 30 units above
        /// the bottom), on a see-through background.
        /// </summary>
        public static Sprite Land(int city, int mask, float markScale, int pxPerUnit = 3)
        {
            return Get($"land{city}_{mask}_{markScale}_{pxPerUnit}", LandLeft, 0, LandWidth, LandHeight, (int)(LandWidth * pxPerUnit), (int)(LandHeight * pxPerUnit), city, c =>
            {
                var cityData = WorldTour.Cities[city];
                Color high = Hex(cityData.SkyHigh), far = Mix(high, Hex(0x6A3CC8), 0.55f), near = Mix(high, Hex(0x4A2A9C), 0.7f);
                const float HZ = LandHorizon;
                c.Below(x => Hill(x, HZ - 20, 34, 1.6f, 1.2f), LandHeight, new Color(far.r, far.g, far.b, 0.55f));
                for (int i = 0; i < WorldTour.MarksPerCity; i++)
                    c.Landmark(cityData.Marks[i], 360 * (0.14f + i * 0.24f), HZ + 2, markScale, WorldTour.IsBuilt(mask, i));
                c.Below(x => Hill(x, HZ + 6, 14, 2.3f, 4f), LandHeight, new Color(near.r, near.g, near.b, 0.45f));
                c.Below(x => Hill(x, HZ + 14, 10, 1.4f, 0.3f), LandHeight, GrassTop);
                c.Below(x => Hill(x, HZ + 14, 10, 1.4f, 0.3f), HZ + 30, new Color(1, 1, 1, 0.18f));
            }, false);
        }

        public static readonly Color GrassTop = new Color32(0x8F, 0xE0, 0x5F, 0xFF), GrassMid = new Color32(0x5C, 0xC2, 0x4E, 0xFF), GrassLow = new Color32(0x3F, 0x9A, 0x45, 0xFF);

        private static float Hill(float x, float y, float amp, float waves, float phase) =>
            y - amp * (0.5f + 0.5f * Mathf.Sin(phase + x / 360f * waves * Mathf.PI * 2f));

        /// <summary>16 soft sun rays around the centre of a 700 x 700 square (white; tint and fade with the Image colour).</summary>
        public static Sprite Rays()
        {
            return Get("rays", -350, -350, 700, 700, 512, 512, 0, c =>
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f, b = a + 0.11f, R = 500f;
                    c.Triangle(0, 0, R * Mathf.Cos(a), R * Mathf.Sin(a), R * Mathf.Cos(b), R * Mathf.Sin(b), Color.white);
                }
            }, false);
        }

        /// <summary>A round glow, white in the middle fading to nothing at the edge.</summary>
        public static Sprite Glow()
        {
            const string key = "glow";
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1, d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 1.6f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = sprite;
            return sprite;
        }

        /// <summary>A round tree with its shadow; the sprite's pivot is where the trunk meets the ground.</summary>
        public static Sprite Tree()
        {
            return Get("tree", -16, -40, 32, 47, 128, 188, 0, c =>
            {
                c.Ellipse(0, 2, 13, 4, new Color(20 / 255f, 40 / 255f, 20 / 255f, 0.25f));
                c.RoundRect(-2.5f, -14, 5, 16, 2, new Color32(0x8A, 0x5A, 0x2B, 0xFF));
                c.Circle(0, -24, 14, new Color32(0x3A, 0x9E, 0x3F, 0xFF));
                c.Circle(-4, -27, 11, new Color32(0x5F, 0xCF, 0x55, 0xFF));
                c.Circle(-7, -31, 3.5f, new Color(1, 1, 1, 0.35f));
            }, false, new Vector2(0.5f, 7f / 47f));
        }

        /// <summary>A small crate (20 units) with outline and planks.</summary>
        public static Sprite Crate(Color color)
        {
            string key = "crate" + ColorUtility.ToHtmlStringRGB(color);
            return Get(key, -2, -2, 24, 26, 96, 104, 0, c => c.Crate(0, 0, 20, color), false);
        }

        /// <summary>
        /// A side-view truck facing right with crates on its bed (440 x 285 units: x from -20 to 420, y from -265 to 20).
        /// The sprite's pivot is the road under the rear of the bed (unit 0, 0).
        /// </summary>
        public static Sprite Truck(Color bed, Color cab, Color[] crates, int pxPerUnit2 = 1)
        {
            string key = $"truck{ColorUtility.ToHtmlStringRGB(bed)}{ColorUtility.ToHtmlStringRGB(cab)}{crates.Length}{(crates.Length > 0 ? ColorUtility.ToHtmlStringRGB(crates[0]) : "")}_{pxPerUnit2}";
            return Get(key, -20, -265, 440, 285, 440 * pxPerUnit2, 285 * pxPerUnit2, 0, c =>
            {
                c.Ellipse(200, 2, 210, 14, new Color(20 / 255f, 10 / 255f, 60 / 255f, 0.25f));
                for (int i = 0; i < crates.Length; i++) c.Crate(14 + i * 80, -232, 72, crates[i]);
                c.RoundRect(-10.5f, -98.5f, 413, 43, 18.5f, Ink);
                c.RoundRect(-1.5f, -89.5f, 395, 25, 9.5f, new Color32(0x4B, 0x3F, 0x6B, 0xFF));
                c.Polygon(new[] { new Vector2(257, -89), new Vector2(257, -232), new Vector2(266, -250), new Vector2(282, -255), new Vector2(330, -255),
                    new Vector2(355, -246), new Vector2(367, -233), new Vector2(397, -172), new Vector2(405, -146), new Vector2(405, -89) }, Ink);
                c.Polygon(new[] { new Vector2(267, -99), new Vector2(267, -228), new Vector2(275, -243), new Vector2(282, -245), new Vector2(330, -245),
                    new Vector2(350, -238), new Vector2(358, -227), new Vector2(387, -168), new Vector2(395, -144), new Vector2(395, -99) }, cab);
                c.Polygon(new[] { new Vector2(286, -232), new Vector2(333, -232), new Vector2(350, -221), new Vector2(376, -172), new Vector2(286, -172) }, Ink);
                c.Polygon(new[] { new Vector2(294, -224), new Vector2(331, -224), new Vector2(344, -215), new Vector2(364, -180), new Vector2(294, -180) }, new Color32(0xBF, 0xE9, 0xFF, 0xFF));
                c.Triangle(298, -221, 314, -221, 300, -192, new Color(1, 1, 1, 0.8f));
                c.RoundRect(-5, -195, 262, 114, 21, Ink);
                c.RoundRect(5, -185, 242, 94, 11, bed);
                c.RoundRect(16, -176, 220, 16, 8, new Color(1, 1, 1, 0.35f));
                foreach (float wx in new[] { 70f, 330f })
                {
                    c.Circle(wx, -40, 44.5f, Ink);
                    c.Circle(wx, -40, 35.5f, new Color32(0x3A, 0x35, 0x50, 0xFF));
                    c.Circle(wx, -40, 21, Ink);
                    c.Circle(wx, -40, 15, new Color32(0xD9, 0xD6, 0xE6, 0xFF));
                }
            }, false, new Vector2(20f / 440f, 20f / 285f));
        }

        private static Sprite Get(string key, float vx, float vy, float vw, float vh, int w, int h, int city, System.Action<Canvas> draw, bool sky = true, Vector2? pivot = null)
        {
            if (cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            var canvas = new Canvas(vx, vy, vw, vh, w, h);
            var c = WorldTour.Cities[city];
            if (sky) canvas.Sky(Hex(c.SkyHigh), Hex(c.SkyLow));
            draw(canvas);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(canvas.Pixels());
            tex.Apply();
            sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot ?? new Vector2(0.5f, 0.5f), 100f);
            cache[key] = sprite;
            return sprite;
        }

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);

        private static Color ShadeOf(char shade, Color main)
        {
            switch (shade)
            {
                case 'd': return new Color(main.r * 0.72f, main.g * 0.72f, main.b * 0.72f, 1);
                case 'l': return Color.Lerp(main, Color.white, 0.6f);
                case 'w': return Warm;
                default: return main;
            }
        }

        /// <summary>A tiny software painter in SVG coordinates (y down), with 3 x 3 samples per pixel for smooth edges.</summary>
        private sealed class Canvas
        {
            private readonly float vx, vy, vw, vh;
            private readonly int w, h;
            private readonly Color[] px;

            public Canvas(float vx, float vy, float vw, float vh, int w, int h)
            {
                this.vx = vx; this.vy = vy; this.vw = vw; this.vh = vh; this.w = w; this.h = h;
                px = new Color[w * h];
            }

            /// <summary>Same as the preview: a gradient over a sky box from y = -100 to y = 300.</summary>
            public void Sky(Color high, Color low)
            {
                for (int y = 0; y < h; y++)
                {
                    float sy = vy + (y + 0.5f) / h * vh;
                    var col = Color.Lerp(high, low, Mathf.Clamp01((sy + 100) / 400f));
                    for (int x = 0; x < w; x++) px[y * w + x] = col;
                }
            }

            public void Rect(float x, float y, float rw, float rh, Color col) =>
                Fill(x, y, x + rw, y + rh, col, (sx, sy) => sx >= x && sx <= x + rw && sy >= y && sy <= y + rh);

            public void Circle(float cx, float cy, float r, Color col) =>
                Fill(cx - r, cy - r, cx + r, cy + r, col, (sx, sy) => (sx - cx) * (sx - cx) + (sy - cy) * (sy - cy) <= r * r);

            public void Triangle(float x1, float y1, float x2, float y2, float x3, float y3, Color col)
            {
                Fill(Mathf.Min(x1, Mathf.Min(x2, x3)), Mathf.Min(y1, Mathf.Min(y2, y3)), Mathf.Max(x1, Mathf.Max(x2, x3)), Mathf.Max(y1, Mathf.Max(y2, y3)), col, (sx, sy) =>
                {
                    float d1 = (sx - x2) * (y1 - y2) - (x1 - x2) * (sy - y2);
                    float d2 = (sx - x3) * (y2 - y3) - (x2 - x3) * (sy - y3);
                    float d3 = (sx - x1) * (y3 - y1) - (x3 - x1) * (sy - y1);
                    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                    return !(neg && pos);
                });
            }

            /// <summary>A landmark standing on the ground at (x, ground), scale s. Not built = a faint silhouette.</summary>
            public void Landmark(WorldTour.Landmark mark, float x, float ground, float s, bool built)
            {
                var main = Hex(mark.Color);
                foreach (var p in WorldTour.Shapes[mark.Shape])
                {
                    var col = built ? ShadeOf(p.Shade, main) : Silhouette;
                    var n = p.N;
                    switch (p.Kind)
                    {
                        case 'r': Rect(x + n[0] * s, ground - (n[1] + n[3]) * s, n[2] * s, n[3] * s, col); break;
                        case 'c': Circle(x + n[0] * s, ground - n[1] * s, n[2] * s, col); break;
                        default: Triangle(x + n[0] * s, ground - n[1] * s, x + n[2] * s, ground - n[3] * s, x + n[4] * s, ground - n[5] * s, col); break;
                    }
                }
            }


            public void Ellipse(float cx, float cy, float rx, float ry, Color col) =>
                Fill(cx - rx, cy - ry, cx + rx, cy + ry, col, (sx, sy) => (sx - cx) * (sx - cx) / (rx * rx) + (sy - cy) * (sy - cy) / (ry * ry) <= 1f);

            public void RoundRect(float x, float y, float rw, float rh, float r, Color col)
            {
                r = Mathf.Min(r, Mathf.Min(rw, rh) / 2f);
                Fill(x, y, x + rw, y + rh, col, (sx, sy) =>
                {
                    if (sx < x || sx > x + rw || sy < y || sy > y + rh) return false;
                    float dx = Mathf.Max(x + r - sx, 0, sx - (x + rw - r)), dy = Mathf.Max(y + r - sy, 0, sy - (y + rh - r));
                    return dx * dx + dy * dy <= r * r;
                });
            }

            /// <summary>A filled polygon (even-odd rule).</summary>
            public void Polygon(Vector2[] pts, Color col)
            {
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (var p in pts) { minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); }
                Fill(minX, minY, maxX, maxY, col, (sx, sy) =>
                {
                    bool inside = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                        if ((pts[i].y > sy) != (pts[j].y > sy) && sx < (pts[j].x - pts[i].x) * (sy - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x) inside = !inside;
                    return inside;
                });
            }

            /// <summary>A crate of size s with its top-left at (x, y): shadow, dark outline, colour and two light planks.</summary>
            public void Crate(float x, float y, float s, Color col)
            {
                float st = s * 0.08f, r = s * 0.16f;
                RoundRect(x, y + s * 0.08f, s, s, r, new Color(Ink.r, Ink.g, Ink.b, 0.35f));
                RoundRect(x - st / 2, y - st / 2, s + st, s + st, r + st / 2, Ink);
                RoundRect(x + st / 2, y + st / 2, s - st, s - st, Mathf.Max(0, r - st / 2), col);
                RoundRect(x + s * 0.14f, y + s * 0.3f, s * 0.72f, s * 0.12f, s * 0.05f, new Color(1, 1, 1, 0.3f));
                RoundRect(x + s * 0.14f, y + s * 0.58f, s * 0.72f, s * 0.12f, s * 0.05f, new Color(1, 1, 1, 0.3f));
            }

            /// <summary>Fills everything under a curve top(x) down to y = bottom (fast: one column at a time, soft top edge).</summary>
            public void Below(System.Func<float, float> top, float bottom, Color col)
            {
                for (int x = 0; x < w; x++)
                {
                    float ux = vx + (x + 0.5f) / w * vw;
                    float py = (top(ux) - vy) / vh * h, pb = (bottom - vy) / vh * h;
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(py)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(pb) - 1);
                    for (int y = y0; y <= y1; y++)
                    {
                        float cover = Mathf.Clamp01(y + 1 - py) * Mathf.Clamp01(pb - y);
                        if (cover <= 0) continue;
                        Blend(ref px[y * w + x], col, col.a * cover);
                    }
                }
            }

            private static void Blend(ref Color d, Color col, float a)
            {
                float na = d.a + (1f - d.a) * a;
                d = na <= 0f ? d : new Color((d.r * d.a * (1f - a) + col.r * a) / na, (d.g * d.a * (1f - a) + col.g * a) / na, (d.b * d.a * (1f - a) + col.b * a) / na, na);
            }

            private void Fill(float minX, float minY, float maxX, float maxY, Color col, System.Func<float, float, bool> inside)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((minX - vx) / vw * w) - 1), x1 = Mathf.Min(w - 1, Mathf.CeilToInt((maxX - vx) / vw * w) + 1);
                int y0 = Mathf.Max(0, Mathf.FloorToInt((minY - vy) / vh * h) - 1), y1 = Mathf.Min(h - 1, Mathf.CeilToInt((maxY - vy) / vh * h) + 1);
                if (x0 > x1 || y0 > y1) return; // the shape lies outside the picture
                // Pixel corners are shared with the neighbours, so test each corner once (one row at a time). When all four
                // corners and the centre agree, the pixel is fully in or out; only edge pixels take 3 x 3 samples.
                int cols = x1 - x0 + 2;
                var above = new bool[cols];
                var below = new bool[cols];
                for (int i = 0; i < cols; i++) above[i] = inside(vx + (float)(x0 + i) / w * vw, vy + (float)y0 / h * vh);
                for (int y = y0; y <= y1; y++)
                {
                    float uy = vy + (float)(y + 1) / h * vh;
                    for (int i = 0; i < cols; i++) below[i] = inside(vx + (float)(x0 + i) / w * vw, uy);
                    for (int x = x0; x <= x1; x++)
                    {
                        int k = x - x0;
                        bool a = above[k];
                        int hits;
                        if (a == above[k + 1] && a == below[k] && a == below[k + 1] &&
                            a == inside(vx + (x + 0.5f) / w * vw, vy + (y + 0.5f) / h * vh))
                            hits = a ? 9 : 0;
                        else
                        {
                            hits = 0;
                            for (int j = 0; j < 3; j++)
                                for (int i = 0; i < 3; i++)
                                    if (inside(vx + (x + (i + 0.5f) / 3f) / w * vw, vy + (y + (j + 0.5f) / 3f) / h * vh)) hits++;
                        }
                        if (hits == 0) continue;
                        float alpha = col.a * hits / 9f;
                        ref var d = ref px[y * w + x];
                        // Normal alpha blending, so shapes can be drawn on a see-through background too.
                        float na = d.a + (1f - d.a) * alpha;
                        d = na <= 0f ? d : new Color((d.r * d.a * (1f - alpha) + col.r * alpha) / na, (d.g * d.a * (1f - alpha) + col.g * alpha) / na, (d.b * d.a * (1f - alpha) + col.b * alpha) / na, na);
                    }
                    var swap = above; above = below; below = swap;
                }
            }

            /// <summary>Unity textures start at the bottom row.</summary>
            public Color32[] Pixels()
            {
                var o = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++) o[(h - 1 - y) * w + x] = px[y * w + x];
                return o;
            }
        }
    }
}
