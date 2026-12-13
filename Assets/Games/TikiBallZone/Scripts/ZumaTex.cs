using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Generator tekstur procedural (bola, lingkaran, glow, background batu).
    /// Resolusi tinggi dan anti-aliasing halus untuk tampilan yang smooth.
    /// </summary>
    public static class ZumaTex
    {
        static Texture2D NewTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.DontSave;
            return tex;
        }

        static Texture2D NewTex(int size)
        {
            return NewTex(size, size);
        }

        /// <summary>Bola putih dengan shading halus & kilau marmer (di-tint lewat SpriteRenderer.color).</summary>
        public static Sprite Ball(int size = 256)
        {
            var tex = NewTex(size);
            var px = new Color32[size * size];
            float r = size * 0.5f - 2.5f;
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float hx = cx - r * 0.34f;
            float hy = cy + r * 0.34f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((r - d + 0.75f) / 1.5f);
                    if (a <= 0.004f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    float t = Mathf.Clamp01(d / r);
                    float shade = 1f - 0.38f * Mathf.Pow(t, 2.2f);

                    // Kilau specular lembut di kiri-atas
                    float hdx = x + 0.5f - hx;
                    float hdy = y + 0.5f - hy;
                    float glow = Mathf.Clamp01(1f - Mathf.Sqrt(hdx * hdx + hdy * hdy) / (r * 0.90f));
                    shade += 0.58f * Mathf.Pow(glow, 3.2f);

                    // Corak marmer halus
                    float ang = Mathf.Atan2(dy, dx);
                    float swirl = Mathf.Sin(ang * 2f + t * 7.2f);
                    float mask = Mathf.SmoothStep(0.92f, 0.25f, t);
                    shade += Mathf.Clamp01(swirl) * 0.16f * mask;

                    float swirl2 = Mathf.Sin(ang * 3f - t * 4.8f + 1.7f);
                    shade += Mathf.Clamp01(swirl2) * 0.09f * Mathf.SmoothStep(0.80f, 0.15f, t);

                    // Rim darkening halus di tepi
                    float rim = Mathf.SmoothStep(r - 4.5f, r - 0.5f, d);
                    shade *= Mathf.Lerp(1f, 0.56f, rim);

                    byte v = (byte)Mathf.Clamp(shade * 255f, 0f, 255f);
                    px[y * size + x] = new Color32(v, v, v, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>Lingkaran putih rata dengan tepi anti-alias halus.</summary>
        public static Sprite Disc(int size = 256)
        {
            var tex = NewTex(size);
            var px = new Color32[size * size];
            float r = size * 0.5f - 1.5f;
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float a = Mathf.Clamp01((r - Mathf.Sqrt(dx * dx + dy * dy) + 0.75f) / 1.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>Cahaya radial lembut (untuk glow dan partikel pecah).</summary>
        public static Sprite Glow(int size = 128)
        {
            var tex = NewTex(size);
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r;
                    float dy = y + 0.5f - r;
                    float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / r);
                    float a = Mathf.Pow(1f - t, 2.2f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>Cincin emas tipis anti-alias untuk bingkai bola & landasan.</summary>
        public static Sprite Ring(int size = 256)
        {
            var tex = NewTex(size);
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float outer = size * 0.5f - 2.5f;
            float inner = outer * 0.79f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float aOut = Mathf.Clamp01((outer - r + 0.75f) / 1.5f);
                    float aIn = Mathf.Clamp01((r - inner + 0.75f) / 1.5f);
                    float a = aOut * aIn;
                    if (a <= 0.004f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                    float k = Mathf.Clamp01((outer - r) / Mathf.Max(0.001f, outer - inner));
                    float shade = 0.58f + 0.42f * Mathf.Pow(k, 0.65f);
                    float highlight = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(dx, dy), new Vector2(-outer * 0.28f, outer * 0.30f)) / (outer * 0.58f));
                    shade += highlight * 0.35f;

                    byte v = (byte)Mathf.Clamp(shade * 255f, 0f, 255f);
                    px[y * size + x] = new Color32(v, v, v, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>Dinding batu gelap berukir glyph + vignette halus (16:9 landscape).</summary>
        public static Sprite Backdrop(int w = 896, int h = 504)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            var rnd = new System.Random(20240607);
            float aspect = (float)w / h;

            int g1x = 20, g1y = 12;
            int g2x = 48, g2y = 27;
            float[,] n1 = new float[g1x + 1, g1y + 1];
            float[,] n2 = new float[g2x + 1, g2y + 1];
            for (int y = 0; y <= g1y; y++) for (int x = 0; x <= g1x; x++) n1[x, y] = (float)rnd.NextDouble();
            for (int y = 0; y <= g2y; y++) for (int x = 0; x <= g2x; x++) n2[x, y] = (float)rnd.NextDouble();

            Color dark = new Color(0.135f, 0.165f, 0.150f);
            Color light = new Color(0.315f, 0.345f, 0.295f);
            Color groove = new Color(0.055f, 0.070f, 0.060f);
            Color bevel = new Color(0.45f, 0.48f, 0.41f);

            float[,] glyphs =
            {
                { 0.14f, 0.20f }, { 0.86f, 0.18f }, { 0.15f, 0.80f },
                { 0.85f, 0.79f }, { 0.33f, 0.63f }, { 0.67f, 0.37f },
                { 0.50f, 0.84f }, { 0.50f, 0.14f },
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    float v = (float)y / (h - 1);
                    float n = Sample(n1, g1x, g1y, u, v) * 0.58f + Sample(n2, g2x, g2y, u, v) * 0.42f;
                    Color c = Color.Lerp(dark, light, Mathf.Clamp01(n * 1.12f));

                    float crack = Mathf.Abs(Mathf.PerlinNoise(u * 23f * aspect + 3.7f, v * 23f + 1.3f) - 0.5f);
                    if (crack < 0.006f) c *= Mathf.Lerp(0.58f, 1f, crack / 0.006f);

                    float seamU = Mathf.Min(Mathf.Abs(u - 0.25f), Mathf.Min(Mathf.Abs(u - 0.75f), Mathf.Abs(u - 0.5f))) * aspect;
                    float seamV = Mathf.Min(Mathf.Abs(v - 0.33f), Mathf.Abs(v - 0.67f));
                    float seam = Mathf.Min(seamU, seamV);
                    if (seam < 0.008f) c *= Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0.002f, 0.008f, seam));

                    float carve = 0f;
                    for (int g = 0; g < glyphs.GetLength(0); g++)
                    {
                        float gu = Mathf.Abs(u - glyphs[g, 0]) * aspect / 0.105f;
                        float gv = Mathf.Abs(v - glyphs[g, 1]) / 0.105f;
                        float m = Mathf.Max(gu, gv);
                        if (m > 1.05f) continue;

                        float d = Mathf.Min(Mathf.Abs(m - 0.90f), Mathf.Abs(m - 0.62f));
                        d = Mathf.Min(d, Mathf.Abs(m - 0.33f));
                        bool notch = (gu > 0.66f && Mathf.Abs(gv - 0.16f) < 0.075f)
                                     || (gv > 0.66f && Mathf.Abs(gu - 0.16f) < 0.075f);
                        if (d < 0.075f && !notch)
                            carve = Mathf.Max(carve, Mathf.Clamp01((0.075f - d) / 0.025f));
                        if (gu < 0.12f && gv < 0.12f) carve = 1f;
                    }

                    if (carve > 0.004f)
                        c = Color.Lerp(c, groove, 0.62f * carve);
                    else
                    {
                        float bevelMask = 0f;
                        for (int g = 0; g < glyphs.GetLength(0); g++)
                        {
                            float gu = Mathf.Abs((u + 0.004f / aspect) - glyphs[g, 0]) * aspect / 0.105f;
                            float gv = Mathf.Abs((v - 0.004f) - glyphs[g, 1]) / 0.105f;
                            float m = Mathf.Max(gu, gv);
                            float d = Mathf.Min(Mathf.Abs(m - 0.90f), Mathf.Abs(m - 0.62f));
                            d = Mathf.Min(d, Mathf.Abs(m - 0.33f));
                            if (m <= 1.05f && d < 0.075f) bevelMask = 1f;
                        }
                        if (bevelMask > 0f) c = Color.Lerp(c, bevel, 0.18f);
                    }

                    float dx = u - 0.5f;
                    float dy = v - 0.5f;
                    float vig = Mathf.Clamp01(1f - (dx * dx + dy * dy) * 1.55f);
                    c *= 0.44f + 0.56f * vig;

                    px[y * w + x] = new Color32(
                        (byte)(Mathf.Clamp01(c.r) * 255f),
                        (byte)(Mathf.Clamp01(c.g) * 255f),
                        (byte)(Mathf.Clamp01(c.b) * 255f), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w / 21.6f);
        }

        static float Sample(float[,] grid, int nx, int ny, float u, float v)
        {
            float gx = Mathf.Clamp(u, 0f, 0.9999f) * nx;
            float gy = Mathf.Clamp(v, 0f, 0.9999f) * ny;
            int x0 = (int)gx, y0 = (int)gy;
            float fx = gx - x0, fy = gy - y0;
            float a = Mathf.Lerp(grid[x0, y0], grid[x0 + 1, y0], fx);
            float b = Mathf.Lerp(grid[x0, y0 + 1], grid[x0 + 1, y0 + 1], fx);
            return Mathf.Lerp(a, b, fy);
        }
    }
}
