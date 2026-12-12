using UnityEngine;
using UnityEngine.UI;

namespace DragonKebab
{
    public static class Ui
    {
        private static Font font;
        // Chunky game font (Titan One, SIL OFL) with the built-in font as a last resort.
        public static Font Font => font ? font : font = Resources.Load<Font>("Fonts/TitanOne-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static bool GameFont => Font != null && Font.name.StartsWith("Titan");

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size, Vector2? anchor = null)
        {
            var rt = Rect("Image", parent, anchor ?? new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite == Sprites.RoundRect) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, Vector2 pos, Vector2 box, Vector2? anchor = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect("Label", parent, anchor ?? new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            // Titan One is wider and already heavy: slightly smaller, no faux bold.
            t.fontSize = GameFont ? Mathf.RoundToInt(size * 0.86f) : size;
            t.fontStyle = GameFont ? FontStyle.Normal : FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Outline Outline(Graphic g, Color c, float d = 3f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = c;
            o.effectDistance = new Vector2(d, -d);
            return o;
        }

        // Billboard world-space canvas for labels floating above objects.
        public static Canvas WorldCanvas(Transform parent, Vector3 localPos, Vector2 size, float scale)
        {
            var g = new GameObject("WorldCanvas", typeof(RectTransform));
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            var c = g.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)g.transform;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one * scale;
            return c;
        }

        public static bool TryApplySafeArea(RectTransform target, Rect area, int width, int height)
        {
            if (width <= 0 || height <= 0 || area.width <= 0f || area.height <= 0f) return false;
            var min = new Vector2(Mathf.Clamp01(area.xMin / width), Mathf.Clamp01(area.yMin / height));
            var max = new Vector2(Mathf.Clamp01(area.xMax / width), Mathf.Clamp01(area.yMax / height));
            if (max.x <= min.x || max.y <= min.y) return false;
            target.anchorMin = min;
            target.anchorMax = max;
            return true;
        }

        public static string Money(int v)
        {
            if (v >= 1000000) return (v / 1000000f).ToString("0.#", Loc.Culture) + "M";
            if (v >= 10000) return (v / 1000f).ToString("0.#", Loc.Culture) + "K";
            return v.ToString(Loc.Culture);
        }
    }
}
