using System.Collections.Generic;
using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>
    /// Visual identity of "AR Nishon Ovchisi" (orange / teal on deep purple): colours, font and procedurally generated UI sprites (rounded panels, circles,
    /// gradients). Generating sprites in code means the project needs no imported texture assets.
    /// </summary>
    public static class UITheme
    {
        // Palette — deep navy background with neon accents.
        public static readonly Color Background = new Color(0.07f, 0.05f, 0.14f, 1f);
        public static readonly Color Panel = new Color(0.13f, 0.09f, 0.24f, 0.94f);
        public static readonly Color PanelLight = new Color(0.22f, 0.16f, 0.36f, 0.96f);
        public static readonly Color Scrim = new Color(0.01f, 0.02f, 0.06f, 0.72f);
        public static readonly Color Primary = new Color(1.00f, 0.62f, 0.11f);   // orange
        public static readonly Color Secondary = new Color(0.18f, 0.77f, 0.71f); // teal
        public static readonly Color Accent = new Color(1.00f, 0.78f, 0.18f);    // gold
        public static readonly Color Success = new Color(0.25f, 0.90f, 0.50f);
        public static readonly Color Danger = new Color(1.00f, 0.30f, 0.30f);
        public static readonly Color Muted = new Color(0.55f, 0.62f, 0.78f);
        public static readonly Color Text = new Color(0.95f, 0.97f, 1.00f);
        public static readonly Color Dark = new Color(0.08f, 0.06f, 0.15f);

        static Font font;
        public static Font Font
        {
            get
            {
                if (font != null) return font;
                // Unity 2022.2+ ships "LegacyRuntime.ttf"; older versions ship "Arial.ttf".
                try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { /* fall through */ }
                if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                if (font == null) font = Font.CreateDynamicFontFromOSFont("Roboto", 32);
                return font;
            }
        }

        static readonly Dictionary<int, Sprite> rounded = new Dictionary<int, Sprite>();
        static Sprite circle, softCircle, ringSprite, vGradient;

        /// <summary>White rounded rectangle, 9-sliced so it scales to any size.</summary>
        public static Sprite Rounded(int radius = 28)
        {
            if (rounded.TryGetValue(radius, out var s) && s != null) return s;
            int size = radius * 2 + 4;
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px); tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius + 1, radius + 1, radius + 1, radius + 1));
            rounded[radius] = s;
            return s;
        }

        public static Sprite Circle => circle != null ? circle : (circle = RadialSprite(128, (d) => Mathf.Clamp01((0.5f - d) * 128f)));
        public static Sprite SoftCircle => softCircle != null ? softCircle : (softCircle = RadialSprite(64, (d) => Mathf.Clamp01(1f - d * 2f) * Mathf.Clamp01(1f - d * 2f)));
        public static Sprite RingSprite => ringSprite != null ? ringSprite : (ringSprite = RadialSprite(128, (d) =>
            Mathf.Clamp01((0.5f - d) * 128f) * Mathf.Clamp01((d - 0.40f) * 128f)));

        static Sprite star;
        /// <summary>Five-pointed star (result screen rating).</summary>
        public static Sprite Star
        {
            get
            {
                if (star != null) return star;
                const int n = 128;
                var pts = new Vector2[10];
                for (int i = 0; i < 10; i++)
                {
                    float r = i % 2 == 0 ? 0.48f : 0.2f;
                    float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                    pts[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.47f + Mathf.Sin(a) * r);
                }
                var tex = NewTex(n, n);
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // 2×2 supersampling for smooth edges
                    int inside = 0;
                    for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                        if (InPolygon(new Vector2((x + 0.25f + sx * 0.5f) / n, (y + 0.25f + sy * 0.5f) / n), pts)) inside++;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(inside * 255 / 4));
                }
                tex.SetPixels32(px); tex.Apply();
                star = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                return star;
            }
        }

        static Sprite heart;
        /// <summary>Heart icon (lives). Implicit heart curve (x²+y²−1)³ − x²y³ ≤ 0, supersampled.</summary>
        public static Sprite Heart
        {
            get
            {
                if (heart != null) return heart;
                const int n = 128;
                var tex = NewTex(n, n);
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float fx = ((x + 0.25f + sx * 0.5f) / n - 0.5f) * 2.6f;
                        float fy = ((y + 0.25f + sy * 0.5f) / n - 0.45f) * 2.6f;
                        float a = fx * fx + fy * fy - 1f;
                        if (a * a * a - fx * fx * fy * fy * fy <= 0f) inside++;
                    }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(inside * 255 / 4));
                }
                tex.SetPixels32(px); tex.Apply();
                heart = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                return heart;
            }
        }

        static bool InPolygon(Vector2 p, Vector2[] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) c = !c;
            return c;
        }

        /// <summary>Vertical white→transparent gradient, tinted by Image.color.</summary>
        public static Sprite VerticalGradient
        {
            get
            {
                if (vGradient != null) return vGradient;
                var tex = NewTex(2, 128);
                for (int y = 0; y < 128; y++)
                {
                    var c = new Color(1, 1, 1, y / 127f);
                    tex.SetPixel(0, y, c); tex.SetPixel(1, y, c);
                }
                tex.Apply();
                vGradient = Sprite.Create(tex, new Rect(0, 0, 2, 128), new Vector2(0.5f, 0.5f));
                return vGradient;
            }
        }

        static Sprite RadialSprite(int size, System.Func<float, float> alphaByDistance)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2((x + 0.5f) / size, (y + 0.5f) / size), new Vector2(0.5f, 0.5f));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(alphaByDistance(d) * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Texture2D NewTex(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }
    }
}
