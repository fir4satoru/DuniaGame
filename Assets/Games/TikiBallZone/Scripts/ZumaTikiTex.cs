using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Tekstur bergaya batu/tiki yang lebih halus (anti-aliased & SmoothStep) untuk HUD & dekorasi.
    /// </summary>
    public static class ZumaTikiTex
    {
        static Texture2D Tex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.hideFlags = HideFlags.DontSave;
            return t;
        }

        static Sprite Sprite9(Texture2D tex, int border)
        {
            var b = new Vector4(border, border, border, border);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b);
        }

        static float RoundedSdf(float x, float y, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(x) - (halfW - r);
            float qy = Mathf.Abs(y) - (halfH - r);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>Papan HUD kayu/batu bertepi emas halus (9-slice).</summary>
        public static Sprite Panel(int size = 256, float borderFraction = 0.30f)
        {
            var tex = Tex(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float radius = size * 0.22f;
            float scale = size / 160f;

            Color outlineCol = new Color(0.06f, 0.045f, 0.03f);
            Color goldBright = new Color(0.95f, 0.78f, 0.36f);
            Color goldOuter = new Color(0.66f, 0.50f, 0.22f);
            Color goldInner = new Color(0.30f, 0.20f, 0.09f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = RoundedSdf(dx, dy, half - 2f, half - 2f, radius);
                    if (d > 1.2f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    float a = Mathf.Clamp01((0.75f - d) / 1.5f);
                    float edge = -d / scale;

                    float grain = Mathf.PerlinNoise((x / scale + 3f) * 0.08f, (y / scale + 7f) * 0.28f);
                    Color fill = Color.Lerp(new Color(0.14f, 0.09f, 0.055f), new Color(0.22f, 0.145f, 0.09f), grain);
                    float hl = Mathf.Clamp01((-(dx + dy)) / (half * 1.15f) + 0.45f);

                    float bezelT = Mathf.Clamp01((edge - 3.5f) / 10f);
                    Color bezel = Color.Lerp(goldOuter, goldInner, bezelT);
                    bezel = Color.Lerp(bezel, new Color(1f, 0.88f, 0.48f), hl * 0.32f);

                    Color c = fill;
                    // Blend halus antar zona outline -> bezel -> rim emas -> fill
                    float wRim = 1f - Mathf.SmoothStep(16.5f, 18.5f, edge);
                    float wBezel = 1f - Mathf.SmoothStep(13.5f, 15.5f, edge);
                    float wOut = 1f - Mathf.SmoothStep(2.5f, 4.2f, edge);

                    c = Color.Lerp(c, goldBright, wRim);
                    c = Color.Lerp(c, bezel, wBezel);
                    c = Color.Lerp(c, outlineCol, wOut);

                    px[y * size + x] = new Color32(
                        (byte)(Mathf.Clamp01(c.r) * 255f),
                        (byte)(Mathf.Clamp01(c.g) * 255f),
                        (byte)(Mathf.Clamp01(c.b) * 255f),
                        (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Sprite9(tex, Mathf.RoundToInt(size * borderFraction));
        }

        /// <summary>Bingkai tipis gelap dengan aksen emas lembut di tepi layar.</summary>
        public static Sprite Frame(int size = 384, int borderPx = 88)
        {
            var tex = Tex(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half);
                    float dy = Mathf.Abs(y + 0.5f - half);
                    float edge = half - Mathf.Max(dx, dy);

                    float outerAlpha = 1f - Mathf.SmoothStep(12f, 44f, edge);
                    float goldLine = Mathf.Exp(-Mathf.Pow((edge - 10f) / 2.2f, 2f));

                    Color stone = new Color(0.06f, 0.075f, 0.065f);
                    Color gold = new Color(0.84f, 0.67f, 0.28f);
                    Color c = Color.Lerp(stone, gold, goldLine * 0.65f);
                    float a = Mathf.Max(outerAlpha * 0.72f, goldLine * 0.55f);

                    px[y * size + x] = new Color32(
                        (byte)(Mathf.Clamp01(c.r) * 255f),
                        (byte)(Mathf.Clamp01(c.g) * 255f),
                        (byte)(Mathf.Clamp01(c.b) * 255f),
                        (byte)(Mathf.Clamp01(a) * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Sprite9(tex, borderPx);
        }

        /// <summary>Permata nyawa (emerald) anti-aliased.</summary>
        public static Sprite Gem(int size = 128)
        {
            var tex = Tex(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float r = size * 0.42f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((r - d + 0.75f) / 1.5f);
                    if (a <= 0.004f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    float t = d / r;
                    Color rim = new Color(0.75f, 0.60f, 0.20f);
                    Color darkGem = new Color(0.10f, 0.48f, 0.24f);
                    Color brightGem = new Color(0.42f, 0.96f, 0.54f);

                    float facet = Mathf.Clamp01((dy - dx * 0.35f) / (r * 1.4f) + 0.5f);
                    Color c = Color.Lerp(darkGem, brightGem, facet);

                    float hl = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(dx, dy), new Vector2(-r * 0.28f, r * 0.30f)) / (r * 0.45f));
                    c = Color.Lerp(c, Color.white, Mathf.Pow(hl, 2.5f) * 0.75f);

                    float rimMix = Mathf.SmoothStep(0.76f, 0.88f, t);
                    c = Color.Lerp(c, rim, rimMix);

                    px[y * size + x] = new Color32(
                        (byte)(Mathf.Clamp01(c.r) * 255f),
                        (byte)(Mathf.Clamp01(c.g) * 255f),
                        (byte)(Mathf.Clamp01(c.b) * 255f),
                        (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Medali matahari emas (lubang tujuan).</summary>
        public static Sprite Sun(int size = 192)
        {
            var tex = Tex(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float R = size * 0.44f;
            Color gold = new Color(0.97f, 0.80f, 0.32f);
            Color goldDark = new Color(0.62f, 0.42f, 0.10f);
            Color dark = new Color(0.20f, 0.12f, 0.03f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int n = 0; Color acc = Color.clear;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float dx = x + (sx + 0.5f) / 2f - half;
                            float dy = y + (sy + 0.5f) / 2f - half;
                            float r = Mathf.Sqrt(dx * dx + dy * dy);
                            n++;
                            if (r > R + 1f) continue;

                            float ang = Mathf.Atan2(dy, dx);
                            float tooth = Mathf.Repeat(ang * 12f / (Mathf.PI * 2f), 1f);
                            bool ray = r > R * 0.66f && r <= R && tooth < 0.44f;

                            if (r <= R * 0.66f || ray)
                            {
                                Color c = (r > R * 0.62f && r < R * 0.68f)
                                    ? goldDark
                                    : Color.Lerp(gold, new Color(1f, 0.93f, 0.62f), Mathf.Clamp01(1f - r / R));
                                if (r > R - 2f) c = dark;

                                if (r < R * 0.58f)
                                {
                                    float e1 = Mathf.Sqrt((dx + R * 0.24f) * (dx + R * 0.24f) + (dy - R * 0.15f) * (dy - R * 0.15f));
                                    float e2 = Mathf.Sqrt((dx - R * 0.24f) * (dx - R * 0.24f) + (dy - R * 0.15f) * (dy - R * 0.15f));
                                    if (e1 < R * 0.085f || e2 < R * 0.085f) c = dark;

                                    float m = Mathf.Abs(Mathf.Sqrt(dx * dx + (dy + R * 0.16f) * (dy + R * 0.16f)) - R * 0.30f);
                                    if (m < R * 0.028f && dy < -R * 0.10f) c = dark;
                                }
                                c.a = 1f;
                                acc += c;
                            }
                        }
                    }

                    float hit = acc.a;
                    if (hit <= 0.001f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    Color col = acc / hit;
                    float a = Mathf.Clamp01(hit / n);
                    px[y * size + x] = new Color32(
                        (byte)(Mathf.Clamp01(col.r) * 255f),
                        (byte)(Mathf.Clamp01(col.g) * 255f),
                        (byte)(Mathf.Clamp01(col.b) * 255f),
                        (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Topeng tiki batu dekorasi.</summary>
        public static Sprite Tiki(int size = 160)
        {
            int w = size;
            int h = Mathf.RoundToInt(size * 1.35f);
            var tex = Tex(w, h);
            var px = new Color32[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - halfW;
                    float dy = y + 0.5f - halfH;
                    float d = RoundedSdf(dx, dy, halfW - 3f, halfH - 3f, w * 0.18f);
                    float a = Mathf.Clamp01((0.75f - d) / 1.5f);
                    if (a <= 0.004f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }

                    float n = Mathf.PerlinNoise(x * 0.07f, y * 0.07f);
                    Color c = Color.Lerp(new Color(0.18f, 0.21f, 0.19f), new Color(0.28f, 0.31f, 0.27f), n);

                    // Ukiran mata & mulut
                    bool eyeL = Vector2.Distance(new Vector2(dx, dy), new Vector2(-w * 0.18f, h * 0.14f)) < w * 0.11f;
                    bool eyeR = Vector2.Distance(new Vector2(dx, dy), new Vector2(w * 0.18f, h * 0.14f)) < w * 0.11f;
                    bool mouth = Mathf.Abs(dx) < w * 0.24f && Mathf.Abs(dy + h * 0.16f) < h * 0.07f;
                    if (eyeL || eyeR || mouth) c *= 0.45f;
                    if (d > -4f) c *= 0.65f;

                    px[y * w + x] = new Color32(
                        (byte)(Mathf.Clamp01(c.r) * 255f),
                        (byte)(Mathf.Clamp01(c.g) * 255f),
                        (byte)(Mathf.Clamp01(c.b) * 255f),
                        (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Glyph ukiran batu latar.</summary>
        public static Sprite Glyph(int size = 128)
        {
            var tex = Tex(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) / half;
                    float dy = Mathf.Abs(y + 0.5f - half) / half;
                    float m = Mathf.Max(dx, dy);
                    float ring1 = Mathf.Abs(m - 0.78f);
                    float ring2 = Mathf.Abs(m - 0.46f);
                    float d = Mathf.Min(ring1, ring2);
                    float a = Mathf.Clamp01((0.08f - d) / 0.04f) * (1f - Mathf.SmoothStep(0.84f, 0.94f, m));
                    if (dx < 0.14f && dy < 0.14f) a = 1f;

                    Color c = new Color(0.24f, 0.27f, 0.23f);
                    px[y * size + x] = new Color32(
                        (byte)(c.r * 255f),
                        (byte)(c.g * 255f),
                        (byte)(c.b * 255f),
                        (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Ikon tombol pause: 0 = Play, 1 = Restart, 2 = Quit (supersampled 3x3).</summary>
        public static Sprite Icon(int kind, int size = 160)
        {
            var tex = Tex(size, size);
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    const int samples = 3;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float u = ((x + (sx + 0.5f) / samples) / size) * 2f - 1f;
                            float v = ((y + (sy + 0.5f) / samples) / size) * 2f - 1f;
                            if (InsideIcon(kind, u, v)) hits++;
                        }
                    }

                    float a = hits / (float)(samples * samples);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static bool InsideIcon(int kind, float u, float v)
        {
            if (kind == 0) // Play triangle
            {
                float x = u + 0.08f;
                return x >= -0.45f && x <= 0.55f && Mathf.Abs(v) <= 0.62f * (0.55f - x) / 1.00f;
            }
            if (kind == 1) // Restart circular arrow
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float ang = Mathf.Atan2(v, u) * Mathf.Rad2Deg;
                bool arc = r >= 0.42f && r <= 0.66f && (ang < 45f || ang > 115f);
                // Arrowhead near top-right
                float ax = u - 0.38f;
                float ay = v - 0.36f;
                bool head = ax >= -0.22f && ax <= 0.22f && ay >= -0.20f && ay <= 0.22f && (ax + ay) <= 0.24f;
                return arc || head;
            }
            // 2 = Quit X
            float d1 = Mathf.Abs(u - v);
            float d2 = Mathf.Abs(u + v);
            return (d1 < 0.20f || d2 < 0.20f) && Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) < 0.58f;
        }
    }
}
