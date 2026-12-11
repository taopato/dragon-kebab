using System;
using System.Collections.Generic;
using UnityEngine;

namespace DragonKebab
{
    // Procedural textures and sprites so the prototype needs no image files.
    public static class Sprites
    {
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        private static Texture2D Make(string key, int w, int h, Func<float, float, Color> pixel)
        {
            if (textures.TryGetValue(key, out Texture2D t)) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = key };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
            t.SetPixels(px);
            t.Apply(true, false);
            textures[key] = t;
            return t;
        }

        private static float Aa(float d, float px = 0.012f) => Mathf.Clamp01(0.5f - d / px);

        public static Texture2D Circle => Make("circle", 128, 128, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) - 0.48f;
            return new Color(1, 1, 1, Aa(d));
        });

        public static Sprite CustomerFace(CustomerMood mood)
        {
            string key = "customerFace" + mood;
            if (sprites.TryGetValue(key, out var face)) return face;
            Color fill = mood switch
            {
                CustomerMood.Happy => Art.Hex("#A5DE83"),
                CustomerMood.Waiting => Art.Hex("#FFD76B"),
                _ => Art.Hex("#FD897B")
            };
            Color line = Art.Hex("#332620");
            var texture = Make(key, 64, 64, (u, v) =>
            {
                float x = u - 0.5f;
                float y = v - 0.5f;
                float edge = new Vector2(x, y).magnitude;
                float eyes = Vector2.Distance(new Vector2(Mathf.Abs(x), y), new Vector2(0.15f, 0.11f));
                float curve = mood == CustomerMood.Waiting ? 0f : (mood == CustomerMood.Happy ? 1.8f : -1.8f);
                float mouthY = -0.16f + curve * (x * x - 0.012f);
                bool mouth = Mathf.Abs(x) < 0.19f && Mathf.Abs(y - mouthY) < 0.023f;
                bool brow = mood == CustomerMood.Angry && Mathf.Abs(x) > 0.07f && Mathf.Abs(x) < 0.25f
                    && Mathf.Abs(y - 0.13f - 0.65f * Mathf.Abs(x)) < 0.025f;
                Color color = eyes < 0.05f || mouth || brow || edge > 0.43f ? line : fill;
                color.a = Aa(edge - 0.47f, 0.025f);
                return color;
            });
            return Of(texture);
        }

        public static Texture2D Flame => Make("streakFlame", 64, 64, (u, v) =>
        {
            float body = Vector2.Distance(new Vector2((u - 0.5f) * 1.05f, v - 0.39f), Vector2.zero) - 0.27f;
            float taper = Mathf.Max(Mathf.Abs(u - Mathf.Lerp(0.53f, 0.43f, v)) - (0.94f - v) * 0.43f, v - 0.94f);
            taper = Mathf.Max(taper, 0.38f - v);
            float tip = Vector2.Distance(new Vector2((u - 0.53f) * 1.6f, v - 0.35f), Vector2.zero) - 0.11f;
            Color color = Color.Lerp(Art.Hex("#FFAD55"), Art.Hex("#FFF1B1"), Aa(tip, 0.04f));
            color.a = Aa(Mathf.Min(body, taper), 0.035f);
            return color;
        });

        public static Texture2D SoftShadow => Make("shadow", 64, 64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float a = Mathf.Clamp01(1f - d);
            return new Color(0, 0, 0, a * a * 0.55f);
        });

        public static Texture2D Ring => Make("ring", 256, 256, (u, v) =>
        {
            float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
            float ring = Mathf.Min(Aa(r - 0.48f, 0.006f), Aa(0.40f - r, 0.006f));
            float fill = Aa(r - 0.40f, 0.006f) * 0.22f;
            return new Color(1, 1, 1, Mathf.Max(ring, fill));
        });

        // Dashed rounded square for unlock pads.
        public static Texture2D DashedSquare => Make("dashed", 256, 256, (u, v) =>
        {
            float x = Mathf.Abs(u - 0.5f), y = Mathf.Abs(v - 0.5f);
            float box = Mathf.Max(x, y);
            float border = Mathf.Min(Aa(box - 0.47f, 0.006f), Aa(0.42f - box, 0.006f));
            float t = x > y ? v : u;
            float dash = Mathf.Repeat(t * 7f, 1f) < 0.62f ? 1f : 0f;
            float fill = Aa(box - 0.42f, 0.006f) * 0.28f;
            return new Color(1, 1, 1, Mathf.Max(border * dash, fill));
        });

        public static Texture2D RoundRectTex => Make("roundrect", 64, 64, (u, v) =>
        {
            float r = 0.32f;
            float x = Mathf.Max(Mathf.Abs(u - 0.5f) - (0.5f - r), 0f);
            float y = Mathf.Max(Mathf.Abs(v - 0.5f) - (0.5f - r), 0f);
            float d = Mathf.Sqrt(x * x + y * y) - r;
            return new Color(1, 1, 1, Aa(d, 0.02f));
        });

        public static Sprite RoundRect
        {
            get
            {
                if (sprites.TryGetValue("rr", out Sprite s)) return s;
                s = Sprite.Create(RoundRectTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
                sprites["rr"] = s;
                return s;
            }
        }

        public static Sprite Of(Texture2D t)
        {
            if (sprites.TryGetValue(t.name, out Sprite s)) return s;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            sprites[t.name] = s;
            return s;
        }

        public static Texture2D Bill => Make("bill", 128, 80, (u, v) =>
        {
            float x = Mathf.Abs(u - 0.5f), y = Mathf.Abs(v - 0.5f);
            if (x > 0.48f || y > 0.46f) return Color.clear;
            Color dark = new Color(0.16f, 0.52f, 0.22f), light = new Color(0.45f, 0.86f, 0.38f);
            if (x > 0.42f || y > 0.36f) return dark;
            float c = Vector2.Distance(new Vector2(u * 1.6f, v), new Vector2(0.8f, 0.5f));
            if (c < 0.22f) return c < 0.16f ? light * 1.1f : dark;
            return light;
        });

        public static Texture2D KebabIcon => Make("kebabicon", 128, 128, (u, v) =>
        {
            // Diagonal skewer with three meat chunks and a pepper.
            Vector2 p = new Vector2(u - 0.5f, v - 0.5f);
            Vector2 dir = new Vector2(0.707f, 0.707f);
            float along = Vector2.Dot(p, dir);
            float across = Mathf.Abs(Vector2.Dot(p, new Vector2(-dir.y, dir.x)));
            Color col = Color.clear;
            if (across < 0.025f && Mathf.Abs(along) < 0.47f) col = new Color(0.62f, 0.45f, 0.28f);
            float[] centers = { -0.24f, -0.02f, 0.2f };
            for (int i = 0; i < 3; i++)
            {
                float d = Vector2.Distance(new Vector2(along, across), new Vector2(centers[i], 0f));
                if (d < 0.11f) col = d < 0.085f ? new Color(0.72f, 0.33f, 0.18f) : new Color(0.42f, 0.18f, 0.1f);
            }
            float dp = Vector2.Distance(new Vector2(along, across), new Vector2(0.37f, 0f));
            if (dp < 0.06f) col = new Color(0.3f, 0.7f, 0.2f);
            return col;
        });

        public static Texture2D AdanaIcon => Make("adanaicon", 128, 128, (u, v) =>
        {
            float along = (u + v - 1f) * 0.707f;
            float across = Mathf.Abs(u - v) * 0.707f;
            float end = Mathf.Max(0f, Mathf.Abs(along + 0.03f) - 0.23f);
            float edge = end * end + across * across;
            if (edge < 0.012f) return edge < 0.007f ? Art.Hex("#B64529") : Art.Hex("#792A19");
            return across < 0.025f && Mathf.Abs(along) < 0.47f ? Art.Hex("#B8864B") : Color.clear;
        });

        public static Texture2D AyranIcon => Make("ayranicon", 128, 128, (u, v) =>
        {
            // Tapered white cup with a blue band and a foamy top.
            float half = Mathf.Lerp(0.2f, 0.27f, v);
            float x = Mathf.Abs(u - 0.5f);
            if (v < 0.1f || v > 0.86f) return Color.clear;
            if (x > half + 0.025f) return Color.clear;
            if (x > half) return new Color(0.55f, 0.6f, 0.68f);
            if (v > 0.78f) return new Color(1f, 1f, 0.98f);
            if (v > 0.38f && v < 0.52f) return new Color(0.2f, 0.55f, 0.9f);
            return new Color(0.96f, 0.95f, 0.92f);
        });

        public static Texture2D Heart => Make("heart", 128, 128, (u, v) =>
        {
            float x = (u - 0.5f) * 2.4f, y = (v - 0.45f) * 2.4f;
            float a = x * x + y * y - 1f;
            bool inside = a * a * a - x * x * y * y * y < 0f;
            return inside ? Color.white : Color.clear;
        });

        public static Texture2D Play => Make("play", 128, 128, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
            if (d > 0.48f) return Color.clear;
            bool tri = u > 0.38f && u < 0.72f && Mathf.Abs(v - 0.5f) < (0.72f - u) * 0.62f;
            return tri ? Color.white : new Color(0.12f, 0.12f, 0.14f, 0.9f);
        });

        public static Texture2D Vignette => Make("vignette", 128, 128, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) / 0.7071f;
            return new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d)));
        });

        public static Texture2D Speed => Make("speed", 128, 128, (u, v) =>
        {
            // Two upward chevrons.
            for (int k = 0; k < 2; k++)
            {
                float y0 = 0.3f + k * 0.28f;
                float d = Mathf.Abs((v - y0) - (0.32f - Mathf.Abs(u - 0.5f) * 0.9f));
                if (d < 0.07f && Mathf.Abs(u - 0.5f) < 0.36f) return Color.white;
            }
            return Color.clear;
        });

        public static Texture2D Arrow => Make("arrow", 128, 128, (u, v) =>
        {
            float x = Mathf.Abs(u - 0.5f);
            bool head = v < 0.55f && x < (0.55f - v) * 0.85f;
            bool shaft = v >= 0.5f && v < 0.95f && x < 0.12f;
            return head || shaft ? Color.white : Color.clear;
        });

        // Folded paper map with a route and a pin, for the HUD map button.
        public static Texture2D MapIcon => Make("mapicon", 128, 128, (u, v) =>
        {
            float x = u - 0.5f, y = v - 0.5f;
            if (Mathf.Abs(x) > 0.4f || Mathf.Abs(y) > 0.32f) return Color.clear;
            int panel = Mathf.Clamp(Mathf.FloorToInt((u - 0.1f) / 0.2667f), 0, 2);
            float skew = (panel % 2 == 0 ? 1f : -1f) * 0.04f * (((u - 0.1f) % 0.2667f) / 0.2667f - 0.5f);
            if (Mathf.Abs(y + skew) > 0.3f) return Color.clear;
            Color paper = panel == 1 ? new Color(0.86f, 0.80f, 0.64f) : new Color(0.96f, 0.91f, 0.76f);
            float route = Mathf.Abs(y - 0.12f * Mathf.Sin(u * 9f)) ;
            if (route < 0.025f && Mathf.Repeat(u * 10f, 1f) < 0.55f) return new Color(0.85f, 0.35f, 0.2f);
            float pin = Vector2.Distance(new Vector2(u, v), new Vector2(0.68f, 0.62f));
            if (pin < 0.07f) return new Color(0.85f, 0.2f, 0.15f);
            return paper;
        });

        // Cog wheel for the settings button.
        public static Texture2D Gear => Make("gear", 128, 128, (u, v) =>
        {
            float x = u - 0.5f, y = v - 0.5f;
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            float teeth = Mathf.Cos(a * 8f) > 0.2f ? 0.46f : 0.36f;
            float outer = Aa(r - teeth);
            float hole = Aa(r - 0.15f);
            return new Color(1, 1, 1, Mathf.Clamp01(outer - hole));
        });

        public static Texture2D Lock => Make("lock", 128, 128, (u, v) =>
        {
            float x = u - 0.5f;
            bool body = Mathf.Abs(x) < 0.27f && v > 0.14f && v < 0.56f;
            float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.58f));
            bool shackle = v > 0.56f && r > 0.13f && r < 0.21f;
            bool hole = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.38f)) < 0.06f || (Mathf.Abs(x) < 0.025f && v > 0.24f && v < 0.38f);
            return (body && !hole) || shackle ? Color.white : Color.clear;
        });

        public static Texture2D Check => Make("check", 128, 128, (u, v) =>
        {
            float d1 = DistSeg(u, v, 0.2f, 0.52f, 0.42f, 0.28f);
            float d2 = DistSeg(u, v, 0.42f, 0.28f, 0.82f, 0.74f);
            return new Color(1, 1, 1, Aa(Mathf.Min(d1, d2) - 0.075f));
        });

        public static Texture2D Star => Make("star", 128, 128, (u, v) =>
        {
            float x = u - 0.5f, y = v - 0.5f;
            float a = Mathf.Atan2(y, x), r = Mathf.Sqrt(x * x + y * y);
            float k = Mathf.Cos(5f * (a - Mathf.PI / 2f)) * 0.5f + 0.5f;
            float edge = Mathf.Lerp(0.2f, 0.47f, Mathf.Pow(k, 1.6f));
            return new Color(1, 1, 1, Aa(r - edge));
        });

        private static float DistSeg(float u, float v, float ax, float ay, float bx, float by)
        {
            Vector2 p = new Vector2(u, v), a = new Vector2(ax, ay), b = new Vector2(bx, by);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return Vector2.Distance(p, a + (b - a) * t);
        }
    }
}
