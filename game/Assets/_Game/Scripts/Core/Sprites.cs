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

        public static Texture2D SpecialtyIcon => RegionProfile.Theme == RegionTheme.Forest || RegionProfile.Theme == RegionTheme.Desert
            ? Make("flatbreadIcon", 64, 64, (u, v) =>
            {
                float x = u - 0.5f;
                float y = (v - 0.5f) * 1.32f;
                float edge = new Vector2(x, y).magnitude;
                Color color = edge > 0.36f ? Art.Hex("#EAC28A") : Art.Hex("#B36136");
                if (edge < 0.32f && Mathf.Sin(x * 54f) * Mathf.Cos(y * 44f) > 0.76f) color = Art.Hex("#527D49");
                color.a = Aa(edge - 0.46f, 0.036f);
                return color;
            })
            : AdanaIcon;

        public static Texture2D Gem => Make("diamondGem", 64, 64, (u, v) =>
        {
            float x = Mathf.Abs(u - 0.5f);
            float y = v - 0.5f;
            float edge = Mathf.Max(x + (y < 0f ? -y * 0.9f : y * 0.45f) - 0.40f, y - 0.28f);
            Color facet = y < 0f ? Art.Hex("#36BBDC") : x < 0.15f ? Art.Hex("#DDFAFF") : Art.Hex("#78DEFA");
            facet.a = Aa(edge, 0.025f);
            return facet;
        });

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

        // Soft radial light behind upgrade icons, with faint rays.
        public static Texture2D Glow => Make("glow", 128, 128, (u, v) =>
        {
            float x = u - 0.5f, y = v - 0.5f;
            float d = Mathf.Sqrt(x * x + y * y) * 2f;
            float rays = 0.75f + 0.25f * Mathf.Cos(Mathf.Atan2(y, x) * 10f);
            float a = Mathf.Clamp01(1f - d);
            return new Color(1f, 1f, 1f, a * a * rays);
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

        // ---- Sticker icons: flat colour layers with an automatic dark outline, 3x3 supersampled. ----
        private delegate bool Shape(float x, float y, float grow);
        private static readonly Color IconInk = new Color(0.24f, 0.14f, 0.08f);

        private static Texture2D Sticker(string key, params (Shape shape, Color color)[] layers) => Make(key, 128, 128, (u, v) =>
        {
            Color sum = Color.clear;
            for (int sy = 0; sy < 3; sy++)
            for (int sx = 0; sx < 3; sx++)
            {
                float x = u - 0.5f + (sx - 1) / 384f, y = v - 0.5f + (sy - 1) / 384f;
                Color c = Color.clear;
                for (int i = layers.Length - 1; i >= 0; i--)
                    if (layers[i].shape(x, y, 0f)) { c = layers[i].color; break; }
                if (c.a == 0f)
                    foreach (var l in layers)
                        if (l.shape(x, y, 0.04f)) { c = IconInk; break; }
                sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
            }
            sum /= 9f;
            return sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : Color.clear;
        });

        private static bool Disc(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r;

        public static Texture2D SwordIcon => Sticker("icon.sword",
            ((x, y, g) => { float q = (x + y) * 0.7071f, p = Mathf.Abs(y - x) * 0.7071f; float w = q < 0.3f ? 0.07f : 0.07f * Mathf.Clamp01((0.40f - q) / 0.1f); return q > -0.08f - g && q < 0.40f + g && p < w + g; }, Art.Hex("#E3E9EE")),
            ((x, y, g) => { float q = (x + y) * 0.7071f, p = (y - x) * 0.7071f; return q > 0f && q < 0.36f && p > 0f && p < 0.03f; }, Art.Hex("#B0BEC5")),
            ((x, y, g) => { float q = (x + y) * 0.7071f, p = Mathf.Abs(y - x) * 0.7071f; return q > -0.36f - g && q < -0.12f && p < 0.045f + g; }, Art.Hex("#7B4A2A")),
            ((x, y, g) => { float q = (x + y) * 0.7071f, p = Mathf.Abs(y - x) * 0.7071f; return q > -0.15f - g && q < -0.07f + g && p < 0.2f + g; }, Art.Hex("#F2B630")),
            ((x, y, g) => Disc(x, y, -0.27f, -0.27f, 0.065f + g), Art.Hex("#F2B630")));

        public static Texture2D BasketIcon => Sticker("icon.basket",
            ((x, y, g) => { float d = Mathf.Sqrt(x * x + (y - 0.06f) * (y - 0.06f)); return y > 0.08f && d > 0.26f - g && d < 0.31f + g; }, Art.Hex("#8D5524")),
            ((x, y, g) => Disc(x, y, -0.12f, 0.12f, 0.12f + g) || Disc(x, y, 0.13f, 0.13f, 0.11f + g), Art.Hex("#C0392B")),
            ((x, y, g) => y > -0.34f - g && y < 0.08f && Mathf.Abs(x) < 0.36f - (0.08f - y) * 0.3f + g, Art.Hex("#C98545")),
            ((x, y, g) => g == 0f && y > -0.32f && y < 0.06f && Mathf.Abs(x) < 0.34f - (0.08f - y) * 0.3f && Mathf.Repeat(x * 7f + y * 3f, 1f) < 0.22f, Art.Hex("#9E5E2C")),
            ((x, y, g) => y > 0.04f - g && y < 0.14f + g && Mathf.Abs(x) < 0.4f + g, Art.Hex("#8D5524")));

        public static Texture2D ChefHatIcon => Sticker("icon.chefhat",
            ((x, y, g) => Disc(x, y, -0.18f, 0.1f, 0.17f + g) || Disc(x, y, 0.18f, 0.1f, 0.17f + g) || Disc(x, y, 0f, 0.2f, 0.21f + g), Color.white),
            ((x, y, g) => Mathf.Abs(x) < 0.25f + g && y > -0.34f - g && y < 0.02f, Art.Hex("#F4F6F7")),
            ((x, y, g) => g == 0f && Mathf.Abs(x) < 0.25f && y > -0.25f && y < -0.17f, Art.Hex("#E53935")),
            ((x, y, g) => g == 0f && (Disc(x, y, -0.07f, 0.24f, 0.07f) || Disc(x, y, 0.2f, 0.12f, 0.05f)), Art.Hex("#E3E9EE")));

        private static bool ShieldShape(float x, float y, float g)
            => (y > -0.04f && y < 0.38f + g && Mathf.Abs(x) < 0.33f + g)
               || (y <= -0.04f && x * x / ((0.33f + g) * (0.33f + g)) + (y + 0.04f) * (y + 0.04f) / ((0.38f + g) * (0.38f + g)) < 1f);

        public static Texture2D ShieldIcon => Sticker("icon.shield",
            ((x, y, g) => ShieldShape(x, y, g), Art.Hex("#F2B630")),
            ((x, y, g) => g == 0f && ShieldShape(x, y, -0.06f), Art.Hex("#1E6FD9")),
            ((x, y, g) => g == 0f && ShieldShape(x, y, -0.06f) && (Mathf.Abs(x) < 0.05f || Mathf.Abs(y - 0.1f) < 0.05f), Art.Hex("#F2B630")));

        public static Texture2D BowIcon => Sticker("icon.bow",
            ((x, y, g) => { float d = Mathf.Sqrt((x + 0.28f) * (x + 0.28f) + y * y); return Mathf.Abs(d - 0.44f) < 0.045f + g && Mathf.Abs(y) < 0.4f + g && x > -0.2f; }, Art.Hex("#8D5524")),
            ((x, y, g) => g == 0f && Mathf.Abs(x + 0.1f) < 0.012f && Mathf.Abs(y) < 0.4f, Art.Hex("#ECEFF1")),
            ((x, y, g) => Mathf.Abs(y) < 0.025f + g && x > -0.42f - g && x < 0.3f, Art.Hex("#D7B98E")),
            ((x, y, g) => x > 0.26f - g && x < 0.45f + g && Mathf.Abs(y) < (0.45f - x) * 0.55f + g, Art.Hex("#B0BEC5")),
            ((x, y, g) => x > -0.44f - g && x < -0.3f + g && Mathf.Abs(y) < 0.09f + g && Mathf.Abs(y) > 0.02f - g, Art.Hex("#E53935")));

        public static Texture2D BootIcon => Sticker("icon.boot",
            ((x, y, g) => (x > -0.24f - g && x < 0.06f + g && y > -0.12f && y < 0.36f + g) || (x > -0.24f - g && x < 0.36f + g && y > -0.3f - g && y < -0.02f && (x < 0.2f || Disc(x, y, 0.2f, -0.16f, 0.16f + g))), Art.Hex("#8D5524")),
            ((x, y, g) => x > -0.26f - g && x < 0.38f + g && y > -0.36f - g && y < -0.26f, Art.Hex("#4E2E16")),
            ((x, y, g) => x > -0.27f - g && x < 0.09f + g && y > 0.26f && y < 0.38f + g, Art.Hex("#F2B630")),
            ((x, y, g) => g == 0f && x < -0.3f && x > -0.46f && (Mathf.Abs(y - 0.12f) < 0.025f || Mathf.Abs(y + 0.02f) < 0.025f || Mathf.Abs(y - 0.26f) < 0.025f), Art.Hex("#FFFFFF")));

        public static Texture2D HeartIcon => Sticker("icon.heart",
            ((x, y, g) => { float s = 2.4f / (1f + g * 2.6f), a = x * s, b = (y + 0.05f) * s; float k = a * a + b * b - 1f; return k * k * k - a * a * b * b * b < 0f; }, Art.Hex("#E53935")),
            ((x, y, g) => g == 0f && Disc(x, y, -0.15f, 0.12f, 0.06f), Art.Hex("#FF8A80")));

        public static Texture2D StarIcon => Sticker("icon.star",
            ((x, y, g) => { float a = Mathf.Atan2(y, x), r = Mathf.Sqrt(x * x + y * y); float k = Mathf.Cos(5f * (a - Mathf.PI / 2f)) * 0.5f + 0.5f; return r < Mathf.Lerp(0.2f, 0.45f, Mathf.Pow(k, 1.6f)) + g; }, Art.Hex("#FFC21A")),
            ((x, y, g) => { if (g != 0f) return false; float a = Mathf.Atan2(y, x), r = Mathf.Sqrt(x * x + y * y); float k = Mathf.Cos(5f * (a - Mathf.PI / 2f)) * 0.5f + 0.5f; return r < Mathf.Lerp(0.2f, 0.45f, Mathf.Pow(k, 1.6f)) - 0.08f && x < 0f; }, Art.Hex("#FFE082")));

        public static Texture2D FlameIcon => Sticker("icon.flame",
            ((x, y, g) => { float w = (0.36f - (y + 0.18f) * 0.5f) ; return (Disc(x, y, 0f, -0.14f, 0.26f + g)) || (y > -0.14f && y < 0.42f + g && Mathf.Abs(x - 0.05f * (y + 0.14f)) < Mathf.Max(0f, (0.42f - y) * 0.48f) + g); }, Art.Hex("#FF7A1A")),
            ((x, y, g) => g == 0f && (Disc(x, y, 0f, -0.18f, 0.15f) || (y > -0.18f && y < 0.12f && Mathf.Abs(x) < (0.12f - y) * 0.5f)), Art.Hex("#FFD54F")));

        public static Texture2D SnowflakeIcon => Sticker("icon.snow",
            ((x, y, g) => FlakeDist(x, y) < 0.06f + g, Art.Hex("#3D8BD4")),
            ((x, y, g) => g == 0f && FlakeDist(x, y) < 0.03f, Art.Hex("#E8F4FF")));

        private static float FlakeDist(float x, float y)
        {
            float d = 9f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + Mathf.PI / 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                d = Mathf.Min(d, DistSeg(x, y, 0f, 0f, c * 0.38f, s * 0.38f));
                float bx = c * 0.22f, by = s * 0.22f;
                for (int k = -1; k <= 1; k += 2)
                {
                    float b = a + k * 0.75f;
                    d = Mathf.Min(d, DistSeg(x, y, bx, by, bx + Mathf.Cos(b) * 0.12f, by + Mathf.Sin(b) * 0.12f));
                }
            }
            return d;
        }

        public static Texture2D CoinIcon => Sticker("icon.coin",
            ((x, y, g) => Disc(x, y, 0f, 0f, 0.4f + g), Art.Hex("#E0A21A")),
            ((x, y, g) => g == 0f && Disc(x, y, 0f, 0f, 0.31f), Art.Hex("#FFC93C")),
            ((x, y, g) => g == 0f && ((Mathf.Abs(x) < 0.045f && Mathf.Abs(y) < 0.2f) || (Mathf.Abs(y) < 0.04f && Mathf.Abs(x) < 0.13f)), Art.Hex("#B57A0E")));

        public static Texture2D DrinkIcon => Sticker("icon.drink",
            ((x, y, g) => y > -0.38f - g && y < 0.3f + g && Mathf.Abs(x) < 0.2f + (y + 0.38f) * 0.12f + g, Art.Hex("#ECEFF1")),
            ((x, y, g) => g == 0f && y > -0.33f && y < 0.14f && Mathf.Abs(x) < 0.15f + (y + 0.38f) * 0.12f, Art.Hex("#FFFFFF")),
            ((x, y, g) => g == 0f && y > 0.1f && y < 0.16f && Mathf.Abs(x) < 0.25f, Art.Hex("#90CAF9")),
            ((x, y, g) => Mathf.Abs(x - 0.12f - (y - 0.3f) * 0.3f) < 0.025f + g && y > 0.1f && y < 0.46f + g, Art.Hex("#E53935")));

        private static bool SpeakerShape(float x, float y, float g)
            => (x > -0.34f - g && x < -0.14f + g && Mathf.Abs(y) < 0.13f + g)
               || (x >= -0.16f && x < 0.06f + g && Mathf.Abs(y) < 0.13f + (x + 0.16f) * 1.3f + g);

        public static Texture2D SpeakerIcon => Sticker("icon.speaker",
            ((x, y, g) => SpeakerShape(x, y, g), Art.Hex("#37474F")),
            ((x, y, g) => { float d = Mathf.Sqrt((x - 0.02f) * (x - 0.02f) + y * y); return x > 0.12f && ((d > 0.17f - g && d < 0.23f + g) || (d > 0.3f - g && d < 0.36f + g)) && Mathf.Abs(y) < (x - 0.02f) * 1.1f; }, Art.Hex("#2F9E8F")));

        public static Texture2D SpeakerOffIcon => Sticker("icon.speakeroff",
            ((x, y, g) => SpeakerShape(x, y, g), Art.Hex("#37474F")),
            ((x, y, g) => x > 0.1f - g && x < 0.42f + g && (Mathf.Abs((x - 0.26f) - y) < 0.05f + g || Mathf.Abs((x - 0.26f) + y) < 0.05f + g) && Mathf.Abs(y) < 0.17f + g, Art.Hex("#E53935")));

        public static Texture2D GlobeIcon => Sticker("icon.globe",
            ((x, y, g) => Disc(x, y, 0f, 0f, 0.4f + g), Art.Hex("#42A5F5")),
            ((x, y, g) => g == 0f && (Disc(x, y, -0.12f, 0.1f, 0.14f) || Disc(x, y, 0.14f, -0.14f, 0.12f) || Disc(x, y, 0.18f, 0.18f, 0.07f)), Art.Hex("#66BB6A")),
            ((x, y, g) => { if (g != 0f || !Disc(x, y, 0f, 0f, 0.4f)) return false; float ex = x / 0.2f; return Mathf.Abs(y) < 0.018f || Mathf.Abs(x) < 0.018f || Mathf.Abs(Mathf.Sqrt(Mathf.Max(0f, 1f - y * y / 0.16f)) * 0.2f - Mathf.Abs(x)) < 0.018f; }, Art.Hex("#E3F2FD")));

        public static Texture2D ResetIcon => Sticker("icon.reset",
            ((x, y, g) => { float d = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x); return d > 0.22f - g && d < 0.34f + g && !(a > 0.2f && a < 1.2f); }, Art.Hex("#FFB74D")),
            ((x, y, g) => { float px = x - 0.3f, py = y - 0.14f; return py < 0.02f + g && py > -0.2f - g && Mathf.Abs(px) < (py + 0.2f) * 0.9f + g; }, Art.Hex("#FFB74D")));

        // Three dots joined by two lines.
        public static Texture2D ShareIcon => Sticker("icon.share",
            ((x, y, g) => Mathf.Min(DistSeg(x, y, -0.2f, 0f, 0.2f, 0.24f), DistSeg(x, y, -0.2f, 0f, 0.2f, -0.24f)) < 0.045f + g, Art.Hex("#90A4AE")),
            ((x, y, g) => Disc(x, y, -0.22f, 0f, 0.13f + g) || Disc(x, y, 0.2f, 0.24f, 0.13f + g) || Disc(x, y, 0.2f, -0.24f, 0.13f + g), Art.Hex("#42A5F5")));

        private static float DistSeg(float u, float v, float ax, float ay, float bx, float by)
        {
            Vector2 p = new Vector2(u, v), a = new Vector2(ax, ay), b = new Vector2(bx, by);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return Vector2.Distance(p, a + (b - a) * t);
        }
    }
}
